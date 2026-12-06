/// <summary>Superuser's own commands: what they take, and which handler runs each.</summary>
public static class SuperuserCommands
{
	public static void Register( SuperuserHostState state )
	{
		foreach ( var command in Descriptors() )
		{
			var problem = state.Dispatcher.Register( command, SuperuserDispatcher.SuperuserOwner, false );
			if ( problem is not null ) Log.Warning( "Superuser: " + problem );
		}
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
		}

		return SuperuserCommandResult.Refused( "unsupported", $"/{name} has no handler." );
	}

	static List<SuperuserCommandDescriptor> Descriptors()
	{
		var anyone = SuperuserTargetPolicy.PunitiveAnyPlayer;
		return new List<SuperuserCommandDescriptor>
		{
			Read( "help", SuperuserPermissions.Help, "List your commands, or explain one." ).Argument( SuperuserArgumentDescriptor.Text( "command", "The command to explain." ).Optional() ),
			Change( "rank", SuperuserPermissions.RanksManage, "Set a player's rank (player, a group, or owner).", anyone ).Argument( SuperuserArgumentDescriptor.Text( "rank", "The rank to give." ) ),
		};
	}

	static SuperuserCommandDescriptor Read( string name, string permission, string description )
		=> new SuperuserCommandDescriptor( name, permission, description, SuperuserExecutionPolicy.ReadOnly );

	static SuperuserCommandDescriptor Change( string name, string permission, string description, SuperuserTargetPolicy policy )
		=> new SuperuserCommandDescriptor( name, permission, description, SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", policy ) );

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
