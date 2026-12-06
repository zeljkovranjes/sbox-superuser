/// <summary>
/// What the host knows about a joining player. Identifiers are hashes the engine computed (never raw IPs); empty or
/// -1 means unknown. Lists are capped: extra items are refused, not silently cut.
/// </summary>
public sealed class SuperuserEvasionProfile
{
	public const int MaximumNames = 8;
	public const int MaximumFriends = 1000;
	public const int MaximumIdentifierLength = 128;

	public string SteamId { get; private set; }

	/// <summary>The account that owns the game when it is family-shared; empty when not.</summary>
	public string FamilyShareOwner { get; private set; }
	public string ClientToken { get; private set; }
	public string IpHash { get; private set; }
	public string SubnetHash { get; private set; }

	/// <summary>Days since the Steam account was made; -1 unknown.</summary>
	public int AccountAgeDays { get; private set; }
	public bool IsPrivate { get; private set; }

	/// <summary>Steam level; -1 unknown.</summary>
	public int SteamLevel { get; private set; }

	List<string> _names = new List<string>();
	HashSet<string> _friends = new HashSet<string>();

	public SuperuserEvasionProfile( string steamId, string name )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
		FamilyShareOwner = "";
		ClientToken = "";
		IpHash = "";
		SubnetHash = "";
		AccountAgeDays = -1;
		SteamLevel = -1;
		AddName( name );
	}

	/// <summary>Identifiers seen on this connection; null or too long counts as unknown.</summary>
	public void Identify( string familyShareOwner, string clientToken, string ipHash, string subnetHash )
	{
		FamilyShareOwner = SuperuserSteamId.IsValid( familyShareOwner ) ? familyShareOwner : "";
		ClientToken = Identifier( clientToken );
		IpHash = Identifier( ipHash );
		SubnetHash = Identifier( subnetHash );
	}

	/// <summary>What the Steam profile shows; -1 for an unknown age or level.</summary>
	public void Describe( int accountAgeDays, bool isPrivate, int steamLevel )
	{
		AccountAgeDays = Math.Max( -1, accountAgeDays );
		IsPrivate = isPrivate;
		SteamLevel = Math.Max( -1, steamLevel );
	}

	/// <summary>The current name first, then earlier names.</summary>
	public void AddName( string name )
	{
		if ( string.IsNullOrWhiteSpace( name ) || _names.Contains( name ) ) return;
		if ( _names.Count >= MaximumNames ) throw new Exception( $"At most {MaximumNames} names per player." );
		_names.Add( name );
	}

	/// <summary>A Steam friend or a party member.</summary>
	public void AddFriend( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) return;
		if ( _friends.Count >= MaximumFriends ) throw new Exception( $"At most {MaximumFriends} friends per player." );
		_friends.Add( steamId );
	}

	public List<string> Names() => _names.ToList();

	static string Identifier( string value ) => string.IsNullOrEmpty( value ) || value.Length > MaximumIdentifierLength ? "" : value;
	public bool IsFriend( string steamId ) => _friends.Contains( steamId );
}
