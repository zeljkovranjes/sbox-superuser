/// <summary>
/// Carries out what flags decided, outside the event that raised them: kicks and bans go through Superuser's own
/// (<see cref="Superuser.Kick"/>, <see cref="Superuser.Ban"/>: journaled, audited, with Superuser's ban screen), a few a
/// tick; one that doesn't happen is recorded on its flag and told to staff. Also tells staff about flags (a chat line
/// each, at most once in a while per player and check) and, unless silent, tells a blocked player why.
/// </summary>
public sealed class CAnticheatEnforcer
{
	const int MostQueued = 64;
	const int RunsPerTick = 4;
	const double TellSeconds = 5;
	const int MostKeys = 2048;
	const string Actor = "CAnticheat";

	List<string> _ids = new List<string>();
	List<string> _actions = new List<string>();
	List<string> _reasons = new List<string>();
	List<string> _flags = new List<string>();
	Dictionary<string, double> _alertedAt = new Dictionary<string, double>();
	Dictionary<string, double> _toldAt = new Dictionary<string, double>();

	/// <summary>
	/// Queues a kick or ban of the player (Steam ID) for flag <paramref name="flagId"/>. Null when queued (or the same
	/// or a stronger one already waits for them), else why it can't be.
	/// </summary>
	public string Queue( string steamId, string action, string reason, string flagId )
	{
		if ( action != CAnticheatActions.Kick && action != CAnticheatActions.Ban ) return $"'{action}' isn't a kick or a ban.";
		for ( int i = 0; i < _ids.Count; i++ )
			if ( _ids[i] == steamId && CAnticheatActions.Rank( _actions[i] ) >= CAnticheatActions.Rank( action ) ) return null;
		if ( _ids.Count >= MostQueued ) return $"{MostQueued} kicks and bans were already waiting.";
		_ids.Add( steamId );
		_actions.Add( action );
		_reasons.Add( reason );
		_flags.Add( flagId );
		return null;
	}

	/// <summary>
	/// Runs a few queued actions (each tick); one that doesn't happen is recorded on its flag in <paramref name="log"/>.
	/// True when a flag changed so.
	/// </summary>
	public bool Run( CAnticheatSettings settings, CAnticheatFlagLog log )
	{
		var changed = false;
		for ( int i = 0; i < RunsPerTick && _ids.Count > 0; i++ )
		{
			var id = _ids[0];
			var action = _actions[0];
			var reason = settings.Silent ? "Removed by the server." : _reasons[0];
			var flag = _flags[0];
			_ids.RemoveAt( 0 );
			_actions.RemoveAt( 0 );
			_reasons.RemoveAt( 0 );
			_flags.RemoveAt( 0 );
			string problem;
			try
			{
				problem = action == CAnticheatActions.Ban ? Superuser.Ban( id, (long)settings.BanMinutes * 60, reason, Actor ) : Kick( id, reason );
			}
			catch ( Exception e )
			{
				problem = e.Message;
			}

			if ( problem is null ) continue;
			Failed( settings, log, flag, id, action, problem );
			changed = true;
		}

		return changed;
	}

	static string Kick( string steamId, string reason )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return Superuser.Kick( connection, reason, Actor );
		return "they had already left.";
	}

	/// <summary>A kick or ban that didn't happen: on its flag, in the log, and to staff.</summary>
	public void Failed( CAnticheatSettings settings, CAnticheatFlagLog log, string flagId, string steamId, string action, string problem )
	{
		var why = $"{action} failed: {problem}";
		log.Fail( flagId, why );
		Log.Warning( $"CAnticheat: couldn't {action} {steamId}: {problem}" );
		Alert( settings, steamId + "|failed", $"CAnticheat couldn't {action} {steamId}: {problem}" );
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
