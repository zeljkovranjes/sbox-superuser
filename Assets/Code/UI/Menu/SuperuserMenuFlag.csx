/// <summary>One anticheat flag on a player (from a module such as CAnticheat), as the profile lists it. Plain data, filled by the menu's data feed.</summary>
public sealed class SuperuserMenuFlag
{
	/// <summary>The check that flagged ("Shot validation").</summary>
	public string Check { get; set; } = "";

	/// <summary>What it saw, one line.</summary>
	public string Detail { get; set; } = "";

	/// <summary>When (UTC ticks).</summary>
	public long AtTicks { get; set; }

	/// <summary>What was done about it ("alert", "kick", "dry run").</summary>
	public string Action { get; set; } = "";
}
