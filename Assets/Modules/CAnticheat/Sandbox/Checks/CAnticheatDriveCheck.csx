/// <summary>
/// Prop driving: flying a driven prop (drive without physics), the player's own machine says where the prop is and the
/// host puts it there. This check holds how far each driven prop moves against Sandbox's drive speed (with sprint), so a
/// game that teleports or speeds what it drives is caught. Driving with physics is the host's own doing (it pushes the
/// prop at the speed it allows); driving while seated, without permission or of a held prop Sandbox already refuses.
/// </summary>
public sealed class CAnticheatDriveCheck : CAnticheatMotionCheck
{
	// The shortest stretch a speed is measured over (s)
	const double Window = 0.5;

	Dictionary<Guid, Guid> _driven = new Dictionary<Guid, Guid>();
	Dictionary<Guid, Vector3> _from = new Dictionary<Guid, Vector3>();
	Dictionary<Guid, double> _fromAt = new Dictionary<Guid, double>();

	public override string Id() => "drive";
	public override string Title() => "Prop driving";
	public override string Description() => "A prop flown with Drive moving faster than the server's drive speed (with sprint) allows: the player's game says where a flown prop is, and the server puts it there.";
	public override string Blind() => "Driving with physics (the server pushes the prop itself, at the speed it allows), and flying within the slack.";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "slack", "integer", "Speed slack (%)", "How much faster than the drive speed with sprint a flown prop may move.", 0, 400, "50", "25", "10", false );
		Setting( "margin", "integer", "Distance margin (units)", "Distance on top of the slack in each measured stretch, for the server easing the prop after the player's game.", 0, 1024, "128", "64", "32", true );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var id = player.Id;
		var owner = body.Components.Get<Player>();
		var driven = owner is null ? null : owner.Driving;
		var prop = driven is null || !driven.IsValid() ? null : driven.Components.Get<DrivenProp>();
		// With physics the server pushes it at the drive speed it allows
		if ( prop is null || prop.HasPhysics )
		{
			Forget( player );
			return;
		}

		var at = driven.WorldPosition;
		if ( !_driven.ContainsKey( id ) || _driven[id] != driven.Id )
		{
			_driven[id] = driven.Id;
			_from[id] = at;
			_fromAt[id] = now;
			return;
		}

		var time = now - _fromAt[id];
		if ( time < Window ) return;
		var moved = at.Distance( _from[id] );
		_from[id] = at;
		_fromAt[id] = now;
		var top = Player.DriveSpeed * Player.DriveSprintMultiplier;
		var allowed = top * time * (1.0 + Number( "slack" ) / 100.0) + Number( "margin" );
		if ( moved <= allowed ) return;
		var name = CAnticheatReach.Name( driven );
		var facts = new CAnticheatFacts()
			.Text( "prop", name )
			.Add( "moved (units)", Math.Round( moved ) )
			.Add( "in (s)", Math.Round( time, 2 ) )
			.Add( "allowed (units)", Math.Round( allowed ) )
			.Add( "drive speed with sprint (units/s)", Math.Round( top ) );
		FlagWith( player, $"flew {name} {Math.Round( moved )} units in {Math.Round( time, 1 )} s while driving it, the server's drive speed allows {Math.Round( allowed )}", facts.Json() );
	}

	public override void Forget( Connection player )
	{
		_driven.Remove( player.Id );
		_from.Remove( player.Id );
		_fromAt.Remove( player.Id );
	}
}
