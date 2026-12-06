/// <summary>What admins rely on after a restart: expiries, lifted restrictions, denies and the audit day are read back unchanged.</summary>
public static class SuperuserStorageRoundTripTests
{
	const string Admin = "76561199000000001";
	const string Bob = "76561199000000002";
	const long Now = 1796515199;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ledger = new SuperuserModerationLedger();
		ledger.Restrict( "a1", SuperuserModerationKind.Ban, Bob, Admin, "Cheating \"wallhack\"", "", SuperuserDuration.Parse( "2h" ), Now );
		ledger.Restrict( "a2", SuperuserModerationKind.TextMute, Bob, Admin, "Spam", "", SuperuserDuration.Permanent(), Now );
		ledger.Lift( Bob, SuperuserModerationKind.TextMute, SuperuserRankResolver.Console, "Appeal", Now + 5 );
		var moderationReader = new SuperuserModerationReader( Reload( SuperuserModerationFormat.Write( ledger ), "moderation" ) );
		Drain( moderationReader );
		var loaded = moderationReader.Ledger;
		var ban = loaded.Active( Bob, SuperuserModerationKind.Ban, Now + 7199 );
		Check( failures, "ban expiry and reason survive", ban is not null && ban.Reason == "Cheating \"wallhack\"" && loaded.Active( Bob, SuperuserModerationKind.Ban, Now + 7200 ) is null );
		Check( failures, "lifted mute stays lifted, with who and why", loaded.Active( Bob, SuperuserModerationKind.TextMute, Now + 10 ) is null
			&& loaded.History( Bob, 0 ).Records[0].RevokedBy == SuperuserRankResolver.Console && loaded.History( Bob, 0 ).Records[0].RevokeReason == "Appeal" );

		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddUser( new SuperuserRankUser( Bob ).Join( "admin" ) );
		ranks.User( Bob ).Permissions.Set( "admin.players.ban", SuperuserPermissionEffect.Deny );
		var ranksReader = new SuperuserRanksReader( Reload( SuperuserRanksFormat.Write( ranks ), "ranks" ) );
		Drain( ranksReader );
		var reloaded = ranksReader.Ranks;
		var resolver = new SuperuserRankResolver( reloaded, new SuperuserOwners(), new List<string> { "admin.players.ban", "admin.players.kick" }, false );
		Check( failures, "a player's deny survives", !resolver.Explain( Bob, "admin.players.ban" ).IsAllowed && resolver.Explain( Bob, "admin.players.kick" ).IsAllowed
			&& resolver.Immunity( Bob ) == 50 );

		Check( failures, "audit day files split on the UTC day", SuperuserStoragePaths.AuditDay( Now, 0 ) == "superuser/audit/2026-12-05.json"
			&& SuperuserStoragePaths.AuditDay( Now + 1, 0 ) == "superuser/audit/2026-12-06.json" );
		return failures;
	}

	// Through text and back, as a save and a restart would
	static JsonObject Reload( JsonObject data, string kind )
	{
		var text = SuperuserDocumentFormat.Write( new SuperuserDocument( kind, 1, 1, data ) );
		return SuperuserDocumentFormat.Read( text, kind, 1 ).Document.Data;
	}

	static void Drain( SuperuserStepReader reader )
	{
		for ( var frame = 0; frame < 100 && !reader.Step(); frame++ ) { }
		if ( reader.Error is not null ) throw new Exception( reader.Error );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "StorageRoundTrip: " + what );
	}
}
