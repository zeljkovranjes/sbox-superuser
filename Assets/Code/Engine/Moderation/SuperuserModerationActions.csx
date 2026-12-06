/// <summary>
/// Kick, ban, gag, warn and note, on the host, after the dispatcher checked permission, rank and immunity: each is
/// recorded in the moderation ledger (saved next frame), applied through the engine, and told to the player.
/// </summary>
public static class SuperuserModerationActions
{
	const string NoReason = "No reason given.";

	public static SuperuserCommandResult Kick( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var connection = state.FindPlayer( target );
		if ( connection is null ) return SuperuserCommandResult.Refused( "notfound", $"{target} isn't online any more." );
		var reason = Reason( arguments, "reason" );
		var problem = state.Data.Ledger.Log( Id(), SuperuserModerationKind.Kick, target, actor, reason, "", 0, SuperuserHostState.Now() );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		state.Data.MarkModeration();
		var who = state.Who( target );
		connection.Kick( reason );
		return SuperuserCommandResult.Success( $"Kicked {who}: {reason}" );
	}

	/// <summary>Bans or gags, within the caller's rank limits; a banned player online is kicked with the ban's text.</summary>
	public static SuperuserCommandResult Restrict( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments, SuperuserModerationKind kind )
	{
		var adapter = host.Adapter;
		if ( kind == SuperuserModerationKind.VoiceGag && (adapter is null || !adapter.CanGag()) )
			return SuperuserCommandResult.Refused( "unsupported", "This game has no voice gag Superuser can enforce." );
		var step = SuperuserPunishmentStep.Restrict( kind, arguments.Duration( "length" ) );
		var limit = state.Data.Punishment.Limits.Check( state.Resolver, actor, step );
		if ( !limit.IsAllowed ) return SuperuserCommandResult.Refused( "denied", limit.Reason );
		return Apply( state, host, actor, arguments.Player( "target" ), step, Reason( arguments, "reason" ) );
	}

