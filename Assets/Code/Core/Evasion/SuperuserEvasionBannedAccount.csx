/// <summary>
/// A banned account and what was seen of it: names (normalized once, when added), client tokens, network hashes,
/// family-share owners it played on, and accounts linked to it. Each list keeps the newest <see cref="MaximumSeen"/>
/// (links <see cref="MaximumLinks"/>): adding past that drops the oldest.
/// </summary>
public sealed class SuperuserEvasionBannedAccount
{
	public const int MaximumSeen = 16;
	public const int MaximumLinks = 64;

	public string SteamId { get; private set; }
	public string Reason { get; private set; }

	/// <summary>When the ban was made (UTC seconds).</summary>
	public long BannedAt { get; private set; }

	List<string> _names = new List<string>();
	List<string> _normalized = new List<string>();
	SuperuserEvasionSeen _tokens = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _ips = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _subnets = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _familyOwners = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _links = new SuperuserEvasionSeen( MaximumLinks );

	public SuperuserEvasionBannedAccount( string steamId, string reason, long bannedAt )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
		Reason = reason ?? "";
		BannedAt = bannedAt;
	}

	/// <summary>A name the account used; names that normalize to nothing are kept for display but never compared.</summary>
	public void AddName( string name )
	{
		if ( string.IsNullOrWhiteSpace( name ) || name.Length > SuperuserEvasionProfile.MaximumIdentifierLength || _names.Contains( name ) ) return;
		if ( _names.Count >= MaximumSeen )
		{
			_names.RemoveAt( 0 );
			_normalized.RemoveAt( 0 );
		}

		_names.Add( name );
		_normalized.Add( SuperuserNameSimilarity.Normalize( name ) );
	}

	public void AddToken( string token ) => _tokens.Add( token );
	public void AddIp( string ipHash ) => _ips.Add( ipHash );
	public void AddSubnet( string subnetHash ) => _subnets.Add( subnetHash );

	/// <summary>An account that family-shared its game to this one.</summary>
	public void AddFamilyOwner( string steamId )
	{
		if ( SuperuserSteamId.IsValid( steamId ) ) _familyOwners.Add( steamId );
	}

	/// <summary>Another account tied to this one (by staff or an earlier match).</summary>
	public void AddLink( string steamId )
	{
		if ( SuperuserSteamId.IsValid( steamId ) ) _links.Add( steamId );
	}

	public List<string> Names() => _names.ToList();
	public List<string> Tokens() => _tokens.Values();
	public List<string> Ips() => _ips.Values();
	public List<string> Subnets() => _subnets.Values();
	public List<string> FamilyOwners() => _familyOwners.Values();
	public List<string> Links() => _links.Values();

	public bool HasToken( string token ) => _tokens.Has( token );
	public bool HasIp( string ipHash ) => _ips.Has( ipHash );
	public bool HasSubnet( string subnetHash ) => _subnets.Has( subnetHash );
	public bool HasFamilyOwner( string steamId ) => _familyOwners.Has( steamId );
	public bool IsLinked( string steamId ) => _links.Has( steamId );

	/// <summary>Name pairs a <see cref="SimilarName"/> call compares against this many player names.</summary>
	public int NamePairs( int playerNames ) => _normalized.Count * playerNames;

	/// <summary>
	/// How one of the player's names (<c>normalized</c> by <see cref="SuperuserNameSimilarity.Normalize"/>, <c>raw</c>
	/// as typed, same order) resembles one of this account's, in plain words; null when none does. Exact and contained
	/// matches always; names a letter or two apart only when <c>closeness</c>. Doesn't allocate unless it finds one.
	/// </summary>
	public string SimilarName( List<string> normalized, List<string> raw, bool closeness )
	{
		for ( var i = 0; i < normalized.Count; i++ )
		{
			for ( var j = 0; j < _normalized.Count; j++ )
			{
				var how = SuperuserNameSimilarity.Describe( normalized[i], _normalized[j], closeness );
				if ( how is not null ) return $"Name '{raw[i]}' and banned name '{_names[j]}': {how}";
			}
		}

		return null;
	}
}
