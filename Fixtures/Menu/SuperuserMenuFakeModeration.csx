/// <summary>
/// The fake feed's bans, gags and logs (<see cref="SuperuserMenuFakeData"/>): made-up restrictions and log lines, their
/// pages (restrictions through the generic <see cref="SuperuserMenuData.Page"/>, logs through their own) answered after a
/// moment by filtering them as the host would, and the ban, gag, lift and audit commands
/// applied to them so the Bans and Logs sections can be tried without the host.
/// </summary>
public sealed class SuperuserMenuFakeModeration
{
	const long TicksPerMinute = 600000000L;
	const long TicksPerSecond = 10000000L;
	const float AnswerSeconds = 0.3f;
	const int MostEntries = 2000;
	const int MadeUpBans = 18;
	const int MadeUpLines = 60;

	List<SuperuserMenuRestriction> _restrictions = new List<SuperuserMenuRestriction>();
	List<SuperuserMenuLogEntry> _audit = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _connections = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _kills = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _spawns = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _tools = new List<SuperuserMenuLogEntry>();
	List<string> _names = new List<string> { "Barney", "Snake", "Jimbo", "Kearney", "Dolph", "Nelson", "Otto", "Cletus", "Gil", "Hans", "Disco Stu", "Sideshow Mel", "Duffman", "Lenny", "Carl", "Wiggum", "Lou", "Troy", "Lionel", "Patty" };
	List<string> _reasons = new List<string> { "ban evasion", "cheating: aimbot", "prop spam", "mic spam", "racism in voice", "griefing builds", "exploiting the physgun", "harassing players" };
	// Names of players whose restriction was lifted, so Undo brings it back under the same name
	Dictionary<string, string> _lifted = new Dictionary<string, string>();
	int _nextId = 1;
	int _seed = 12345;

	/// <summary>Whether the last <see cref="Apply"/> refused its command.</summary>
	public bool LastFailed { get; private set; }

	/// <summary>Fills the menu's restrictions, log kinds and audit store; called once.</summary>
	public void Fill( SuperuserMenuData menu, long now )
	{
		var kinds = menu.LogKinds();
		kinds.Add( "audit" );
		kinds.Add( "connections" );
		kinds.Add( "kills" );
		kinds.Add( "spawns" );
		kinds.Add( "tools" );
		menu.SetOwner( menu.IsAdmin() );
		MakeRestrictions( _restrictions, now );
		MakeAudit( now );
		MakeEvents( now );
		var store = menu.AuditStore();
		store.RetentionDays = 180;
		store.OldestTicks = _audit.Count > 0 ? _audit[_audit.Count - 1].AtTicks : 0;
		store.Bytes = _audit.Count * 214L;
	}

	void MakeRestrictions( List<SuperuserMenuRestriction> list, long now )
	{
		list.Add( Restriction( "gag", "76561198000000104", "Moe", "mic spam", "76561198000000101", "Lisa", now - 2 * TicksPerMinute, now + 28 * TicksPerMinute ) );
		list.Add( Restriction( "ban", "76561198000000777", "Barney", "ban evasion", "76561198000000101", "Lisa", now - 63 * TicksPerMinute, now + (24 * 60 - 63) * TicksPerMinute ) );
		list.Add( Restriction( "ban", "76561198000000778", "Snake", "cheating: aimbot", "76561198000000103", "Edna", now - 3 * 24 * 60 * TicksPerMinute, 0 ) );
		list.Add( Restriction( "gag", "76561198000000102", "Milhouse", "crying in voice", "", "Server", now - 20 * TicksPerMinute, now + 40 * TicksPerSecond ) );
		for ( int i = 0; i < MadeUpBans; i++ )
		{
			var created = now - (i + 2) * 7 * 60 * TicksPerMinute;
			var days = Next( 4 );
			var expires = days == 0 ? 0 : now + (days * 24 * 60 - i * 17) * TicksPerMinute;
			var staff = Next( 2 ) == 0;
			var steamId = (76561198000001000L + i).ToString();
			list.Add( Restriction( Next( 5 ) == 0 ? "gag" : "ban", steamId, _names[(i + 2) % _names.Count], _reasons[Next( _reasons.Count )],
				staff ? "76561198000000101" : "76561198000000103", staff ? "Lisa" : "Edna", created, expires ) );
		}
	}

