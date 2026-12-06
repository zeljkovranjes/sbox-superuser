/// <summary>
/// The paged lists of the admin menu, answered on the host for one staff member's request, one page at a time and only
/// with what their permissions let them see: players online and recently left, restrictions in force, a player's
/// profile, history, notes and addresses; ranks (<see cref="SuperuserMenuRankLists"/>), modules and modules' own lists
/// (<see cref="SuperuserMenuModuleLists"/>). Each answer is {"ok","count","pages","items"} or {"ok":false,"problem"}.
/// </summary>
public static class SuperuserMenuLists
{
	public static JsonObject Failed( string problem ) => SuperuserMenuJson.Failed( problem );

	public static JsonObject Answer( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu, Connection caller, string actor, SuperuserMenuRequest request )
	{
		string list = request.List;
		switch ( list )
		{
			case "players": return !state.SeesPlayers( actor ) ? Failed( "You can't see the players." ) : SuperuserMenuPlayerLists.Online( state, actor, request );
			case "recent": return !state.SeesPlayers( actor ) ? Failed( "You can't see the players." ) : SuperuserMenuPlayerLists.Recent( state, menu, actor, request );
			case "restrictions": return Restrictions( state, actor, request );
			case "profile": return !state.SeesPlayers( actor ) ? Failed( "You can't see players' profiles." ) : SuperuserMenuPlayerLists.Profile( state, actor, request.Key );
			case "history": return Records( state, actor, request, false );
			case "notes": return Records( state, actor, request, true );
			case "addresses": return Addresses( state, actor, request );
			case "linked":
			case "evidence": return Failed( "Ban evasion isn't running on this server yet." );
			case "ranks":
			case "rank":
			case "members":
			case "user":
			case "permissions":
			case "granted": return SuperuserMenuRankLists.Answer( state, actor, request );
			case "modules":
			case "module": return SuperuserMenuModuleLists.Answer( state, actor, request );
		}

		return SuperuserMenuModuleLists.Owned( state, caller, actor, request );
	}

	/// <summary>Whether the actor may see bans in force, with their reason, actor and end: ban, unban or history.</summary>
	public static bool SeesBans( SuperuserHostState state, string actor )
		=> state.Has( actor, SuperuserPermissions.History ) || state.Has( actor, SuperuserPermissions.Ban ) || state.Has( actor, SuperuserPermissions.Unban );

	/// <summary>Whether the actor may see gags' reason, actor and end (that a player is gagged, every machine knows): gag, ungag or history.</summary>
	public static bool SeesGags( SuperuserHostState state, string actor )
		=> state.Has( actor, SuperuserPermissions.History ) || state.Has( actor, SuperuserPermissions.Gag ) || state.Has( actor, SuperuserPermissions.Ungag );

	// Bans need ban, unban or history; gags need gag, ungag or history. Newest first.
	static JsonObject Restrictions( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		var bans = SeesBans( state, actor );
		var gags = SeesGags( state, actor );
		if ( request.Key == "ban" ) gags = false;
		else if ( request.Key == "gag" ) bans = false;
		else if ( request.Key != "" ) return Failed( "Restrictions are \"ban\", \"gag\" or both." );
		if ( !bans && !gags ) return Failed( "You can't see bans or gags." );

		var now = SuperuserHostState.Now();
		var matches = new List<SuperuserModerationRecord>();
		var records = state.Data.Ledger.All();
		for ( var i = records.Count - 1; i >= 0; i-- )
		{
			var record = records[i];
			if ( !record.IsActive( now ) ) continue;
			if ( record.Kind == SuperuserModerationKind.Ban ? !bans : !gags ) continue;
			if ( request.Search != "" && !SuperuserMenuJson.Matches( request.Search, SuperuserMenuJson.Name( state, record.Target ), record.Target ) ) continue;
			matches.Add( record );
		}

		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( Restriction( state, matches[i] ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	static JsonObject Restriction( SuperuserHostState state, SuperuserModerationRecord record )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( record.Id );
		json["kind"] = JsonValue.Create( SuperuserMenuJson.Kind( record.Kind ) );
		json["steamId"] = JsonValue.Create( record.Target );
		json["name"] = JsonValue.Create( SuperuserMenuJson.Name( state, record.Target ) );
		json["reason"] = JsonValue.Create( record.Reason );
		json["actorSteamId"] = JsonValue.Create( record.Actor == SuperuserRankResolver.Console ? "" : record.Actor );
		json["actorName"] = JsonValue.Create( SuperuserMenuJson.Name( state, record.Actor ) );
		json["created"] = JsonValue.Create( SuperuserMenuJson.Ticks( record.Created ) );
		json["expires"] = JsonValue.Create( SuperuserMenuJson.Ticks( record.Expires ) );
		return json;
	}

	// A player's history (everything but notes) or notes, newest first; both need the history permission
	static JsonObject Records( SuperuserHostState state, string actor, SuperuserMenuRequest request, bool notes )
	{
		if ( !SuperuserSteamId.IsValid( request.Key ) ) return Failed( "Name a player by Steam ID." );
		if ( !state.Has( actor, SuperuserPermissions.History ) ) return Failed( "You can't see players' history." );
		var matches = new List<SuperuserModerationRecord>();
		var records = state.Data.Ledger.All();
		for ( var i = records.Count - 1; i >= 0; i-- )
		{
			var record = records[i];
			if ( record.Target != request.Key || (record.Kind == SuperuserModerationKind.Note) != notes ) continue;
			matches.Add( record );
		}

		var now = SuperuserHostState.Now();
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( SuperuserMenuJson.Record( state, matches[i], now ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	// The addresses a player was seen from, newest first: only for staff with admin.players.ip
	static JsonObject Addresses( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		if ( !SuperuserSteamId.IsValid( request.Key ) ) return Failed( "Name a player by Steam ID." );
		if ( !state.Has( actor, SuperuserPermissions.PlayersIp ) ) return Failed( "You can't see players' addresses." );
		var player = state.Menu.Seen.Player( request.Key );
		var addresses = player is null ? new List<string>() : player.Addresses();
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( addresses.Count, request.Page );
		for ( var i = first; i < addresses.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( JsonValue.Create( addresses[i] ) );
		return SuperuserMenuJson.Page( items, addresses.Count );
	}
}
