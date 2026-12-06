/// <summary>Shots against the rounds a magazine gave up: honest firing, reloads and late looks stay even; shots without rounds owe.</summary>
public static class CAnticheatAmmoLedgerTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();

		var honest = new CAnticheatAmmoLedger();
		honest.Seen( 30 );
		for ( int clip = 29; clip >= 0; clip-- )
		{
			honest.Seen( clip );
			honest.Shot();
		}

		Check( failures, "a magazine fired empty, a round a shot, owes nothing", !honest.Owes( 0 ) && honest.Shots == 30 && honest.Spent == 30 );

		var late = new CAnticheatAmmoLedger();
		late.Seen( 30 );
		late.Seen( 28 );
		late.Shot();
		late.Shot();
		Check( failures, "two rounds seen out before both shots arrive owe nothing", !late.Owes( 0 ) );

		var free = new CAnticheatAmmoLedger();
		free.Seen( 30 );
		for ( int i = 0; i < 3; i++ )
		{
			free.Seen( 30 );
			free.Shot();
		}

		Check( failures, "shots the magazine never paid for owe past the slack", free.Owes( 2 ) && !free.Owes( 3 ) );
		Check( failures, "a reload starts the count again", free.Seen( 30 ) == false && free.Seen( 31 ) && !free.Owes( 0 ) && free.Shots == 0 );

		var empty = new CAnticheatAmmoLedger();
		empty.Seen( 0 );
		empty.Shot();
		empty.Shot();
		Check( failures, "shots from an empty magazine owe", empty.Owes( 1 ) );

		var dropped = new CAnticheatAmmoLedger();
		dropped.Seen( 30 );
		dropped.Seen( 20 );
		for ( int i = 0; i < 5; i++ ) dropped.Shot();
		Check( failures, "rounds lost without shots don't pay for later free shots", dropped.Owes( 2 ) );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatAmmoLedger: " + what );
	}
}
