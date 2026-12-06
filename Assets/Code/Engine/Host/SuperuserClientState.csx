/// <summary>
/// What one machine heard from the host: answers to its requests, its command catalog and notices (shown as chat
/// lines), and the gagged players, whose voice the game's adapter stops playing on this machine.
/// </summary>
public sealed class SuperuserClientState
{
	public const int KeptAnswers = 20;
	const int MaximumLines = 40;
	const float SilenceSeconds = 1f;

	List<string> _answers = new List<string>();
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
		var adapter = host.Adapter;
		if ( adapter is not null ) adapter.Silence( host.Gagged ?? "" );
	}

	// Each line as its own system line in the chat box
	static void Show( string text )
	{
		var lines = text.Split( '\n' );
		for ( var i = 0; i < lines.Length && i < MaximumLines; i++ )
			if ( lines[i] != "" ) Sandbox.Platform.Chat.AddText( lines[i] );
	}
}
