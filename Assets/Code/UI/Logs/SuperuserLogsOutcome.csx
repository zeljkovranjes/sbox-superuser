/// <summary>
/// An audit outcome as the Logs section shows it: its word and the colour of that word. No outcome written (only the
/// intent) is "Unknown" in amber, never success: the command may or may not have happened.
/// </summary>
public static class SuperuserLogsOutcome
{
	public static string Word( string outcome )
	{
		switch ( outcome ?? "" )
		{
			case "success": return "Success";
			case "nochange": return "No change";
			case "invalid": return "Invalid";
			case "denied": return "Denied";
			case "notfound": return "Not found";
			case "unsupported": return "Unsupported";
			case "cancelled": return "Cancelled";
			case "conflict": return "Conflict";
			case "failed": return "Failed";
			case "storage": return "Not saved";
		}
		return "Unknown";
	}

	/// <summary>The table tone: "ok" (green), "muted", "warn" (amber) or "error" (red).</summary>
	public static string Tone( string outcome )
	{
		switch ( SuperuserMenuLogQuery.OutcomeGroup( outcome ) )
		{
			case "success": return "ok";
			case "nochange": return "muted";
			case "unknown": return "warn";
		}
		return "error";
	}

	/// <summary>What the word means, for its tooltip.</summary>
	public static string Tip( string outcome )
	{
		switch ( SuperuserMenuLogQuery.OutcomeGroup( outcome ) )
		{
			case "success": return "It ran and changed what it said.";
			case "nochange": return "It ran, but there was nothing to change.";
			case "refused": return "Refused before anything changed.";
			case "failed": return "It failed on the server; the reply says why.";
		}
		return "No outcome was recorded (the server stopped or the action was interrupted). Check before running it again.";
	}
}
