/// <summary>What <see cref="SuperuserLoadAtCapTests"/> keeps between frames.</summary>
public sealed class SuperuserLoadAtCapState
{
	public SuperuserModerationLedger Ledger;
	public SuperuserReportBook Book;
	public SuperuserRanks Ranks;
	public int Stage;
	public string Text = "";
	public SuperuserStepReader Reader;
	public List<string> Results = new List<string>();
}

/// <summary>
/// Every big file, full to its cap with worst-case text, is written in one frame and read back across frames, each
/// frame inside s&amp;box's 10M instructions. Guards the load that would otherwise fail on a busy server.
/// </summary>
public static class SuperuserLoadAtCapTests
{
	public const int StepBudget = 4000000;
	const int Kinds = 3;

	public static SuperuserLoadAtCapState Prepare()
	{
		var cap = new SuperuserLoadAtCapState();
		var reason = new string( 'Ж', SuperuserModerationRecord.MaximumReasonLength );
		cap.Ledger = new SuperuserModerationLedger();
		for ( var i = 0; i < SuperuserModerationLedger.MaximumRecords; i++ )
			Require( cap.Ledger.Log( i.ToString( "x8" ) + "-0000-0000-0000-000000000000", SuperuserModerationKind.Note, Player( i ), Player( 0 ), reason, "", 0, 1796000000 + i ) );

		cap.Book = new SuperuserReportBook();
		for ( var i = 0; i < SuperuserReportBook.MaximumReports; i++ )
			Require( cap.Book.File( i.ToString( "x8" ), Player( i + 1 ), Player( 0 ), reason, 1796000000 + i ) );

		cap.Ranks = SuperuserDefaultRanks.Create();
		for ( var g = 3; g < SuperuserRanks.MaximumGroups; g++ )
		{
			var group = new SuperuserGroup( "group" + g, g % 99 ).Inherit( SuperuserRanks.PlayerGroup );
			for ( var k = 0; k < SuperuserPermissionEntries.MaximumEntries; k++ ) group.Allow( "module" + g + ".permission.number" + k );
			cap.Ranks.AddGroup( group );
		}

		for ( var i = 0; i < SuperuserRanks.MaximumUsers; i++ )
		{
			var user = new SuperuserRankUser( Player( i ) ).Join( "admin" ).Join( "group" + (3 + i % (SuperuserRanks.MaximumGroups - 3)) );
			user.Permissions.Set( SuperuserPermissions.Ban, SuperuserPermissionEffect.Deny );
			cap.Ranks.AddUser( user );
		}

		return cap;
	}

	/// <summary>Per kind: write (one frame), parse (one frame), then read step by step.</summary>
	public static bool Step( SuperuserLoadAtCapState cap )
	{
		var kind = cap.Stage / 3;
		var phase = cap.Stage % 3;
		if ( kind >= Kinds ) return true;
		if ( phase == 0 ) cap.Text = Write( cap, kind );
		else if ( phase == 1 ) cap.Reader = Reader( cap, kind );
		else if ( !cap.Reader.Step() ) return false;
		else cap.Results.Add( cap.Reader.Error ?? Count( cap, kind ) );
		cap.Stage++;
		return false;
	}

	public static List<string> Run( SuperuserLoadAtCapState cap )
	{
		var failures = new List<string>();
		var expected = new List<string> { "moderation 5000", "reports 1000", "ranks 4000 players" };
		for ( var i = 0; i < Kinds; i++ )
			if ( i >= cap.Results.Count || cap.Results[i] != expected[i] ) failures.Add( $"LoadAtCap: expected {expected[i]}, got {(i < cap.Results.Count ? cap.Results[i] : "nothing")}" );
		return failures;
	}

	static string Write( SuperuserLoadAtCapState cap, int kind )
	{
		if ( kind == 0 ) return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserModerationFormat.Kind, 1, 1, SuperuserModerationFormat.Write( cap.Ledger ) ) );
		if ( kind == 1 ) return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserReportsFormat.Kind, 1, 1, SuperuserReportsFormat.Write( cap.Book ) ) );
		return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserRanksFormat.Kind, 1, 1, SuperuserRanksFormat.Write( cap.Ranks ) ) );
	}

	static SuperuserStepReader Reader( SuperuserLoadAtCapState cap, int kind )
	{
		if ( kind == 0 ) return new SuperuserModerationReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserModerationFormat.Kind, 1 ).Document.Data );
		if ( kind == 1 ) return new SuperuserReportsReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserReportsFormat.Kind, 1 ).Document.Data );
		return new SuperuserRanksReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserRanksFormat.Kind, 1 ).Document.Data );
	}

	static string Count( SuperuserLoadAtCapState cap, int kind )
	{
		if ( kind == 0 ) return "moderation " + (cap.Reader as SuperuserModerationReader).Ledger.Count;
		if ( kind == 1 ) return "reports " + (cap.Reader as SuperuserReportsReader).Book.Count;
		return "ranks " + (cap.Reader as SuperuserRanksReader).Ranks.Users().Count + " players";
	}

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Require( string problem )
	{
		if ( problem is not null ) throw new Exception( problem );
	}
}
