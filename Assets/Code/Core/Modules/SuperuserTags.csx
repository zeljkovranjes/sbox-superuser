/// <summary>
/// Tags Superuser puts on game objects. Every object Superuser or a module creates for itself carries
/// <see cref="Own"/>; the game adapter keeps such objects (and everything under them) out of map cleanups.
/// </summary>
public static class SuperuserTags
{
	/// <summary>Marks an object as Superuser's or a module's own: <c>go.Tags.Add( SuperuserTags.Own )</c>.</summary>
	public const string Own = "superuser";
}