	SuperuserMenuRestriction Restriction( string kind, string steamId, string name, string reason, string actorId, string actor, long created, long expires )
	{
		var restriction = new SuperuserMenuRestriction();
		restriction.Id = "r" + (_nextId++);
		restriction.Kind = kind;
		restriction.SteamId = steamId;
		restriction.Name = name;
		restriction.Reason = reason;
		restriction.ActorSteamId = actorId;
		restriction.ActorName = actor;
		restriction.CreatedTicks = created;
		restriction.ExpiresTicks = expires;
		return restriction;
	}

	void MakeAudit( long now )
	{
		var commands = new List<string> { "ban", "gag", "kick", "warn", "unban", "note", "rank", "set" };
		var outcomes = new List<string> { "success", "success", "success", "success", "denied", "nochange", "failed", "", "notfound", "storage" };
		for ( int i = 0; i < MadeUpLines; i++ )
		{
			var target = i % _names.Count;
			var lisa = Next( 2 ) == 0;
			var command = commands[Next( commands.Count )];
			var outcome = outcomes[Next( outcomes.Count )];
			var entry = Line( now - (long)(i * 53 + 1) * TicksPerMinute, lisa ? "76561198000000101" : "76561198000000103", lisa ? "Lisa" : "Edna",
				(76561198000001000L + target).ToString(), _names[target], command, _reasons[Next( _reasons.Count )], outcome );
			entry.Message = outcome == "success" ? "Done." : outcome == "" ? "" : Refusal( outcome );
			_audit.Add( entry );
		}
	}

	static string Refusal( string outcome )
	{
		switch ( outcome )
		{
			case "denied": return "You can't act on someone of equal or higher rank.";
			case "nochange": return "Nothing to change.";
			case "notfound": return "No player by that name.";
			case "storage": return "The change couldn't be saved; nothing was changed.";
		}
		return "It failed on the server.";
	}

	void MakeEvents( long now )
	{
		var weapons = new List<string> { "the pistol", "the crowbar", "the shotgun", "a prop", "the SMG" };
		var models = new List<string> { "models/props_c17/oildrum001.vmdl", "models/sbox_props/wooden_crate/wooden_crate.vmdl", "models/citizen_props/chair01.vmdl" };
		var tools = new List<string> { "Weld", "Rope", "Balloon", "Thruster", "Remover" };
		for ( int i = 0; i < MadeUpLines; i++ )
		{
			var at = now - (long)(i * 7 + 1) * TicksPerMinute;
			var a = i % _names.Count;
			var b = (i * 7 + 3) % _names.Count;
			var aId = (76561198000001000L + a).ToString();
			var bId = (76561198000001000L + b).ToString();
			_connections.Add( Line( at, aId, _names[a], "", "", "", i % 3 == 0 ? "left" : "joined", "" ) );
			_kills.Add( Line( at, aId, _names[a], bId, _names[b], "", "killed with " + weapons[Next( weapons.Count )], "" ) );
			var model = models[Next( models.Count )];
			_spawns.Add( Line( at, aId, _names[a], "", model, "", "spawned a prop", "" ) );
			_tools.Add( Line( at, aId, _names[a], "", "prop", "", "used " + tools[Next( tools.Count )], "" ) );
		}
	}

	SuperuserMenuLogEntry Line( long at, string actorId, string actor, string targetId, string target, string command, string text, string outcome )
	{
		var entry = new SuperuserMenuLogEntry();
		entry.Id = "e" + (_nextId++);
		entry.AtTicks = at;
		entry.ActorSteamId = actorId;
		entry.ActorName = actor;
		entry.TargetSteamId = targetId;
		entry.TargetName = target;
		entry.Command = command;
		entry.Text = text;
		entry.Outcome = outcome;
		return entry;
	}

	// A small fixed sequence, so the made-up data is the same every run
	int Next( int below )
	{
		_seed = (int)(((long)_seed * 1103515245L + 12345L) & 0x7fffffffL);
		return below <= 1 ? 0 : (_seed >> 8) % below;
	}

