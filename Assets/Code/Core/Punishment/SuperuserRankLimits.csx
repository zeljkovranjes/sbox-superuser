/// <summary>
/// The longest ban, mute or gag each rank may give (e.g. moderators ban at most 1d). A limit belongs to one group and
/// isn't inherited: the caller's rank is their highest-immunity group. No limit set means no limit. Owners, the
/// console and holders of <see cref="SuperuserPermissions.LimitsBypass"/> have none.
/// </summary>
public sealed class SuperuserRankLimits
{
	public const int MaximumLimits = 768;

	Dictionary<string, SuperuserDuration> _limits = new Dictionary<string, SuperuserDuration>();

	public void Set( string group, SuperuserModerationKind kind, SuperuserDuration longest )
	{
		if ( !SuperuserKey.IsValid( group ) || !SuperuserModerationRecord.IsRestrictionKind( kind ) || longest is null )
			throw new Exception( "A limit needs a group, a ban, mute or gag, and a length." );
		var key = Key( group, kind );
		if ( !_limits.ContainsKey( key ) && _limits.Count >= MaximumLimits ) throw new Exception( $"At most {MaximumLimits} rank limits." );
		_limits[key] = longest;
	}

	public void Clear( string group, SuperuserModerationKind kind ) => _limits.Remove( Key( group, kind ) );

	/// <summary>The group's limit for this kind, or null when it has none.</summary>
	public SuperuserDuration Limit( string group, SuperuserModerationKind kind )
	{
		var key = Key( group, kind );
		return _limits.ContainsKey( key ) ? _limits[key] : null;
	}

	/// <summary>Every group with a limit for this kind (for saving and the settings page).</summary>
	public List<string> Groups( SuperuserModerationKind kind )
	{
		var groups = new List<string>();
		var suffix = "|" + SuperuserPunishmentStep.Noun( kind );
		foreach ( var key in _limits.Keys )
			if ( key.EndsWith( suffix ) ) groups.Add( key.Substring( 0, key.Length - suffix.Length ) );
		groups.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return groups;
	}

	/// <summary>May the actor give this punishment? Warnings and kicks have no limits.</summary>
	public SuperuserPunishmentDecision Check( SuperuserRankResolver resolver, string actor, SuperuserPunishmentStep step )
	{
		if ( step is null ) return new SuperuserPunishmentDecision( false, "No punishment was given.", null, 0 );
		if ( !SuperuserModerationRecord.IsRestrictionKind( step.Kind ) ) return Allowed( step, "Warnings and kicks have no length limit." );

		var rank = resolver.RankGroup( actor );
		if ( rank == SuperuserRankResolver.Console || rank == SuperuserGroup.OwnerId ) return Allowed( step, "Owners and the console have no length limits." );
		if ( resolver.Explain( actor, SuperuserPermissions.LimitsBypass ).IsAllowed ) return Allowed( step, "Your rank may exceed length limits." );

		var limit = Limit( rank, step.Kind );
		if ( limit is null || step.Duration.IsWithin( limit ) ) return Allowed( step, limit is null ? $"Rank '{rank}' has no {SuperuserPunishmentStep.Noun( step.Kind )} limit." : $"Within rank '{rank}''s limit of {limit.Text()}." );

		var most = limit.IsPermanent ? "permanently" : "for at most " + limit.Text();
		return new SuperuserPunishmentDecision( false, $"Rank '{rank}' can {SuperuserPunishmentStep.Noun( step.Kind )} {most}; ask a higher rank.", null, 0 );
	}

	static SuperuserPunishmentDecision Allowed( SuperuserPunishmentStep step, string reason ) => new SuperuserPunishmentDecision( true, reason, step, 0 );

	static string Key( string group, SuperuserModerationKind kind ) => group + "|" + SuperuserPunishmentStep.Noun( kind );
}
