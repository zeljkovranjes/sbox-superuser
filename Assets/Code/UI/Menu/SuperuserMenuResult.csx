/// <summary>Where one request to the host stands. Plain data, kept by a <see cref="SuperuserMenuData"/> provider.</summary>
public sealed class SuperuserMenuResult
{
	public int Request { get; set; }

	/// <summary>The command line asked for.</summary>
	public string Command { get; set; } = "";

	/// <summary>"pending" until the host answers, then "ok" or "failed".</summary>
	public string State { get; set; } = "pending";

	/// <summary>The host's answer ("Kicked Ralph."), "" while pending.</summary>
	public string Text { get; set; } = "";
}
