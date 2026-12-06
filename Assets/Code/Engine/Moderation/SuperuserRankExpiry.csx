/// <summary>
/// Ends temporary ranks on the host when their time is up, online or not: checked once a second and right after
/// startup (so a rank that ran out while the server was down never applies). Each end is journaled, audited as
/// Superuser's, and told to the player when online. A failed end is tried again every half minute, with one staff
/// notice per rank.
/// </summary>
public sealed class SuperuserRankExpiry
{
	const int MostPerCheck = 16;
	const int MostRemembered = 256;
	const float RetrySeconds = 30f;

	Dictionary<string, float> _failedAt = new Dictionary<string, float>();
	// The earliest end among the ranks seen at _revision (0: none is temporary), so an idle check walks nothing
	SuperuserRanks _ranks;
	long _revision = -1;
	long _earliest;

	public void Check( SuperuserHostState state, SuperuserHost host )
	{
		var now = SuperuserHostState.Now();
		var ranks = state.Data.Ranks;
		if ( ranks != _ranks || ranks.Revision != _revision )
		{
			_ranks = ranks;
			_revision = ranks.Revision;
			_earliest = 0;
			foreach ( var user in ranks.Users() )
				if ( user.IsTemporary && (_earliest == 0 || user.Until < _earliest) ) _earliest = user.Until;
		}

		if ( _earliest == 0 || now < _earliest ) return;
		var ended = state.Data.Ranks.Ended( now, MostPerCheck );
		if ( ended.Count == 0 ) return;
		var changed = false;
		foreach ( var user in ended )
			if ( End( state, host, user.SteamId, user.Until, user.Groups(), user.Restore() ) ) changed = true;
		if ( changed ) state.Rebuild( host );
	}

	bool End( SuperuserHostState state, SuperuserHost host, string target, long until, List<string> groups, List<string> restore )
	{
		var key = target + "|" + until;
		var failed = _failedAt.ContainsKey( key );
		if ( failed && RealTime.Now - _failedAt[key] < RetrySeconds ) return false;
		var rank = SuperuserRankActions.Names( groups );
		var back = SuperuserRankActions.Names( restore );
		var arguments = $"{target} {back}";
		var targets = new List<string> { target };
		// Journaled with its audit intent, as a command's change is, so a crash after the end still audits it
		var id = Guid.NewGuid().ToString();
		state.Journal.Begin( state.Audit( id, SuperuserAuditStage.Intent, SuperuserRankResolver.Console, "Superuser", "rank", arguments, targets, "", "" ) );
		var refused = state.Commit( SuperuserJournalChange.RankEnd( target, until ) );
		if ( refused is not null )
		{
			state.Journal.End( state.Store, state.Audit( id, SuperuserAuditStage.Outcome, SuperuserRankResolver.Console, "Superuser", "rank", arguments, targets,
				refused.Outcome, refused.Message ) );
			if ( _failedAt.Count >= MostRemembered ) _failedAt.Clear();
			_failedAt[key] = RealTime.Now;
			if ( !failed ) state.NotifyStaff( host, $"The temporary rank of {state.Who( target )} couldn't end yet: {refused.Message} Superuser tries again every {RetrySeconds:0} seconds." );
			return false;
		}

		_failedAt.Remove( key );
		var message = $"The temporary rank {rank} of {state.Who( target )} ended at {SuperuserUtc.Text( until )}; back to {back}.";
		state.Journal.End( state.Store, state.Audit( id, SuperuserAuditStage.Outcome, SuperuserRankResolver.Console, "Superuser", "rank", arguments, targets,
			"success", message ) );
		state.Notify( host, state.FindPlayer( target ), $"Your temporary rank {rank} has ended; your rank is {back} again." );
		return true;
	}
}
