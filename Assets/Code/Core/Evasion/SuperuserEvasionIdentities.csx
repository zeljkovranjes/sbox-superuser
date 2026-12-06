/// <summary>
/// The identities kept for ban-evasion matching, one per account, with the server's salt for network hashes. At most
/// <see cref="MaximumAccounts"/> (its file must save within one frame): a newly seen account replaces the one seen longest ago that isn't pinned (banned).
/// </summary>
public sealed class SuperuserEvasionIdentities
{
	public const int MaximumAccounts = 2000;

	Dictionary<string, SuperuserEvasionIdentity> _byId = new Dictionary<string, SuperuserEvasionIdentity>();

	/// <summary>This server's salt for <see cref="SuperuserNetworkHash.Hash"/>; made once, kept with the identities.</summary>
	public string Salt { get; private set; }

	public int Count => _byId.Count;

	public SuperuserEvasionIdentities( string salt )
	{
		if ( !SuperuserNetworkHash.IsHex( salt ) ) throw new Exception( "The salt must be 32 lowercase hex digits." );
		Salt = salt;
	}

	/// <summary>The identity stored for this account, or null.</summary>
	public SuperuserEvasionIdentity Find( string steamId ) => steamId is not null && _byId.ContainsKey( steamId ) ? _byId[steamId] : null;

	/// <summary>
	/// The account's identity, made when new and marked seen at <c>now</c>. Null when every place holds a pinned identity.
	/// </summary>
	public SuperuserEvasionIdentity Seen( string steamId, long now )
	{
		var identity = Find( steamId );
		if ( identity is null )
		{
			if ( _byId.Count >= MaximumAccounts && !DropLeastRecent() ) return null;
			identity = new SuperuserEvasionIdentity( steamId );
			_byId[steamId] = identity;
		}

		identity.Seen( now );
		return identity;
	}

	/// <summary>Adds an identity read from storage. Null when added, else why not.</summary>
	public string Restore( SuperuserEvasionIdentity identity )
	{
		if ( identity is null ) return "The identity is missing.";
		if ( _byId.ContainsKey( identity.SteamId ) ) return $"{identity.SteamId} appears twice.";
		if ( _byId.Count >= MaximumAccounts ) return $"More than {MaximumAccounts} identities.";
		_byId[identity.SteamId] = identity;
		return null;
	}

	/// <summary>Every identity (a copy, for saving).</summary>
	public List<SuperuserEvasionIdentity> All() => _byId.Values.ToList();

	bool DropLeastRecent()
	{
		SuperuserEvasionIdentity oldest = null;
		foreach ( var identity in _byId.Values )
			if ( !identity.Pinned && (oldest is null || identity.LastSeen < oldest.LastSeen) ) oldest = identity;
		if ( oldest is null ) return false;
		_byId.Remove( oldest.SteamId );
		return true;
	}
}