	public static SuperuserCommandResult Lift( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments, SuperuserModerationKind kind )
	{
		var target = arguments.Player( "target" );
		var reason = Reason( arguments, "reason" );
		var problem = state.Data.Ledger.Lift( target, kind, actor, reason, SuperuserHostState.Now() );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "nochange", problem );
		state.Data.MarkModeration();
		if ( kind == SuperuserModerationKind.VoiceGag ) state.GagsChanged( host );
		return SuperuserCommandResult.Success( $"Lifted the {SuperuserPunishmentStep.Noun( kind )} on {state.Who( target )}: {reason}" );
	}

	/// <summary>A one-point warning, shown to the player; reaching a warning-points threshold applies its punishment.</summary>
	public static SuperuserCommandResult Warn( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var reason = Reason( arguments, "reason" );
		var now = SuperuserHostState.Now();
		var problem = state.Data.Ledger.Log( Id(), SuperuserModerationKind.Warn, target, actor, reason, "", 1, now );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		state.Data.MarkModeration();
		state.Notify( host, state.FindPlayer( target ), "Warning from staff: " + reason );

		var message = $"Warned {state.Who( target )}: {reason}";
		var escalation = SuperuserPunishmentRules.Escalation( state.Data.Punishment, state.Resolver, actor, state.Data.Ledger, target, 1, now );
		if ( escalation is null ) return SuperuserCommandResult.Success( message );
		if ( !escalation.IsAllowed ) return SuperuserCommandResult.Success( message + "\n" + escalation.Reason );

		// The server's warning policy acts, not the warner: recorded and audited as such
		var policy = $"Policy escalation triggered by {state.Who( actor )}: {escalation.Reason}";
		var applied = Apply( state, host, actor, target, escalation.Step, Fit( policy ) );
		state.Audit( Id(), SuperuserAuditStage.Outcome, actor, Name( state, actor ), "escalate", "", new List<string> { target }, applied.Outcome, policy + " " + applied.Message );
		return new SuperuserCommandResult( applied.Outcome == "success" ? "success" : "failed", message + "\n" + policy + " " + applied.Message );
	}

	public static SuperuserCommandResult Note( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var text = Reason( arguments, "text" );
		var problem = state.Data.Ledger.Log( Id(), SuperuserModerationKind.Note, target, actor, text, "", 0, SuperuserHostState.Now() );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		state.Data.MarkModeration();
		return SuperuserCommandResult.Success( $"Noted on {state.Who( target )}." );
	}

	public static SuperuserCommandResult History( SuperuserHostState state, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var page = state.Data.Ledger.History( target, arguments.Has( "page" ) ? (int)arguments.Integer( "page" ) - 1 : 0 );
		if ( page.Total == 0 ) return SuperuserCommandResult.Success( $"{state.Who( target )} has no history." );
		var now = SuperuserHostState.Now();
		var lines = new List<string> { $"{state.Who( target )}: {page.Total} records, page {page.Page + 1} of {page.PageCount}" };
		foreach ( var record in page.Records )
			lines.Add( $"{SuperuserUtc.Text( record.Created )} {SuperuserModerationFormat.KindName( record.Kind )} by {Actor( state, record.Actor )}: {record.Reason}{State( record, now )}" );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	// Records a ban, gag, warning or kick step and applies it to the player if online
	static SuperuserCommandResult Apply( SuperuserHostState state, SuperuserHost host, string actor, string target, SuperuserPunishmentStep step, string reason )
	{
		var ledger = state.Data.Ledger;
		var now = SuperuserHostState.Now();
		var connection = state.FindPlayer( target );
		var who = state.Who( target );
		if ( step.Kind == SuperuserModerationKind.Kick )
		{
			if ( connection is null ) return SuperuserCommandResult.Refused( "notfound", $"{who} isn't online to kick." );
			var refused = ledger.Log( Id(), SuperuserModerationKind.Kick, target, actor, reason, "", 0, now );
			if ( refused is not null ) return SuperuserCommandResult.Refused( "conflict", refused );
			state.Data.MarkModeration();
			connection.Kick( reason );
			return SuperuserCommandResult.Success( $"Kicked {who}." );
		}

		var problem = ledger.Restrict( Id(), step.Kind, target, actor, reason, "", step.Duration, now );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		state.Data.MarkModeration();
		var record = ledger.Active( target, step.Kind, now );
		if ( step.Kind == SuperuserModerationKind.Ban )
		{
			if ( connection is not null && !connection.IsHost ) connection.Kick( SuperuserHostState.BanText( record ) );
			return SuperuserCommandResult.Success( $"Banned {who} {SuperuserHostState.Until( record )}: {reason}" );
		}

		state.GagsChanged( host );
		state.Notify( host, connection, $"You are gagged {SuperuserHostState.Until( record )}: {reason}. Other players can't hear your voice." );
		return SuperuserCommandResult.Success( $"Gagged {who} {SuperuserHostState.Until( record )}: {reason}" );
	}

	static string State( SuperuserModerationRecord record, long now )
	{
		if ( record.IsRevoked ) return $" (lifted by {record.RevokedBy}: {record.RevokeReason})";
		if ( record.IsActive( now ) ) return " (in force " + SuperuserHostState.Until( record ) + ")";
		return record.IsRestriction ? " (ended)" : "";
	}

	static string Actor( SuperuserHostState state, string actor ) => actor == SuperuserRankResolver.Console ? "the console" : state.Who( actor );

	static string Reason( SuperuserArguments arguments, string name )
	{
		if ( !arguments.Has( name ) ) return NoReason;
		var text = arguments.Text( name ).Trim();
		if ( text == "" ) return NoReason;
		return text.Length > SuperuserModerationRecord.MaximumReasonLength ? text.Substring( 0, SuperuserModerationRecord.MaximumReasonLength ) : text;
	}

	static string Id() => Guid.NewGuid().ToString();

	static string Name( SuperuserHostState state, string actor )
	{
		var connection = state.FindPlayer( actor );
		return connection is null ? "" : connection.DisplayName;
	}

	static string Fit( string text ) => text.Length > SuperuserModerationRecord.MaximumReasonLength ? text.Substring( 0, SuperuserModerationRecord.MaximumReasonLength ) : text;
}
