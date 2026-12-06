/// <summary>
/// A stand-in for the host while the host side is being built: fills the menu's data with the players actually
/// connected plus a few made up, a fixed set of problems, activity, commands, settings and modules, and answers
/// requests after a moment (an unknown command fails, as the host would refuse it). The listen host is an admin with
/// every permission, everyone else isn't (as on a fresh server), unless this machine's data folder holds
/// <c>superuser/fake-admin</c> (testing the menu from a joined client). The host-backed feed outranks it
/// (<see cref="Priority"/>).
/// </summary>
public sealed class SuperuserMenuFakeData : SuperuserMenuFeed
{
	const float AnswerSeconds = 0.35f;
	const float PlayersSeconds = 1f;
	const long TicksPerMinute = 600000000L;
	const string AdminFile = "superuser/fake-admin";

	List<SuperuserMenuPlayer> _madeUp = new List<SuperuserMenuPlayer>();
	SuperuserMenuFakeModules _modules = new SuperuserMenuFakeModules();
	SuperuserMenuFakeRestrictions _restrictions = new SuperuserMenuFakeRestrictions();
	bool _filled;
	int _connections = -1;
	float _playersAt = -100f;

	public override int Priority() => 1;

	public override void Update( object data )
	{
		var menu = data as SuperuserMenuData;
		if ( menu is null ) return;
		if ( !_filled )
		{
			_filled = true;
			Fill( menu );
		}
		if ( RealTime.Now - _playersAt >= PlayersSeconds )
		{
			_playersAt = RealTime.Now;
			var count = Connection.All.Count;
			if ( count != _connections )
			{
				_connections = count;
				FillPlayers( menu );
				menu.Changed();
			}
		}
		Answer( menu );
		AnswerPages( menu );
	}

	// Pages a moment old get their answer from the made-up lists; a list it doesn't know fails, as the host would
	void AnswerPages( SuperuserMenuData menu )
	{
		var pages = menu.Pages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.Sent || RealTime.Now - page.AskedAt < AnswerSeconds ) continue;
			page.Sent = true;
			string list = page.Query.List;
			if ( list == "restrictions" ) _restrictions.Answer( page );
			else if ( !(_modules.AnswerPage( menu, page )) )
			{
				page.State = "failed";
				page.Problem = "The stand-in feed has no '" + list + "' list.";
			}

