/// <summary>
/// Shared base of the Sandbox movement checks (teleport, speed, fly, fake lag, air jump); not a check itself (no id).
/// Looks at a few players each tick, tells its check when a player can move in ways walking can't, and why:
/// seated or driving (the host moves them), held by a physgun, just thrown by an explosion or put back by CAnticheat
/// (both kept in the player's history, so every movement check sees them), or a new body (respawn).
/// Staff commands that may move players (bring, goto, send) are noted so a teleport right after one is forgiven.
/// </summary>
public class CAnticheatMotionCheck : CAnticheatCheck
{
	const int MostPlayers = 256;
	const double LaunchSeconds = 3;
	const double SeatSeconds = 1.5;
	const double HeldSeconds = 2;

	// Public properties with private setters, made on first use: Breen refuses a base method writing a private field of a
	// derived instance, and base field initializers (see CAnticheatCheck). Its helpers are protected virtual: Breen refuses
	// a base method calling the base's private ones on a derived instance ("Call 'Held' is unavailable", VM 2026-12-06).

	/// <summary>The players this tick (reused).</summary>
	public List<Player> Players { get; private set; }

	/// <summary>The roots every physgun holds or pulls this tick.</summary>
	public HashSet<string> HeldRoots { get; private set; }

	/// <summary>Each player's body (connection id → object id), to tell a respawn.</summary>
	public Dictionary<string, string> Bodies { get; private set; }

	/// <summary>Until when each player is excused by this check's own look (seats, physgun holds).</summary>
	public Dictionary<string, double> ExcusedUntil { get; private set; }

	/// <summary>The next player to look at.</summary>
	public int Cursor { get; private set; }

	/// <summary>Whether a staff member sent a command since the check started, and when the last one came.</summary>
	public bool StaffSeen { get; private set; }
	public double StaffAt { get; private set; }

	protected virtual void Ready()
	{
		if ( Players is not null ) return;
		Players = new List<Player>();
		HeldRoots = new HashSet<string>();
		Bodies = new Dictionary<string, string>();
		ExcusedUntil = new Dictionary<string, double>();
	}

	/// <summary>
	/// One look at a player: <paramref name="body"/> is their Player's object; <paramref name="excused"/> when they may
	/// move in ways walking can't (see the class), <paramref name="fresh"/> on the first look at a new body.
	/// </summary>
	public virtual void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
	}

	/// <summary>Whether a staff member sent a command in the last <paramref name="seconds"/> (it may have moved someone).</summary>
	public virtual bool StaffActed( double now, double seconds ) => StaffSeen && now - StaffAt <= seconds;

	public override void OnTick( int budget )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		var now = RealTime.Now;
		Ready();
		Players.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( Players.Count >= MostPlayers ) break;
			Players.Add( player );
		}

		if ( Players.Count == 0 ) return;
		Held( scene );
		for ( int n = 0; n < budget && n < Players.Count; n++ )
		{
			Cursor = (Cursor + 1) % Players.Count;
			var player = Players[Cursor];
			var owner = player.Network.Owner;
			if ( owner is null || owner.IsHost || !Watching( owner ) ) continue;
			var body = player.GameObject;
			var id = owner.Id.ToString();
			var bodyId = body.Id.ToString();
			var fresh = !Bodies.ContainsKey( id ) || Bodies[id] != bodyId;
			Bodies[id] = bodyId;
			Look( owner, body, now, Excused( id, owner, player, now ), fresh );
		}
	}

	// The roots every physgun holds or pulls right now (once a tick, not once a player)
	protected virtual void Held( Scene scene )
	{
		HeldRoots.Clear();
		foreach ( var gun in scene.GetAllComponents<Physgun>() )
		{
			var state = gun._state;
			if ( (state.Active || state.Pulling) && state.GameObject is not null && state.GameObject.IsValid() ) HeldRoots.Add( state.GameObject.Root.Id.ToString() );
		}
	}

	protected virtual bool Excused( string id, Connection owner, Player player, double now )
	{
		// Seated: Sandbox parents a sitting player to the seat, so their body is no longer a root object
		var seated = player.GameObject.Root.Id.ToString() != player.GameObject.Id.ToString() || (player.Driving is not null && player.Driving.IsValid());
		var held = HeldRoots.Contains( player.GameObject.Root.Id.ToString() );
		if ( seated ) Excuse( id, now + SeatSeconds );
		if ( held ) Excuse( id, now + HeldSeconds );
		var history = History( owner ) as CAnticheatHistory;
		var shared = history is not null && now < history.ExcusedUntil;
		return seated || held || shared || (ExcusedUntil.ContainsKey( id ) && now < ExcusedUntil[id]);
	}

	protected virtual void Excuse( string id, double until )
	{
		Ready();
		if ( !ExcusedUntil.ContainsKey( id ) || ExcusedUntil[id] < until ) ExcusedUntil[id] = until;
	}

	/// <summary>Whether the player may fly through walls right now: noclip on, and Sandbox allows them noclip.</summary>
	public virtual bool NoclipAllowed( GameObject body )
	{
		var player = body.Components.Get<Player>();
		return player is not null && player.IsNoclipping && ServerSettings.CanNoclip( player.Network.Owner );
	}

	/// <summary>The speed the player's state allows across the ground (units/s): noclip's when they may noclip, else running.</summary>
	public virtual float FullSpeed( GameObject body )
	{
		var player = body.Components.Get<Player>();
		if ( player is null || player.Controller is null ) return 0f;
		if ( NoclipAllowed( body ) )
		{
			var noclip = body.Components.Get<NoclipMoveMode>( true );
			var run = noclip is null ? 600f : Math.Max( noclip.RunSpeed, noclip.WalkSpeed );
			return run * NoclipMoveMode.SpeedScale;
		}

		return Math.Max( player.Controller.RunSpeed, player.Controller.WalkSpeed );
	}

	// An explosion throws whoever it hits: their odd movement for a few seconds is the blast's (every movement check's)
	public override void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		var info = e.DamageInfo;
		if ( info is null || !info.IsExplosion || e.Victim is null || !e.Victim.IsValid() ) return;
		var owner = e.Victim.Root.Network.Owner;
		if ( owner is null ) return;
		var history = History( owner ) as CAnticheatHistory;
		if ( history is not null ) history.Excuse( RealTime.Now + LaunchSeconds );
	}

	/// <summary>On or by a ladder (Sandbox climbs anything tagged "ladder").</summary>
	public virtual bool OnLadder( Vector3 at )
	{
		var trace = Game.ActiveScene.Trace.Sphere( 40f, at + Vector3.Up * 36f, at + Vector3.Up * 36f ).WithTag( "ladder" ).Run();
		return trace.Hit || trace.StartedSolid;
	}

	/// <summary>In water (the engine swims in triggers tagged "water").</summary>
	public virtual bool InWater( Vector3 at )
	{
		var box = new BBox( new Vector3( -16f, -16f, 0f ), new Vector3( 16f, 16f, 64f ) );
		var trace = Game.ActiveScene.Trace.Box( box, at, at ).HitTriggers().WithTag( "water" ).Run();
		return trace.Hit || trace.StartedSolid;
	}

	public override void OnRequest( Connection player )
	{
		if ( !IsStaff( player ) ) return;
		StaffSeen = true;
		StaffAt = RealTime.Now;
	}

	public override void OnLeave( Connection player )
	{
		Ready();
		Bodies.Remove( player.Id.ToString() );
		ExcusedUntil.Remove( player.Id.ToString() );
		Forget( player );
	}

	/// <summary>The player left: drop what the check kept about them.</summary>
	public virtual void Forget( Connection player )
	{
	}
}
