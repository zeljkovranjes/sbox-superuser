/// <summary>
/// What every machine needs to refuse grabs and tool selections before they reach the host: which online players may
/// touch which owners' props (buddies and higher ranks; owners online or gone less than the grace period), who is
/// whose buddy, and whose the props of departed owners are. Worked out on the host a few pairs a frame and published
/// on <see cref="SuperuserPropProtectionNet"/>. The host decides again on every action it sees.
/// </summary>
public sealed class SuperuserPropProtectionRules
{
	/// <summary>The most departed owners' props published (each "root id&gt;Steam ID", ~56 characters).</summary>
	public const int MaximumDeparted = 2048;
	const int MaximumPlayers = 128;
	const int MaximumOwners = 256;
	const int PairsPerFrame = 256;
	const float SweepSeconds = 1f;

	List<Connection> _players;
	List<string> _ids = new List<string>();
	List<string> _owners = new List<string>();
	List<string> _away = new List<string>();
	List<string> _departed = new List<string>();
	HashSet<string> _awaySet = new HashSet<string>();
	HashSet<string> _allowed = new HashSet<string>();
	HashSet<string> _buddies = new HashSet<string>();
	int _pair;
	float _sweptAt = -100f;

	/// <summary>One frame of the sweep.</summary>
	public void Sweep( SuperuserPropProtectionState state, SuperuserPropProtectionNet net )
	{
		if ( _players is null )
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
		net.Publish( Joined( _allowed ), Joined( _buddies ), Guards( state.Settings ), Joined( _departed ) );
		_players = null;
	}

	// Actors are the players online; owners are those plus the departed owners whose props still stand
	void Begin( SuperuserPropProtectionState state )
	{
		_players = new List<Connection>();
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
		_awaySet.Clear();
		foreach ( var id in _away )
		{
			if ( _owners.Contains( id ) ) continue;
			_awaySet.Add( id );
			_owners.Add( id );
		}

		state.Props.Departed( _awaySet, _departed, MaximumDeparted );
		_allowed.Clear();
		_buddies.Clear();
		_pair = 0;
	}

	static string Joined( IEnumerable<string> pairs )
	{
		var list = pairs.ToList();
		list.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return string.Join( ",", list );
	}

	static int Guards( SuperuserPropProtectionSettings settings )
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
