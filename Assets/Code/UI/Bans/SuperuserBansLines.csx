/// <summary>The command lines the Bans section asks the host to run: lifting a restriction, and issuing again what was left of it (Undo).</summary>
public static class SuperuserBansLines
{
	/// <summary>"unban &lt;steamid&gt; [reason]" or "ungag …".</summary>
	public static string Lift( SuperuserMenuRestriction restriction, string reason )
	{
		var line = (restriction.Kind == "ban" ? "unban " : "ungag ") + restriction.SteamId;
		var clean = Clean( reason );
		return clean == "" ? line : line + " " + clean;
	}

	/// <summary>
	/// The restriction again for the time it had left (whole minutes, rounded up; "perm" for a permanent one) with its
	/// reason: "ban &lt;steamid&gt; 1381m ban evasion". "" when it had run out.
	/// </summary>
	public static string Restore( SuperuserMenuRestriction restriction, long nowTicks )
	{
		var seconds = SuperuserLogsTime.SecondsUntil( restriction.ExpiresTicks, nowTicks );
		if ( restriction.ExpiresTicks != 0 && seconds <= 0 ) return "";
		var length = restriction.ExpiresTicks == 0 ? "perm" : SuperuserLogsTime.Length( seconds );
		var line = (restriction.Kind == "ban" ? "ban " : "gag ") + restriction.SteamId + " " + length;
		var clean = Clean( restriction.Reason );
		return clean == "" ? line : line + " " + clean;
	}

	/// <summary>A reason fit for one command line: control characters become spaces, trimmed, at most a record's reason length.</summary>
	public static string Clean( string text )
	{
		if ( string.IsNullOrWhiteSpace( text ) ) return "";
		var fitted = new StringBuilder();
		var length = Math.Min( text.Length, SuperuserModerationRecord.MaximumReasonLength );
		for ( int i = 0; i < length; i++ ) fitted.Append( char.IsControl( text[i] ) ? ' ' : text[i] );
		return fitted.ToString().Trim();
	}
}
