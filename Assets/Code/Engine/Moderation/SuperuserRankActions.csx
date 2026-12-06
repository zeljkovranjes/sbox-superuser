/// <summary>
/// Setting a player's rank: a group below the caller's own rank, "player" (no group), or "owner" (owners only). The
/// dispatcher already checked that the caller outranks the player.
/// </summary>
public static class SuperuserRankActions
{
	public static SuperuserCommandResult Rank( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var rank = arguments.Text( "rank" ).ToLowerInvariant();
		var data = state.Data;
		if ( rank == SuperuserGroup.OwnerId ) return MakeOwner( state, host, actor, target );

		var group = data.Ranks.Group( rank );
		if ( group is null ) return SuperuserCommandResult.Refused( "invalid", $"There is no rank '{rank}'. Ranks: {RankList( data.Ranks )}." );
		if ( rank != SuperuserRanks.PlayerGroup && !state.IsOwner( actor ) && group.Immunity >= state.Resolver.Immunity( actor ) )
			return SuperuserCommandResult.Refused( "denied", $"You can only give ranks below your own ('{rank}' has immunity {group.Immunity})." );
		if ( data.Owners.Contains( target ) )
		{
			if ( !state.IsOwner( actor ) ) return SuperuserCommandResult.Refused( "denied", "Only owners can take ownership away." );
			try
			{
				data.Owners.Remove( target );
			}
			catch ( Exception e )
			{
				return SuperuserCommandResult.Refused( "conflict", e.Message );
			}

			data.MarkOwners();
		}

		var problem = Assign( data.Ranks, target, rank );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		data.MarkRanks();
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank}." );
		return SuperuserCommandResult.Success( $"{state.Who( target )} is now {rank}." );
	}

	static SuperuserCommandResult MakeOwner( SuperuserHostState state, SuperuserHost host, string actor, string target )
	{
		if ( !state.IsOwner( actor ) ) return SuperuserCommandResult.Refused( "denied", "Only owners can make owners." );
		if ( state.Data.Owners.Contains( target ) ) return SuperuserCommandResult.Refused( "nochange", $"{state.Who( target )} is already an owner." );
		try
		{
			state.Data.Owners.Add( target );
		}
		catch ( Exception e )
		{
			return SuperuserCommandResult.Refused( "conflict", e.Message );
		}

		state.Data.MarkOwners();
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), "You are now an owner of this server." );
		return SuperuserCommandResult.Success( $"{state.Who( target )} is now an owner." );
	}

	// The player keeps only the new group ("player" means none); a failed change leaves their groups as they were
	static string Assign( SuperuserRanks ranks, string target, string rank )
	{
		var user = ranks.User( target );
		if ( user is null )
		{
			if ( rank == SuperuserRanks.PlayerGroup ) return null;
			try
			{
				user = new SuperuserRankUser( target );
				ranks.AddUser( user );
			}
			catch ( Exception e )
			{
				return e.Message;
			}
		}

		var previous = user.Groups();
		foreach ( var group in previous ) user.Leave( group );
		if ( rank != SuperuserRanks.PlayerGroup ) user.Join( rank );
		var problem = ranks.Validate();
		if ( problem is null ) return null;
		foreach ( var group in user.Groups() ) user.Leave( group );
		foreach ( var group in previous ) user.Join( group );
		ranks.Validate();
		return problem;
	}

	static string RankList( SuperuserRanks ranks )
	{
		var names = new List<string> { SuperuserGroup.OwnerId };
		foreach ( var group in ranks.Groups() ) names.Add( group.Id );
		return string.Join( ", ", names );
	}
}
