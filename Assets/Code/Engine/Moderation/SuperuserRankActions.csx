/// <summary>
/// Setting a player's rank: a group below the caller's own rank, "player" (no group), or "owner" (owners only), as the
/// resolver's rank rule decides.
/// </summary>
public static class SuperuserRankActions
{
	public static SuperuserCommandResult Rank( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var rank = arguments.Text( "rank" ).ToLowerInvariant();
		var data = state.Data;
		var decision = state.Resolver.MayChangeRank( actor, target, rank );
		if ( !decision.IsAllowed )
		{
			var unknown = rank != SuperuserGroup.OwnerId && data.Ranks.Group( rank ) is null;
			return SuperuserCommandResult.Refused( unknown ? "invalid" : "denied", unknown ? $"There is no rank '{rank}'. Ranks: {RankList( data.Ranks )}." : decision.Reason );
		}

		if ( rank == SuperuserGroup.OwnerId ) return MakeOwner( state, host, target );
		var problem = Assign( data.Ranks, target, rank );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		data.MarkRanks();

		// Ownership goes only once the new rank is in place
		if ( data.Owners.Contains( target ) )
		{
			try
			{
				data.Owners.Remove( target );
				data.MarkOwners();
			}
			catch ( Exception e )
			{
				state.Rebuild( host );
				return SuperuserCommandResult.Refused( "conflict", $"{state.Who( target )} is now {rank}, but stays an owner: {e.Message}" );
			}
		}

		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank}." );
		return SuperuserCommandResult.Success( $"{state.Who( target )} is now {rank}." );
	}

	static SuperuserCommandResult MakeOwner( SuperuserHostState state, SuperuserHost host, string target )
	{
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
		state.Claim.Close( state );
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
