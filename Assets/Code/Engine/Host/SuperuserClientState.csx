/// <summary>
/// What one machine heard from the host: answers to its requests, its command catalog and notices (shown as chat
/// lines), and the gagged players, whose voice the game's adapter stops playing on this machine. A joined player's
/// machine also reports its client token once.
/// </summary>
public sealed class SuperuserClientState
{
	public const int KeptAnswers = 20;
	const int MaximumLines = 40;
	const int MaximumWarnings = 8;
	const float SilenceSeconds = 1f;

	const string TokenPath = "superuser/client-token.txt";

	List<string> _answers = new List<string>();
	float _silencedAt = -100f;
	bool _identified;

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

	/// <summary>Warnings from the host: each as chat lines and on the centre notice, then confirmed back so the host stops keeping them.</summary>
	public void Warned( SuperuserHost host, string json )
	{
		var notices = new List<SuperuserWarningNotice>();
		try
		{
			var root = SuperuserJson.Parse( "{\"notices\":" + (json ?? "") + "}" );
			var array = SuperuserJson.Array( root, "notices", MaximumWarnings, "warnings" );
			for ( var i = 0; i < array.Count; i++ ) notices.Add( SuperuserWarningNotice.Read( SuperuserJson.Item( array, i, "warning" ), "warning" ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: warnings from the host couldn't be read: " + e.Message );
			return;
		}

		var ids = new List<string>();
		foreach ( var notice in notices )
		{
			Show( string.Join( "\n", notice.ChatLines() ) );
			ids.Add( notice.Id );
		}

		SuperuserWarningScreen.Show( host.Scene, notices );
		if ( ids.Count > 0 ) host.WarningsSeen( string.Join( ",", ids ) );
	}

	public void Update( SuperuserHost host )
	{
		if ( !_identified ) Identify( host );
		if ( RealTime.Now - _silencedAt < SilenceSeconds ) return;
		_silencedAt = RealTime.Now;
		var adapter = host.Adapter;
		if ( adapter is not null ) adapter.Silence( host.Gagged ?? "" );
	}

	// Once per connection, a joined player's machine tells the host its client token, one of the ban-evasion signals:
	// a hash of the machine's own secret (made once, kept in its data folder, never sent) and the server's Steam ID,
	// so each server gets a different value that is useless on any other. No server ID, no token. The host itself
	// has nothing to report.
	void Identify( SuperuserHost host )
	{
		if ( !Networking.IsActive || Networking.IsHost ) return;
		_identified = true;
		var server = Connection.Host;
		var serverId = server is null ? "" : server.SteamId.ToString();
		if ( serverId == "" || serverId == "0" ) return;
		var secret = ClientToken();
		if ( secret != "" ) host.Identify( SuperuserNetworkHash.Hash( secret, "server|" + serverId ) );
	}

	static string ClientToken()
	{
		try
		{
			var saved = FileSystem.Data.FileExists( TokenPath ) ? (FileSystem.Data.ReadAllText( TokenPath ) ?? "").Trim() : "";
			if ( SuperuserNetworkHash.IsHex( saved ) ) return saved;
			var token = SuperuserNetworkHash.NewRandom();
			FileSystem.Data.CreateDirectory( "superuser" );
			FileSystem.Data.WriteAllText( TokenPath, token );
			return token;
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: the client token couldn't be read or made: " + e.Message );
			return "";
		}
	}

	// Each line as its own system line in the chat box
	static void Show( string text )
	{
		var lines = text.Split( '\n' );
		for ( var i = 0; i < lines.Length && i < MaximumLines; i++ )
			if ( lines[i] != "" ) Sandbox.Platform.Chat.AddText( lines[i] );
	}
}
