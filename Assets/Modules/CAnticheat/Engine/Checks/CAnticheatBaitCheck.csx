/// <summary>
/// Bait player: a citizen model the host keeps under the floor a few steps in front of one watched player at a time,
/// sliding from side to side. It is under the world and see-through, with no collision, shadow or player component,
/// so nothing in Sandbox treats it as a player and an honest player never sees it; an ESP or aimbot reading the
/// scene's models does. Following it with the view while it slides (the eyes on its head and turning with it), or
/// firing at it, is what only those tools do. Off by default.
/// </summary>
public sealed class CAnticheatBaitCheck : CAnticheatCheck
{
	const string BaitModel = "models/citizen/citizen.vmdl";
	const float Ahead = 300f;
	const float Below = 110f;
	const float Sweep = 120f;
	const double SweepSeconds = 8;
	const float HeadHeight = 64f;
	const float FloorReach = 400f;
	const double Window = 10;
	const double TurnStep = 0.3;

	GameObject _bait;
	Connection _target;
	double _targetSince = -100;
	double _sweepAt = -100;
	Vector3 _anchorForward;
	bool _hasAnchor;
	float _lastPitch;
	float _lastYaw;
	bool _hasLast;
	CAnticheatRate _rate = new CAnticheatRate();
	List<Connection> _online = new List<Connection>();
	int _next;

	public override string Id() => "bait";
	public override string Title() => "Bait player";
	public override string Description() => "An invisible model under the floor in front of a player that only ESP and aimbots can see: following it with the view, or shooting at it, gives them away.";
	public override string Blind() => "Cheats that only show or aim at real players (by their player component), and aimbots that check what is visible.";
	public override string Actions() => "log,kick,ban";
	public override string DefaultAction() => "log";
	public override bool StartsOn() => false;

	public override void Define()
	{
		Setting( "rotate", "integer", "Seconds per player", "The bait follows one player this long, then the next.", 5, 600, "30", "30", "20", false );
		Setting( "lock", "number", "On the bait (degrees)", "The view within this angle of the bait's head counts as on it.", 0.5, 10, "2", "2.5", "3.5", true );
		Setting( "tracked", "integer", "Tracking samples in 10 s", "Moments (ten a second) the view is on the sliding bait and turning with it, in 10 seconds, before a flag.", 3, 100, "20", "12", "8", false );
		Setting( "shots", "integer", "Shots at the bait in 10 s", "Shots fired with the aim on the bait in 10 seconds before a flag.", 1, 20, "3", "2", "1", false );
	}

	public override void OnTick( int budget )
	{
		var scene = Game.ActiveScene;
		if ( scene is null || !Networking.IsActive ) return;
		var now = (double)RealTime.Now;
		if ( _target is null || !Watching( _target ) || now - _targetSince >= Number( "rotate" ) ) Pick( now );
		var controller = Controller( scene, _target );
		if ( controller is null || controller.Mode is Sandbox.Movement.SitMoveMode )
		{
			Hide();
			return;
		}

		// Judge against where the bait already sat (what the client actually saw), then slide it to its next spot
		if ( _hasAnchor && _bait is not null && _bait.IsValid() && !_bait.IsDestroyed ) Sample( controller, now );
		Place( scene, controller, now );
	}

	// The next watched player in turn (none: the bait goes away)
	void Pick( double now )
	{
		_online.Clear();
		foreach ( var connection in Connection.All )
			if ( Watching( connection ) ) _online.Add( connection );
		_targetSince = now;
		_hasAnchor = false;
		_hasLast = false;
		if ( _target is not null ) _rate.Forget( _target.Id.ToString() + "|track" );
		_target = _online.Count == 0 ? null : _online[_next++ % _online.Count];
	}

	// Under the floor in front of the player, sliding along a fixed line so tracking it doesn't spin it away
	bool Place( Scene scene, PlayerController controller, double now )
	{
		var facing = controller.EyeAngles.WithPitch( 0 ).ToRotation().Forward;
		if ( !_hasAnchor || Vector3.Dot( facing, _anchorForward ) < 0 )
		{
			_anchorForward = facing;
			_sweepAt = now;
			_hasAnchor = true;
			_hasLast = false;
		}

		var side = new Vector3( -_anchorForward.y, _anchorForward.x, 0 );
		var slide = (float)Math.Sin( (now - _sweepAt) * 2 * Math.PI / SweepSeconds ) * Sweep;
		var spot = controller.WorldPosition + _anchorForward * Ahead + side * slide + Vector3.Up * 32f;
		var floor = scene.Trace.Ray( spot, spot + Vector3.Down * FloorReach ).WithoutTags( "player", "trigger" ).Run();
		if ( !floor.Hit )
		{
			Hide();
			return false;
		}

		var bait = Bait( scene );
		if ( bait is null ) return false;
		bait.WorldPosition = floor.EndPosition + Vector3.Down * Below;
		bait.WorldRotation = Rotation.LookAt( -_anchorForward );
		var keeper = bait.Components.Get<CAnticheatBaitKeeper>();
		if ( keeper is not null ) keeper.MovedAt = now;
		return true;
	}

