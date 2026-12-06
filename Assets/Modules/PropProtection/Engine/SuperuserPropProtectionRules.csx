/// <summary>
/// What every machine needs to refuse grabs and tool selections before they reach the host: which online players may
/// touch which online players' props (buddies and higher ranks), and who is whose buddy, worked out on the host a few
/// pairs a frame and published on <see cref="SuperuserPropProtectionNet"/>. The host decides again on every action.
/// </summary>
public sealed class SuperuserPropProtectionRules
{
	const int MaximumPlayers = 128;
	const int PairsPerFrame = 256;
	const float SweepSeconds = 1f;

	List<Connection> _players;
	List<string> _ids = new List<string>();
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
			Begin();
		}

		var count = _players.Count;
		var total = count * count;
		var asked = 0;
		while ( asked < PairsPerFrame && _pair < total )
		{
			var actor = _pair / count;
			var owner = _pair % count;
			_pair++;
			asked++;
			if ( actor == owner ) continue;
			if ( state.Buddies.Has( _ids[owner], _ids[actor] ) )
			{
				_buddies.Add( _ids[owner] + ">" + _ids[actor] );
				_allowed.Add( _ids[actor] + ">" + _ids[owner] );
			}
			else if ( state.MayBypass( _players[actor], _ids[owner] ) ) _allowed.Add( _ids[actor] + ">" + _ids[owner] );
		}

		if ( _pair < total ) return;
		net.Publish( Joined( _allowed ), Joined( _buddies ), Guards( state.Settings ) );
		_players = null;
	}

	void Begin()
	{
		_players = new List<Connection>();
		_ids.Clear();
		foreach ( var connection in Connection.All )
		{
			if ( _players.Count >= MaximumPlayers ) break;
			_players.Add( connection );
			_ids.Add( connection.SteamId.ToString() );
		}

		_allowed.Clear();
		_buddies.Clear();
		_pair = 0;
	}

	static string Joined( HashSet<string> pairs )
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
