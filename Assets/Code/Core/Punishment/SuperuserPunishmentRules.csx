/// <summary>Picks punishments from templates and warning points, with the reason in plain words.</summary>
public static class SuperuserPunishmentRules
{
	/// <summary>The step for the target's next offence under this template, counted from the ledger at <c>now</c>.</summary>
	public static SuperuserPunishmentDecision FromTemplate( SuperuserPunishmentTemplate template, SuperuserModerationLedger ledger, string target, long now )
	{
		if ( template is null || ledger is null ) return new SuperuserPunishmentDecision( false, "No template was given.", null, 0 );
		if ( template.StepCount == 0 ) return new SuperuserPunishmentDecision( false, $"Template '{template.Id}' has no steps.", null, 0 );

		var since = template.ForgetAfterDays == 0 ? 0 : now - template.ForgetAfterDays * SuperuserDuration.Day;
		var offence = ledger.Offences( target, template.Id, since ) + 1;
		var step = template.StepFor( offence );
		var window = template.ForgetAfterDays == 0 ? "" : $" in the last {template.ForgetAfterDays} days";
		return new SuperuserPunishmentDecision( true, $"{Ordinal( offence )} offence of '{template.Reason}'{window}: {step.Text()}.", step, offence );
	}

	/// <summary>
	/// After a warning worth <c>added</c> points was recorded: the escalation it triggers, or null for none.
	/// </summary>
	public static SuperuserPunishmentDecision Escalation( SuperuserWarningPolicy policy, SuperuserModerationLedger ledger, string target, int added, long now )
	{
		if ( policy is null || ledger is null ) return null;
		var after = policy.ActivePoints( ledger, target, now );
		var reached = policy.Crossed( after - added, after );
		if ( reached is null ) return null;
		return new SuperuserPunishmentDecision( true, $"{after} active warning points reached {reached.Threshold}: {reached.Punishment.Text()}.", reached.Punishment, 0 );
	}

	/// <summary>1st, 2nd, 3rd, 4th, 11th, 12th, 13th, 21st, ...</summary>
	public static string Ordinal( int number )
	{
		var lastTwo = number % 100;
		if ( lastTwo >= 11 && lastTwo <= 13 ) return number + "th";
		switch ( number % 10 )
		{
			case 1: return number + "st";
			case 2: return number + "nd";
			case 3: return number + "rd";
		}

		return number + "th";
	}
}
