/// <summary>Ban-evasion menu projection: linked accounts priority, dismissal filtering, permission gating, signal labels, and zero raw IP/hash exposure.</summary>
public static class SuperuserEvasionMenuTests
{
	const string Salt = "0123456789abcdef0123456789abcdef";
	const string Player = "76561199000000001";
	const string StaffAlt = "76561199000000002";
	const string Lender = "76561199000000003";
	const string TokenAlt = "76561199000000004";
	const string IpAlt = "76561199000000005";
	const string SubnetAlt = "76561199000000006";
	const string DismissedAlt = "76561199000000007";
	const string FlaggedAlt = "76561199000000008";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var tokenHash = SuperuserNetworkHash.Hash( Salt, "deadbeefdeadbeefdeadbeefdeadbeef" );
		var ipHash = SuperuserNetworkHash.Hash( Salt, "203.0.113.42" );
		var subnetHash = SuperuserNetworkHash.Hash( Salt, "203.0.113.0/24" );

		var identities = new SuperuserEvasionIdentities( Salt );
		var me = identities.Seen( Player, 1000 );
		me.AddFamilyOwner( Lender );
		me.AddToken( tokenHash );
		me.AddIp( ipHash );
		me.AddSubnet( subnetHash );
		me.AddLink( StaffAlt );
		me.Dismiss( DismissedAlt );

		var staffAlt = identities.Seen( StaffAlt, 1000 );
		staffAlt.AddLink( Player );
		staffAlt.AddSubnet( subnetHash );

		var tokenPeer = identities.Seen( TokenAlt, 1000 );
		tokenPeer.AddToken( tokenHash );
		tokenPeer.AddIp( ipHash );

		var ipPeer = identities.Seen( IpAlt, 1000 );
		ipPeer.AddIp( ipHash );
		ipPeer.AddSubnet( subnetHash );

		var subnetPeer = identities.Seen( SubnetAlt, 1000 );
		subnetPeer.AddSubnet( subnetHash );

		var dismissedPeer = identities.Seen( DismissedAlt, 1000 );
		dismissedPeer.AddToken( tokenHash );
		dismissedPeer.AddIp( ipHash );

		var evidence = new List<SuperuserEvasionEvidence>
		{
			new SuperuserEvasionEvidence( SuperuserEvasionSignal.LinkedAlt, 90, $"Linked to banned {FlaggedAlt} by staff or an earlier match." ),
			new SuperuserEvasionEvidence( SuperuserEvasionSignal.IpAddress, 40, $"Same IP address (hashed) as banned {FlaggedAlt}." ),
		};
		var result = new SuperuserEvasionResult( 130, SuperuserEvasionTier.Action, SuperuserEvasionAction.FlagOnly, FlaggedAlt, evidence, "Score 130" );

		var linked = SuperuserEvasionMenu.Linked( identities, result, Player );
		Check( failures, "returns 6 linked accounts in priority order", linked.Count == 6
			&& linked[0].SteamId == StaffAlt && linked[0].Why == "Linked by staff"
			&& linked[1].SteamId == Lender && linked[1].Why == "Family-share owner"
			&& linked[2].SteamId == TokenAlt && linked[2].Why == "Same client token"
			&& linked[3].SteamId == IpAlt && linked[3].Why == "Same IP address"
			&& linked[4].SteamId == FlaggedAlt && linked[4].Why == "Flagged match (score 130)"
			&& linked[5].SteamId == SubnetAlt && linked[5].Why == "Same network" );

		var safe = true;
		for ( var i = 0; i < linked.Count; i++ )
		{
			var why = linked[i].Why;
			if ( linked[i].SteamId == Player || linked[i].SteamId == DismissedAlt ) safe = false;
			if ( why.Contains( tokenHash ) || why.Contains( ipHash ) || why.Contains( subnetHash ) || why.Contains( "203.0.113" ) ) safe = false;
		}
		Check( failures, "excludes self and dismissed, never leaks raw IP or hashes", safe );
		Check( failures, "family owner resolves to newest lender", SuperuserEvasionMenu.FamilyOwner( identities, Player ) == Lender );

		// Permission gating: denied callers always see -1
		Check( failures, "permission gate hides count and score when denied",
			SuperuserEvasionMenu.VisibleCount( false, linked.Count ) == -1
			&& SuperuserEvasionMenu.VisibleScore( false, result ) == -1
			&& SuperuserEvasionMenu.VisibleCount( true, linked.Count ) == 6
			&& SuperuserEvasionMenu.VisibleScore( true, result ) == 130
			&& SuperuserEvasionMenu.VisibleScore( true, null ) == -1 );

		// Evidence projection and signal titles
		var rows = SuperuserEvasionMenu.Evidence( result );
		Check( failures, "evidence projection preserves rows", rows.Count == 2 && rows[0].Points == 90 && rows[1].Points == 40 );
		Check( failures, "empty evidence for null result", SuperuserEvasionMenu.Evidence( null ).Count == 0 );
		Check( failures, "signal titles cover signals", SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.LinkedAlt ) == "Linked account"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.FamilyShareOwner ) == "Family-share owner"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.ClientToken ) == "Same client token"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.IpAddress ) == "Same IP address"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.Subnet ) == "Same network"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.NameSimilar ) == "Similar name" );

		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "EvasionMenu: " + what );
	}
}