	// The view on the bait's head while turning with it: a tracking sample
	void Sample( PlayerController controller, double now )
	{
		var eyes = controller.EyePosition;
		var angles = controller.EyeAngles;
		var turned = _hasLast ? Math.Abs( Delta( angles.yaw, _lastYaw ) ) + Math.Abs( Delta( angles.pitch, _lastPitch ) ) : 0;
		_lastPitch = angles.pitch;
		_lastYaw = angles.yaw;
		_hasLast = true;
		if ( turned < TurnStep || Off( eyes, angles.ToRotation().Forward ) > Number( "lock" ) ) return;
		var tracked = _rate.Hit( _target.Id.ToString() + "|track", now, Window );
		if ( tracked < (int)Number( "tracked" ) ) return;
		var facts = new CAnticheatFacts()
			.Add( "tracking samples in 10 s", tracked )
			.Add( "view off the bait's head (degrees)", Math.Round( Off( eyes, angles.ToRotation().Forward ) * 10 ) / 10 )
			.Add( "bait under the floor (units)", Below )
			.Add( "following for (s)", Math.Round( now - _targetSince ) );
		FlagWith( _target, $"followed the hidden bait under the floor with their view ({tracked} samples in {Window} s)", facts.Json() );
		_rate.Forget( _target.Id.ToString() + "|track" );
	}

	public override void OnAttack( Connection player, BaseCombatWeapon weapon )
	{
		if ( player is null || player != _target || weapon is null || _bait is null || !_bait.IsValid() ) return;
		var ray = weapon.AimRay;
		var off = Off( ray.Position, ray.Forward );
		if ( off > Number( "lock" ) ) return;
		var shots = _rate.Hit( player.Id.ToString() + "|shot", RealTime.Now, Window );
		if ( shots < (int)Number( "shots" ) ) return;
		var facts = new CAnticheatFacts()
			.Add( "shots at the bait in 10 s", shots )
			.Add( "aim off the bait's head (degrees)", Math.Round( off * 10 ) / 10 )
			.Text( "weapon", WeaponKey( weapon.GameObject ) );
		FlagWith( player, $"fired at the hidden bait under the floor ({shots} shots in {Window} s)", facts.Json() );
		_rate.Forget( player.Id.ToString() + "|shot" );
	}

	// Degrees between a ray and the line to the bait's head
	double Off( Vector3 from, Vector3 forward )
	{
		if ( _bait is null || !_bait.IsValid() ) return 180;
		var to = (_bait.WorldPosition + Vector3.Up * HeadHeight - from).Normal;
		var cos = Math.Clamp( (double)Vector3.Dot( forward.Normal, to ), -1.0, 1.0 );
		return Math.Acos( cos ) * 180.0 / Math.PI;
	}

	static double Delta( float a, float b )
	{
		var step = Math.Abs( (double)a - b ) % 360.0;
		return step > 180 ? 360 - step : step;
	}

	static PlayerController Controller( Scene scene, Connection player )
	{
		if ( player is null ) return null;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
			if ( controller.GameObject.Network.Owner == player ) return controller;
		return null;
	}

	// The bait: made and networked when missing (a cleanup took it, or the first tick)
	GameObject Bait( Scene scene )
	{
		if ( _bait is not null && _bait.IsValid() && !_bait.IsDestroyed ) return _bait;
		var bait = scene.CreateObject( true );
		bait.Name = "Player";
		bait.Flags = bait.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( bait );
		var body = bait.Components.Create<SkinnedModelRenderer>();
		body.Model = Model.Load( BaitModel );
		body.Tint = Color.Transparent;
		body.RenderType = ModelRenderer.ShadowRenderType.Off;
		var keeper = bait.Components.Create<CAnticheatBaitKeeper>();
		keeper.Flags = keeper.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		keeper.MovedAt = RealTime.Now;
		bait.NetworkSpawn( true, null );
		_bait = bait;
		return bait;
	}

	void Hide()
	{
		if ( _bait is not null && _bait.IsValid() ) _bait.Destroy();
		_bait = null;
		_hasAnchor = false;
		_hasLast = false;
	}

	public override void OnLeave( Connection player )
	{
		_rate.Forget( player.Id.ToString() + "|track" );
		_rate.Forget( player.Id.ToString() + "|shot" );
		if ( player == _target ) _target = null;
	}

	public override void OnStop()
	{
		Hide();
	}
}
