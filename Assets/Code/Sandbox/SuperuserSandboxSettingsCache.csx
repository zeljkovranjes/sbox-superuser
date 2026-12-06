/// <summary>The adapter's last list of Sandbox's settings, and whether Superuser itself is changing one right now.</summary>
public sealed class SuperuserSandboxSettingsCache
{
	/// <summary>The last JSON built, or null to build it again.</summary>
	public string Text { get; set; }

	public float BuiltAt { get; set; }

	/// <summary>True while Superuser's own ServerSettings.Set runs (Sandbox's admin event for it is already audited).</summary>
	public bool Applying { get; set; }
}
