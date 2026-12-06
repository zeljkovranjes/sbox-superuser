/// <summary>Superuser's own commands: what they take, and which handler runs each.</summary>
public static class SuperuserCommands
{
	public static void Register( SuperuserHostState state )
	{
		foreach ( var command in Descriptors() ) Add( state, command, false );
		// Anyone may try these: the setting's own key (admin.settings.<key>) or admin.settings.edit decides, on the host
		foreach ( var command in SettingDescriptors() ) Add( state, command, true );
	}

	static void Add( SuperuserHostState state, SuperuserCommandDescriptor command, bool open )
	{
		var problem = state.Dispatcher.Register( command, SuperuserDispatcher.SuperuserOwner, open );
		if ( problem is not null ) Log.Warning( "Superuser: " + problem );
	}

	public static SuperuserCommandResult Run( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, SuperuserDispatch dispatch )
	{
		var arguments = dispatch.Arguments;
		string name = dispatch.Command.Name;
		switch ( name )
		{
			case "help": return Help( state, actor, arguments );
			case "claim": return state.Claim.Run( state, host, actor, arguments.Text( "code" ) );
			case "rank": return SuperuserRankActions.Rank( state, host, actor, arguments );
			case "kick": return SuperuserModerationActions.Kick( state, actor, arguments );
			case "ban": return SuperuserModerationActions.Restrict( state, host, actor, arguments, SuperuserModerationKind.Ban );
			case "gag": return SuperuserModerationActions.Restrict( state, host, actor, arguments, SuperuserModerationKind.VoiceGag );
			case "unban": return SuperuserModerationActions.Lift( state, host, actor, arguments, SuperuserModerationKind.Ban );
			case "ungag": return SuperuserModerationActions.Lift( state, host, actor, arguments, SuperuserModerationKind.VoiceGag );
			case "warn": return SuperuserModerationActions.Warn( state, host, actor, arguments );
			case "unwarn": return SuperuserModerationActions.Unwarn( state, actor, arguments );
			case "note": return SuperuserModerationActions.Note( state, actor, arguments );
			case "history": return SuperuserModerationActions.History( state, arguments );
			case "screenshot": return Screenshot( state, host, caller, arguments );
			case "screenshots": return Screenshots( state, host, caller, arguments );
			case "modules": return state.Modules.List();
			case "module": return state.Modules.Toggle( state, host, arguments.Text( "id" ), arguments.Text( "state" ) == "on" );
			case "set": return SuperuserSettingActions.Set( state, host, caller, actor, arguments, false );
			case "reset": return SuperuserSettingActions.Set( state, host, caller, actor, arguments, true );
			case "preset": return SuperuserSettingActions.Preset( state, actor, arguments );
			case "group": return SuperuserRankDefinitionActions.Group( state, host, actor, arguments );
			case "user": return SuperuserRankDefinitionActions.User( state, host, actor, arguments );
			case "explain": return SuperuserRankDefinitionActions.Explain( state, arguments );
			case "audit": return Audit( state, host, caller, actor, arguments );
		}

		return SuperuserCommandResult.Refused( "unsupported", $"/{name} has no handler." );
	}

