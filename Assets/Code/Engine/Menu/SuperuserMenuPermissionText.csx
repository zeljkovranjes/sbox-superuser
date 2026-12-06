/// <summary>One sentence for each of Superuser's own permission keys, for picking one to grant; modules' keys have none.</summary>
public static class SuperuserMenuPermissionText
{
	public static string Describe( string key )
	{
		switch ( key )
		{
			case SuperuserPermissions.Help: return "List your commands and read their help.";
			case SuperuserPermissions.ResultsOwn: return "See the results of your own commands.";
			case SuperuserPermissions.Kick: return "Remove a player from the server.";
			case SuperuserPermissions.Warn: return "Warn a player; warnings add up to the escalation rules.";
			case SuperuserPermissions.Note: return "Leave staff notes on players.";
			case SuperuserPermissions.Gag: return "Stop a player's voice reaching anyone.";
			case SuperuserPermissions.Ungag: return "Lift a player's gag.";
			case SuperuserPermissions.Ban: return "Ban players, online or not.";
			case SuperuserPermissions.Unban: return "Lift bans.";
			case SuperuserPermissions.History: return "Read players' moderation history and notes.";
			case SuperuserPermissions.PlayersIp: return "See the addresses players connect from.";
			case SuperuserPermissions.Report: return "Report a player to staff.";
			case SuperuserPermissions.ReportsRead: return "Read player reports.";
			case SuperuserPermissions.ReportsHandle: return "Claim and resolve player reports.";
			case SuperuserPermissions.LimitsBypass: return "Give bans and gags longer than the rank's limits.";
			case SuperuserPermissions.EvasionReview: return "Review ban evasion alerts.";
			case SuperuserPermissions.EvasionBypass: return "Never be scored for ban evasion.";
			case SuperuserPermissions.ChatRead: return "Read the chat log.";
			case SuperuserPermissions.AuditRead: return "Read every staff action in the audit log, and staff notices.";
			case SuperuserPermissions.PermissionsExplain: return "See ranks and explain why a player has a permission.";
			case SuperuserPermissions.SecurityManage: return "Change security settings.";
			case SuperuserPermissions.SettingsEdit: return "Change every server setting.";
			case SuperuserPermissions.PrefixesManage: return "Manage name prefixes.";
			case SuperuserPermissions.RanksManage: return "Give and take ranks below your own.";
			case SuperuserPermissions.ModulesManage: return "Turn modules on and off.";
		}

		return key.StartsWith( "admin.settings." ) ? "Change the server setting " + key.Substring( "admin.settings.".Length ) + "." : "";
	}
}
