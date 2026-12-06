/// <summary>
/// What the admin menu shows and asks on this machine: the client side of the host's data, one instance per menu
/// (<see cref="SuperuserMenu.Data"/>). Screens read it; a feed (<see cref="SuperuserMenuFeed"/>: the fake one while
/// the host side is being built, the host-backed one later) fills it, changing the lists in place and calling
/// <see cref="Changed"/>. Reads are cheap and allocate nothing; <see cref="Version"/> goes up on every change, so
/// screens rebuild only then. Lists are shared: screens read them, only feeds change them. A request
/// (<see cref="Run"/>) is queued at once; the feed sends it and answers it later (<see cref="Answer"/>).
/// Sealed on purpose: a script class derived from a script base whose members name script types fails to load.
/// </summary>
public sealed class SuperuserMenuData
{
	const int MostResults = 64;
	const int MostLine = 512;

	List<SuperuserMenuPlayer> _players = new List<SuperuserMenuPlayer>();
	List<SuperuserMenuProblem> _problems = new List<SuperuserMenuProblem>();
	List<SuperuserMenuActivity> _activity = new List<SuperuserMenuActivity>();
	List<SuperuserCommandDescriptor> _commands = new List<SuperuserCommandDescriptor>();
	List<SuperuserMenuSetting> _settings = new List<SuperuserMenuSetting>();
	List<SuperuserMenuModule> _modules = new List<SuperuserMenuModule>();
	List<SuperuserMenuResult> _results = new List<SuperuserMenuResult>();
	HashSet<string> _permissions = new HashSet<string>();
	SuperuserMenuServer _server = new SuperuserMenuServer();
	bool _admin;
	bool _allPermissions;
	int _version = 1;
	int _nextRequest = 1;

	/// <summary>Goes up whenever anything a screen shows changed.</summary>
	public int Version() => _version;

	/// <summary>Feeds: something changed (screens rebuild what they show).</summary>
	public void Changed() => _version++;

	/// <summary>Whether this player holds any admin permission: only then is the menu built at all.</summary>
	public bool IsAdmin() => _admin;

	/// <summary>Whether this player holds the exact permission key (<c>admin.bans.edit</c>).</summary>
	public bool Has( string permission ) => _admin && (_allPermissions || _permissions.Contains( permission ?? "" ));

	/// <summary>Feeds: what this player may do (<paramref name="all"/>: every permission, as an owner).</summary>
	public void SetAccess( bool admin, bool all, List<string> permissions )
	{
		if ( !admin ) Forget();
		_admin = admin;
		_allPermissions = all;
		_permissions.Clear();
		if ( permissions is not null )
			for ( int i = 0; i < permissions.Count && i < 1024; i++ ) _permissions.Add( permissions[i] );
		_version++;
	}

	/// <summary>Drops everything the host sent and every request (access lost, or a feed starting over): nothing of it stays in memory.</summary>
	public void Forget()
	{
		_players.Clear();
		_problems.Clear();
		_activity.Clear();
		_commands.Clear();
		_settings.Clear();
		_modules.Clear();
		_results.Clear();
		_permissions.Clear();
		_admin = false;
		_allPermissions = false;
		_server = new SuperuserMenuServer();
		_version++;
	}

	/// <summary>The server as a whole: name, map, players, uptime.</summary>
	public SuperuserMenuServer Server() => _server;

	/// <summary>The players online, in join order.</summary>
	public List<SuperuserMenuPlayer> Players() => _players;

	/// <summary>What needs an admin now (Home shows these first), worst first.</summary>
	public List<SuperuserMenuProblem> Problems() => _problems;

	/// <summary>The latest staff actions and server events, newest first (at most 50).</summary>
	public List<SuperuserMenuActivity> Activity() => _activity;

	/// <summary>The commands this player may run (the host sends each player only theirs).</summary>
	public List<SuperuserCommandDescriptor> Commands() => _commands;

	/// <summary>The settings this player may see, for the palette and the Settings section.</summary>
	public List<SuperuserMenuSetting> Settings() => _settings;

	/// <summary>The modules installed on the server (a running module's section is in the rail).</summary>
	public List<SuperuserMenuModule> Modules() => _modules;

	/// <summary>Asks the host to run <paramref name="commandLine"/> ("kick Ralph afk"); returns the request's id (0: refused here, nothing queued).</summary>
	public int Run( string commandLine )
	{
		var line = (commandLine ?? "").Trim();
		if ( line.StartsWith( "/" ) ) line = line.Substring( 1 ).Trim();
		if ( line == "" || line.Length > MostLine ) return 0;
		var result = new SuperuserMenuResult();
		result.Request = _nextRequest++;
		result.Command = line;
		result.AskedAt = RealTime.Now;
		_results.Add( result );
		if ( _results.Count > MostResults ) _results.RemoveAt( 0 );
		_version++;
		return result.Request;
	}

	/// <summary>Where request <paramref name="request"/> stands; null for an unknown id.</summary>
	public SuperuserMenuResult Result( int request )
	{
		for ( int i = 0; i < _results.Count; i++ )
			if ( _results[i].Request == request ) return _results[i];
		return null;
	}

	/// <summary>Feeds: the requests asked for, oldest first (send those not yet <see cref="SuperuserMenuResult.Sent"/>).</summary>
	public List<SuperuserMenuResult> Requests() => _results;

	/// <summary>Feeds: the host answered request <paramref name="request"/>.</summary>
	public void Answer( int request, bool ok, string text )
	{
		var result = Result( request );
		if ( result is null || result.State != "pending" ) return;
		result.State = ok ? "ok" : "failed";
		result.Text = text ?? "";
		_version++;
	}
}