			menu.Answered( page );
		}
	}

	void Fill( SuperuserMenuData menu )
	{
		var now = System.DateTime.UtcNow.Ticks;
		menu.SetAccess( !Networking.IsActive || Networking.IsHost || FileSystem.Data.FileExists( AdminFile ), true, null );
		var server = menu.Server();
		server.Name = "Superuser test server";
		server.Map = Game.ActiveScene is null ? "" : Game.ActiveScene.Name;
		server.MaxPlayers = 32;
		server.StartedTicks = now - 154 * TicksPerMinute;
		server.Version = "0.1.0";
		MakePlayers( now );
		MakeProblems( menu.Problems() );
		MakeActivity( menu.Activity(), now );
		MakeCommands( menu.Commands() );
		MakeSettings( menu.Settings() );
		MakeModules( menu.Modules() );
		_modules.Fill( menu );
		menu.Changed();
	}

	// Requests a moment old get their answer: a known command works, anything else is refused
	void Answer( SuperuserMenuData menu )
	{
		var requests = menu.Requests();
		for ( int i = 0; i < requests.Count; i++ )
		{
			var request = requests[i];
			request.Sent = true;
			if ( request.State != "pending" || RealTime.Now - request.AskedAt < AnswerSeconds ) continue;
			var line = request.Command;
			var space = line.IndexOf( ' ' );
			var name = (space < 0 ? line : line.Substring( 0, space )).ToLowerInvariant();
			var switched = _modules.Answer( menu, line );
			if ( switched != "" )
			{
				var done = switched.StartsWith( "ok:" );
				AddActivity( menu.Activity(), System.DateTime.UtcNow.Ticks, "You", (done ? "ran /" : "tried /") + line, "/" + line, done ? "ok" : "failed", true );
				menu.Answer( request.Request, done, switched.Substring( 3 ) );
				continue;
			}
			var known = Known( menu, name ) && (name != "set" || Set( menu, line ));
			AddActivity( menu.Activity(), System.DateTime.UtcNow.Ticks, "You", known ? "ran /" + line : "tried /" + line, "/" + line, known ? "ok" : "failed", true );
			menu.Answer( request.Request, known, known ? "Done: /" + line : "Unknown command: " + name );
		}
	}

	// "set <key> <value>": the setting takes the value (any value, as text)
	static bool Set( SuperuserMenuData menu, string line )
	{
		var first = line.IndexOf( ' ' );
		var second = first < 0 ? -1 : line.IndexOf( ' ', first + 1 );
		if ( second < 0 ) return false;
		var key = line.Substring( first + 1, second - first - 1 );
		var settings = menu.Settings();
		for ( int i = 0; i < settings.Count; i++ )
		{
			if ( settings[i].Key != key ) continue;
			settings[i].Value = line.Substring( second + 1 ).Trim();
			return true;
		}
		return false;
	}

	static bool Known( SuperuserMenuData menu, string name )
	{
		var commands = menu.Commands();
		for ( int i = 0; i < commands.Count; i++ )
			if ( commands[i].Answers( name ) ) return true;
		return false;
	}

	// The connected players first (the local one an owner when hosting), then the made-up ones
	void FillPlayers( SuperuserMenuData menu )
	{
		var players = menu.Players();
		players.Clear();
		var now = System.DateTime.UtcNow.Ticks;
		foreach ( var connection in Connection.All )
		{
			if ( players.Count >= 64 ) break;
			var player = new SuperuserMenuPlayer();
			player.SteamId = connection.SteamId.ToString();
			player.Name = connection.DisplayName;
			player.IsStaff = connection.IsHost;
			player.Rank = connection.IsHost ? "owner" : "user";
			player.RankTitle = connection.IsHost ? "Owner" : "User";
			player.Ping = (int)connection.Ping;
			player.JoinedTicks = now;
			players.Add( player );
		}
		for ( int i = 0; i < _madeUp.Count; i++ ) players.Add( _madeUp[i] );
		menu.Server().Players = players.Count;
	}

	void MakePlayers( long now )
	{
		AddMadeUp( "76561198000000101", "Lisa", "moderator", "Moderator", true, 41, now - 72 * TicksPerMinute );
		AddMadeUp( "76561198000000102", "Milhouse", "user", "User", false, 88, now - 35 * TicksPerMinute );
		AddMadeUp( "76561198000000103", "Edna", "admin", "Admin", true, 23, now - 128 * TicksPerMinute );
		AddMadeUp( "76561198000000104", "Moe", "user", "User", false, 132, now - 9 * TicksPerMinute );
		AddMadeUp( "76561198000000105", "Apu Nahasapeemapetilon", "user", "User", false, 57, now - 3 * TicksPerMinute );
		_madeUp[3].Gagged = true;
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

	static void MakeProblems( List<SuperuserMenuProblem> problems )
	{
		var damaged = new SuperuserMenuProblem();
		damaged.Id = "storage.bans.backup";
		damaged.Severity = "red";
		damaged.Title = "Bans were read from the backup copy";
		damaged.Detail = "The newest copy was damaged. The last ban change before 14:02 may be missing.";
		damaged.Section = "bans";
		problems.Add( damaged );
		var reports = new SuperuserMenuProblem();
		reports.Id = "reports.waiting";
		reports.Severity = "amber";
		reports.Title = "2 reports waiting";
		reports.Detail = "Oldest: Moe reported by Milhouse 6 min ago.";
		reports.Section = "players";
		reports.Key = "76561198000000104";
		problems.Add( reports );
	}

	static void MakeActivity( List<SuperuserMenuActivity> activity, long now )
	{
		AddActivity( activity, now - 2 * TicksPerMinute, "Lisa", "gagged Moe for 30 min: mic spam", "/gag Moe 30m mic spam", "ok", false );
		AddActivity( activity, now - 11 * TicksPerMinute, "Edna", "warned Milhouse: prop spam", "/warn Milhouse prop spam", "ok", false );
		AddActivity( activity, now - 26 * TicksPerMinute, "Server", "Apu joined for the first time", "", "", false );
		AddActivity( activity, now - 41 * TicksPerMinute, "Edna", "couldn't kick Lisa: equal rank", "/kick Lisa", "failed", false );
		AddActivity( activity, now - 63 * TicksPerMinute, "Lisa", "banned 76561198000000777 for 1 day: ban evasion", "/ban 76561198000000777 1d ban evasion", "ok", false );
	}

	static void AddActivity( List<SuperuserMenuActivity> activity, long at, string actor, string text, string command, string outcome, bool newest )
	{
		var entry = new SuperuserMenuActivity();
		entry.AtTicks = at;
		entry.Actor = actor;
		entry.Text = text;
		entry.Command = command;
		entry.Outcome = outcome;
		if ( newest ) activity.Insert( 0, entry );
		else activity.Add( entry );
		if ( activity.Count > 50 ) activity.RemoveAt( activity.Count - 1 );
	}

	static void MakeCommands( List<SuperuserCommandDescriptor> commands )
	{
		var change = SuperuserExecutionPolicy.ChangesState;
		var online = SuperuserTargetPolicy.PunitiveOnlinePlayer;
		var anyone = SuperuserTargetPolicy.PunitiveAnyPlayer;
		commands.Add( new SuperuserCommandDescriptor( "kick", "admin.kick", "Disconnects a player with a reason.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to kick.", online ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "ban", "admin.ban", "Bans a player, online or not, for a time or for good.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ban.", anyone ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long (30m, 2h, 7d, perm)." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "unban", "admin.unban", "Lifts a ban.", change )
			.Argument( SuperuserArgumentDescriptor.Text( "steamid", "The banned SteamID." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "warn", "admin.warn", "Warns a player; warnings add up to the escalation rules.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to warn.", anyone ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "gag", "admin.gag", "Stops a player's voice reaching anyone.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to gag.", online ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "ungag", "admin.gag", "Lets a gagged player speak again.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ungag.", SuperuserTargetPolicy.OnlinePlayer ) ) );
		commands.Add( new SuperuserCommandDescriptor( "announce", "admin.announce", "Shows a message to everyone, in chat and centre screen.", change )
			.Argument( SuperuserArgumentDescriptor.Remainder( "message", "What to say." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "rank", "admin.ranks.manage", "Gives a player a rank, optionally for a time.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose rank.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Choice( "rank", "The rank.", new List<string> { "user", "moderator", "admin" } ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "For how long (temporary ranks)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "set", "admin.settings.edit", "Changes a setting.", change )
			.Argument( SuperuserArgumentDescriptor.Text( "key", "The setting's key." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "value", "Its new value." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "who", "admin.players.view", "Lists the players online with their ranks.", SuperuserExecutionPolicy.ReadOnly ) );
	}

	static void MakeSettings( List<SuperuserMenuSetting> settings )
	{
		AddSetting( settings, "moderation.equal_rank", "Staff can act on equal rank", "Moderation", "bool", "false", 0f, 1f );
		AddSetting( settings, "moderation.warn_gag_at", "Warnings before a gag", "Moderation", "number", "3", 1f, 10f );
		AddSetting( settings, "moderation.warn_ban_at", "Warnings before a temporary ban", "Moderation", "number", "5", 1f, 20f );
		AddSetting( settings, "audit.retention_days", "Days of audit kept", "Audit", "number", "90", 7f, 365f );
		AddSetting( settings, "evasion.alert_score", "Ban evasion alert score", "Ban evasion", "number", "40", 0f, 100f );
	}

	static void AddSetting( List<SuperuserMenuSetting> settings, string key, string title, string group, string kind, string value, float min, float max )
	{
		var setting = new SuperuserMenuSetting();
		setting.Key = key;
		setting.Title = title;
		setting.Group = group;
		setting.Kind = kind;
		setting.Value = value;
		setting.Default = value;
		setting.Min = min;
		setting.Max = max;
		settings.Add( setting );
	}

	static void MakeModules( List<SuperuserMenuModule> modules )
	{
		AddModule( modules, "canticheat", "CAnticheat", true );
		AddModule( modules, "gameplay", "Gameplay settings", true );
		AddModule( modules, "playercommands", "Player commands", true );
		AddModule( modules, "propprotection", "Prop protection", false );
		AddModule( modules, "prefixes", "Prefixes", true );
	}

	static void AddModule( List<SuperuserMenuModule> modules, string id, string title, bool running )
	{
		var module = new SuperuserMenuModule();
		module.Id = id;
		module.Title = title;
		module.Version = "1.0";
		module.Author = "chomnr";
		module.Running = running;
		modules.Add( module );
	}
}
