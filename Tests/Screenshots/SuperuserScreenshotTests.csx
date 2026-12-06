/// <summary>
/// Screenshot parts from a player's machine (a hostile one may send anything), the kept-screenshot caps and the
/// record file's schema check.
/// </summary>
public static class SuperuserScreenshotTests
{
	const string Player = "76561199000000004";
	const string Staff = "76561199000000003";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Parts( failures );
		Shelf( failures );
		Records( failures );
		return failures;
	}

	static void Parts( List<string> failures )
	{
		var full = new string( 'A', SuperuserScreenshotLimits.PartCharacters );
		var parts = new SuperuserScreenshotParts( "nonce", 10 );
		Check( failures, "another request's nonce is refused", parts.Accept( "other", 0, 2, full ) is not null && parts.Received == 0 );
		Check( failures, "parts arrive in order only", parts.Accept( "nonce", 1, 2, "AAAA" ) is not null );
		Check( failures, "a short part before the last is refused", parts.Accept( "nonce", 0, 2, "AAAA" ) is not null );
		Check( failures, "the first part is taken", parts.Accept( "nonce", 0, 2, full ) is null && !parts.IsComplete );
		Check( failures, "the count can't change", parts.Accept( "nonce", 1, 3, "AAAA" ) is not null );
		Check( failures, "a quote can't break out of the JSON string", parts.Accept( "nonce", 1, 2, "AA\"A" ) is not null );
		Check( failures, "the last part completes it", parts.Accept( "nonce", 1, 2, "AAAA" ) is null && parts.IsComplete
			&& parts.Text().Length == SuperuserScreenshotLimits.PartCharacters + 4 );
		Check( failures, "nothing after the last", parts.Accept( "nonce", 2, 2, "AAAA" ) is not null );
		Check( failures, "too many parts are refused", new SuperuserScreenshotParts( "n", 0 ).Accept( "n", 0, SuperuserScreenshotLimits.MaximumParts + 1, full ) is not null );
		Check( failures, "the answer time runs out", parts.Expired( 10 + SuperuserScreenshotLimits.AnswerSeconds + 1, SuperuserScreenshotLimits.AnswerSeconds )
			&& !parts.Expired( 11, SuperuserScreenshotLimits.AnswerSeconds ) );
		var split = SuperuserScreenshotParts.Split( new string( 'B', SuperuserScreenshotLimits.PartCharacters * 2 + 7 ) );
		var whole = new SuperuserScreenshotParts( "k", 0 );
		var accepted = true;
		for ( var i = 0; i < split.Count; i++ ) accepted &= whole.Accept( "k", i, split.Count, split[i] ) is null;
		Check( failures, "what Split cuts is accepted whole", split.Count == 3 && accepted && whole.IsComplete );
		Check( failures, "an image over the cap isn't split", SuperuserScreenshotParts.Split( new string( 'B', SuperuserScreenshotLimits.MaximumCharacters + 1 ) ).Count == 0 );
	}

	static void Shelf( List<string> failures )
	{
		var shelf = new SuperuserScreenshotShelf();
		var dropped = new List<string>();
		for ( var i = 0; i < SuperuserScreenshotLimits.MaximumKept + 3; i++ ) dropped.AddRange( shelf.Add( Ok( 1000 + i, "a" + i, 100 ) ) );
		Check( failures, "past the count cap the oldest go", shelf.Count == SuperuserScreenshotLimits.MaximumKept && dropped.Count == 3
			&& dropped[0] == "1000-a0" && dropped[2] == "1002-a2" );
		var big = new SuperuserScreenshotShelf();
		var large = (int)(SuperuserScreenshotLimits.MaximumKeptCharacters / 3) + 1;
		big.Add( Ok( 10, "x", Math.Min( large, SuperuserScreenshotLimits.MaximumCharacters ) ) );
		var gone = new List<string>();
		for ( var i = 0; i < 70; i++ ) gone.AddRange( big.Add( Ok( 20 + i, "y" + i, SuperuserScreenshotLimits.MaximumCharacters ) ) );
		Check( failures, "past the size cap the oldest go", big.Characters <= SuperuserScreenshotLimits.MaximumKeptCharacters && gone.Count > 0 && gone[0] == "10-x" );
		Check( failures, "a late record (an older time) is kept; the oldest other one goes", shelf.Add( Ok( 5, "old", 100 ) ).Count == 1 && shelf.Find( "5-old" ) is not null );
		var page = shelf.Page( "", 1 );
		Check( failures, "pages are newest first", page.Count == SuperuserScreenshotLimits.PageSize && page[0].Id == "1202-a202" );
	}

	static void Records( List<string> failures )
	{
		var record = SuperuserScreenshotRecord.Create( "1700000000-abc123", 1700000000, Player, "Maggie", SuperuserRankResolver.Console, "Module",
			"aim flag", SuperuserScreenshotRecord.NoAnswer, "", 0, 0, 0, 0, 0 );
		var back = SuperuserScreenshotRecord.Read( SuperuserJson.Parse( record.Write() ) );
		Check( failures, "a record reads back", back.Id == record.Id && back.Status == SuperuserScreenshotRecord.NoAnswer && back.Taker == SuperuserRankResolver.Console );
		Check( failures, "an unknown schema is refused", Throws( record.Write().Replace( "\"schema\":1", "\"schema\":2" ) ) );
		Check( failures, "ids are safe as file names", SuperuserScreenshotRecord.IsId( SuperuserScreenshotRecord.NewId( 1700000000, "AB-cd-12" ) )
			&& !SuperuserScreenshotRecord.IsId( "1700000000-../x" ) && !SuperuserScreenshotRecord.IsId( "x-1" ) );
	}

	static SuperuserScreenshotRecord Ok( long time, string tail, int characters )
		=> SuperuserScreenshotRecord.Create( time + "-" + tail, time, Player, "Maggie", Staff, "Ralph", "", SuperuserScreenshotRecord.Ok, "", 640, 360, characters, 5, 9 );

	static bool Throws( string text )
	{
		try
		{
			SuperuserScreenshotRecord.Read( SuperuserJson.Parse( text ) );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Screenshots: " + what );
	}
}
