/// <summary>
/// Why staff should look at a player who just joined (a returning offender or a flagged account): the lines say what
/// was found ("Ban for 'Cheating' ended 2d ago.", "Ban evasion: …", a module's flag). Kept on the host while the
/// player is online, for staff's Home and /alerts.
/// </summary>
public sealed class SuperuserJoinAlert
{
	public const int MaximumLines = 12;
	public const int MaximumLineLength = 256;

	List<string> _lines = new List<string>();

	public string SteamId { get; private set; }
	public string Name { get; private set; }

	/// <summary>When the player joined (UTC Unix seconds).</summary>
	public long Since { get; private set; }

	public SuperuserJoinAlert( string steamId, string name, long since )
	{
		SteamId = steamId;
		Name = name ?? "";
		Since = since;
	}

	/// <summary>What was found, oldest first (a copy).</summary>
	public List<string> Lines() => _lines.ToList();

	/// <summary>Adds a line (cut to fit); false when it was already there or the alert is full.</summary>
	public bool Add( string line )
	{
		var text = (line ?? "").Trim();
		if ( text.Length > MaximumLineLength ) text = text.Substring( 0, MaximumLineLength - 1 ) + "…";
		if ( text == "" || _lines.Contains( text ) || _lines.Count >= MaximumLines ) return false;
		_lines.Add( text );
		return true;
	}
}
