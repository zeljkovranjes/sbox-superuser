/// <summary>One player online, as the menu shows them. Plain data, filled by a <see cref="SuperuserMenuData"/> provider.</summary>
public sealed class SuperuserMenuPlayer
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";

	/// <summary>The rank's key ("moderator") and its title ("Moderator").</summary>
	public string Rank { get; set; } = "";
	public string RankTitle { get; set; } = "";

	/// <summary>Whether the rank holds any admin permission.</summary>
	public bool IsStaff { get; set; }

	/// <summary>Round trip in milliseconds.</summary>
	public int Ping { get; set; }

	/// <summary>When they joined this session (UTC ticks).</summary>
	public long JoinedTicks { get; set; }

	/// <summary>Voice gagged now.</summary>
	public bool Gagged { get; set; }
}
