/// <summary>Heartbeat answers: in time, late, forged, replayed, made up, or from an earlier run.</summary>
public static class CAnticheatBeatBookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var book = new CAnticheatBeatBook( "aaaa1111" );
		var nonce = book.Ask( "p1", 100, 112, "0badf00d" );
		var proof = CAnticheatProof.Of( nonce, 10.2, -5, 64 );
		Check( failures, "a proof binds the reported position", proof != CAnticheatProof.Of( nonce, 400, -5, 64 ) && proof.Length == CAnticheatProof.Length );
		Check( failures, "an answer with a wrong proof is forged", book.Answer( "p1", nonce, "0000000000000000", proof, 101 ) == CAnticheatBeatBook.Forged );
		Check( failures, "an answer in time with its proof is ok", book.Answer( "p1", nonce, proof, proof, 101 ) == CAnticheatBeatBook.Ok );
		Check( failures, "the same answer again is a replay", book.Answer( "p1", nonce, proof, proof, 102 ) == CAnticheatBeatBook.Replayed );
		Check( failures, "an earlier run's answer is ignored", book.Answer( "p1", "bbbb2222-1-0badf00d", proof, proof, 102 ) == CAnticheatBeatBook.Ignored );
		Check( failures, "a challenge number never given out is made up", book.Answer( "p1", "aaaa1111-99-0badf00d", proof, proof, 102 ) == CAnticheatBeatBook.Unknown );

		// Three challenges run out: three misses; the second answered after its time is late and stays a miss
		var late = "";
		var first = "";
		for ( int i = 0; i < 3; i++ )
		{
			var asked = book.Ask( "p1", 200 + i, 212 + i, "1234abcd" );
			if ( i == 0 ) first = asked;
			if ( i == 1 ) late = asked;
		}

		Check( failures, "nothing is missed before its time", book.Expire( "p1", 211 ) == 0 );
		Check( failures, "challenges past due are misses", book.Expire( "p1", 215 ) == 3 );
		var lateProof = CAnticheatProof.Of( late, 0, 0, 0 );
		Check( failures, "an answer after its time is late", book.Answer( "p1", late, lateProof, lateProof, 216 ) == CAnticheatBeatBook.Late && book.Misses( "p1" ) == 3 && book.Lates( "p1" ) == 1 );
		Check( failures, "another random part on a real number is made up", book.Answer( "p1", first.Substring( 0, first.LastIndexOf( '-' ) + 1 ) + "ffffffff", lateProof, lateProof, 216 ) == CAnticheatBeatBook.Unknown );
		var next = book.Ask( "p1", 220, 232, "00000001" );
		var nextProof = CAnticheatProof.Of( next, 0, 0, 0 );
		Check( failures, "an answer in time clears the misses", book.Answer( "p1", next, nextProof, nextProof, 221 ) == CAnticheatBeatBook.Ok && book.Misses( "p1" ) == 0 );
		Check( failures, "a challenge sent to another player isn't theirs to answer in time", book.Answer( "p2", next, nextProof, nextProof, 221 ) != CAnticheatBeatBook.Ok );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatBeatBook: " + what );
	}
}
