/// <summary>
/// The menu's real data: the host's. On every machine it says hello to the host (again whenever ranks change); the
/// host answers only staff, pushing what they may see as it changes, and the version of every paged list. Requests
/// the menu queues go to the host as commands (answered to the menu, not the chat box); pages screens ask for go one
/// at a time, the next page fetched ahead once; a list whose version moved is fetched again only where screens still
/// show it. Losing staff access wipes everything held. Outranks the stand-in feed.
/// </summary>
public sealed class SuperuserMenuHostFeed : SuperuserMenuFeed
{
	const int MostAsked = 64;
	const int MostMessages = 64;

	const float AnswerSeconds = 5f;

	Guid _hostId;
	bool _hello;
	string _ranks;
	List<float> _askedTimes = new List<float>();
	int _nextId = 1;
	List<int> _askedIds = new List<int>();
	List<SuperuserMenuPage> _askedPages = new List<SuperuserMenuPage>();
	List<string> _commandIds = new List<string>();
	List<int> _commandRequests = new List<int>();
	Dictionary<string, int> _versions = new Dictionary<string, int>();
	HashSet<string> _prefetched = new HashSet<string>();

	public override int Priority() => 10;

	public override void Update( object data )
	{
		var menu = data as SuperuserMenuData;
		if ( menu is null ) return;
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is null ) return;
		var ranks = host.Ranks ?? "";
		if ( !_hello || !_hostId.Equals( host.Id ) || ranks != _ranks )
		{
			_hello = true;
			_hostId = host.Id;
			_ranks = ranks;
			Send( host, "{\"op\":\"hello\"}" );
		}

		Receive( menu, host );
		Ask( menu, host );
		Fetch( menu, host );
	}

	// ---- To the host

	void Send( SuperuserHost host, string json )
	{
		if ( Connection.Local is null ) return;
		if ( host.State is not null ) host.State.Menu.Ask( host.State, host, Connection.Local, json );
		else host.MenuAsk( json );
	}

	// Commands go as the command bar's do, under ids whose answers come back to the menu
	void Ask( SuperuserMenuData menu, SuperuserHost host )
	{
		var requests = menu.Requests();
		for ( int i = 0; i < requests.Count; i++ )
		{
			var request = requests[i];
			if ( request.Sent ) continue;
			request.Sent = true;
			if ( host.State is not null )
			{
				var result = SuperuserCommandRunner.Run( host.State, host, Connection.Local, request.Command );
				if ( result.Outcome == "success" ) request.Undo = result.Undo;
				menu.Answer( request.Request, result.Outcome == "success", result.Message );
				continue;
			}

			var id = Guid.NewGuid().ToString();
			host.Client.Quiet( id );
			_commandIds.Add( id );
			_commandRequests.Add( request.Request );
			if ( _commandIds.Count > MostAsked )
			{
				_commandIds.RemoveAt( 0 );
				_commandRequests.RemoveAt( 0 );
			}

			host.Ask( SuperuserRequest.Write( id, request.Command ) );
		}
	}

	// Pages screens asked for (and the next one after each, once)
	void Fetch( SuperuserMenuData menu, SuperuserHost host )
	{
		Expire();
		var pages = menu.Pages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.Sent ) continue;
			page.Sent = true;
			string list = page.Query.List;
			if ( list == "commands" )
			{
				SuperuserMenuCommandPages.Fill( menu, page );
				menu.Answered( page );
				continue;
			}

			var id = _nextId++;
			_askedIds.Add( id );
			_askedPages.Add( page );
			_askedTimes.Add( RealTime.Now );
			if ( _askedIds.Count > MostAsked ) Unask( 0 );

			Send( host, PageJson( id, page.Query ) );
		}
	}

	// A page whose answer didn't come (lost, or the host was busy) is asked for again
	void Expire()
	{
		for ( int i = _askedIds.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - _askedTimes[i] < AnswerSeconds ) continue;
			_askedPages[i].Sent = false;
			Unask( i );
		}
	}

	void Unask( int index )
	{
		_askedIds.RemoveAt( index );
		_askedPages.RemoveAt( index );
		_askedTimes.RemoveAt( index );
	}

	static string PageJson( int id, SuperuserMenuQuery query )
	{
		var json = new JsonObject();
		json["op"] = JsonValue.Create( "page" );
		json["id"] = JsonValue.Create( id );
		json["list"] = JsonValue.Create( query.List );
		json["key"] = JsonValue.Create( query.Key );
		json["search"] = JsonValue.Create( query.Search );
		json["page"] = JsonValue.Create( query.Page );
		return json.ToJsonString();
	}

	// ---- From the host

	void Receive( SuperuserMenuData menu, SuperuserHost host )
	{
		foreach ( var json in host.Client.TakeMenuAnswers() ) Answered( menu, json );
		var messages = host.Client.TakeMenu();
		for ( int i = 0; i < messages.Count && i < MostMessages; i++ )
		{
			try
			{
				var message = SuperuserJson.Parse( messages[i] );
				string op = SuperuserMenuHostRows.Text( message, "op" );
				if ( op == "state" ) SuperuserMenuHostState.Apply( menu, message, _versions );
				else if ( op == "page" ) Paged( menu, message );
			}
			catch ( Exception e )
			{
				Log.Warning( "Superuser: menu data from the host couldn't be read: " + e.Message );
			}
		}
	}

	void Answered( SuperuserMenuData menu, string json )
	{
		try
		{
			var answer = SuperuserJson.Parse( json );
			var index = _commandIds.IndexOf( SuperuserMenuHostRows.Text( answer, "id" ) );
			if ( index < 0 ) return;
			var result = menu.Result( _commandRequests[index] );
			if ( result is not null ) result.Undo = SuperuserMenuHostRows.Text( answer, "undo" );
			menu.Answer( _commandRequests[index], SuperuserMenuHostRows.Text( answer, "outcome" ) == "success", SuperuserMenuHostRows.Text( answer, "text" ) );
			_commandIds.RemoveAt( index );
			_commandRequests.RemoveAt( index );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: an answer to the menu couldn't be read: " + e.Message );
		}
	}

	void Paged( SuperuserMenuData menu, JsonObject answer )
	{
		var index = _askedIds.IndexOf( SuperuserMenuHostRows.Int( answer, "id" ) );
		if ( index < 0 ) return;
		var page = _askedPages[index];
		Unask( index );
		if ( menu.Pages().IndexOf( page ) < 0 ) return;
		SuperuserMenuHostPages.Fill( page, answer );
		menu.Answered( page );
		Prefetch( menu, page );
	}

	// The next page of what a screen shows comes ahead of time, once (a prefetched page doesn't fetch another)
	void Prefetch( SuperuserMenuData menu, SuperuserMenuPage page )
	{
		var query = page.Query;
		var key = query.List + "|" + query.Key + "|" + query.Search + "|" + query.Page;
		if ( page.State != "ok" || query.Page + 1 >= page.Pages || _prefetched.Contains( key ) ) return;
		var next = new SuperuserMenuQuery();
		next.CopyFrom( query );
		next.Page = query.Page + 1;
		if ( _prefetched.Count > MostAsked ) _prefetched.Clear();
		_prefetched.Add( query.List + "|" + query.Key + "|" + query.Search + "|" + next.Page );
		menu.Page( next );
	}
}
