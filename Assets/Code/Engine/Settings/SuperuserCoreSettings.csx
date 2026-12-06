/// <summary>
/// Superuser's own settings, declared at start like a module's and saved under superuser/modules/audit/settings: only
/// owners change them (set audit.retention_days 365).
/// </summary>
public static class SuperuserCoreSettings
{
	/// <summary>The id their settings file goes under (reserved: no module may use it).</summary>
	public const string Module = "audit";

	/// <summary>Days of audit log kept before older days are deleted.</summary>
	public const string AuditRetention = "audit.retention_days";

	public static void Declare( SuperuserHostState state )
	{
		var retention = new SuperuserSettingDefinition( Module, AuditRetention, "integer", SuperuserArgumentParser.Whole( SuperuserAuditFormat.KeptDays ),
			SuperuserAuditFormat.MinimumKeptDays, SuperuserAuditFormat.MaximumKeptDays, "", "Audit", SuperuserSettingDefinition.SharedSection,
			"Days of audit log kept", "Older days of the audit log are deleted.", false ).ForOwners();
		state.Settings.Registry.Declare( retention, state.Data.Settings );
	}
}
