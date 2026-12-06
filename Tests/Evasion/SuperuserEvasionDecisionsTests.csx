/// <summary>
/// Staff decisions on ban-evasion matches, through the journal's changes: a dismissed pair is never scored again
/// (whatever signals they share), reset brings the signals back, a link makes two accounts with nothing in common
/// score as alts; retention forgets old accounts but keeps banned ones and staff decisions.
/// </summary>
public static class SuperuserEvasionDecisionsTests
{
	const string Bob = "76561199000000002";
	const string Robert = "76561199000000009";
	const string Dave = "76561199000000010";
	const string Old = "76561199000000011";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var data = new SuperuserData();
		Apply( data, SuperuserEvasionChanges.Identity( Bob, "Bob", "", Hex( 1 ), Hex( 2 ), "", Now - 3 * Day ) );
		Apply( data, SuperuserEvasionChanges.Identity( Robert, "Robert", "", Hex( 1 ), "", "", Now ) );
		var banned = new SuperuserEvasionBanList();
		banned.Add( new SuperuserEvasionBannedAccount( data.Identities.Find( Bob ), "Cheating", Now - 2 * Day ) );

		Check( failures, "a shared client token links the alt", Score( data, Robert, banned ).BannedSteamId == Bob );
		Apply( data, SuperuserEvasionChanges.Link( Robert, Bob, "unlink" ) );
		var dismissed = Score( data, Robert, banned );
		Check( failures, "a dismissed pair isn't scored, whatever they share", dismissed.Tier == SuperuserEvasionTier.None && dismissed.BannedSteamId == "" );
		Apply( data, SuperuserEvasionChanges.Link( Robert, Bob, "reset" ) );
		Check( failures, "reset weighs the pair by its signals again", Score( data, Robert, banned ).BannedSteamId == Bob );

		Apply( data, SuperuserEvasionChanges.Identity( Dave, "Dave", "", Hex( 5 ), Hex( 6 ), "", Now ) );
		Check( failures, "nothing links a stranger", Score( data, Dave, banned ).Tier == SuperuserEvasionTier.None );
		Apply( data, SuperuserEvasionChanges.Link( Dave, Bob, "link" ) );
		var linked = Score( data, Dave, banned );
		Check( failures, "a staff link scores as an alt", linked.BannedSteamId == Bob && linked.Evidence[0].Signal == SuperuserEvasionSignal.LinkedAlt
			&& linked.Tier != SuperuserEvasionTier.None );

		Apply( data, SuperuserEvasionChanges.Identity( Old, "Old", "", "", Hex( 7 ), "", Now - 400 * Day ) );
		data.Identities.Find( Bob ).Pin( true );
		var gone = data.Identities.Prune( Now, 180 );
		Check( failures, "retention forgets only unpinned accounts without decisions", gone == 1 && data.Identities.Find( Old ) is null
			&& data.Identities.Find( Bob ) is not null && data.Identities.Find( Robert ) is not null );

		var change = SuperuserJournalChange.Read( SuperuserJournalChange.Evasion( SuperuserEvasionChanges.Link( Dave, Bob, "unlink" ) ).Write(), "test" );
		Check( failures, "a decision reads back from the journal and applies", change.Apply( data, Now ) is null && data.Identities.Find( Dave ).IsDismissed( Bob )
			&& !data.Identities.Find( Bob ).IsLinked( Dave ) );
		return failures;
	}

	static void Apply( SuperuserData data, JsonObject change )
	{
		var problem = SuperuserEvasionChanges.Apply( change, data );
		if ( problem is not null ) throw new Exception( problem );
	}

	static SuperuserEvasionResult Score( SuperuserData data, string steamId, SuperuserEvasionBanList banned )
	{
		var identity = data.Identities.Find( steamId );
		var profile = SuperuserEvasionProfile.Of( identity, steamId, identity.Names()[0], "", Last( identity.Tokens() ), Last( identity.Ips() ), "" );
		var check = new SuperuserEvasionCheck( profile, banned, new SuperuserEvasionSettings(), false, Now );
		for ( var step = 0; step < 100 && !check.Step(); step++ ) { }
		return check.Result;
	}

	static string Last( List<string> values ) => values.Count == 0 ? "" : values[values.Count - 1];

	static string Hex( int value ) => value.ToString( "x32" );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "EvasionDecisions: " + what );
	}
}
