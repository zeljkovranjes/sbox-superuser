/// <summary>
/// The command bar's completion, kept apart from the bar so any text input can reuse it (a module's chat box, a
/// game's own console). Three layers, take the ones you need:
/// <list type="number">
/// <item><see cref="SuperuserCompletion.Suggest"/> (Core, engine-free): the line, the caret, the catalog
/// (<see cref="SuperuserMenuData.Commands"/>: only what this player may run) and the players online give what to
/// replace, the values to offer, the usage and the argument's help.</item>
/// <item><see cref="Rows"/> here: those values as <see cref="SuperuserSuggestion"/> rows for a
/// <see cref="SuperuserSuggestField"/> (players with their avatar, commands with what they do, durations in
/// words), each row's <c>Key</c> the whole line with the value put in.</item>
/// <item><see cref="SuperuserCommandBarPanel"/>: the field, the hint line and Enter/Tab/Escape.</item>
/// </list>
/// Nothing is kept between calls; <see cref="Candidates"/> fills a list the caller keeps.
/// </summary>
public static class SuperuserCommandCompleter
{
	/// <summary>Fills <paramref name="into"/> (cleared first) with the players a player argument may name.</summary>
	public static void Candidates( SuperuserMenuData data, List<SuperuserPlayerCandidate> into )
	{
		into.Clear();
		var players = data.Players();
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
			into.Add( new SuperuserPlayerCandidate( players[i].SteamId, players[i].Name ) );
	}

	/// <summary>
	/// The rows for <paramref name="result"/> (from <see cref="SuperuserCompletion.Suggest"/> on <paramref name="line"/>):
	/// each one's <c>Key</c> is the line with the value put in and a space after it, ready for the next argument.
	/// </summary>
	public static List<SuperuserSuggestion> Rows( string line, SuperuserCompletionResult result, SuperuserMenuData data )
	{
		var rows = new List<SuperuserSuggestion>();
		var text = line ?? "";
		var start = Math.Clamp( result.ReplaceStart, 0, text.Length );
		var end = Math.Clamp( result.ReplaceEnd, start, text.Length );
		var before = text.Substring( 0, start );
		var after = text.Substring( end );
		var kind = Kind( result, text, data );
		for ( int i = 0; i < result.Suggestions.Count && i < SuperuserCompletion.MaximumSuggestions; i++ )
		{
			var value = result.Suggestions[i];
			var row = new SuperuserSuggestion();
			row.Kind = "complete";
			row.Name = value;
			row.Key = before + value + (after == "" ? " " : after);
			Describe( row, value, kind, data );
			rows.Add( row );
		}
		return rows;
	}

	// What the values are: "command" on the name, else the argument's kind
	static string Kind( SuperuserCompletionResult result, string line, SuperuserMenuData data )
	{
		if ( result.ArgumentIndex < 0 ) return "command";
		var command = Command( line, data );
		if ( command is null ) return "";
		var arguments = command.Arguments;
		if ( result.ArgumentIndex >= arguments.Count ) return "";
		var kind = arguments[result.ArgumentIndex].Kind;
		if ( kind == SuperuserArgumentKind.Player ) return "player";
		return kind == SuperuserArgumentKind.Duration ? "duration" : "";
	}

	static void Describe( SuperuserSuggestion row, string value, string kind, SuperuserMenuData data )
	{
		row.Icon = "chevron-right";
		if ( kind == "command" )
		{
			row.Icon = "code";
			var command = Named( data, value );
			row.Sub = command is null ? "" : command.Description;
		}
		else if ( kind == "player" ) DescribePlayer( row, value, data );
		else if ( kind == "duration" ) row.Sub = Words( value );
	}

	// A player row shows their avatar, rank and Steam id
	static void DescribePlayer( SuperuserSuggestion row, string value, SuperuserMenuData data )
	{
		var players = data.Players();
		for ( int i = 0; i < players.Count; i++ )
		{
			var player = players[i];
			if ( player.SteamId != value && SuperuserCommandLine.Quote( player.Name ) != value ) continue;
			row.Picture = "avatar:" + player.SteamId;
			row.Name = player.Name;
			row.Sub = (player.RankTitle != "" ? player.RankTitle + "   " : "") + player.SteamId;
			return;
		}
	}

	/// <summary>A duration in words: "30m" → "30 minutes", "perm" → "For good"; "" for anything else.</summary>
	public static string Words( string value )
	{
		var duration = SuperuserDuration.Parse( value );
		if ( duration is null ) return "";
		if ( duration.IsPermanent ) return "For good";
		var seconds = duration.Seconds;
		if ( seconds % SuperuserDuration.Week == 0 ) return Count( seconds / SuperuserDuration.Week, "week" );
		if ( seconds % SuperuserDuration.Day == 0 ) return Count( seconds / SuperuserDuration.Day, "day" );
		if ( seconds % SuperuserDuration.Hour == 0 ) return Count( seconds / SuperuserDuration.Hour, "hour" );
		if ( seconds % SuperuserDuration.Minute == 0 ) return Count( seconds / SuperuserDuration.Minute, "minute" );
		return Count( seconds, "second" );
	}

	static string Count( long amount, string unit ) => amount + " " + unit + (amount == 1 ? "" : "s");

	/// <summary>The command a line starts with (with or without its /), or null.</summary>
	public static SuperuserCommandDescriptor Command( string line, SuperuserMenuData data )
	{
		var text = (line ?? "").TrimStart();
		if ( text.StartsWith( "/" ) || text.StartsWith( "!" ) ) text = text.Substring( 1 );
		var space = text.IndexOf( ' ' );
		return Named( data, (space < 0 ? text : text.Substring( 0, space )).ToLowerInvariant() );
	}

	static SuperuserCommandDescriptor Named( SuperuserMenuData data, string name )
	{
		var commands = data.Commands();
		for ( int i = 0; i < commands.Count && i < SuperuserCompletion.MaximumCommands; i++ )
			if ( commands[i].Answers( name ) ) return commands[i];
		return null;
	}
}
