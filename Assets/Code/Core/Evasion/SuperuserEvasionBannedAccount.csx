/// <summary>A banned account and what was seen of it: names, client tokens and network hashes, and accounts linked to it.</summary>
public sealed class SuperuserEvasionBannedAccount
{
	public const int MaximumSeen = 16;
	public const int MaximumLinks = 64;

	public string SteamId { get; private set; }
	public string Reason { get; private set; }

	/// <summary>When the ban was made (UTC seconds).</summary>
	public long BannedAt { get; private set; }

	List<string> _names = new List<string>();
	HashSet<string> _tokens = new HashSet<string>();
	HashSet<string> _ips = new HashSet<string>();
	HashSet<string> _subnets = new HashSet<string>();
	HashSet<string> _links = new HashSet<string>();

	public SuperuserEvasionBannedAccount( string steamId, string reason, long bannedAt )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
		Reason = reason ?? "";
		BannedAt = bannedAt;
	}

	public void AddName( string name ) => AddTo( _names, name );
	public void AddToken( string token ) => AddTo( _tokens, token );
	public void AddIp( string ipHash ) => AddTo( _ips, ipHash );
	public void AddSubnet( string subnetHash ) => AddTo( _subnets, subnetHash );

	/// <summary>Another account tied to this one (by staff or an earlier match).</summary>
	public void AddLink( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) return;
		if ( _links.Count >= MaximumLinks ) throw new Exception( $"At most {MaximumLinks} linked accounts." );
		_links.Add( steamId );
	}

	public List<string> Names() => _names.ToList();
	public bool HasToken( string token ) => token != "" && _tokens.Contains( token );
	public bool HasIp( string ipHash ) => ipHash != "" && _ips.Contains( ipHash );
	public bool HasSubnet( string subnetHash ) => subnetHash != "" && _subnets.Contains( subnetHash );
	public bool IsLinked( string steamId ) => _links.Contains( steamId );

	static void AddTo( ICollection<string> into, string value )
	{
		if ( string.IsNullOrEmpty( value ) || value.Length > SuperuserEvasionProfile.MaximumIdentifierLength || into.Contains( value ) ) return;
		if ( into.Count >= MaximumSeen ) throw new Exception( $"At most {MaximumSeen} of each identifier per banned account." );
		into.Add( value );
	}
}
