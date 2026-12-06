/// <summary>
/// How a table orders its rows, engine-free: a stable merge sort of row positions by one text key each, so rows with
/// equal keys keep the owner's order. Keys compare as numbers when both are whole numbers (with an optional minus),
/// else as text ignoring case.
/// </summary>
public static class SuperuserTableSort
{
	/// <summary>The positions 0..keys.Count-1 in the order of their keys; <paramref name="descending"/> reverses it (ties keep the owner's order).</summary>
	public static List<int> Order( List<string> keys, bool descending )
	{
		var order = new List<int>();
		for ( int i = 0; i < keys.Count; i++ ) order.Add( i );
		var scratch = new List<int>( order );
		Split( keys, order, scratch, 0, order.Count, descending );
		return order;
	}

	// Sorts order[from..to) using scratch as room
	static void Split( List<string> keys, List<int> order, List<int> scratch, int from, int to, bool descending )
	{
		if ( to - from < 2 ) return;
		var middle = (from + to) / 2;
		Split( keys, order, scratch, from, middle, descending );
		Split( keys, order, scratch, middle, to, descending );
		var a = from;
		var b = middle;
		for ( int i = from; i < to; i++ )
		{
			var takeA = b >= to || (a < middle && Sign( Compare( keys[order[a]], keys[order[b]] ), descending ) <= 0);
			scratch[i] = takeA ? order[a++] : order[b++];
		}
		for ( int i = from; i < to; i++ ) order[i] = scratch[i];
	}

	static int Sign( int compared, bool descending ) => descending ? -compared : compared;

	/// <summary>Below 0 when <paramref name="a"/> sorts first, 0 when equal, above 0 when <paramref name="b"/> does.</summary>
	public static int Compare( string a, string b )
	{
		a = a ?? "";
		b = b ?? "";
		if ( IsWhole( a ) && IsWhole( b ) )
		{
			var negativeA = a[0] == '-';
			var negativeB = b[0] == '-';
			if ( negativeA != negativeB ) return negativeA ? -1 : 1;
			var digitsA = Digits( a );
			var digitsB = Digits( b );
			var byNumber = digitsA.Length != digitsB.Length ? digitsA.Length - digitsB.Length : string.CompareOrdinal( digitsA, digitsB );
			return negativeA ? -byNumber : byNumber;
		}
		return string.Compare( a, b, System.StringComparison.OrdinalIgnoreCase );
	}

	// The digits without a minus or leading zeros ("0" for zero)
	static string Digits( string text )
	{
		var start = text[0] == '-' ? 1 : 0;
		while ( start < text.Length - 1 && text[start] == '0' ) start++;
		return text.Substring( start );
	}

	static bool IsWhole( string text )
	{
		if ( text.Length == 0 || text.Length > 19 ) return false;
		var start = text[0] == '-' ? 1 : 0;
		if ( start == text.Length ) return false;
		for ( int i = start; i < text.Length; i++ )
			if ( text[i] < '0' || text[i] > '9' ) return false;
		return true;
	}
}
