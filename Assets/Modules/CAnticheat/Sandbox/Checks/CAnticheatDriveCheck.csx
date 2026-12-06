/// <summary>
/// Prop driving: flying a driven prop (drive without physics), the player's own machine says where the prop is and the
/// host puts it there; and Sandbox's start-driving request doesn't check prop protection. This check flags driving a
/// prop the server's rules don't let the player select, and holds how far each flown prop moves against Sandbox's drive
/// speed (with sprint), so a game that drives others' props or speeds what it drives is caught. Blocking stops the drive.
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
	public override string Description() => "Driving a prop the server's rules don't let the player touch, or flying a driven prop faster than the server's drive speed (with sprint) allows. Blocking stops the drive.";
	public override string Blind() => "Speed while driving with physics (the server pushes the prop itself, at the speed it allows), and flying within the slack.";
	public override string Actions() => "log,block,kick,ban";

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
		if ( prop is null )
		{
			Forget( player );
			return;
		}

		var at = driven.WorldPosition;
		var started = !_driven.ContainsKey( id ) || _driven[id] != driven.Id;
		if ( started )
		{
			_driven[id] = driven.Id;
			_from[id] = at;
			_fromAt[id] = now;
			if ( !CAnticheatReach.MaySelect( driven.Root, player ) )
			{
				var propName = CAnticheatReach.Name( driven.Root );
				if ( FlagWith( player, $"drove {propName}, which the server's rules don't let them touch", new CAnticheatFacts().Text( "prop", propName ).Json() ) )
					StopDrive( driven, prop );
			}

			return;
		}

		// With physics the server pushes it at the drive speed it allows
		if ( prop.HasPhysics )
		{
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
		if ( FlagWith( player, $"flew {name} {Math.Round( moved )} units in {Math.Round( time, 1 )} s while driving it, the server's drive speed allows {Math.Round( allowed )}", facts.Json() ) )
			StopDrive( driven, prop );
	}

	static void StopDrive( GameObject driven, DrivenProp prop )
	{
		if ( !prop.HasPhysics ) driven.Tags.Remove( "noclip" );
		prop.Destroy();
		if ( driven.Network.Active ) driven.Network.Refresh();
	}

	public override void Forget( Connection player )
	{
		_driven.Remove( player.Id );
		_from.Remove( player.Id );
		_fromAt.Remove( player.Id );
	}
}
