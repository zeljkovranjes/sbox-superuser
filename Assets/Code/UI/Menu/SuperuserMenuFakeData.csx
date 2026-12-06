/// <summary>
/// A stand-in for the host's data while the host side is being built: the players actually connected plus a few made
/// up, a fixed set of problems, activity, commands, settings and modules, and requests that answer after a moment
/// (an unknown command fails, as the host would refuse it). The listen host is an admin, everyone else isn't (as on a
/// fresh server). The host-backed provider outranks it (<see cref="Priority"/>).
/// </summary>
public sealed class SuperuserMenuFakeData : SuperuserMenuData
{
	const float AnswerSeconds = 0.35f;
	const float PlayersSeconds = 1f;
	const int MostResults = 64;
	const long TicksPerMinute = 600000000L;

	List<SuperuserMenuPlayer> _players = new List<SuperuserMenuPlayer>();
	List<SuperuserMenuPlayer> _madeUp = new List<SuperuserMenuPlayer>();
	List<SuperuserMenuProblem> _problems = new List<SuperuserMenuProblem>();
	List<SuperuserMenuActivity> _activity = new List<SuperuserMenuActivity>();
	List<SuperuserCommandDescriptor> _commands = new List<SuperuserCommandDescriptor>();
	List<SuperuserMenuSetting> _settings = new List<SuperuserMenuSetting>();
	List<SuperuserMenuModule> _modules = new List<SuperuserMenuModule>();
	List<SuperuserMenuResult> _results = new List<SuperuserMenuResult>();
	List<float> _askedAt = new List<float>();
	SuperuserMenuServer _server = new SuperuserMenuServer();
	int _version = 1;
	int _nextRequest = 1;
	int _connections = -1;
	float _playersAt = -100f;

	public SuperuserMenuFakeData()
	{
		var now = System.DateTime.UtcNow.Ticks;
		_server.Name = "Superuser test server";
		_server.MaxPlayers = 32;
		_server.StartedTicks = now - 154 * TicksPerMinute;
		_server.Version = "0.1.0";
		MakePlayers( now );
		MakeProblems();
		MakeActivity( now );
		MakeCommands();
		MakeSettings();
		MakeModules();
	}

	public override int Priority() => 1;

	public override int Version() => _version;

	public override bool IsAdmin() => !Networking.IsActive || Networking.IsHost;

	public override bool Has( string permission ) => IsAdmin();

	public override SuperuserMenuServer Server() => _server;

	public override List<SuperuserMenuPlayer> Players() => _players;

	public override List<SuperuserMenuProblem> Problems() => _problems;

	public override List<SuperuserMenuActivity> Activity() => _activity;

	public override List<SuperuserCommandDescriptor> Commands() => _commands;

	public override List<SuperuserMenuSetting> Settings() => _settings;

	public override List<SuperuserMenuModule> Modules() => _modules;

	public override void Update()
	{
		if ( RealTime.Now - _playersAt >= PlayersSeconds )
		{
			_playersAt = RealTime.Now;
			var count = Connection.All.Count;
			if ( count != _connections )
			{
				_connections = count;
				FillPlayers();
				_version++;
			}
		}
		Answer();
	}

	public override int Run( string commandLine )
	{
		var line = (commandLine ?? "").Trim();
		if ( line == "" || line.Length > 512 ) return 0;
		var result = new SuperuserMenuResult();
		result.Request = _nextRequest++;
		result.Command = line;
		_results.Add( result );
		_askedAt.Add( RealTime.Now );
		if ( _results.Count > MostResults )
		{
			_results.RemoveAt( 0 );
			_askedAt.RemoveAt( 0 );
		}
		_version++;
		return result.Request;
	}

	public override SuperuserMenuResult Result( int request )
	{
		for ( int i = 0; i < _results.Count; i++ )
			if ( _results[i].Request == request ) return _results[i];
		return null;
	}

	// Pending requests a moment old get their answer: a known command works, anything else is refused
	void Answer()
	{
		for ( int i = 0; i < _results.Count; i++ )
		{
			var result = _results[i];
			if ( result.State != "pending" || RealTime.Now - _askedAt[i] < AnswerSeconds ) continue;
			var line = result.Command.StartsWith( "/" ) ? result.Command.Substring( 1 ) : result.Command;
			var space = line.IndexOf( ' ' );
			var name = (space < 0 ? line : line.Substring( 0, space )).ToLowerInvariant();
			var known = Known( name );
			result.State = known ? "ok" : "failed";
			result.Text = known ? "Done: /" + line : "Unknown command: " + name;
			Record( "You", known ? line : "tried /" + line, "/" + line, result.State );
			_version++;
		}
	}

