/// <summary>
/// Carries out what flags decided, outside the event that raised them: kicks and bans run as Superuser's own commands
/// from the server console (journaled, audited, with Superuser's ban screen), a few a tick. Also tells staff about
/// flags (a chat line each, at most once in a while per player and check) and, unless silent, tells a blocked player why.
/// </summary>
public sealed class CAnticheatEnforcer
{
	const int MostQueued = 64;
	const int RunsPerTick = 4;
	const double TellSeconds = 5;
	const int MostKeys = 2048;

	List<string> _ids = new List<string>();
	List<string> _actions = new List<string>();
	List<string> _reasons = new List<string>();
	Dictionary<string, double> _alertedAt = new Dictionary<string, double>();
	Dictionary<string, double> _toldAt = new Dictionary<string, double>();

	/// <summary>Queues a kick or ban of the player (Steam ID); a second one for the same player waits its turn.</summary>
	public void Queue( string steamId, string action, string reason )
	{
		if ( _ids.Count >= MostQueued || (action != CAnticheatActions.Kick && action != CAnticheatActions.Ban) ) return;
		_ids.Add( steamId );
		_actions.Add( action );
		_reasons.Add( reason );
	}

	/// <summary>Runs a few queued actions (each tick).</summary>
	public void Run( CAnticheatSettings settings )
	{
		for ( int i = 0; i < RunsPerTick && _ids.Count > 0; i++ )
		{
			var id = _ids[0];
			var action = _actions[0];
			var reason = settings.Silent ? "Removed by the server." : _reasons[0];
			_ids.RemoveAt( 0 );
			_actions.RemoveAt( 0 );
			_reasons.RemoveAt( 0 );
			var length = settings.BanMinutes <= 0 ? "perm" : ((long)settings.BanMinutes) + "m";
			var line = action == CAnticheatActions.Ban ? $"ban {id} {length} {reason}" : $"kick {id} {reason}";
			try
			{
				Superuser.Run( null, line );
			}
			catch ( Exception e )
			{
				Log.Warning( $"CAnticheat: couldn't {action} {id}: {e.Message}" );
			}
		}
	}

	/// <summary>A chat line to every online player holding canticheat.alerts, unless one went for this key lately.</summary>
	public void Alert( CAnticheatSettings settings, string key, string text )
	{
		if ( !settings.Alerts || !Due( _alertedAt, key, settings.AlertSeconds ) ) return;
		foreach ( var connection in Connection.All )
			if ( Superuser.Has( connection, "canticheat.alerts" ) ) Superuser.Notify( connection, text );
	}

	/// <summary>A chat line to the player (not in silent mode), at most once every few seconds.</summary>
	public void Tell( CAnticheatSettings settings, Connection player, string text )
	{
		if ( settings.Silent || player is null || !Due( _toldAt, player.SteamId.ToString(), TellSeconds ) ) return;
		Superuser.Notify( player, text );
	}

	static bool Due( Dictionary<string, double> times, string key, double seconds )
	{
		var now = RealTime.Now;
		if ( times.ContainsKey( key ) && now - times[key] < seconds ) return false;
		if ( times.Count >= MostKeys ) times.Clear();
		times[key] = now;
		return true;
	}
}
