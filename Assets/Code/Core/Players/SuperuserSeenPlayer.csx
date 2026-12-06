/// <summary>
/// What the host remembers of one player across sessions: their name and earlier names, when they were first and last
/// seen, how many sessions and how long they played, and their last few addresses (shown only to staff with
/// admin.players.ip). Kept in <see cref="SuperuserSeenBook"/>.
/// </summary>
public sealed class SuperuserSeenPlayer
{
	public const int MaximumNameLength = 64;
	public const int MaximumAddressLength = 64;
	public const int KeptNames = 4;
	public const int KeptAddresses = 3;

	List<string> _names = new List<string>();
	List<string> _addresses = new List<string>();

	public string SteamId { get; private set; }
	public string Name { get; private set; } = "";

	/// <summary>First and last seen (UTC Unix seconds; last seen moves while they play), sessions, playtime in seconds.</summary>
	public long First { get; private set; }
	public long Last { get; private set; }
	public int Sessions { get; private set; }
	public long Playtime { get; private set; }

	/// <summary>When the session under way began (UTC Unix seconds); 0 while they are away. Never saved.</summary>
	public long Since { get; private set; }

	public SuperuserSeenPlayer( string steamId, string name, long first, long last, int sessions, long playtime )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a Steam ID." );
		SteamId = steamId;
		Name = Clip( name, MaximumNameLength );
		First = Math.Max( 0, first );
		Last = Math.Max( First, last );
		Sessions = Math.Max( 0, sessions );
		Playtime = Math.Max( 0, playtime );
	}

	/// <summary>Earlier names, newest first (the current one not among them).</summary>
	public List<string> Names() => _names.ToList();

	/// <summary>Addresses, newest first.</summary>
	public List<string> Addresses() => _addresses.ToList();

	/// <summary>A session begins: the name (an earlier one is kept), the address ("" when unknown) and the time.</summary>
	public void Join( string name, string address, long now )
	{
		Rename( name );
		Remember( _addresses, Clip( address, MaximumAddressLength ), KeptAddresses );
		Sessions++;
		Since = now;
		Last = Math.Max( Last, now );
	}

	/// <summary>The session under way ends at <paramref name="now"/>: its length joins the playtime.</summary>
	public void Leave( long now )
	{
		if ( Since > 0 && now > Since ) Playtime += now - Since;
		Since = 0;
		Last = Math.Max( Last, now );
	}

	/// <summary>Still playing at <paramref name="now"/> (last seen moves, playtime counts when they leave).</summary>
	public void Touch( long now )
	{
		Last = Math.Max( Last, now );
	}

	/// <summary>Loading: an earlier name or an address, oldest first, as saved.</summary>
	public void Restore( List<string> names, List<string> addresses )
	{
		for ( var i = names.Count - 1; i >= 0; i-- ) Remember( _names, Clip( names[i], MaximumNameLength ), KeptNames );
		for ( var i = addresses.Count - 1; i >= 0; i-- ) Remember( _addresses, Clip( addresses[i], MaximumAddressLength ), KeptAddresses );
	}

	void Rename( string name )
	{
		var clipped = Clip( name, MaximumNameLength );
		if ( clipped == "" || clipped == Name ) return;
		if ( Name != "" ) Remember( _names, Name, KeptNames );
		_names.Remove( clipped );
		Name = clipped;
	}

	static void Remember( List<string> list, string value, int kept )
	{
		if ( value == "" ) return;
		list.Remove( value );
		list.Insert( 0, value );
		while ( list.Count > kept ) list.RemoveAt( list.Count - 1 );
	}

	static string Clip( string text, int length )
	{
		var value = (text ?? "").Trim();
		return value.Length > length ? value.Substring( 0, length ) : value;
	}
}
