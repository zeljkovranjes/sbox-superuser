/// <summary>
/// What one machine heard from the host: answers to its requests, its command catalog and notices (shown as chat
/// lines), and the gagged players, whose voice this machine stops playing.
/// </summary>
public sealed class SuperuserClientState
{
	public const int KeptAnswers = 20;
	const int MaximumLines = 40;
	const int MaximumGagged = 256;
	const float SilenceSeconds = 1f;

	List<string> _answers = new List<string>();
	HashSet<string> _silenced = new HashSet<string>();
	float _silencedAt = -100f;

	/// <summary>The commands this player may run, as the host last sent them (JSON).</summary>
	public string Catalog { get; private set; } = "";

	/// <summary>Goes up whenever something here changes.</summary>
	public int Version { get; private set; }

	/// <summary>The latest answers, oldest first (JSON, a copy).</summary>
	public List<string> Answers() => _answers.ToList();

	public void Answered( string json )
	{
		if ( json is null || json.Length > SuperuserRequest.MaximumLength * 8 ) return;
		_answers.Add( json );
		if ( _answers.Count > KeptAnswers ) _answers.RemoveAt( 0 );
		Version++;
		try
		{
			var text = SuperuserJson.Text( SuperuserJson.Parse( json ), "text", SuperuserRequest.MaximumLength * 8, "answer" );
			Show( text );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: an answer from the host couldn't be read: " + e.Message );
		}
	}

	public void Cataloged( string json )
	{
		Catalog = json ?? "";
		Version++;
	}

	public void Noticed( string text ) => Show( text ?? "" );

	public void Update( SuperuserHost host )
	{
		if ( RealTime.Now - _silencedAt < SilenceSeconds ) return;
		_silencedAt = RealTime.Now;
		Silence( host.Gagged ?? "" );
	}

	// Each line as its own system line in the chat box
	static void Show( string text )
	{
		var lines = text.Split( '\n' );
		for ( var i = 0; i < lines.Length && i < MaximumLines; i++ )
			if ( lines[i] != "" ) Sandbox.Platform.Chat.AddText( lines[i] );
	}

	// Mutes gagged players in Sandbox's voice mute list, and unmutes only those this machine muted for a gag
	void Silence( string gagged )
	{
		var ids = gagged == "" ? new List<string>() : gagged.Split( ',' ).Take( MaximumGagged ).ToList();
		var local = Connection.Local is null ? "" : Connection.Local.SteamId.ToString();
		foreach ( var connection in Connection.All )
		{
			var id = connection.SteamId.ToString();
			if ( id == local ) continue;
			var muted = SandboxVoice.IsMuted( connection.SteamId );
			if ( ids.Contains( id ) )
			{
				if ( muted ) continue;
				SandboxVoice.Mute( connection.SteamId );
				_silenced.Add( id );
			}
			else if ( _silenced.Contains( id ) )
			{
				if ( muted ) SandboxVoice.Mute( connection.SteamId );
				_silenced.Remove( id );
			}
		}
	}
}
