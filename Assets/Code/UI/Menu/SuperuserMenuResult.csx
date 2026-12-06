/// <summary>Where one request to the host stands (the command line without its /). Plain data, kept by <see cref="SuperuserMenuData"/>.</summary>
public sealed class SuperuserMenuResult
{
	public int Request { get; set; }

	/// <summary>The command line asked for.</summary>
	public string Command { get; set; } = "";

	/// <summary>"pending" until the host answers, then "ok" or "failed".</summary>
	public string State { get; set; } = "pending";

	/// <summary>The host's answer ("Kicked Ralph."), "" while pending.</summary>
	public string Text { get; set; } = "";

	/// <summary>When it was asked (RealTime.Now).</summary>
	public float AskedAt { get; set; }

	/// <summary>Feeds: whether it went to the host.</summary>
	public bool Sent { get; set; }
}