	/// <summary>Answers the log pages asked for a moment ago; true when any was answered.</summary>
	public bool AnswerPages( SuperuserMenuData menu )
	{
		var answered = false;
		var pages = menu.LogPages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.State != "pending" || RealTime.Now - page.AskedAt < AnswerSeconds ) continue;
			FillLogPage( page );
			menu.LogAnswered( page );
			answered = true;
		}
		return answered;
	}

	/// <summary>Fills a page of the "restrictions" list: those in force, newest first, by kind (Key) and text (Search).</summary>
	public void AnswerRestrictions( SuperuserMenuPage page )
	{
		var now = System.DateTime.UtcNow.Ticks;
		var first = page.Query.Page * SuperuserMenuPage.PageSize;
		var matched = 0;
		page.Items.Clear();
		for ( int r = 0; r < _restrictions.Count; r++ )
		{
			var restriction = _restrictions[r];
			if ( restriction.ExpiresTicks > 0 && restriction.ExpiresTicks <= now ) continue;
			if ( page.Query.Key != "" && restriction.Kind != page.Query.Key ) continue;
			if ( !Matches( restriction, page.Query.Search ) ) continue;
			if ( matched >= first && page.Items.Count < SuperuserMenuPage.PageSize ) page.Items.Add( restriction );
			matched++;
		}
		page.Count = matched;
		page.Pages = Math.Max( 1, (matched + SuperuserMenuPage.PageSize - 1) / SuperuserMenuPage.PageSize );
		page.State = "ok";
		page.Problem = "";
	}

	static bool Matches( SuperuserMenuRestriction restriction, string search )
	{
		if ( search == "" ) return true;
		var ignore = System.StringComparison.OrdinalIgnoreCase;
		return restriction.Name.IndexOf( search, ignore ) >= 0 || restriction.SteamId.IndexOf( search, ignore ) >= 0
			|| restriction.Reason.IndexOf( search, ignore ) >= 0 || restriction.ActorName.IndexOf( search, ignore ) >= 0;
	}

	void FillLogPage( SuperuserMenuLogPage page )
	{
		var query = page.Query;
		var source = Source( query.Kind );
		page.Entries.Clear();
		if ( source is null )
		{
			page.State = "failed";
			page.Problem = "The server keeps no " + query.Kind + " log.";
			return;
		}
		var first = query.Page * SuperuserMenuLogPage.PageSize;
		var matched = 0;
		for ( int i = 0; i < source.Count; i++ )
		{
			if ( !MatchesLog( source[i], query ) ) continue;
			if ( matched >= first && page.Entries.Count < SuperuserMenuLogPage.PageSize ) page.Entries.Add( source[i] );
			matched++;
		}
		page.Pages = Math.Max( 1, (matched + SuperuserMenuLogPage.PageSize - 1) / SuperuserMenuLogPage.PageSize );
		page.State = "ok";
	}

	List<SuperuserMenuLogEntry> Source( string kind )
	{
		switch ( kind )
		{
			case "audit": return _audit;
			case "connections": return _connections;
			case "kills": return _kills;
			case "spawns": return _spawns;
			case "tools": return _tools;
		}
		return null;
	}

	static bool MatchesLog( SuperuserMenuLogEntry entry, SuperuserMenuLogQuery query )
	{
		if ( query.Command != "" && entry.Command != query.Command ) return false;
		if ( query.Outcome != "" && SuperuserMenuLogQuery.OutcomeGroup( entry.Outcome ) != query.Outcome ) return false;
		return Names( entry.ActorSteamId, entry.ActorName, query.Actor ) && Names( entry.TargetSteamId, entry.TargetName, query.Target );
	}

	static bool Names( string steamId, string name, string wanted )
		=> wanted == "" || steamId == wanted || name.IndexOf( wanted, System.StringComparison.OrdinalIgnoreCase ) >= 0;

	/// <summary>
	/// Applies a moderation or audit command to the made-up data and logs it; returns the answer ("" for a command it
	/// doesn't handle). <see cref="LastFailed"/> says whether it was refused.
	/// </summary>
	public string Apply( SuperuserMenuData menu, string line )
	{
		LastFailed = false;
		var words = line.Split( ' ' );
		var name = words[0].ToLowerInvariant();
		var first = words.Length > 1 ? words[1] : "";
		var rest = words.Length > 2 ? line.Substring( line.IndexOf( ' ', name.Length + 1 ) + 1 ).Trim() : "";
		var answer = "";
		if ( name == "unban" || name == "ungag" ) answer = Lift( menu, name == "unban" ? "ban" : "gag", first );
		else if ( name == "ban" || name == "gag" ) answer = Restrict( menu, name, first, rest );
		else if ( name == "audit" ) answer = Audit( menu, first, rest );
		else if ( name == "set" && first == SuperuserLogsStore.RetentionKey ) answer = Audit( menu, "retention", rest );
		else return "";
		_audit.Insert( 0, Line( System.DateTime.UtcNow.Ticks, Connection.Local is null ? "" : Connection.Local.SteamId.ToString(), "You",
			SuperuserSteamId.IsValid( first ) ? first : "", Display( menu, first ), name, rest, LastFailed ? "notfound" : "success" ) );
		_audit[0].Message = answer;
		if ( _audit.Count > MostEntries ) _audit.RemoveAt( _audit.Count - 1 );
		menu.ForgetLogs();
		if ( name != "audit" && name != "set" ) menu.ListChanged( "restrictions" );
		return answer;
	}

	string Lift( SuperuserMenuData menu, string kind, string steamId )
	{
		var list = _restrictions;
		for ( int i = 0; i < list.Count; i++ )
		{
			if ( list[i].Kind != kind || list[i].SteamId != steamId ) continue;
			var who = list[i].Name;
			if ( _lifted.Count < MostEntries ) _lifted[steamId] = who;
			list.RemoveAt( i );
			if ( kind == "gag" ) SetGagged( menu, steamId, IsGagged( menu, steamId ) );
			return (kind == "ban" ? "Unbanned " : "Ungagged ") + who + ".";
		}
		LastFailed = true;
		return "Nothing to lift: " + steamId + " has no active " + kind + ".";
	}

	string Restrict( SuperuserMenuData menu, string kind, string target, string rest )
	{
		var space = rest.IndexOf( ' ' );
		var length = SuperuserDuration.Parse( space < 0 ? rest : rest.Substring( 0, space ) );
		var reason = space < 0 ? "" : rest.Substring( space + 1 ).Trim();
		if ( length is null || !SuperuserSteamId.IsValid( target ) )
		{
			LastFailed = true;
			return "Give a Steam ID and a length (30m, 2h, 7d, perm).";
		}
		var now = System.DateTime.UtcNow.Ticks;
		var expires = length.IsPermanent ? 0 : now + length.Seconds * TicksPerSecond;
		var list = _restrictions;
		for ( int i = list.Count - 1; i >= 0; i-- )
			if ( list[i].Kind == kind && list[i].SteamId == target ) list.RemoveAt( i );
		var you = Connection.Local is null ? "" : Connection.Local.SteamId.ToString();
		list.Insert( 0, Restriction( kind, target, Display( menu, target ), reason == "" ? "No reason given" : reason, you, "You", now, expires ) );
		if ( kind == "gag" ) SetGagged( menu, target, true );
		return (kind == "ban" ? "Banned " : "Gagged ") + Display( menu, target ) + ".";
	}

	string Audit( SuperuserMenuData menu, string action, string value )
	{
		var store = menu.AuditStore();
		if ( action == "retention" )
		{
			var days = 0;
			for ( int i = 0; i < value.Length && i < 5; i++ )
				days = value[i] >= '0' && value[i] <= '9' ? days * 10 + (value[i] - '0') : -100000;
			if ( value == "" || value.Length > 4 || days < store.MinimumDays || days > store.MaximumDays )
			{
				LastFailed = true;
				return "Keep the audit log " + store.MinimumDays + " to " + store.MaximumDays + " days.";
			}
			store.RetentionDays = days;
			return "The audit log keeps " + days + " days.";
		}
		if ( action == "export" )
		{
			var today = System.DateTime.UtcNow;
			store.LastExport = $"superuser/exports/audit-{today.Year}-{today.Month:00}-{today.Day:00}.json";
			return "Exported the audit log (" + (value == "" ? "all" : value) + ") to " + store.LastExport + ".";
		}
		LastFailed = true;
		return "Use /audit export <24h|7d|30d|all>.";
	}

	// The name the menu knows for a Steam ID: a player online, someone restricted, else the ID itself
	string Display( SuperuserMenuData menu, string steamId )
	{
		if ( _lifted.ContainsKey( steamId ) ) return _lifted[steamId];
		var players = menu.Players();
		for ( int i = 0; i < players.Count; i++ )
			if ( players[i].SteamId == steamId ) return players[i].Name;
		var list = _restrictions;
		for ( int i = 0; i < list.Count; i++ )
			if ( list[i].SteamId == steamId && list[i].Name != "" ) return list[i].Name;
		return steamId;
	}

	bool IsGagged( SuperuserMenuData menu, string steamId )
	{
		var list = _restrictions;
		for ( int i = 0; i < list.Count; i++ )
			if ( list[i].Kind == "gag" && list[i].SteamId == steamId ) return true;
		return false;
	}

	static void SetGagged( SuperuserMenuData menu, string steamId, bool gagged )
	{
		var players = menu.Players();
		for ( int i = 0; i < players.Count; i++ )
			if ( players[i].SteamId == steamId ) players[i].Gagged = gagged;
	}
}
