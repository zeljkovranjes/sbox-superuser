/// <summary>
/// Answers "may A do permission P (to player B)" with a reason. Permissions are exact keys, denied until granted:
/// a direct player entry beats group entries, and among groups a deny beats an allow. Owners have every known
/// permission; the server console has every known permission and may target anyone. Against a player, the actor's
/// immunity must be higher than the target's (or equal, when <c>equalRankMayAct</c>); nobody acts on an owner but
/// another owner, and nobody on themself.
/// </summary>
public sealed class SuperuserRankResolver
{
	/// <summary>The actor id of the dedicated server's console (Steam IDs are digits, so it can't clash).</summary>
	public const string Console = "console";
	public const int ConsoleImmunity = 1000;
	public const int MaximumPermissions = 4096;

	SuperuserRanks _ranks;
	SuperuserOwners _owners;
	HashSet<string> _known = new HashSet<string>();
	bool _equalRankMayAct;

	/// <summary>
	/// Resolves over validated ranks. <c>knownPermissions</c> are the keys registered by Superuser and its modules:
	/// any other key is denied to everyone. Throws when the ranks don't validate.
	/// </summary>
	public SuperuserRankResolver( SuperuserRanks ranks, SuperuserOwners owners, List<string> knownPermissions, bool equalRankMayAct )
	{
		if ( ranks is null || owners is null || knownPermissions is null ) throw new Exception( "Ranks, owners and permissions are required." );
		var problem = ranks.Validate();
		if ( problem is not null ) throw new Exception( "Invalid ranks: " + problem );
		if ( knownPermissions.Count > MaximumPermissions ) throw new Exception( $"At most {MaximumPermissions} permissions." );
		foreach ( var permission in knownPermissions )
			if ( !SuperuserKey.IsValid( permission ) || !_known.Add( permission ) ) throw new Exception( $"Permission '{permission}' is malformed or repeated." );

		_ranks = ranks;
		_owners = owners;
		_equalRankMayAct = equalRankMayAct;
	}

	public bool EqualRankMayAct => _equalRankMayAct;

	/// <summary>The highest immunity among a player's groups; owners 100, the console above all.</summary>
	public int Immunity( string actor )
	{
		if ( actor == Console ) return ConsoleImmunity;
		if ( _owners.Contains( actor ) ) return SuperuserOwners.OwnerImmunity;
		var level = 0;
		foreach ( var groupId in _ranks.ApplicableGroups( actor ) ) level = Math.Max( level, _ranks.Group( groupId ).Immunity );
		return level;
	}

	/// <summary>
	/// The player's rank: their applicable group with the highest immunity (the first by id on a tie). Owners and the
	/// console answer "owner" and "console"; they have no rank limits.
	/// </summary>
	public string RankGroup( string actor )
	{
		if ( actor == Console ) return Console;
		if ( _owners.Contains( actor ) ) return SuperuserGroup.OwnerId;
		var best = SuperuserRanks.PlayerGroup;
		var level = -1;
		foreach ( var groupId in _ranks.ApplicableGroups( actor ) )
		{
			var immunity = _ranks.Group( groupId ).Immunity;
			if ( immunity <= level ) continue;
			best = groupId;
			level = immunity;
		}

		return best;
	}

	/// <summary>May the actor (a Steam ID or <see cref="Console"/>) use this permission at all?</summary>
	public SuperuserRankDecision Explain( string actor, string permission )
	{
		if ( actor != Console && !SuperuserSteamId.IsValid( actor ) ) return Denied( "The caller couldn't be identified.", 0 );
		var level = Immunity( actor );
		if ( permission is null || !_known.Contains( permission ) ) return Denied( $"'{permission}' isn't a known permission.", level );
		if ( actor == Console ) return Allowed( "The server console has every permission.", level, 0 );
		if ( _owners.Contains( actor ) ) return Allowed( "Owners have every permission.", level, 0 );

		var user = _ranks.User( actor );
		var direct = user is null ? SuperuserPermissionEffect.Unset : user.Permissions.Effect( permission );
		if ( direct == SuperuserPermissionEffect.Allow ) return Allowed( $"Allowed '{permission}' for this player directly.", level, 0 );
		if ( direct == SuperuserPermissionEffect.Deny ) return Denied( $"Denied '{permission}' for this player directly.", level );

		string allowedBy = null;
		foreach ( var groupId in _ranks.ApplicableGroups( actor ) )
		{
			var effect = _ranks.Group( groupId ).Permissions.Effect( permission );
			if ( effect == SuperuserPermissionEffect.Deny ) return Denied( $"Group '{groupId}' denies '{permission}'.", level );
			if ( effect == SuperuserPermissionEffect.Allow && allowedBy is null ) allowedBy = groupId;
		}

		return allowedBy is null
			? Denied( $"No group grants '{permission}'.", level )
			: Allowed( $"Group '{allowedBy}' grants '{permission}'.", level, 0 );
	}

	/// <summary>May the actor use this permission against the target player (kick, ban, mute, ...)?</summary>
	public SuperuserRankDecision MayAct( string actor, string permission, string target )
	{
		var decision = Explain( actor, permission );
		if ( !decision.IsAllowed ) return decision;
		if ( !SuperuserSteamId.IsValid( target ) ) return Denied( $"'{target}' isn't a valid Steam ID.", decision.ActorImmunity );

		var actorLevel = decision.ActorImmunity;
		var targetLevel = Immunity( target );
		if ( actor == target ) return Result( SuperuserRankOutcome.SelfTarget, "You can't do this to yourself.", actorLevel, targetLevel );
		if ( actor == Console ) return Allowed( "The server console may target anyone.", actorLevel, targetLevel );
		if ( _owners.Contains( target ) && !_owners.Contains( actor ) )
			return Result( SuperuserRankOutcome.OwnerProtected, "Owners can only be targeted by other owners.", actorLevel, targetLevel );
		if ( targetLevel > actorLevel )
			return Result( SuperuserRankOutcome.Immune, $"The target outranks you (immunity {targetLevel}, yours {actorLevel}).", actorLevel, targetLevel );
		if ( targetLevel == actorLevel && !_equalRankMayAct )
			return Result( SuperuserRankOutcome.Immune, $"The target has your rank (immunity {targetLevel}); equal ranks can't act on each other here.", actorLevel, targetLevel );
		return Allowed( decision.Reason, actorLevel, targetLevel );
	}

	static SuperuserRankDecision Allowed( string reason, int actor, int target ) => Result( SuperuserRankOutcome.Allowed, reason, actor, target );
	static SuperuserRankDecision Denied( string reason, int actor ) => Result( SuperuserRankOutcome.Denied, reason, actor, 0 );

	static SuperuserRankDecision Result( SuperuserRankOutcome outcome, string reason, int actor, int target )
		=> new SuperuserRankDecision( outcome, reason, actor, target );
}
