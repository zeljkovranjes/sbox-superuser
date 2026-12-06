/// <summary>The seen players: playtime and names survive a save, and a full book makes room by the one seen longest ago, never one playing now.</summary>
public static class SuperuserSeenBookTests
{
	const long Noon = 1796472000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var book = new SuperuserSeenBook();
		book.Join( "76561199000000001", "Ralph", "10.0.0.1", Noon );
		book.Leave( "76561199000000001", Noon + 600 );
		book.Join( "76561199000000001", "Ralphie", "10.0.0.2", Noon + 3600 );
		var read = SuperuserSeenFormat.Read( SuperuserSeenFormat.Write( book, Noon + 3900 ) ).Player( "76561199000000001" );
		Check( failures, "playtime, sessions, names and addresses survive a save", read is not null && read.Playtime == 900 && read.Sessions == 2
			&& read.Name == "Ralphie" && read.Names()[0] == "Ralph" && read.Addresses()[0] == "10.0.0.2" );

		var full = new SuperuserSeenBook();
		full.Join( "76561199000000002", "Playing", "", Noon - 100000 );
		for ( var i = 0; i < SuperuserSeenBook.MaximumPlayers; i++ )
		{
			var id = (76561199000100000L + i).ToString();
			full.Join( id, "P", "", Noon + i );
			full.Leave( id, Noon + i );
		}

		Check( failures, "a full book keeps whoever is playing", full.Count == SuperuserSeenBook.MaximumPlayers && full.Player( "76561199000000002" ) is not null
			&& full.Player( "76561199000100000" ) is null );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "SeenBook: " + what );
	}
}
