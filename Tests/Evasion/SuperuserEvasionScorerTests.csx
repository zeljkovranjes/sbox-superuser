/// <summary>A banned cheater returns on a fresh account with the same client token and a look-alike name.</summary>
public static class SuperuserEvasionScorerTests
{
	const string Bob = "76561199000000002";
	const string Carol = "76561199000000003";
	const string Robert = "76561199000000009";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var bob = new SuperuserEvasionBannedAccount( Bob, "Cheating", Now - 2 * Day );
		bob.AddName( "B0bby_" );
		bob.AddToken( "token-1" );
		bob.AddIp( "ip-1" );
		var carol = new SuperuserEvasionBannedAccount( Carol, "Griefing", Now - Day );
		carol.AddName( "Carol" );
		var banned = new List<SuperuserEvasionBannedAccount> { carol, bob };

		var robert = new SuperuserEvasionProfile( Robert, "bobby" );
		robert.Identify( "", "token-1", "ip-2", "subnet-2" );
		robert.Describe( 3, true, 0 );
		var settings = new SuperuserEvasionSettings();

		var result = SuperuserEvasionScorer.Score( robert, banned, settings, false, Now );
		Check( failures, "token and name link to Bob, account signals add weight", result.Score == 140 && result.BannedSteamId == Bob
			&& result.Tier == SuperuserEvasionTier.Action && result.Action == SuperuserEvasionAction.FlagOnly && result.Evidence.Count == 5 );
		Check( failures, "evidence in plain words", result.Evidence[0].Text == $"Same client token as banned {Bob}."
			&& result.Evidence[1].Text == $"Name 'bobby' and banned name 'B0bby_': the same name once symbols and look-alike characters are ignored (banned {Bob})." );

		var stranger = new SuperuserEvasionProfile( "76561199000000010", "Dave" );
		stranger.Describe( 1, true, 0 );
		Check( failures, "a fresh private account with no link isn't flagged", SuperuserEvasionScorer.Score( stranger, banned, settings, false, Now ).Tier == SuperuserEvasionTier.None );

		settings.SetWindows( 1, 30, 2, 24 );
		Check( failures, "bans older than the window are ignored", SuperuserEvasionScorer.Score( robert, banned, settings, false, Now ).Score == 0 );
		settings.Allow( Robert );
		Check( failures, "the allow-list skips scoring", SuperuserEvasionScorer.Score( robert, banned, new SuperuserEvasionSettings(), true, Now ).Summary == "Exempt from evasion checks by permission."
			&& SuperuserEvasionScorer.Score( robert, banned, settings, false, Now ).Summary == "On the evasion allow-list: not scored." );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "EvasionScorer: " + what );
	}
}
