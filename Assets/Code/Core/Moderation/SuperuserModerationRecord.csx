/// <summary>
/// One moderation action against a player. Times are UTC Unix seconds; a restriction's expiry is fixed when it is made,
/// so it survives restarts unchanged. Expires 0 means permanent (restrictions) or not applicable (warn, note, kick).
/// </summary>
public sealed class SuperuserModerationRecord
{
	public const int MaximumReasonLength = 256;
	public const int MaximumIdLength = 64;
	public const int MaximumPoints = 10;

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

	/// <summary>The punishment template it was made from (counts toward that template's offences); empty when typed by hand.</summary>
	public string Template { get; private set; }

	/// <summary>Warning points (warnings only, 1-10); 0 for every other kind.</summary>
	public int Points { get; private set; }

	bool _classified;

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
		Template = "";
	}

	public bool IsRestriction => IsRestrictionKind( Kind );
	public bool IsPermanent => IsRestriction && Expires == 0;
	public bool IsRevoked => Revoked != 0;

	/// <summary>Bans and gags are lifted, warnings removed (their points stop counting); notes and kicks stay as they are.</summary>
	public bool Liftable => IsRestriction || Kind == SuperuserModerationKind.Warn;

	/// <summary>A restriction that wasn't lifted and hasn't expired at <c>now</c>.</summary>
	public bool IsActive( long now ) => IsRestriction && !IsRevoked && (Expires == 0 || Expires > now);

	public static bool IsRestrictionKind( SuperuserModerationKind kind )
		=> kind == SuperuserModerationKind.Ban || kind == SuperuserModerationKind.VoiceGag;

	/// <summary>Null when the record is well formed, else what is wrong (used for new records and for loaded ones).</summary>
	public string Problem()
	{
		if ( !IsId( Id ) ) return "The record id is missing or malformed.";
		if ( !SuperuserSteamId.IsValid( Target ) ) return "The target isn't a valid Steam ID.";
		if ( Actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !IsReason( Reason ) ) return $"A reason of 1-{MaximumReasonLength} printable characters is required.";
		if ( Template != "" && !SuperuserKey.IsValid( Template ) ) return "The template isn't a lowercase key.";
		if ( Kind == SuperuserModerationKind.Warn ? Points < 1 || Points > MaximumPoints : Points != 0 )
			return $"Warnings carry 1-{MaximumPoints} points; other records none.";
		if ( Created <= 0 || Created > SuperuserUtc.MaximumSeconds ) return "The creation time is out of range.";
		if ( Expires != 0 && (!IsRestriction || Expires <= Created || Expires > SuperuserUtc.MaximumSeconds) )
			return "Only bans and gags expire, after they are made and before the year 10000.";
		if ( !IsRevoked ) return null;
		if ( !Liftable || Revoked < Created || Revoked > SuperuserUtc.MaximumSeconds ) return "Only restrictions and warnings are lifted, after they are made.";
		if ( RevokedBy != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( RevokedBy ) ) return "Whoever lifted it isn't a valid Steam ID.";
		return IsReason( RevokeReason ) ? null : $"A lift reason of 1-{MaximumReasonLength} printable characters is required.";
	}

	/// <summary>
	/// Lifts the restriction (the record stays in history). A clock that stepped back can't put the lift before the
	/// record. Throws when it was already lifted or the actor or reason is invalid.
	/// </summary>
	public void Revoke( string actor, string reason, long now )
	{
		if ( IsRevoked ) throw new Exception( "This restriction was already lifted." );
		if ( !Liftable ) throw new Exception( "Only restrictions and warnings are lifted." );
		if ( actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( actor ) ) throw new Exception( "Whoever lifts it must be a valid Steam ID or the console." );
		if ( !IsReason( reason ) ) throw new Exception( $"A lift reason of 1-{MaximumReasonLength} printable characters is required." );
		Revoked = Math.Max( now, Created );
		RevokedBy = actor;
		RevokeReason = reason;
	}

	/// <summary>
	/// Sets the template and warning points, once, right after the record is made or read. Throws when called again or
	/// when they don't fit the record (a malformed template, points on anything but a warning, a warning without points).
	/// </summary>
	public void Classify( string template, int points )
	{
		if ( _classified ) throw new Exception( $"Record {Id} already has its template and points." );
		var key = template ?? "";
		if ( key != "" && !SuperuserKey.IsValid( key ) ) throw new Exception( "The template isn't a lowercase key." );
		if ( Kind == SuperuserModerationKind.Warn ? points < 1 || points > MaximumPoints : points != 0 )
			throw new Exception( $"Warnings carry 1-{MaximumPoints} points; other records none." );
		Template = key;
		Points = points;
		_classified = true;
	}

	/// <summary>
	/// 1-256 visible characters: no control characters and no invisible formatting (zero-width spaces, right-to-left
	/// overrides), which would let a player's text look different to staff than what is stored.
	/// </summary>
	public static bool IsReason( string text )
	{
		if ( string.IsNullOrWhiteSpace( text ) || text.Length > MaximumReasonLength ) return false;
		foreach ( var character in text )
			if ( char.IsControl( character ) || IsInvisible( character ) ) return false;
		return true;
	}

	// Unicode format characters that change how text shows without being seen; most text leaves at the first test
	static bool IsInvisible( char character )
	{
		if ( character < '\u00AD' ) return false;
		if ( character == '\u00AD' || character == '\u061C' || character == '\uFEFF' ) return true;
		if ( character < '\u200B' || character > '\u2069' ) return false;
		return character <= '\u200F' || (character >= '\u202A' && character <= '\u202E') || character >= '\u2060';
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
