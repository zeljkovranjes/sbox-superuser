/// <summary>
/// What is wrong with a player's name, if anything: too short or too long (in visible characters), stacked combining
/// marks or invisible characters (zalgo, blank names), or posing as staff: a staff rank's word on its own ("[Admin]
/// Bob", "M0DERATOR") or a name that reads like an online staff member's ("Hoar" → "H0ar"). Letters are compared
/// folded: lower case, look-alike digits and symbols turned into letters, everything else dropped.
/// </summary>
public static class CAnticheatNames
{
	const int MostName = 256;
	const int MostWords = 64;
	// A word this long also counts inside a longer one ("serveradmin"); shorter ones only on their own ("mod")
	const int EmbeddedWord = 5;
	// Staff names this long (folded) also count one edit away
	const int NearName = 5;

	/// <summary>The problem in words ("" when the name is fine).</summary>
	public static string Problem( string name, int shortest, int longest, int mostMarks, List<string> words, List<string> staffNames )
	{
		var text = name ?? "";
		if ( text.Length > MostName ) text = text.Substring( 0, MostName );
		var visible = Visible( text );
		if ( visible < shortest ) return $"name too short ({visible} visible characters, at least {shortest})";
		if ( longest > 0 && visible > longest ) return $"name too long ({visible} visible characters, at most {longest})";
		var marks = Marks( text );
		if ( marks > mostMarks ) return $"{marks} combining marks or invisible characters in the name (at most {mostMarks})";
		var word = StaffWord( text, words );
		if ( word != "" ) return $"name poses as staff (\"{word}\")";
		var staff = StaffName( text, staffNames );
		return staff == "" ? "" : $"name reads like staff member {staff}";
	}

	/// <summary>Combining marks and invisible or format characters (zero-width, direction marks, fillers).</summary>
	public static int Marks( string text )
	{
		var count = 0;
		for ( int i = 0; i < text.Length; i++ )
			if ( IsMark( text[i] ) ) count++;
		return count;
	}

	public static int Visible( string text )
	{
		var count = 0;
		for ( int i = 0; i < text.Length; i++ )
			if ( !IsMark( text[i] ) && !char.IsWhiteSpace( text[i] ) && !char.IsLowSurrogate( text[i] ) ) count++;
		return count;
	}

	static bool IsMark( char c )
	{
		int code = c;
		return (code >= 0x0300 && code <= 0x036F) || (code >= 0x0483 && code <= 0x0489) || (code >= 0x1AB0 && code <= 0x1AFF)
			|| (code >= 0x1DC0 && code <= 0x1DFF) || (code >= 0x20D0 && code <= 0x20FF) || (code >= 0xFE20 && code <= 0xFE2F)
			|| (code >= 0x200B && code <= 0x200F) || (code >= 0x202A && code <= 0x202E) || (code >= 0x2060 && code <= 0x206F)
			|| code == 0x00AD || code == 0x034F || code == 0x115F || code == 0x1160 || code == 0x3164 || code == 0xFEFF || code == 0xFFA0;
	}

	/// <summary>The staff word the name carries on its own, or inside a longer word for long staff words; "" for none.</summary>
	public static string StaffWord( string text, List<string> words )
	{
		if ( words is null ) return "";
		var tokens = Tokens( text );
		for ( int w = 0; w < words.Count && w < MostWords; w++ )
		{
			var word = Fold( words[w] );
			if ( word == "" ) continue;
			for ( int t = 0; t < tokens.Count; t++ )
				if ( tokens[t] == word || (word.Length >= EmbeddedWord && tokens[t].Contains( word )) ) return words[w];
			if ( word.Length >= EmbeddedWord && Fold( text ).Contains( word ) ) return words[w];
		}

		return "";
	}

	/// <summary>The online staff member whose name this one reads like (the same folded, or one edit away for longer names); "" for none.</summary>
	public static string StaffName( string text, List<string> staffNames )
	{
		if ( staffNames is null ) return "";
		var folded = Fold( text );
		if ( folded == "" ) return "";
		for ( int i = 0; i < staffNames.Count && i < MostWords; i++ )
		{
			var staff = Fold( staffNames[i] );
			if ( staff == "" ) continue;
			if ( folded == staff || (staff.Length >= NearName && OneEditApart( folded, staff )) ) return staffNames[i];
		}

		return "";
	}

	/// <summary>Lower case letters and digits that don't stand for letters; look-alikes become the letter they imitate.</summary>
	public static string Fold( string text )
	{
		var folded = "";
		var source = text ?? "";
		for ( int i = 0; i < source.Length && i < MostName; i++ )
		{
			var c = Look( char.ToLowerInvariant( source[i] ) );
			if ( (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ) folded += c;
		}

		return folded;
	}

	// The words of a name: runs of letters and look-alikes, folded
	static List<string> Tokens( string text )
	{
		var tokens = new List<string>();
		var current = "";
		for ( int i = 0; i < text.Length && i < MostName; i++ )
		{
			var c = Look( char.ToLowerInvariant( text[i] ) );
			if ( (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') )
			{
				current += c;
				continue;
			}

			if ( IsMark( text[i] ) ) continue;
			if ( current != "" ) tokens.Add( current );
			current = "";
		}

		if ( current != "" ) tokens.Add( current );
		return tokens;
	}

	static char Look( char c )
	{
		if ( c == '0' ) return 'o';
		if ( c == '1' || c == '!' || c == '|' ) return 'i';
		if ( c == '3' ) return 'e';
		if ( c == '4' || c == '@' ) return 'a';
		if ( c == '5' || c == '$' ) return 's';
		if ( c == '7' ) return 't';
		if ( c == '8' ) return 'b';
		return c;
	}

	// One insertion, deletion or substitution at most
	static bool OneEditApart( string a, string b )
	{
		if ( Math.Abs( a.Length - b.Length ) > 1 ) return false;
		var i = 0;
		var j = 0;
		var edits = 0;
		while ( i < a.Length && j < b.Length )
		{
			if ( a[i] == b[j] )
			{
				i++;
				j++;
				continue;
			}

			if ( ++edits > 1 ) return false;
			if ( a.Length > b.Length ) i++;
			else if ( b.Length > a.Length ) j++;
			else
			{
				i++;
				j++;
			}
		}

		return edits + (a.Length - i) + (b.Length - j) <= 1;
	}
}
