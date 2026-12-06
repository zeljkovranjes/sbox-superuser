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
		// Journaled before it takes effect: the new group alone, and no longer an owner
		var refused = state.Commit( SuperuserJournalChange.Rank( target, rank ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank}." );
		return SuperuserCommandResult.Success( $"{state.Who( target )} is now {rank}." );
	}

	static SuperuserCommandResult MakeOwner( SuperuserHostState state, SuperuserHost host, string target )
	{
		if ( state.Data.Owners.Contains( target ) ) return SuperuserCommandResult.Refused( "nochange", $"{state.Who( target )} is already an owner." );
		var refused = state.Commit( SuperuserJournalChange.Rank( target, SuperuserGroup.OwnerId ) );
		if ( refused is not null ) return refused;
		state.Claim.Close( state );
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), "You are now an owner of this server." );
		return SuperuserCommandResult.Success( $"{state.Who( target )} is now an owner." );
	}

	static string RankList( SuperuserRanks ranks )
	{
		var names = new List<string> { SuperuserGroup.OwnerId };
		foreach ( var group in ranks.Groups() ) names.Add( group.Id );
		return string.Join( ", ", names );
	}
}
