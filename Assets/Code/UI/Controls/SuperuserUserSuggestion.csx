/// <summary>A player offered by <see cref="SuperuserUserPicker"/>: Steam id, display name, avatar URL ("" for none) and rank name ("" for none; shown as it is). Plain data.</summary>
public sealed class SuperuserUserSuggestion
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Avatar { get; set; } = "";
	public string Role { get; set; } = "";
}
