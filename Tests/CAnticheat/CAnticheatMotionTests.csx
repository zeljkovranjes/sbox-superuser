/// <summary>
/// Movement decisions: a late update that catches up is paid from the bank but steady overspeed isn't, a fast clock
/// shows over a long run, jumping and falling aren't flying, and fake lag's stall-and-jump is told from steady updates.
/// </summary>
public static class CAnticheatMotionTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		// 470 u/s full speed, 20 % slack, 1 s bank, looked at 10 times a second
		var honest = new CAnticheatSpeedBudget();
		var flagged = false;
		for ( int i = 1; i <= 100; i++ ) flagged |= honest.Step( i * 0.1, 0.1, i % 10 == 0 ? 0 : 47.0, 564, 470, 1, 0 );
		// a 0.6 s stall and then the whole way at once
		for ( int i = 1; i <= 6; i++ ) flagged |= honest.Step( 10 + i * 0.1, 0.1, 0, 564, 470, 1, 0 );
		flagged |= honest.Step( 10.7, 0.1, 47.0 * 7, 564, 470, 1, 0 );
		Check( failures, "running flat out and catching up after a stall stays in the allowance", !flagged );

		var fast = new CAnticheatSpeedBudget();
		var when = -1.0;
		for ( int i = 1; i <= 100 && when < 0; i++ )
			if ( fast.Step( i * 0.1, 0.1, 470 * 1.5 * 0.1, 564, 470, 1, 0 ) ) when = i * 0.1;
		Check( failures, "half again as fast drains the bank within a few seconds", when > 0.5 && when < 5 );

		var clock = new CAnticheatSpeedBudget();
		var drift = 0.0;
		for ( int i = 1; i <= 210; i++ )
		{
			clock.Step( i * 0.1, 0.1, 470 * 1.05 * 0.1, 564, 470, 1, 0 );
			if ( clock.Drift > 0 ) drift = clock.Drift;
		}

		Check( failures, "a 5 % fast clock shows as drift over a window", drift > 1.04 && drift < 1.06 );

		// Running at full speed along a platform moving 100 units/s: ground covered is the platform's doing too
		var riding = new CAnticheatSpeedBudget();
		var ridden = 0.0;
		for ( int i = 1; i <= 210; i++ )
		{
			riding.Step( i * 0.1, 0.1, (470 + 100) * 0.1, 664, 470, 1, 100 );
			if ( riding.Drift > 0 ) ridden = riding.Drift;
		}

		Check( failures, "running on a moving platform isn't clock drift", ridden == 0 );

		var jump = new CAnticheatAirtime();
		jump.Ground( 0 );
		var verdict = CAnticheatAirtime.None;
		// a jump of 60 units and a fall off a 2000 unit cliff
		for ( int i = 1; i <= 60; i++ )
		{
			var t = i * 0.1;
			var z = t < 0.7 ? 340 * t - 400 * t * t : 0.0;
			if ( t > 1.5 ) z = -400 * (t - 1.5) * (t - 1.5);
			var step = jump.Air( t, z, 160, 2, 1, 80 );
			if ( step != CAnticheatAirtime.None ) verdict = step;
		}

		Check( failures, "jumping and falling aren't flying", verdict == CAnticheatAirtime.None );
		var hover = new CAnticheatAirtime();
		hover.Ground( 0 );
		var hovered = CAnticheatAirtime.None;
		for ( int i = 1; i <= 30 && hovered == CAnticheatAirtime.None; i++ ) hovered = hover.Air( i * 0.1, 100, 160, 2, 1, 80 );
		var climb = new CAnticheatAirtime();
		climb.Ground( 0 );
		var rose = CAnticheatAirtime.None;
		for ( int i = 1; i <= 30 && rose == CAnticheatAirtime.None; i++ ) rose = climb.Air( i * 0.1, i * 20.0, 160, 2, 1, 80 );
		Check( failures, "hanging in the air and climbing without support are flying", hovered == CAnticheatAirtime.Hovered && rose == CAnticheatAirtime.Rose );

		var steady = new CAnticheatCadence();
		var lagging = new CAnticheatCadence();
		var x = 0.0;
		for ( int i = 1; i <= 600; i++ )
		{
			var t = i / 60.0;
			x += 470 / 60.0;
			steady.Step( t, x, 0, 0, 0.2, 120 );
			// the cheat sends nothing for 15 frames, then everything at once
			if ( i % 20 < 5 ) lagging.Step( t, x, 0, 0, 0.2, 120 );
		}

		Check( failures, "steady updates have no stalls, held-back ones do", steady.StallsSince( 0 ) == 0 && lagging.StallsSince( 0 ) >= 25 );
		var ring = new CAnticheatHistory();
		for ( int i = 0; i < CAnticheatHistory.MostTicks + 40; i++ ) ring.Tick( i * 0.01, 0, 0, 0, 0, 0, true );
		var newest = (CAnticheatHistory.MostTicks + 39) * 0.01;
		Check( failures, "the tick at a time is the newest at or before it, past the ring's start nothing",
			ring.TickAt( newest + 1 ) == 0 && ring.TickAt( newest - 0.055 ) == 6 && ring.TickAt( 0.3 ) == -1
			&& ring.TickAt( ring.TickTime( CAnticheatHistory.MostTicks - 1 ) ) == CAnticheatHistory.MostTicks - 1 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatMotion: " + what );
	}
}
