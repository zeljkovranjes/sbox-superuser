/// <summary>
/// A banned cheater returns on a fresh account with the same client token and a look-alike name; names match past
/// the comparison budget, newest bans first, and through Cyrillic, Greek and fullwidth look-alikes.
/// </summary>
public static class SuperuserEvasionCheckTests
{
	const string Bob = "76561199000000002";
	const string Carol = "76561199000000003";
	const string Robert = "76561199000000009";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var bob = new SuperuserEvasionBannedAccount( new SuperuserEvasionIdentity( Bob ), "Cheating", Now - 2 * Day );
		bob.Identity.AddName( "B0bby_" );
		bob.Identity.AddToken( Hex( 1 ) );
		bob.Identity.AddIp( Hex( 2 ) );
		var carol = new SuperuserEvasionBannedAccount( new SuperuserEvasionIdentity( Carol ), "Griefing", Now - Day );
		carol.Identity.AddName( "Carol" );
		var banned = new SuperuserEvasionBanList();
		banned.Add( bob );
		banned.Add( carol );

		var robert = new SuperuserEvasionProfile( Robert, "bobby" );
		robert.Identify( "", Hex( 1 ), Hex( 3 ), Hex( 4 ) );
		robert.Describe( 3, true, 0 );
		var settings = new SuperuserEvasionSettings();

		var result = Score( robert, banned, settings, false );
		Check( failures, "token and name link to Bob, account signals add weight", result.Score == 140 && result.BannedSteamId == Bob
			&& result.Tier == SuperuserEvasionTier.Action && result.Action == SuperuserEvasionAction.FlagOnly && result.Evidence.Count == 5 );
		Check( failures, "evidence in plain words", result.Evidence[0].Text == $"Same client token as banned {Bob}."
			&& result.Evidence[1].Text == $"Name 'bobby' and banned name 'B0bby_': the same name once symbols and look-alike characters are ignored (banned {Bob})." );

		var stranger = new SuperuserEvasionProfile( "76561199000000010", "Dave" );
		stranger.Describe( 1, true, 0 );
		Check( failures, "a fresh private account with no link isn't flagged", Score( stranger, banned, settings, false ).Tier == SuperuserEvasionTier.None );

		var lender = new SuperuserEvasionProfile( "76561199000000011", "Eve" );
		lender.Identify( "76561199000000012", "", "", "" );
		bob.Identity.AddFamilyOwner( "76561199000000012" );
		Check( failures, "the same family-share lender as a banned account links them", Score( lender, banned, settings, false ).BannedSteamId == Bob );

		settings.SetWindows( 1, 30, 2, 24 );
		Check( failures, "bans older than the window are ignored", Score( robert, banned, settings, false ).Score == 0 );
		settings.Allow( Robert );
		Check( failures, "the allow-list skips scoring", Score( robert, banned, new SuperuserEvasionSettings(), true ).Summary == "Exempt from evasion checks by permission."
			&& Score( robert, banned, settings, false ).Summary == "On the evasion allow-list: not scored." );

		Names( failures );
		return failures;
	}

	// 300 bans, more than the close-comparison budget: exact names match on every one, close names on the newest first
	static void Names( List<string> failures )
	{
		var many = new SuperuserEvasionBanList();
		for ( var i = 0; i < 300; i++ )
		{
			var account = new SuperuserEvasionBannedAccount( new SuperuserEvasionIdentity( Player( i ) ), "Griefing", Now - 1000 * Day + i * Day );
			account.Identity.AddName( i == 0 ? "B0bby_" : "Filler " + i );
			many.Add( account );
		}

		var bobby = new SuperuserEvasionProfile( Robert, "bobby" );
		var settings = new SuperuserEvasionSettings();
		Check( failures, "the oldest of many bans is still name-checked", Score( bobby, many, settings, false ).BannedSteamId == Player( 0 ) );

		var newest = new SuperuserEvasionBannedAccount( new SuperuserEvasionIdentity( Player( 300 ) ), "Griefing", Now );
		newest.Identity.AddName( "Bobx" );
		many.Add( newest );
		var bobbo = new SuperuserEvasionProfile( Robert, "Bobb" );
		Check( failures, "names a letter apart are compared newest first", Score( bobbo, many, settings, false ).BannedSteamId == Player( 300 ) );

		var plain = SuperuserNameSimilarity.Normalize( "Bobby" );
		Check( failures, "Cyrillic, Greek and fullwidth look-alikes read as Latin", SuperuserNameSimilarity.Normalize( "Воbby" ) == plain
			&& SuperuserNameSimilarity.Normalize( "Βοbby" ) == plain && SuperuserNameSimilarity.Normalize( "Ｂｏｂｂｙ" ) == plain );
		Check( failures, "other scripts are kept, not dropped", SuperuserNameSimilarity.Normalize( "Жора" ) == "жopa" && SuperuserNameSimilarity.Normalize( "太郎" ) == "太郎" );
	}

	static SuperuserEvasionResult Score( SuperuserEvasionProfile player, SuperuserEvasionBanList banned, SuperuserEvasionSettings settings, bool exempt )
	{
		var check = new SuperuserEvasionCheck( player, banned, settings, exempt, Now );
		for ( var step = 0; step < 100 && !check.Step(); step++ ) { }
		return check.Result;
	}

	static string Hex( int value ) => value.ToString( "x32" );

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "EvasionCheck: " + what );
	}
}
