/// <summary>Where prefixes show, as the host's settings say: the body tag and its distance, the scoreboard, the nameplates. Plain data.</summary>
public sealed class SuperuserPrefixesSettings
{
	public const long LeastDistance = 50;
	public const long MostDistance = 2000;
	public const long DefaultDistance = 300;

	/// <summary>The role and name on other players' chests, up close.</summary>
	public bool BodyTag { get; set; } = true;

	/// <summary>How near (world units) a player must be for their body tag to show.</summary>
	public long Distance { get; set; } = DefaultDistance;

	public bool Scoreboard { get; set; } = true;
	public bool Nameplates { get; set; } = true;
}
