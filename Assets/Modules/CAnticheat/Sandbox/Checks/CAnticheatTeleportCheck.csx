/// <summary>
/// Teleport jumps: a player's own machine moves them, so a cheat can put them anywhere at once. Each step between two
/// host frames is held against what their speed covers in the time since they last moved (a laggy connection that
/// catches up is allowed for); a jump far beyond it, with nothing that moves players (a seat, a physgun, an explosion,
/// a respawn, a staff command) to explain it, is a teleport.
/// </summary>
public sealed class CAnticheatTeleportCheck : CAnticheatMotionCheck
{
	// Falling: the fastest a body drops (units/s), far above Sandbox's terminal speeds
	const double FallSpeed = 3500;
	const int MostSteps = 512;

	Dictionary<string, double> _seenAt = new Dictionary<string, double>();

	public override string Id() => "teleport";
	public override string Title() => "Teleport";
	public override string Description() => "A player jumping across the map at once, faster than any movement or lag catch-up explains, with no seat, physgun, explosion, respawn or staff command behind it.";
	public override string Blind() => "Teleports by other addons' tools or map triggers made on the player's own machine (they look the same), and short hops within the slack.";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "distance", "integer", "Shortest jump (units)", "A step shorter than this is never a teleport.", 128, 8192, "1024", "512", "384", false );
		Setting( "staff", "number", "Staff command grace (s)", "Jumps this soon after any staff command are forgiven (bring, goto, send).", 0, 30, "5", "3", "2", true );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var history = History( player ) as CAnticheatHistory;
		var id = player.Id.ToString();
		var seen = _seenAt.ContainsKey( id ) ? _seenAt[id] : -1.0;
		_seenAt[id] = now;
		if ( history is null || history.Ticks < 2 || excused || fresh || seen < 0 ) return;
		var speed = FullSpeed( body );
		var distance = Number( "distance" );
		var frozen = 0.0;
		// Oldest unseen step first, so a stall before a jump counts towards what the jump may cover
		// From the newest tick a second before the last look, not the whole ring (VM 2026-12-06: 532 us a tick, 2 players)
		var since = history.TickAt( seen - 1.0 );
		var oldest = Math.Min( since < 0 ? history.Ticks - 1 : since, MostSteps );
		for ( int back = oldest; back >= 1; back-- )
		{
			if ( history.TickTime( back - 1 ) <= seen - 1.0 ) continue;
			var dt = history.TickTime( back - 1 ) - history.TickTime( back );
			var dx = history.TickX( back - 1 ) - history.TickX( back );
			var dy = history.TickY( back - 1 ) - history.TickY( back );
			var dz = history.TickZ( back - 1 ) - history.TickZ( back );
			var across = Math.Sqrt( dx * dx + dy * dy );
			if ( across < 0.01 && Math.Abs( dz ) < 0.01 )
			{
				frozen += dt;
				continue;
			}

			var time = frozen + dt;
			frozen = 0;
			if ( history.TickTime( back - 1 ) <= seen ) continue;
			var reach = Math.Max( distance, speed * time * 1.5 + 64 );
			var drop = dz < 0 ? -dz : 0.0;
			var rise = dz > 0 ? dz : 0.0;
			var jump = Math.Sqrt( across * across + rise * rise );
			if ( jump <= reach && drop <= Math.Max( distance, FallSpeed * time + 64 ) ) continue;
			if ( StaffActed( now, Number( "staff" ) ) ) return;
			Report( player, history, back, jump, drop, reach, time );
			return;
		}
	}

	void Report( Connection player, CAnticheatHistory history, int back, double jump, double drop, double reach, double time )
	{
		var facts = new CAnticheatFacts()
			.Add( "jump (units)", Math.Round( Math.Max( jump, drop ) ) )
			.Add( "allowed (units)", Math.Round( reach ) )
			.Add( "in (ms)", Math.Round( time * 1000.0 ) )
			.Text( "from", Where( history, back ) )
			.Text( "to", Where( history, back - 1 ) );
		FlagWith( player, $"jumped {Math.Round( Math.Max( jump, drop ) )} units in {Math.Round( time * 1000.0 )} ms (allowed {Math.Round( reach )})", facts.Json() );
	}

	static string Where( CAnticheatHistory history, int back ) => $"{Math.Round( history.TickX( back ) )}, {Math.Round( history.TickY( back ) )}, {Math.Round( history.TickZ( back ) )}";

	public override void Forget( Connection player )
	{
		_seenAt.Remove( player.Id.ToString() );
	}
}
