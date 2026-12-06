/// <summary>Command lines built from the host's data: one line each, so a value can never smuggle in a second command.</summary>
public static class SuperuserMenuLines
{
	const int MostLength = 512;

	/// <summary><paramref name="text"/> with every control character (line breaks, tabs) made a space, cut to 512 characters.</summary>
	public static string Clean( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		var length = Math.Min( text.Length, MostLength );
		var clean = new StringBuilder();
		for ( int i = 0; i < length; i++ ) clean.Append( char.IsControl( text[i] ) ? ' ' : text[i] );
		return clean.ToString();
	}
}
