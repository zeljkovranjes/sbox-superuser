/// <summary>
/// One line of the audit log: who ran which command with what, against whom, and (for the outcome stage) how it ended.
/// Arguments are the safe summary the command gives, never free text it didn't mean to log.
/// </summary>
public sealed class SuperuserAuditEntry
{
	public const int MaximumArgumentsLength = 512;
	public const int MaximumNameLength = 64;
	public const int MaximumTargets = 64;
	public const string Outcomes = "success,nochange,invalid,denied,notfound,unsupported,cancelled,failed,conflict,storage";

	public string Id { get; private set; }
	public SuperuserAuditStage Stage { get; private set; }
	public long Time { get; private set; }
	public string Actor { get; private set; }
	public string ActorName { get; private set; }
	public string Command { get; private set; }
	public string Arguments { get; private set; }
	public List<string> Targets { get; private set; }

	/// <summary>One of <see cref="Outcomes"/> for the outcome stage; empty for the intent.</summary>
	public string Outcome { get; private set; }

	/// <summary>The reply the caller got (outcome stage); may be empty.</summary>
	public string Message { get; private set; }

	public SuperuserAuditEntry( string id, SuperuserAuditStage stage, long time, string actor, string actorName, string command,
		string arguments, List<string> targets, string outcome, string message )
	{
		Id = id;
		Stage = stage;
		Time = time;
		Actor = actor;
		ActorName = actorName ?? "";
		Command = command;
		Arguments = arguments ?? "";
		Targets = targets is null ? new List<string>() : targets.ToList();
		Outcome = outcome ?? "";
		Message = message ?? "";
	}

	/// <summary>Null when well formed, else what is wrong.</summary>
	public string Problem()
	{
		if ( !SuperuserModerationRecord.IsId( Id ) ) return "The entry id is missing or malformed.";
		if ( Time <= 0 || Time > SuperuserUtc.MaximumSeconds ) return "The time is out of range.";
		if ( Actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !IsText( ActorName, MaximumNameLength ) ) return "The actor name is too long or has control characters.";
		if ( !SuperuserKey.IsValid( Command ) ) return "The command isn't a lowercase key.";
		if ( !IsText( Arguments, MaximumArgumentsLength ) ) return "The arguments are too long or have control characters.";
		if ( Targets.Count > MaximumTargets ) return $"More than {MaximumTargets} targets.";
		foreach ( var target in Targets )
			if ( !SuperuserSteamId.IsValid( target ) ) return $"Target '{target}' isn't a valid Steam ID.";
		if ( Stage == SuperuserAuditStage.Intent && Outcome != "" ) return "An intent has no outcome yet.";
		if ( Stage == SuperuserAuditStage.Outcome && (Outcome == "" || !Outcomes.Split( ',' ).Contains( Outcome )) ) return $"Unknown outcome '{Outcome}'.";
		return IsText( Message, SuperuserModerationRecord.MaximumReasonLength ) ? null : "The message is too long or has control characters.";
	}

	static bool IsText( string text, int maximumLength )
	{
		if ( text.Length > maximumLength ) return false;
		foreach ( var character in text )
			if ( char.IsControl( character ) ) return false;
		return true;
	}
}
