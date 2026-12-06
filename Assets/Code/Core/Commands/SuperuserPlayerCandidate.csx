/// <summary>An online player a player argument can name.</summary>
public sealed class SuperuserPlayerCandidate
{
	public string SteamId { get; private set; }
	public string DisplayName { get; private set; }

	public SuperuserPlayerCandidate( string steamId, string displayName )
	{
		SteamId = steamId;
		DisplayName = displayName;
	}
}
