/// <summary>One setting the admin may see (for the palette and the Settings section). Plain data, filled by a <see cref="SuperuserMenuData"/> provider.</summary>
public sealed class SuperuserMenuSetting
{
	/// <summary>Its key ("moderation.equal_rank", "sandbox.allow.pvp").</summary>
	public string Key { get; set; } = "";
	public string Title { get; set; } = "";

	/// <summary>Its group on the settings page ("Moderation").</summary>
	public string Group { get; set; } = "";

	/// <summary>The section that shows it ("settings", or a module's id).</summary>
	public string Section { get; set; } = "settings";

	/// <summary>Its value as text.</summary>
	public string Value { get; set; } = "";
}
