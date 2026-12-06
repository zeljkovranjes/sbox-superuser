/// <summary>
/// One staff member whose menu said hello to the host: their connection, and what was last sent to them of each pushed
/// part (access, server, problems, activity, commands, settings, modules, versions), so only changes go out.
/// </summary>
public sealed class SuperuserMenuSubscriber
{
	public Connection Connection { get; private set; }
	public string Key { get; private set; }
	public string SteamId { get; private set; }

	Dictionary<string, string> _sent = new Dictionary<string, string>();

	public SuperuserMenuSubscriber( Connection connection, string steamId )
	{
		Connection = connection;
		Key = connection.Id.ToString();
		SteamId = steamId;
	}

	/// <summary>Whether <paramref name="json"/> differs from what this subscriber last got for <paramref name="part"/>; remembers it when it does.</summary>
	public bool Differs( string part, string json )
	{
		if ( _sent.ContainsKey( part ) && _sent[part] == json ) return false;
		_sent[part] = json;
		return true;
	}

	/// <summary>Everything goes out again (the client's menu was made again).</summary>
	public void Reset()
	{
		_sent.Clear();
	}
}
