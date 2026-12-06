/// <summary>Ladders climb per template and forget old offences, rank limits cap lengths, warning points escalate once.</summary>
public static class SuperuserPunishmentRulesTests
{
	const string Admin = "76561199000000001";
	const string Mod = "76561199000000002";
	const string Bob = "76561199000000003";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var settings = SuperuserDefaultPunishment.Create();
		var ledger = new SuperuserModerationLedger();
		var spam = settings.Template( "mic-spam" );

		var first = SuperuserPunishmentRules.FromTemplate( spam, ledger, Bob, Now );
		Check( failures, "first offence", first.Offence == 1 && first.Reason == "1st offence of 'Spamming voice chat' in the last 30 days: gag for 10m." );
		ledger.Restrict( "a1", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", first.Step.Duration, Now );
		ledger.Restrict( "a2", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", SuperuserDuration.Parse( "1h" ), Now + Day );
		ledger.Restrict( "a3", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", SuperuserDuration.Parse( "1d" ), Now + 2 * Day );
		ledger.Lift( Bob, SuperuserModerationKind.VoiceGag, Admin, "Wrong player", Now + 2 * Day + 60 );
		Check( failures, "lifted offences don't count", SuperuserPunishmentRules.FromTemplate( spam, ledger, Bob, Now + 3 * Day ).Offence == 3 );
		var later = SuperuserPunishmentRules.FromTemplate( spam, ledger, Bob, Now + 3 * Day );
		ledger.Restrict( "a4", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", later.Step.Duration, Now + 3 * Day );
		Check( failures, "past the ladder stays on its last step", SuperuserPunishmentRules.FromTemplate( spam, ledger, Bob, Now + 4 * Day ).Step.Text() == "gag for 1d" );
		Check( failures, "offences older than the window are forgotten", SuperuserPunishmentRules.FromTemplate( spam, ledger, Bob, Now + 33 * Day + 1 ).Offence == 1 );

		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddUser( new SuperuserRankUser( Mod ).Join( "moderator" ) );
		ranks.AddUser( new SuperuserRankUser( Admin ).Join( "admin" ) );
		var resolver = new SuperuserRankResolver( ranks, new SuperuserOwners(), SuperuserPermissions.All(), false );
		var week = SuperuserPunishmentStep.Restrict( SuperuserModerationKind.Ban, SuperuserDuration.Parse( "7d" ) );
		Check( failures, "moderator capped", settings.Limits.Check( resolver, Mod, week ).Reason == "Rank 'moderator' can ban for at most 1d; ask a higher rank." );
		Check( failures, "moderator within the cap", settings.Limits.Check( resolver, Mod, SuperuserPunishmentStep.Restrict( SuperuserModerationKind.Ban, SuperuserDuration.Parse( "24h" ) ) ).IsAllowed );
		Check( failures, "perm exceeds a cap", !settings.Limits.Check( resolver, Mod, SuperuserPunishmentStep.Restrict( SuperuserModerationKind.VoiceGag, SuperuserDuration.Permanent() ) ).IsAllowed );
		Check( failures, "the cap isn't inherited by admin", settings.Limits.Check( resolver, Admin, week ).IsAllowed );

		var policy = settings.Warnings;
		for ( var i = 0; i < 2; i++ ) ledger.Log( "c" + i, SuperuserModerationKind.Warn, Bob, Mod, "Rude", "", 1, Now + 40 * Day );
		Check( failures, "below the first step", SuperuserPunishmentRules.Escalation( policy, ledger, Bob, 1, Now + 40 * Day ) is null );
		ledger.Log( "c2", SuperuserModerationKind.Warn, Bob, Mod, "Rude", "", 3, Now + 41 * Day );
		var escalation = SuperuserPunishmentRules.Escalation( policy, ledger, Bob, 3, Now + 41 * Day );
		Check( failures, "jumping past two steps applies the higher", escalation is not null && escalation.Reason == "5 active warning points reached 5: ban for 1d." );
		Check( failures, "expired points don't count", policy.ActivePoints( ledger, Bob, Now + 71 * Day ) == 0 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PunishmentRules: " + what );
	}
}
