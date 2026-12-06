/// <summary>
/// One staff member the host feeds: their connection, and what was last sent to them of each pushed part (access,
/// server, problems, activity, commands, modules, logs, versions), so only changes go out. A part counts as sent only
/// once its message went (<see cref="Commit"/>).
/// </summary>
public sealed class SuperuserMenuSubscriber
{
	const float ResetSeconds = 5f;

	public Connection Connection { get; private set; }
	public string Key { get; private set; }
	public string SteamId { get; private set; }

	Dictionary<string, string> _sent = new Dictionary<string, string>();
	List<string> _pendingParts = new List<string>();
	List<string> _pendingTexts = new List<string>();
	float _resetAt = -100f;

	public SuperuserMenuSubscriber( Connection connection, string steamId )
	{
		Connection = connection;
		Key = connection.Id.ToString();
		SteamId = steamId;
	}

	/// <summary>Whether <paramref name="json"/> differs from what this subscriber last got for <paramref name="part"/>; kept pending until <see cref="Commit"/>.</summary>
	public bool Differs( string part, string json )
	{
		if ( _sent.ContainsKey( part ) && _sent[part] == json ) return false;
		_pendingParts.Add( part );
		_pendingTexts.Add( json );
		return true;
	}

	/// <summary>The message with the pending parts went out.</summary>
	public void Commit()
	{
		for ( var i = 0; i < _pendingParts.Count; i++ ) _sent[_pendingParts[i]] = _pendingTexts[i];
		Discard();
	}

	/// <summary>The message didn't go: its parts stay unsent.</summary>
	public void Discard()
	{
		_pendingParts.Clear();
		_pendingTexts.Clear();
	}

	/// <summary>Everything goes out again (the client's menu was made again), at most once every few seconds.</summary>
	public void Reset( float now )
	{
		if ( now - _resetAt < ResetSeconds ) return;
		_resetAt = now;
		_sent.Clear();
	}
}
