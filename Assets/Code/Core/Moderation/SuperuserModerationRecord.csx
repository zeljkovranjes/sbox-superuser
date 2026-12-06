/// <summary>
/// One moderation action against a player. Times are UTC Unix seconds; a restriction's expiry is fixed when it is made,
/// so it survives restarts unchanged. Expires 0 means permanent (restrictions) or not applicable (warn, note, kick).
/// </summary>
public sealed class SuperuserModerationRecord
{
	public const int MaximumReasonLength = 256;
	public const int MaximumIdLength = 64;

	public string Id { get; private set; }
	public SuperuserModerationKind Kind { get; private set; }
	public string Target { get; private set; }

	/// <summary>A Steam ID, or <see cref="SuperuserRankResolver.Console"/>.</summary>
	public string Actor { get; private set; }

	public string Reason { get; private set; }
	public long Created { get; private set; }
	public long Expires { get; private set; }
	public long Revoked { get; private set; }
	public string RevokedBy { get; private set; }
	public string RevokeReason { get; private set; }

	public SuperuserModerationRecord( string id, SuperuserModerationKind kind, string target, string actor, string reason, long created, long expires )
	{
		Id = id;
		Kind = kind;
		Target = target;
		Actor = actor;
		Reason = reason;
		Created = created;
		Expires = expires;
		RevokedBy = "";
		RevokeReason = "";
	}

	public bool IsRestriction => IsRestrictionKind( Kind );
	public bool IsPermanent => IsRestriction && Expires == 0;
	public bool IsRevoked => Revoked != 0;

	/// <summary>A restriction that wasn't lifted and hasn't expired at <c>now</c>.</summary>
	public bool IsActive( long now ) => IsRestriction && !IsRevoked && (Expires == 0 || Expires > now);

	public static bool IsRestrictionKind( SuperuserModerationKind kind )
		=> kind == SuperuserModerationKind.Ban || kind == SuperuserModerationKind.TextMute || kind == SuperuserModerationKind.VoiceGag;

	/// <summary>Null when the record is well formed, else what is wrong (used for new records and for loaded ones).</summary>
	public string Problem()
	{
		if ( !IsId( Id ) ) return "The record id is missing or malformed.";
		if ( !SuperuserSteamId.IsValid( Target ) ) return "The target isn't a valid Steam ID.";
		if ( Actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !IsReason( Reason ) ) return $"A reason of 1-{MaximumReasonLength} printable characters is required.";
		if ( Created <= 0 || Created > SuperuserUtc.MaximumSeconds ) return "The creation time is out of range.";
		if ( Expires != 0 && (!IsRestriction || Expires <= Created || Expires > SuperuserUtc.MaximumSeconds) )
			return "Only bans, mutes and gags expire, after they are made and before the year 10000.";
		if ( !IsRevoked ) return null;
		if ( !IsRestriction || Revoked < Created || Revoked > SuperuserUtc.MaximumSeconds ) return "Only restrictions are lifted, after they are made.";
		if ( RevokedBy != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( RevokedBy ) ) return "Whoever lifted it isn't a valid Steam ID.";
		return IsReason( RevokeReason ) ? null : $"A lift reason of 1-{MaximumReasonLength} printable characters is required.";
	}

	/// <summary>Lifts the restriction (the record stays in history). Throws when it was already lifted.</summary>
	public void Revoke( string actor, string reason, long now )
	{
		if ( IsRevoked ) throw new Exception( "This restriction was already lifted." );
		Revoked = now;
		RevokedBy = actor;
		RevokeReason = reason;
	}

	public static bool IsReason( string text )
	{
		if ( string.IsNullOrWhiteSpace( text ) || text.Length > MaximumReasonLength ) return false;
		foreach ( var character in text )
			if ( char.IsControl( character ) ) return false;
		return true;
	}

	/// <summary>Record and request ids: 1-64 lowercase hex digits and dashes, as Guid.NewGuid().ToString() gives.</summary>
	public static bool IsId( string id )
	{
		if ( string.IsNullOrEmpty( id ) || id.Length > MaximumIdLength ) return false;
		foreach ( var character in id )
			if ( !((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f') || character == '-') ) return false;
		return true;
	}
}
