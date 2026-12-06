/// <summary>A full history still takes warnings by pruning the oldest inactive record for the archive, and keeps headroom from bans.</summary>
public static class SuperuserLedgerFullTests
{
	const string Admin = "76561199000000001";
	const long Now = 1796000000;

	public static SuperuserModerationLedger Prepare()
	{
		var ledger = new SuperuserModerationLedger();
		var bans = SuperuserModerationLedger.MaximumRecords - SuperuserModerationLedger.Headroom;
		for ( var i = 0; i < SuperuserModerationLedger.MaximumRecords; i++ )
		{
			var kind = i < SuperuserModerationLedger.Headroom ? SuperuserModerationKind.Warn : SuperuserModerationKind.Ban;
			var record = new SuperuserModerationRecord( i.ToString( "x8" ), kind, Player( i ), Admin, "Reason", Now + i, 0 );
			record.Classify( "", kind == SuperuserModerationKind.Warn ? 1 : 0 );
			var problem = ledger.Restore( record );
			if ( problem is not null ) throw new Exception( problem );
		}

		return ledger;
	}

	public static bool Step( SuperuserModerationLedger ledger ) => true;

	public static List<string> Run( SuperuserModerationLedger ledger )
	{
		var failures = new List<string>();
		var refused = ledger.Restrict( "ffff0001", SuperuserModerationKind.Ban, Player( 9999 ), Admin, "Cheating", "", SuperuserDuration.Permanent(), Now + 9000 );
		Check( failures, "bans stop at the headroom", refused == "4500 bans, mutes and gags are in force, the most the history keeps; lift some or let them expire." );
		Check( failures, "a warning still fits", ledger.Log( "ffff0002", SuperuserModerationKind.Warn, Player( 9999 ), Admin, "Rude", "", 1, Now + 9001 ) is null
			&& ledger.Count == SuperuserModerationLedger.MaximumRecords );
		var pruned = ledger.TakePruned();
		Check( failures, "the oldest inactive record waits for the archive, once", pruned.Count == 1 && pruned[0].Id == "00000000" && ledger.TakePruned().Count == 0 );
		return failures;
	}

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "LedgerFull: " + what );
	}
}
