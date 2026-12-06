/// <summary>
/// What every machine needs to refuse grabs and tool selections before they reach the host: which online players may
/// touch which owners' props (buddies and higher ranks; owners online or gone less than the grace period) and who is
/// whose buddy. Worked out on the host a few pairs a frame and published on <see cref="SuperuserPropProtectionNet"/>
/// (the text is rebuilt only when a pair changed). Whose a prop is travels with it (its networked hook). The host
/// decides again on every action it sees.
/// </summary>
public sealed class SuperuserPropProtectionRules
{
	const int MaximumPlayers = 128;
	const int MaximumOwners = 256;
	const int PairsPerFrame = 256;
	const float SweepSeconds = 1f;

	List<Connection> _players = new List<Connection>();
	List<string> _ids = new List<string>();
	List<string> _owners = new List<string>();
	List<string> _away = new List<string>();
	List<string> _sorted = new List<string>();
	HashSet<string> _allowed = new HashSet<string>();
	HashSet<string> _buddies = new HashSet<string>();
	HashSet<string> _allowedSent = new HashSet<string>();
	HashSet<string> _buddiesSent = new HashSet<string>();
	string _allowedText = "";
	string _buddiesText = "";
	bool _sweeping;
	int _pair;
	float _sweptAt = -100f;

	/// <summary>One frame of the sweep.</summary>
	public void Sweep( SuperuserPropProtectionState state, SuperuserPropProtectionNet net )
	{
		if ( !_sweeping )
		{
			if ( RealTime.Now - _sweptAt < SweepSeconds ) return;
			_sweptAt = RealTime.Now;
			Begin( state );
		}

		var actors = _players.Count;
		var owners = _owners.Count;
		var total = actors * owners;
		var asked = 0;
		while ( asked < PairsPerFrame && _pair < total )
		{
			var actor = _pair / owners;
			var owner = _pair % owners;
			_pair++;
			asked++;
			var actorId = _ids[actor];
			var ownerId = _owners[owner];
			if ( actorId == ownerId ) continue;
			if ( state.Buddies.Has( ownerId, actorId ) )
			{
				_buddies.Add( ownerId + ">" + actorId );
				_allowed.Add( actorId + ">" + ownerId );
			}
			else if ( state.MayBypass( _players[actor], ownerId ) ) _allowed.Add( actorId + ">" + ownerId );
		}

		if ( _pair < total ) return;
		_sweeping = false;
		if ( !_allowed.SetEquals( _allowedSent ) ) _allowedText = Joined( _allowed, _allowedSent );
		if ( !_buddies.SetEquals( _buddiesSent ) ) _buddiesText = Joined( _buddies, _buddiesSent );
		net.Publish( _allowedText, _buddiesText, Guards( state.Settings ) );
	}

	// Actors are the players online; owners are those plus the departed owners whose props still stand
	void Begin( SuperuserPropProtectionState state )
	{
		_sweeping = true;
		_players.Clear();
		_ids.Clear();
		_owners.Clear();
		foreach ( var connection in Connection.All )
		{
			if ( _players.Count >= MaximumPlayers ) break;
			var id = connection.SteamId.ToString();
			_players.Add( connection );
			_ids.Add( id );
			_owners.Add( id );
		}

		state.Departures.Away( _away, MaximumOwners );
		foreach ( var id in _away )
			if ( !_owners.Contains( id ) ) _owners.Add( id );
		_allowed.Clear();
		_buddies.Clear();
		_pair = 0;
	}

	// The pairs, sorted, as published text; remembered as sent
	string Joined( HashSet<string> pairs, HashSet<string> sent )
	{
		sent.Clear();
		sent.UnionWith( pairs );
		_sorted.Clear();
		_sorted.AddRange( pairs );
		_sorted.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return string.Join( ",", _sorted );
	}

	/// <summary>Which grabs every machine refuses itself, from the settings.</summary>
	public static int Guards( SuperuserPropProtectionSettings settings )
	{
		var guards = 0;
		if ( settings.GuardPhysgun ) guards |= SuperuserPropProtectionNet.GuardPhysgun;
		if ( settings.GuardToolgun ) guards |= SuperuserPropProtectionNet.GuardToolgun;
		if ( settings.GuardCarry ) guards |= SuperuserPropProtectionNet.GuardCarry;
		return guards;
	}

	/// <summary>On any machine: whether a published pair list holds "a&gt;b".</summary>
	public static bool Holds( string pairs, string first, string second )
	{
		if ( string.IsNullOrEmpty( pairs ) || first is null || second is null ) return false;
		return ("," + pairs + ",").Contains( "," + first + ">" + second + "," );
	}
}