	bool Known( string name )
	{
		for ( int i = 0; i < _commands.Count; i++ )
			if ( _commands[i].Answers( name ) ) return true;
		return false;
	}

	void Record( string actor, string text, string command, string outcome )
	{
		var entry = new SuperuserMenuActivity();
		entry.AtTicks = System.DateTime.UtcNow.Ticks;
		entry.Actor = actor;
		entry.Text = text;
		entry.Command = command;
		entry.Outcome = outcome;
		_activity.Insert( 0, entry );
		if ( _activity.Count > 50 ) _activity.RemoveAt( _activity.Count - 1 );
	}

	// The connected players first (the local one an owner when hosting), then the made-up ones
	void FillPlayers()
	{
		_players.Clear();
		var now = System.DateTime.UtcNow.Ticks;
		foreach ( var connection in Connection.All )
		{
			if ( _players.Count >= 64 ) break;
			var player = new SuperuserMenuPlayer();
			player.SteamId = connection.SteamId.ToString();
			player.Name = connection.DisplayName;
			player.IsStaff = connection.IsHost;
			player.Rank = connection.IsHost ? "owner" : "user";
			player.RankTitle = connection.IsHost ? "Owner" : "User";
			player.Ping = (int)connection.Ping;
			player.JoinedTicks = now;
			_players.Add( player );
		}
		for ( int i = 0; i < _madeUp.Count; i++ ) _players.Add( _madeUp[i] );
		_server.Players = _players.Count;
	}

	void MakePlayers( long now )
	{
		AddMadeUp( "76561198000000101", "Lisa", "moderator", "Moderator", true, 41, now - 72 * TicksPerMinute );
		AddMadeUp( "76561198000000102", "Milhouse", "user", "User", false, 88, now - 35 * TicksPerMinute );
		AddMadeUp( "76561198000000103", "Edna", "admin", "Admin", true, 23, now - 128 * TicksPerMinute );
		AddMadeUp( "76561198000000104", "Moe", "user", "User", false, 132, now - 9 * TicksPerMinute );
		AddMadeUp( "76561198000000105", "Apu Nahasapeemapetilon", "user", "User", false, 57, now - 3 * TicksPerMinute );
		_madeUp[3].Gagged = true;
		FillPlayers();
	}

	void AddMadeUp( string steamId, string name, string rank, string rankTitle, bool staff, int ping, long joined )
	{
		var player = new SuperuserMenuPlayer();
		player.SteamId = steamId;
		player.Name = name;
		player.Rank = rank;
		player.RankTitle = rankTitle;
		player.IsStaff = staff;
		player.Ping = ping;
		player.JoinedTicks = joined;
		_madeUp.Add( player );
	}

	void MakeProblems()
	{
		var damaged = new SuperuserMenuProblem();
		damaged.Id = "storage.bans.backup";
		damaged.Severity = "red";
		damaged.Title = "Bans were read from the backup copy";
		damaged.Detail = "The newest copy was damaged. The last ban change before 14:02 may be missing.";
		damaged.Section = "bans";
		_problems.Add( damaged );
		var reports = new SuperuserMenuProblem();
		reports.Id = "reports.waiting";
		reports.Severity = "amber";
		reports.Title = "2 reports waiting";
		reports.Detail = "Oldest: Moe reported by Milhouse 6 min ago.";
		reports.Section = "players";
		reports.Key = "76561198000000104";
		_problems.Add( reports );
	}

	void MakeActivity( long now )
	{
		AddActivity( now - 2 * TicksPerMinute, "Lisa", "gagged Moe for 30 min: mic spam", "/gag Moe 30m mic spam", "ok" );
		AddActivity( now - 11 * TicksPerMinute, "Edna", "warned Milhouse: prop spam", "/warn Milhouse prop spam", "ok" );
		AddActivity( now - 26 * TicksPerMinute, "Server", "Apu joined for the first time", "", "" );
		AddActivity( now - 41 * TicksPerMinute, "Edna", "couldn't kick Lisa: equal rank", "/kick Lisa", "failed" );
		AddActivity( now - 63 * TicksPerMinute, "Lisa", "banned 76561198000000777 for 1 day: ban evasion", "/ban 76561198000000777 1d ban evasion", "ok" );
	}

