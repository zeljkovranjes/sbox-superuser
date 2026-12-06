/// <summary>Lag blame: a flag is laggy only when the player's own ping spiked or their packets stopped just before it.</summary>
public static class CAnticheatLagBlameTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var blame = new CAnticheatLagBlame();
		for ( int t = 0; t < 10; t++ ) blame.Sample( "p", t, 60, 0.02, 150, 0.3 );
		Check( failures, "a flag on a steady connection isn't laggy", !blame.Flagged( "p", 10, 5 ) );
		blame.Sample( "p", 11, 400, 0.02, 150, 0.3 );
		Check( failures, "a flag soon after a ping spike is laggy", blame.Flagged( "p", 13, 5 ) );
		Check( failures, "a flag long after the spike isn't", !blame.Flagged( "p", 30, 5 ) );
		blame.Sample( "p", 40, 60, 0.8, 150, 0.3 );
		Check( failures, "a gap in packets counts as lag", blame.Flagged( "p", 41, 5 ) );
		Check( failures, "flags and laggy ones are counted", blame.Flags( "p", 41 ) == 4 && blame.Laggy( "p", 41 ) == 2 );
		Check( failures, "the best ping and the worst spike are kept", blame.Baseline( "p" ) == 60 && blame.Peak( "p" ) == 400 );
		Check( failures, "flags older than the window drop out", blame.Flags( "p", 41 + CAnticheatLagBlame.Window ) == 1 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatLagBlame: " + what );
	}
}
