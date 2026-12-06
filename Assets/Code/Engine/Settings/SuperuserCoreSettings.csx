/// <summary>
/// Superuser's own settings, declared at start like a module's: the audit log's under superuser/modules/audit/settings
/// and ban evasion's under superuser/modules/evasion/settings. Only owners change them (set audit.retention_days 365,
/// set evasion.action kick).
/// </summary>
public static class SuperuserCoreSettings
{
	/// <summary>The id their settings file goes under (reserved: no module may use it).</summary>
	public const string Module = "audit";

	/// <summary>Ban evasion's settings file id (reserved like <see cref="Module"/>).</summary>
	public const string EvasionModule = "evasion";

	/// <summary>Days of audit log kept before older days are deleted.</summary>
	public const string AuditRetention = "audit.retention_days";

	/// <summary>The ban-evasion score from which staff are alerted.</summary>
	public const string EvasionThreshold = "evasion.threshold";

	/// <summary>What happens at <see cref="EvasionKickThreshold"/>: "alert" (staff decide) or "kick".</summary>
	public const string EvasionAction = "evasion.action";

	/// <summary>The score from which the player is kicked when <see cref="EvasionAction"/> is kick.</summary>
	public const string EvasionKickThreshold = "evasion.kick_threshold";

	/// <summary>Days an account's names and hashes are kept after it was last seen (banned accounts and staff decisions stay).</summary>
	public const string EvasionRetention = "evasion.retention_days";

	public const string EvasionAlert = "alert";
	public const string EvasionKick = "kick";

	public static void Declare( SuperuserHostState state )
	{
		var retention = new SuperuserSettingDefinition( Module, AuditRetention, "integer", SuperuserArgumentParser.Whole( SuperuserAuditFormat.KeptDays ),
			SuperuserAuditFormat.MinimumKeptDays, SuperuserAuditFormat.MaximumKeptDays, "", "Audit", SuperuserSettingDefinition.SharedSection,
			"Days of audit log kept", "Older days of the audit log are deleted.", false ).ForOwners();
		state.Settings.Registry.Declare( retention, state.Data.Settings );
		DeclareEvasion( state );
	}

	static void DeclareEvasion( SuperuserHostState state )
	{
		const string group = "Ban evasion";
		var shared = SuperuserSettingDefinition.SharedSection;
		var most = SuperuserEvasionSettings.MaximumThreshold;
		var definitions = new List<SuperuserSettingDefinition>
		{
			new SuperuserSettingDefinition( EvasionModule, EvasionThreshold, "integer", "40", 1, most - 1, "", group, shared, "Alert staff from score",
				"A joining player whose signals (family-share owner, client token, IP address, names, timing) add up to this many points against a banned account is reported to staff with the evidence.", false ),
			new SuperuserSettingDefinition( EvasionModule, EvasionAction, "choice", EvasionAlert, 0, 0, EvasionAlert + "," + EvasionKick, group, shared, "Action",
				"alert: staff decide. kick: players scoring the kick threshold or more are also kicked.", false ),
			new SuperuserSettingDefinition( EvasionModule, EvasionKickThreshold, "integer", "100", 2, most, "", group, shared, "Kick from score",
				"With the kick action, the score from which the player is kicked (at least one above the alert score).", false ),
			new SuperuserSettingDefinition( EvasionModule, EvasionRetention, "integer", "180", 1, 3650, "", group, shared, "Days identities are kept",
				"Names and hashed addresses of accounts not seen for this long are forgotten; banned accounts and staff links stay.", true ),
		};
		foreach ( var definition in definitions ) state.Settings.Registry.Declare( definition.ForOwners(), state.Data.Settings );
	}
}
