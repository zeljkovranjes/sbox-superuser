/// <summary>The flag log: newest-first pages with totals, evidence kept only for the newest, and its saved form.</summary>
public static class CAnticheatFlagLogTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var log = new CAnticheatFlagLog();
		for ( int i = 0; i < 45; i++ ) log.Add( Flag( i, i % 3 == 0 ? "names" : "floods" ) );
		var total = new int[1];
		var page = log.Page( "floods", "", "", 1, 20, total );
		Check( failures, "pages count every match and list newest first", total[0] == 30 && page.Count == 10 && page[0].Id == "f14" );
		Check( failures, "counts per check since a time", log.CountSince( "names", "", 1030 ) == 5 );
		Check( failures, "the last flag of a check", log.Last( "names" ).Id == "f42" );
		var search = log.Page( "", "", "player 7", 0, 20, total );
		Check( failures, "search matches the name", total[0] == 1 && search[0].Id == "f7" );

		var expired = new List<string>();
		for ( int i = 45; i < CAnticheatFlagLog.MostWithEvidence + 50; i++ )
		{
			var gone = log.Add( Flag( i, "floods" ) );
			if ( gone is not null ) expired.Add( gone );
		}

		Check( failures, "only the newest keep evidence, and the owner hears which goes", !log.Find( "f45" ).HasEvidence && log.Last( "" ).HasEvidence
			&& expired.Count == 50 && expired[0] == "f0" && log.WithEvidence().Count == CAnticheatFlagLog.MostWithEvidence );

		var copy = CAnticheatFlagLog.Read( log.Write() );
		Check( failures, "the saved form reads back", copy.Count == log.Count && copy.Last( "" ).HasEvidence && !copy.Find( "f3" ).HasEvidence && copy.Find( "f3" ).Check == "names" );
		var refused = false;
		try
		{
			CAnticheatFlagLog.Read( log.Write().Replace( "\"schema\":1", "\"schema\":2" ) );
		}
		catch ( Exception )
		{
			refused = true;
		}

		Check( failures, "a newer schema is refused", refused );
		return failures;
	}

	static CAnticheatFlag Flag( int i, string check )
	{
		var flag = new CAnticheatFlag();
		flag.Id = "f" + i;
		flag.Check = check;
		flag.SteamId = "7656119800000" + (1000 + i);
		flag.Name = "Player " + i;
		flag.At = 1000 + i;
		flag.Reason = "reason " + i;
		flag.HasEvidence = true;
		return flag;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatFlagLog: " + what );
	}
}
