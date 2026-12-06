/// <summary>
/// Speed: ground covered against what the player's state allows (running, or noclip when Sandbox allows it), kept as
/// a balance so a late update that catches up is fine but steady extra speed drains it (speedhack); and, over a long
/// window of running flat out, more ground than real time allows, which a client clock running fast leaves behind
/// even when each step stays inside the slack (timer, tickbase).
/// </summary>
public sealed class CAnticheatSpeedCheck : CAnticheatMotionCheck
{
	Dictionary<string, CAnticheatSpeedBudget> _budgets = new Dictionary<string, CAnticheatSpeedBudget>();
	Dictionary<string, double> _lastAt = new Dictionary<string, double>();
	Dictionary<string, Vector3> _lastPosition = new Dictionary<string, Vector3>();

	public override string Id() => "speed";
	public override string Title() => "Speed";
	public override string Description() => "Moving faster than running (or noclip, where allowed) allows, steadily or over a long run: speedhacks and sped-up game clocks.";
	public override string Blind() => "Vehicles, seats, physgun throws and explosions (excused), riding moving props, addon movement (jetpacks, grapples), and speed gained in the air. Log only out of the box.";
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "slack", "integer", "Speed slack (%)", "How much faster than the allowed speed a player may move before the balance drains.", 0, 200, "35", "20", "12", false );
		// Bank calibrated on the VM (2026-12-06, 5-minute honest runs): the join's machine hitched for up to 1.85 s and
		// caught up 527-609 units at once, 145 units over a 1 s bank; a 1.8x speedhack held for 8 s overdrew a 2 s bank by
		// only 2 units, so Standard sits between at 1.5 s
		Setting( "bank", "number", "Banked catch-up (s)", "Seconds of allowed movement a late update may spend at once.", 0.2, 5, "2.5", "1.5", "1", true );
		Setting( "drift", "number", "Clock drift (%)", "Over 20 s of running flat out, ground covered beyond full speed by more than this flags a fast game clock (0 off).", 0, 50, "8", "4", "2.5", false );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var id = player.Id.ToString();
		if ( !_budgets.ContainsKey( id ) ) _budgets[id] = new CAnticheatSpeedBudget();
		var budget = _budgets[id];
		var at = body.WorldPosition;
		var hadLast = _lastAt.ContainsKey( id );
		var dt = hadLast ? now - _lastAt[id] : 0.0;
		var moved = hadLast ? (at - _lastPosition[id]).WithZ( 0 ).Length : 0f;
		_lastAt[id] = now;
		_lastPosition[id] = at;
		if ( excused || fresh || !hadLast || dt <= 0 || dt > 2 )
		{
			budget.Reset();
			return;
		}

		var full = FullSpeed( body );
		var allowed = full * (1.0 + Number( "slack" ) / 100.0) + Riding( body );
		if ( budget.Step( now, dt, moved, allowed, full, Number( "bank" ) ) )
		{
			var facts = new CAnticheatFacts()
				.Add( "over the allowance by (units)", Math.Round( budget.Overdraft ) )
				.Add( "allowed speed (units/s)", Math.Round( allowed ) )
				.Add( "full speed (units/s)", Math.Round( full ) )
				.Add( "banked (s)", Number( "bank" ) );
			FlagWith( player, $"moved {Math.Round( budget.Overdraft )} units more than {Math.Round( allowed )} units/s allows", facts.Json() );
			return;
		}

		var drift = Number( "drift" );
		if ( drift <= 0 || budget.Drift <= 1.0 + drift / 100.0 ) return;
		var ratio = budget.Drift;
		var seconds = budget.DriftSeconds;
		budget.DriftRead();
		var clock = new CAnticheatFacts()
			.Add( "ground over full speed", Math.Round( ratio * 1000.0 ) / 1000.0 )
			.Add( "seconds running", Math.Round( seconds ) )
			.Add( "full speed (units/s)", Math.Round( full ) );
		FlagWith( player, $"covered {Math.Round( (ratio - 1.0) * 100.0, 1 )} % more ground than full speed over {Math.Round( seconds )} s of running: their game clock runs fast", clock.Json() );
	}

	// Standing on something that moves (a prop being carried along, a platform): its speed adds to theirs
	static float Riding( GameObject body )
	{
		var at = body.WorldPosition;
		var trace = Game.ActiveScene.Trace.Ray( at + Vector3.Up * 4f, at + Vector3.Down * 16f ).IgnoreGameObjectHierarchy( body.Root ).Run();
		if ( !trace.Hit || trace.GameObject is null ) return 0f;
		var rigidbody = trace.GameObject.Components.GetInAncestorsOrSelf<Rigidbody>();
		return rigidbody is null ? 0f : rigidbody.Velocity.WithZ( 0 ).Length;
	}

	public override void Forget( Connection player )
	{
		var id = player.Id.ToString();
		_budgets.Remove( id );
		_lastAt.Remove( id );
		_lastPosition.Remove( id );
	}
}