	void AddActivity( long at, string actor, string text, string command, string outcome )
	{
		var entry = new SuperuserMenuActivity();
		entry.AtTicks = at;
		entry.Actor = actor;
		entry.Text = text;
		entry.Command = command;
		entry.Outcome = outcome;
		_activity.Add( entry );
	}

	void MakeCommands()
	{
		var change = SuperuserExecutionPolicy.ChangesState;
		var online = SuperuserTargetPolicy.PunitiveOnlinePlayer;
		var anyone = SuperuserTargetPolicy.PunitiveAnyPlayer;
		_commands.Add( new SuperuserCommandDescriptor( "kick", "admin.kick", "Disconnects a player with a reason.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to kick.", online ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ).Optional() ) );
		_commands.Add( new SuperuserCommandDescriptor( "ban", "admin.ban", "Bans a player, online or not, for a time or for good.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ban.", anyone ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long (30m, 2h, 7d, perm)." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ).Optional() ) );
		_commands.Add( new SuperuserCommandDescriptor( "unban", "admin.unban", "Lifts a ban.", change )
			.Argument( SuperuserArgumentDescriptor.Text( "steamid", "The banned SteamID." ) ) );
		_commands.Add( new SuperuserCommandDescriptor( "warn", "admin.warn", "Warns a player; warnings add up to the escalation rules.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to warn.", anyone ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ) ) );
		_commands.Add( new SuperuserCommandDescriptor( "gag", "admin.gag", "Stops a player's voice reaching anyone.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to gag.", online ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() ) );
		_commands.Add( new SuperuserCommandDescriptor( "ungag", "admin.gag", "Lets a gagged player speak again.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ungag.", SuperuserTargetPolicy.OnlinePlayer ) ) );
		_commands.Add( new SuperuserCommandDescriptor( "announce", "admin.announce", "Shows a message to everyone, in chat and centre screen.", change )
			.Argument( SuperuserArgumentDescriptor.Remainder( "message", "What to say." ) ) );
		_commands.Add( new SuperuserCommandDescriptor( "rank", "admin.ranks.manage", "Gives a player a rank, optionally for a time.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose rank.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Choice( "rank", "The rank.", new List<string> { "user", "moderator", "admin" } ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "For how long (temporary ranks)." ).Optional() ) );
		_commands.Add( new SuperuserCommandDescriptor( "who", "admin.players.view", "Lists the players online with their ranks.", SuperuserExecutionPolicy.ReadOnly ) );
	}

	void MakeSettings()
	{
		AddSetting( "moderation.equal_rank", "Staff can act on equal rank", "Moderation", "Off" );
		AddSetting( "moderation.warn_mute_at", "Warnings before a gag", "Moderation", "3" );
		AddSetting( "moderation.warn_ban_at", "Warnings before a temporary ban", "Moderation", "5" );
		AddSetting( "audit.retention_days", "Keep audit days", "Audit", "90" );
		AddSetting( "evasion.alert_score", "Ban evasion alert score", "Ban evasion", "40" );
	}

	void AddSetting( string key, string title, string group, string value )
	{
		var setting = new SuperuserMenuSetting();
		setting.Key = key;
		setting.Title = title;
		setting.Group = group;
		setting.Value = value;
		_settings.Add( setting );
	}

	void MakeModules()
	{
		AddModule( "canticheat", "CAnticheat", "1.0", true, "" );
		AddModule( "gameplay", "Gameplay settings", "1.0", true, "" );
		AddModule( "playercommands", "Player commands", "1.0", true, "" );
		AddModule( "propprotection", "Prop protection", "1.0", false, "" );
		AddModule( "prefixes", "Prefixes", "1.0", true, "" );
	}

	void AddModule( string id, string title, string version, bool running, string problem )
	{
		var module = new SuperuserMenuModule();
		module.Id = id;
		module.Title = title;
		module.Version = version;
		module.Author = "chomnr";
		module.Running = running;
		module.Problem = problem;
		_modules.Add( module );
	}
}
