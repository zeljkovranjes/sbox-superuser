/// <summary>
/// Every permission key Superuser itself uses, in one place: commands, the menu and the host checks name these
/// constants, never string literals. Modules register their own keys under their module id.
/// </summary>
public static class SuperuserPermissions
{
	public const string Help = "admin.help";
	public const string ResultsOwn = "admin.results.own";

	public const string Kick = "admin.players.kick";
	public const string Warn = "admin.players.warn";

	/// <summary>Remove a warning (its points stop counting); the record stays in the player's history.</summary>
	public const string Unwarn = "admin.players.unwarn";
	public const string Note = "admin.players.note";
	public const string Gag = "admin.players.gag";
	public const string Ungag = "admin.players.ungag";
	public const string Ban = "admin.players.ban";
	public const string Unban = "admin.players.unban";
	public const string History = "admin.players.history";

	/// <summary>Ask a player's machine for a screenshot of their view, and see and save the kept ones; moderators by default.</summary>
	public const string Screenshot = "admin.players.screenshot";

	/// <summary>See players' IP addresses (dedicated servers) in their profile.</summary>
	public const string Ip = "admin.players.ip";

	/// <summary>A player files a report about another player.</summary>
	public const string Report = "admin.players.report";
	public const string ReportsRead = "admin.reports.read";
	public const string ReportsHandle = "admin.reports.handle";

	/// <summary>Use punishment lengths past the caller's rank limits.</summary>
	public const string LimitsBypass = "admin.limits.bypass";
	public const string EvasionReview = "admin.evasion.review";

	/// <summary>Never scored for ban evasion (shared households, staff test accounts); no group has it by default.</summary>
	public const string EvasionBypass = "admin.evasion.bypass";

	public const string AuditRead = "admin.audit.read";
	public const string PermissionsExplain = "admin.permissions.explain";
	public const string SecurityManage = "admin.security.manage";

	/// <summary>Change every setting (the game's and the modules'); one setting alone is <see cref="Setting"/>.</summary>
	public const string SettingsEdit = "admin.settings.edit";

	/// <summary>Save, load and delete modules' setting presets; owners only (no group has it by default).</summary>
	public const string SettingsPresets = "admin.settings.presets";

	const string SettingPrefix = "admin.settings.";
	public const string PrefixesManage = "admin.prefixes.manage";

	/// <summary>Set a player's rank (groups); admins by default.</summary>
	public const string RanksManage = "admin.ranks.manage";

	/// <summary>Turn modules on and off; owners only (no group has it by default).</summary>
	public const string ModulesManage = "admin.modules.manage";

	/// <summary>Create, change and delete ranks and direct entries; owners only (no group has it by default).</summary>
	public const string RanksDefine = "admin.ranks.define";

	/// <summary>Set how long the audit log is kept and export it; owners only (no group has it by default).</summary>
	public const string AuditManage = "admin.audit.manage";

	/// <summary>All of the above, for registering them with the resolver.</summary>
	public static List<string> All() => new List<string>
	{
		Help, ResultsOwn, Kick, Warn, Unwarn, Note, Gag, Ungag, Ban, Unban, History, Screenshot, Ip, Report, ReportsRead,
		ReportsHandle, LimitsBypass, EvasionReview, EvasionBypass, AuditRead, PermissionsExplain, SecurityManage,
		SettingsEdit, SettingsPresets, PrefixesManage, RanksManage, ModulesManage, RanksDefine, AuditManage,
	};

	/// <summary>
	/// The key to change one setting: admin.settings.&lt;setting key&gt; (e.g. admin.settings.sbox.noclip,
	/// admin.settings.canticheat.floods.spawns). Null when the name can't make a key (not a lowercase key, or "edit" or
	/// "presets", which are <see cref="SettingsEdit"/> and <see cref="SettingsPresets"/>). Register one per setting,
	/// alongside <see cref="All"/>.
	/// </summary>
	public static string Setting( string convar )
	{
		if ( convar is null || convar == "edit" || convar == "presets" ) return null;
		var key = SettingPrefix + convar;
		return SuperuserKey.IsValid( key ) ? key : null;
	}

	/// <summary>The keys for these settings (one per name that makes a key), for registering them with the resolver.</summary>
	public static List<string> Settings( List<string> convars )
	{
		var keys = new List<string>();
		foreach ( var convar in convars )
		{
			var key = Setting( convar );
			if ( key is not null && !keys.Contains( key ) ) keys.Add( key );
		}

		return keys;
	}
}
