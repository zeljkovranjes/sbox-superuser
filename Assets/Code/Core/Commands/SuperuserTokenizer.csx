/// <summary>
/// Splits a command line into tokens. Whitespace separates tokens; a token wrapped in ' or " keeps its spaces, and
/// inside quotes only the matching quote or a backslash may be escaped with a backslash.
/// </summary>
public static class SuperuserTokenizer
{
	public const int MaximumTextLength = 4096;
	public const int MaximumTokenLength = 512;
	public const int MaximumTokens = 64;

	/// <summary>Tokenizes a line; malformed input returns an error and no tokens, never a partial result.</summary>
	public static SuperuserTokenization Tokenize( string text )
	{
		if ( text is null || text.Length > MaximumTextLength || HasControl( text ) )
			return Failed( "Command text is missing, oversized or contains control characters." );

		var tokens = new List<string>();
		var index = 0;
		while ( index < text.Length )
		{
			if ( char.IsWhiteSpace( text[index] ) )
			{
				index++;
				continue;
			}

			if ( tokens.Count >= MaximumTokens ) return Failed( "Too many command tokens." );

			var quoted = text[index] == '\'' || text[index] == '"';
			var quote = quoted ? text[index] : ' ';
			if ( quoted ) index++;
			var token = new StringBuilder();
			var tokenLength = 0;
			var closed = !quoted;
			while ( index < text.Length )
			{
				var character = text[index];
				index++;
				if ( quoted && character == quote )
				{
					closed = true;
					if ( index < text.Length && !char.IsWhiteSpace( text[index] ) )
						return Failed( "A closing quote must be followed by whitespace or the end of input." );
					break;
				}

				if ( !quoted && char.IsWhiteSpace( character ) ) break;
				if ( !quoted && (character == '\'' || character == '"') ) return Failed( "Quotes must surround a complete token." );

				if ( quoted && character == '\\' )
				{
					if ( index >= text.Length || (text[index] != '\\' && text[index] != quote) )
						return Failed( "Inside quotes, escape only the matching quote or a backslash." );
					character = text[index];
					index++;
				}

				token.Append( character );
				tokenLength++;
				if ( tokenLength > MaximumTokenLength ) return Failed( "A command token is too long." );
			}

			if ( !closed ) return Failed( "Unterminated quoted token." );
			tokens.Add( token.ToString() );
		}

		return new SuperuserTokenization( tokens, null );
	}

	static bool HasControl( string text )
	{
		foreach ( var character in text )
			if ( char.IsControl( character ) && character != '\t' ) return true;
		return false;
	}

	static SuperuserTokenization Failed( string error ) => new SuperuserTokenization( new List<string>(), error );
}
