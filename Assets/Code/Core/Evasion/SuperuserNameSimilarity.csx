/// <summary>
/// Whether two player names look alike once case, symbols and look-alike digits are set aside ("B0bby_" ~ "Bobby"):
/// the same after that, one inside the other (4+ letters), or at most a couple of letters apart.
/// </summary>
public static class SuperuserNameSimilarity
{
	public const int MaximumLength = 32;
	const int MinimumContained = 4;

	/// <summary>Lowercase letters and digits only, with 0 1 3 4 5 7 @ $ read as o i e a s t a s; at most 32 characters.</summary>
	public static string Normalize( string name )
	{
		var text = new StringBuilder();
		var length = 0;
		if ( name is null ) return "";
		foreach ( var raw in name.ToLowerInvariant() )
		{
			if ( length >= MaximumLength ) break;
			var character = LookAlike( raw );
			if ( !((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9')) ) continue;
			text.Append( character );
			length++;
		}

		return StripRepeats( text.ToString() );
	}

	/// <summary>How the two normalized names relate, in plain words; null when they don't look alike.</summary>
	public static string Describe( string a, string b )
	{
		if ( a.Length < 3 || b.Length < 3 ) return null;
		if ( a == b ) return "the same name once symbols and look-alike characters are ignored";
		var shorter = a.Length <= b.Length ? a : b;
		var longer = a.Length <= b.Length ? b : a;
		if ( shorter.Length >= MinimumContained && longer.Contains( shorter ) ) return "one name contains the other";
		var allowed = shorter.Length >= 8 ? 2 : 1;
		if ( longer.Length - shorter.Length > allowed ) return null;
		return Distance( a, b, allowed ) <= allowed ? "names only a letter or two apart" : null;
	}

	// Edit distance with two rows, stopping once every cell exceeds the allowance; names are at most 32 characters
	static int Distance( string a, string b, int allowed )
	{
		var previous = new int[b.Length + 1];
		var current = new int[b.Length + 1];
		for ( var j = 0; j <= b.Length; j++ ) previous[j] = j;
		for ( var i = 1; i <= a.Length; i++ )
		{
			current[0] = i;
			var best = current[0];
			for ( var j = 1; j <= b.Length; j++ )
			{
				var cost = a[i - 1] == b[j - 1] ? 0 : 1;
				current[j] = Math.Min( Math.Min( previous[j] + 1, current[j - 1] + 1 ), previous[j - 1] + cost );
				best = Math.Min( best, current[j] );
			}

			if ( best > allowed ) return best;
			var swap = previous;
			previous = current;
			current = swap;
		}

		return previous[b.Length];
	}

	static char LookAlike( char character )
	{
		switch ( character )
		{
			case '0': return 'o';
			case '1': return 'i';
			case '3': return 'e';
			case '4': return 'a';
			case '5': return 's';
			case '7': return 't';
			case '@': return 'a';
			case '$': return 's';
			case '|': return 'i';
		}

		return character;
	}

	// "xxbobxx" stays, but "booob" becomes "bob": runs of one letter count once
	static string StripRepeats( string text )
	{
		var result = new StringBuilder();
		for ( var i = 0; i < text.Length; i++ )
			if ( i == 0 || text[i] != text[i - 1] ) result.Append( text[i] );
		return result.ToString();
	}
}