	static List<SuperuserCommandDescriptor> Descriptors()
	{
		var players = SuperuserTargetPolicy.PunitiveOnlinePlayer;
		var anyone = SuperuserTargetPolicy.PunitiveAnyPlayer;
		return new List<SuperuserCommandDescriptor>
		{
			Read( "help", SuperuserPermissions.Help, "List your commands, or explain one." ).Argument( SuperuserArgumentDescriptor.Text( "command", "The command to explain." ).Optional() ),
			Change( "rank", SuperuserPermissions.RanksManage, "Set a player's rank (player, a group, or owner).", anyone ).Argument( SuperuserArgumentDescriptor.Text( "rank", "The rank to give." ) ),
			Change( "kick", SuperuserPermissions.Kick, "Remove a player from the server.", players ).Argument( Reason() ),
			Change( "ban", SuperuserPermissions.Ban, "Ban a player, online or not, for a length of time or for good.", anyone ).Argument( Length() ).Argument( Reason() ),
			Change( "unban", SuperuserPermissions.Unban, "Lift a player's ban.", SuperuserTargetPolicy.AnyPlayer ).Argument( Reason() ),
			Change( "gag", SuperuserPermissions.Gag, "Stop everyone hearing a player's voice for a length of time.", anyone ).Argument( Length() ).Argument( Reason() ),
			Change( "ungag", SuperuserPermissions.Ungag, "Lift a player's gag.", SuperuserTargetPolicy.AnyPlayer ).Argument( Reason() ),
			Change( "warn", SuperuserPermissions.Warn, "Warn a player; enough warnings punish on their own.", anyone ).Argument( Reason() ),
			Change( "unwarn", SuperuserPermissions.Unwarn, "Remove one of a player's warnings; it stays in their history.", anyone )
				.Argument( SuperuserArgumentDescriptor.Text( "warning", "The warning's id, from their history." ) ).Argument( Reason() ),
			Change( "note", SuperuserPermissions.Note, "Leave a note on a player for staff; they never see it.", anyone )
				.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The note." ) ),
			Change( "screenshot", SuperuserPermissions.Screenshot, "See what a player's game shows: their machine sends a screenshot of its own rendered frame.", players )
				.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why, for the record." ).Optional() ),
			Read( "screenshots", SuperuserPermissions.Screenshot, "Open a player's kept screenshots in the viewer, online or not." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose screenshots: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) ),
			Read( "history", SuperuserPermissions.History, "A player's bans, gags, warnings, notes and kicks, newest first." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose history.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Integer( "page", "The page, from 1." ).Between( 1, 1000 ).Optional() ),
			Read( "modules", SuperuserPermissions.ModulesManage, "List the installed modules and why any isn't running." ),
			new SuperuserCommandDescriptor( "module", SuperuserPermissions.ModulesManage, "Turn a module on or off.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "id", "The module's id." ) )
				.Argument( SuperuserArgumentDescriptor.Choice( "state", "on or off.", new List<string> { "on", "off" } ) ),
			new SuperuserCommandDescriptor( "preset", SuperuserPermissions.SettingsPresets, "List, save, load or delete a module's setting presets.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "list, save, load or delete.", new List<string> { "list", "save", "load", "delete" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "module", "The module's id." ) )
				.Argument( SuperuserArgumentDescriptor.Text( "name", "The preset's name." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Text( "group", "Load only this settings group." ).Optional() ),
			new SuperuserCommandDescriptor( "group", SuperuserPermissions.RanksDefine, "Create, change or delete a rank (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "What to change.", new List<string> { "create", "delete", "immunity", "parents", "allow", "deny", "unset", "limit" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "rank", "The rank's id." ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "value", "Immunity and parents (create), immunity, parents, a permission key, or ban|gag and a length (limit)." ).Optional() ),
			new SuperuserCommandDescriptor( "user", SuperuserPermissions.RanksDefine, "Allow, deny or unset a permission for one player directly (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "allow, deny or unset.", new List<string> { "allow", "deny", "unset" } ) )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The permission key." ) ),
			Read( "explain", SuperuserPermissions.PermissionsExplain, "Why a player has a permission, or doesn't." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The permission key." ) ),
			new SuperuserCommandDescriptor( "audit", SuperuserPermissions.AuditManage, "Set how many days of audit are kept, or export it (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "retention or export.", new List<string> { "retention", "export" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "value", "Days to keep (retention), or 24h, 7d, 30d or all (export)." ) ),
		};
	}

	static List<SuperuserCommandDescriptor> SettingDescriptors()
	{
		return new List<SuperuserCommandDescriptor>
		{
			new SuperuserCommandDescriptor( "set", SuperuserPermissions.SettingsEdit, "Change a setting, or one rank's own value of it.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The setting's key." ) )
				.Argument( SuperuserArgumentDescriptor.Text( "value", "The new value (quote text with spaces)." ) )
				.Argument( RankFlag() ).Argument( Rank() ),
			new SuperuserCommandDescriptor( "reset", SuperuserPermissions.SettingsEdit, "Put a setting back to its default, or drop one rank's own value.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The setting's key." ) )
				.Argument( RankFlag() ).Argument( Rank() ),
		};
	}

	static SuperuserArgumentDescriptor RankFlag()
		=> SuperuserArgumentDescriptor.Choice( "for", "--rank, to change one rank's own value.", new List<string> { SuperuserSettingActions.RankFlag } ).Optional();

	static SuperuserArgumentDescriptor Rank() => SuperuserArgumentDescriptor.Text( "rank", "The rank (after --rank)." ).Optional();


	// Owners only, whatever the permission says: retention in days, or an export range
	static SuperuserCommandResult Audit( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, SuperuserArguments arguments )
	{
		var may = state.Resolver.MayEditRanks( actor );
		if ( !may.IsAllowed ) return SuperuserCommandResult.Refused( "denied", "Only owners manage the audit log." );
		var value = arguments.Text( "value" ).Trim().ToLowerInvariant();
		if ( arguments.Text( "action" ) == "export" ) return state.Menu.Audit.Export( state, caller, value );
		var days = 0;
		for ( var i = 0; i < value.Length && i < 5; i++ )
		{
			if ( value[i] < '0' || value[i] > '9' ) return SuperuserCommandResult.Refused( "invalid", "Give the days to keep as a number." );
			days = days * 10 + (value[i] - '0');
		}

		return state.Menu.Audit.Retain( state, host, days );
	}

	static SuperuserCommandDescriptor Read( string name, string permission, string description )
		=> new SuperuserCommandDescriptor( name, permission, description, SuperuserExecutionPolicy.ReadOnly );

	static SuperuserCommandDescriptor Change( string name, string permission, string description, SuperuserTargetPolicy policy )
		=> new SuperuserCommandDescriptor( name, permission, description, SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", policy ) );

	static SuperuserArgumentDescriptor Reason() => SuperuserArgumentDescriptor.Remainder( "reason", "Why, for the record and the player." ).Optional();

	static SuperuserArgumentDescriptor Length() => SuperuserArgumentDescriptor.Duration( "length", "How long: 30m, 2h, 7d or perm." );

	static SuperuserCommandResult Screenshot( SuperuserHostState state, SuperuserHost host, Connection caller, SuperuserArguments arguments )
	{
		var target = state.FindPlayer( arguments.Player( "target" ) );
		var request = state.Screenshots.Request( state, host, caller, "Console", target, arguments.Has( "reason" ) ? arguments.Text( "reason" ) : "" );
		if ( request is null ) return SuperuserCommandResult.Refused( "conflict", state.Screenshots.Refusal );
		var where = caller is null ? $"it is kept in {SuperuserScreenshots.Folder}/" : "it opens for you when it arrives";
		return SuperuserCommandResult.Success( $"Asked {request.TargetName} for a screenshot ({request.Id}); {where}." );
	}

	static SuperuserCommandResult Screenshots( SuperuserHostState state, SuperuserHost host, Connection caller, SuperuserArguments arguments )
	{
		if ( caller is null ) return SuperuserCommandResult.Refused( "unsupported", "Screenshots open in the game's viewer; the console can't show them." );
		var target = arguments.Player( "target" );
		state.Screenshots.Open( host, caller, target );
		return SuperuserCommandResult.Success( $"Opening the kept screenshots of {target}." );
	}

	static SuperuserCommandResult Help( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var catalog = state.Dispatcher.Catalog( state.Resolver, actor );
		if ( !arguments.Has( "command" ) )
		{
			var names = new List<string>();
			foreach ( var command in catalog ) names.Add( "/" + command.Name );
			return SuperuserCommandResult.Success( "Your commands: " + string.Join( " ", names ) + ". Type /help <command> for one." );
		}

		var wanted = state.Dispatcher.Find( arguments.Text( "command" ).TrimStart( '/', '!' ).ToLowerInvariant() );
		foreach ( var command in catalog )
		{
			if ( wanted is null || command.Name != wanted.Name ) continue;
			var lines = new List<string> { "/" + command.Syntax() + " — " + command.Description };
			lines.AddRange( command.ArgumentHelp() );
			return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
		}

		return SuperuserCommandResult.Refused( "notfound", "You have no such command. Type /help for yours." );
	}
}
