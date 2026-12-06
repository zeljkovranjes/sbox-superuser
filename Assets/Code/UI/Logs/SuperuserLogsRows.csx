/// <summary>
/// The Logs section's tables: their columns, and a log line as a table row (pooled rows, cells set in place). Audit:
/// time, actor, command, target, details, outcome (its word in its colour). Events: time, player, what happened,
/// target. Times are UTC, exact on hover; players show their avatar, their Steam ID on hover.
/// </summary>
public static class SuperuserLogsRows
{
	const int Cells = 6;

	public static void AuditColumns( SuperuserTable table )
	{
		table.AddColumn( "Time (UTC)", 104f, false, false );
		table.AddPlayerColumn( "Actor", 150f, false );
		table.AddColumn( "Command", 88f, false, false );
		table.AddPlayerColumn( "Target", 150f, false );
		table.AddColumn( "Details", 0f, false, false );
		table.AddColumn( "Outcome", 96f, false, false );
		table.Empty = "Loading…";
	}

	public static void EventColumns( SuperuserTable table )
	{
		table.AddColumn( "Time (UTC)", 104f, false, false );
		table.AddPlayerColumn( "Player", 170f, false );
		table.AddColumn( "What happened", 0f, false, false );
		table.AddPlayerColumn( "Target", 170f, false );
		table.Empty = "Loading…";
	}

	/// <summary>A row with room for either table's cells.</summary>
	public static SuperuserTableRow NewRow()
	{
		var row = new SuperuserTableRow();
		for ( int c = 0; c < Cells; c++ )
		{
			row.Cells.Add( "" );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}
		return row;
	}

	public static void Audit( SuperuserTableRow row, SuperuserMenuLogEntry entry, long nowTicks )
	{
		row.Key = entry.Id;
		Set( row, 0, SuperuserLogsTime.Clock( entry.AtTicks, nowTicks ), "", "", SuperuserLogsTime.Exact( entry.AtTicks ) );
		Set( row, 1, Actor( entry ), entry.ActorSteamId, "", entry.ActorSteamId );
		Set( row, 2, entry.Command, "", "", "/" + entry.Command + (entry.Text != "" ? " " + entry.Text : "") );
		Set( row, 3, Target( entry ), entry.TargetSteamId, "", entry.TargetSteamId );
		// Details are often longer than their column: the whole line on hover
		var details = entry.Message != "" && entry.Text != "" ? entry.Text + ": " + entry.Message : entry.Text + entry.Message;
		Set( row, 4, details, "", "", details );
		Set( row, 5, SuperuserLogsOutcome.Word( entry.Outcome ), "", SuperuserLogsOutcome.Tone( entry.Outcome ), SuperuserLogsOutcome.Tip( entry.Outcome ) );
	}

	public static void Event( SuperuserTableRow row, SuperuserMenuLogEntry entry, long nowTicks )
	{
		row.Key = entry.Id;
		var player = entry.TargetSteamId != "";
		var what = !player && entry.TargetName != "" ? entry.Text + ": " + entry.TargetName : entry.Text;
		Set( row, 0, SuperuserLogsTime.Clock( entry.AtTicks, nowTicks ), "", "", SuperuserLogsTime.Exact( entry.AtTicks ) );
		Set( row, 1, Actor( entry ), entry.ActorSteamId, "", entry.ActorSteamId );
		Set( row, 2, what, "", "", "" );
		Set( row, 3, player ? Target( entry ) : "", entry.TargetSteamId, "", entry.TargetSteamId );
		Set( row, 4, "", "", "", "" );
		Set( row, 5, "", "", "", "" );
	}

	static void Set( SuperuserTableRow row, int column, string text, string steamId, string tone, string tip )
	{
		row.Cells[column] = text;
		row.SteamIds[column] = steamId;
		row.Tones[column] = tone;
		row.Tips[column] = tip;
	}

	static string Actor( SuperuserMenuLogEntry entry )
		=> entry.ActorName != "" ? entry.ActorName : entry.ActorSteamId != "" ? "Unknown player" : "Server";

	// A player the server never saw has no name: said so, the Steam ID on hover (never a bare 17-digit number)
	static string Target( SuperuserMenuLogEntry entry )
		=> entry.TargetName != "" ? entry.TargetName : entry.TargetSteamId != "" ? "Unknown player" : "";

	/// <summary>A log's tab title.</summary>
	public static string KindTitle( string kind )
	{
		switch ( kind )
		{
			case "audit": return "Audit";
			case "connections": return "Connections";
			case "kills": return "Kills";
			case "spawns": return "Spawns";
			case "tools": return "Tools";
		}
		return kind;
	}

	/// <summary>The whole line in words, for under the table.</summary>
	public static string Whole( SuperuserMenuLogEntry entry, bool audit )
	{
		var when = SuperuserLogsTime.Exact( entry.AtTicks ) + ". ";
		var target = Target( entry );
		if ( !audit ) return when + Actor( entry ) + " " + entry.Text + (target != "" ? ": " + target : "") + ".";
		var text = when + Actor( entry ) + " ran /" + entry.Command + (entry.Text != "" ? " " + entry.Text : "")
			+ (target != "" ? " on " + target : "") + ". " + SuperuserLogsOutcome.Word( entry.Outcome ) + ".";
		if ( entry.Message != "" ) text += " Reply: " + entry.Message;
		if ( entry.Outcome == "" ) text += " " + SuperuserLogsOutcome.Tip( entry.Outcome );
		return text + " Request " + entry.Id + ".";
	}
}
