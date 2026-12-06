/// <summary>Who may do what to whom: permission precedence, owners, immunity and the equal-rank setting.</summary>
public static class SuperuserRankResolverTests
{
	const string Owner = "76561199000000001";
	const string AdminA = "76561199000000002";
	const string AdminB = "76561199000000003";
	const string Mod = "76561199000000004";
	const string Player = "76561199000000005";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ranks = SuperuserDefaultRanks.Create();
		ranks.Group( "moderator" ).Deny( "admin.chat.read" );
		ranks.AddGroup( new SuperuserGroup( "reader", 0 ).Allow( "admin.chat.read" ) );
		ranks.AddUser( new SuperuserRankUser( AdminA ).Join( "admin" ) );
		ranks.AddUser( new SuperuserRankUser( AdminB ).Join( "admin" ) );
		var mod = new SuperuserRankUser( Mod ).Join( "moderator" ).Join( "reader" );
		mod.Permissions.Set( "admin.players.ban", SuperuserPermissionEffect.Allow );
		ranks.AddUser( mod );
		ranks.Group( "admin" ).Allow( "admin.chat.read" );
		var owners = new SuperuserOwners();
		owners.Add( Owner );
		var known = new List<string> { "admin.players.kick", "admin.players.ban", "admin.chat.read" };
		var strict = new SuperuserRankResolver( ranks, owners, known, false );

		Check( failures, "inherited allow", strict.Explain( AdminA, "admin.players.kick" ).IsAllowed );
		Check( failures, "a group deny beats another group's allow", !strict.Explain( Mod, "admin.chat.read" ).IsAllowed );
		Check( failures, "an ancestor's deny beats the child group's allow", !strict.Explain( AdminA, "admin.chat.read" ).IsAllowed );
		Check( failures, "a direct allow beats the groups", strict.Explain( Mod, "admin.players.ban" ).IsAllowed );
		Check( failures, "denied until granted", !strict.Explain( Player, "admin.players.kick" ).IsAllowed );
		Check( failures, "owners hold every known permission, never an unknown one",
			strict.Explain( Owner, "admin.players.ban" ).IsAllowed && !strict.Explain( Owner, "admin.players.slap" ).IsAllowed );

		Check( failures, "higher rank acts on lower", strict.MayAct( AdminA, "admin.players.kick", Mod ).IsAllowed );
		Check( failures, "lower rank can't act on higher", strict.MayAct( Mod, "admin.players.ban", AdminA ).Outcome == SuperuserRankOutcome.Immune );
		Check( failures, "equal rank refused by default", strict.MayAct( AdminA, "admin.players.kick", AdminB ).Outcome == SuperuserRankOutcome.Immune );
		var equal = new SuperuserRankResolver( ranks, owners, known, true );
		Check( failures, "equal rank allowed by the setting", equal.MayAct( AdminA, "admin.players.kick", AdminB ).IsAllowed );
		Check( failures, "owners protected even with the setting", equal.MayAct( AdminA, "admin.players.kick", Owner ).Outcome == SuperuserRankOutcome.OwnerProtected );
		Check( failures, "no acting on yourself", strict.MayAct( Owner, "admin.players.kick", Owner ).Outcome == SuperuserRankOutcome.SelfTarget );
		Check( failures, "console targets owners", strict.MayAct( SuperuserRankResolver.Console, "admin.players.kick", Owner ).IsAllowed );
		Check( failures, "cached answers stay per target rank", strict.MayAct( AdminA, "admin.players.kick", Owner ).Outcome == SuperuserRankOutcome.OwnerProtected
			&& strict.MayAct( AdminA, "admin.players.kick", Mod ).IsAllowed && strict.MayAct( AdminA, "admin.players.kick", AdminB ).Outcome == SuperuserRankOutcome.Immune );

		const string Promoted = "76561199000000006";
		ranks.AddUser( new SuperuserRankUser( Promoted ).Join( "admin" ) );
		ranks.Group( SuperuserRanks.PlayerGroup ).Inherit( "admin" );
		Check( failures, "inheritance cycles are refused", ( ranks.Validate() ?? "" ).EndsWith( "inherits itself through its parents." ) );
		Check( failures, "edits after it was made don't reach a resolver", strict.Explain( AdminA, "admin.players.kick" ).IsAllowed
			&& strict.Immunity( Promoted ) == 0 && !strict.Explain( Promoted, "admin.players.kick" ).IsAllowed );
		ranks.Group( SuperuserRanks.PlayerGroup ).RemoveParent( "admin" );
		Check( failures, "each validated edit raises the revision", ranks.Revision == 0 && ranks.Validate() is null && ranks.Revision == 1 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "RankResolver: " + what );
	}
}
