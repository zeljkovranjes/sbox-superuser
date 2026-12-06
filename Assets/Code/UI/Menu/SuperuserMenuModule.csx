/// <summary>
/// One module installed on the server, as the menu shows it. A module's own section (<see cref="SuperuserMenuSection.Module"/>)
/// is in the rail only while its module runs. Plain data, filled by a <see cref="SuperuserMenuData"/> provider.
/// </summary>
public sealed class SuperuserMenuModule
{
	public string Id { get; set; } = "";
	public string Title { get; set; } = "";
	public string Version { get; set; } = "";
	public string Author { get; set; } = "";

	/// <summary>Whether it is running now.</summary>
	public bool Running { get; set; }

	/// <summary>Why it isn't running ("needs canticheat 2.0"); "" when it runs or was turned off.</summary>
	public string Problem { get; set; } = "";
}
