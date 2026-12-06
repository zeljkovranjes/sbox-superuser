/// <summary>
/// Setting a player's rank: a group below the caller's own rank, "player" (no group), or "owner" (owners only), as the
/// resolver's rank rule decides; for good, or for a length of time after which the player goes back to the groups
/// held before (<see cref="SuperuserRankExpiry"/> ends it, also across restarts and while the player is offline).
/// Without a rank, shows the player's rank and how long a temporary one has left.
/// </summary>
public static class SuperuserRankActions
{
	public static SuperuserCommandResult Rank( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		if ( !arguments.Has( "rank" ) ) return SuperuserCommandResult.Success( Describe( state, target, SuperuserHostState.Now() ) );
		var rank = arguments.Text( "rank" ).ToLowerInvariant();
		var data = state.Data;
		var decision = state.Resolver.MayChangeRank( actor, target, rank );
		if ( !decision.IsAllowed )
		{
			var unknown = rank != SuperuserGroup.OwnerId && data.Ranks.Group( rank ) is null;
			return SuperuserCommandResult.Refused( unknown ? "invalid" : "denied", unknown ? $"There is no rank '{rank}'. Ranks: {RankList( data.Ranks )}." : decision.Reason );
		}

		var length = arguments.Has( "length" ) ? arguments.Duration( "length" ) : null;
		var now = SuperuserHostState.Now();
		var undo = UndoLine( state, target, now );
		if ( length is not null && !length.IsPermanent ) return Temporary( state, host, target, rank, length, now, undo );
		if ( rank == SuperuserGroup.OwnerId ) return MakeOwner( state, host, target, undo );
		// Journaled before it takes effect: the new group alone, for good, and no longer an owner
		var refused = state.Commit( SuperuserJournalChange.Rank( target, rank ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank}." );
		return SuperuserCommandResult.Undoable( $"{state.Who( target )} is now {rank}.", undo );
	}

	// Until now + length, then back to the rank held before (see SuperuserRankUser.ReturnTo)
	static SuperuserCommandResult Temporary( SuperuserHostState state, SuperuserHost host, string target, string rank, SuperuserDuration length,
		long now, string undo )
	{
		if ( rank == SuperuserGroup.OwnerId ) return SuperuserCommandResult.Refused( "invalid", "Owner can't be given for a time; leave out the length." );
		if ( length.Seconds > SuperuserUtc.MaximumSeconds - now ) return SuperuserCommandResult.Refused( "invalid", "That length is too long; use perm for good." );
		// Saved owners, the listen server's host and the game's admins are owners whatever rank they hold
		if ( state.Data.Owners.Contains( target ) )
			return SuperuserCommandResult.Refused( "invalid", $"{state.Who( target )} is an owner; give them a rank for good first, then a temporary one." );
		if ( state.Resolver.RankGroup( target ) == SuperuserGroup.OwnerId )
			return SuperuserCommandResult.Refused( "invalid", $"{state.Who( target )} is an owner while connected (the host, or a game admin); a temporary rank would change nothing." );
		var restore = SuperuserRankUser.ReturnTo( state.Data.Ranks.User( target ) );
		var until = now + length.Seconds;
		var refused = state.Commit( SuperuserJournalChange.TemporaryRank( target, rank, until, restore ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		var then = Names( restore );
		var when = $"for {length.Text()} (until {SuperuserUtc.Text( until )})";
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank} {when}; then {then} again." );
		return SuperuserCommandResult.Undoable( $"{state.Who( target )} is now {rank} {when}, then {then} again.", undo );
	}

	static SuperuserCommandResult MakeOwner( SuperuserHostState state, SuperuserHost host, string target, string undo )
	{
		if ( state.Data.Owners.Contains( target ) ) return SuperuserCommandResult.Refused( "nochange", $"{state.Who( target )} is already an owner." );
		var refused = state.Commit( SuperuserJournalChange.Rank( target, SuperuserGroup.OwnerId ) );
		if ( refused is not null ) return refused;
		state.Claim.Close( state );
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), "You are now an owner of this server." );
		return SuperuserCommandResult.Undoable( $"{state.Who( target )} is now an owner.", undo );
	}

	/// <summary>"Ralph (…) is admin for 1h 20m more (until 2026-12-06 16:00 UTC), then moderator again." or "… is moderator."</summary>
	public static string Describe( SuperuserHostState state, string target, long now )
	{
		var who = state.Who( target );
		if ( state.Data.Owners.Contains( target ) ) return $"{who} is an owner.";
		var user = state.Data.Ranks.User( target );
		var rank = Names( user is null ? new List<string>() : user.Groups() );
		if ( user is null || !user.IsTemporary ) return $"{who} is {rank}.";
		return $"{who} is {rank} for {SuperuserDuration.Span( user.Until - now )} more (until {SuperuserUtc.Text( user.Until )}), then {Names( user.Restore() )} again.";
	}

	// The command that puts the player's rank back as it is now (a temporary one with the time it has left)
	static string UndoLine( SuperuserHostState state, string target, long now )
	{
		if ( state.Data.Owners.Contains( target ) ) return $"rank {target} {SuperuserGroup.OwnerId}";
		var user = state.Data.Ranks.User( target );
		var rank = user is null ? SuperuserRanks.PlayerGroup : Top( state.Data.Ranks, user.Groups() );
		if ( user is null || !user.IsTemporary || user.Until <= now ) return $"rank {target} {rank}";
		// Rounded up to the minute, so it reads "45m" rather than "2689s"
		var left = (user.Until - now + SuperuserDuration.Minute - 1) / SuperuserDuration.Minute * SuperuserDuration.Minute;
		return $"rank {target} {rank} {SuperuserDuration.OfSeconds( left ).Text()}";
	}

	// The group with the highest immunity (first on a tie); "player" for none
	static string Top( SuperuserRanks ranks, List<string> groups )
	{
		var top = SuperuserRanks.PlayerGroup;
		var level = -1;
		foreach ( var id in groups )
		{
			var group = ranks.Group( id );
			if ( group is null || group.Immunity <= level ) continue;
			top = id;
			level = group.Immunity;
		}

		return top;
	}

	/// <summary>Groups as people read them: "moderator", "moderator, builder", or "player" for none.</summary>
	public static string Names( List<string> groups ) => groups.Count == 0 ? SuperuserRanks.PlayerGroup : string.Join( ", ", groups );

	static string RankList( SuperuserRanks ranks )
	{
		var names = new List<string> { SuperuserGroup.OwnerId };
		foreach ( var group in ranks.Groups() ) names.Add( group.Id );
		return string.Join( ", ", names );
	}
}
