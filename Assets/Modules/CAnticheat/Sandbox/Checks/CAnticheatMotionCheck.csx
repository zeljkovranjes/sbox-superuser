/// <summary>
/// Shared base of the Sandbox movement checks (teleport, speed, fly, fake lag); not a check itself (no id). Looks at
/// a few players each tick, tells its check when a player can move in ways walking can't, and why:
/// seated or driving (the host moves them), held by a physgun, just thrown by an explosion, or a new body (respawn).
/// Staff commands that may move players (bring, goto, send) are noted so a teleport right after one is forgiven.
/// </summary>
public class CAnticheatMotionCheck : CAnticheatCheck
{
	const int MostPlayers = 256;
	const double LaunchSeconds = 3;
	const double SeatSeconds = 1.5;
	const double HeldSeconds = 2;

	List<Player> _players = new List<Player>();
	HashSet<string> _held = new HashSet<string>();
	Dictionary<string, string> _bodies = new Dictionary<string, string>();
	Dictionary<string, double> _excusedUntil = new Dictionary<string, double>();
	int _cursor;
	double _staffAt = -100;

	/// <summary>
	/// One look at a player: <paramref name="body"/> is their Player's object; <paramref name="excused"/> when they may
	/// move in ways walking can't (see the class), <paramref name="fresh"/> on the first look at a new body.
	/// </summary>
	public virtual void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
	}

	/// <summary>Whether a staff member sent a command in the last <paramref name="seconds"/> (it may have moved someone).</summary>
	public virtual bool StaffActed( double now, double seconds ) => now - _staffAt <= seconds;

	public override void OnTick( int budget )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		var now = RealTime.Now;
		_players.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( _players.Count >= MostPlayers ) break;
			_players.Add( player );
		}

		if ( _players.Count == 0 ) return;
		Held( scene );
		for ( int n = 0; n < budget && n < _players.Count; n++ )
		{
			_cursor = (_cursor + 1) % _players.Count;
			var player = _players[_cursor];
			var owner = player.Network.Owner;
			if ( owner is null || owner.IsHost || !Watching( owner ) ) continue;
			var body = player.GameObject;
			var id = owner.Id.ToString();
			var bodyId = body.Id.ToString();
			var fresh = !_bodies.ContainsKey( id ) || _bodies[id] != bodyId;
			_bodies[id] = bodyId;
			Look( owner, body, now, Excused( id, player, now ), fresh );
		}
	}

	// The roots every physgun holds or pulls right now (once a tick, not once a player)
	void Held( Scene scene )
	{
		_held.Clear();
		foreach ( var gun in scene.GetAllComponents<Physgun>() )
		{
			var state = gun._state;
			if ( (state.Active || state.Pulling) && state.GameObject is not null && state.GameObject.IsValid() ) _held.Add( state.GameObject.Root.Id.ToString() );
		}
	}

	bool Excused( string id, Player player, double now )
	{
		// Seated: Sandbox parents a sitting player to the seat, so their body is no longer a root object
		var seated = player.GameObject.Root.Id.ToString() != player.GameObject.Id.ToString() || (player.Driving is not null && player.Driving.IsValid());
		var held = _held.Contains( player.GameObject.Root.Id.ToString() );
		if ( seated ) Excuse( id, now + SeatSeconds );
		if ( held ) Excuse( id, now + HeldSeconds );
		return seated || held || (_excusedUntil.ContainsKey( id ) && now < _excusedUntil[id]);
	}

	void Excuse( string id, double until )
	{
		if ( !_excusedUntil.ContainsKey( id ) || _excusedUntil[id] < until ) _excusedUntil[id] = until;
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

	// An explosion throws whoever it hits: their odd movement for a few seconds is the blast's
	public override void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		var info = e.DamageInfo;
		if ( info is null || !info.IsExplosion || e.Victim is null || !e.Victim.IsValid() ) return;
		var owner = e.Victim.Root.Network.Owner;
		if ( owner is not null ) Excuse( owner.Id.ToString(), RealTime.Now + LaunchSeconds );
	}

	public override void OnRequest( Connection player )
	{
		if ( IsStaff( player ) ) _staffAt = RealTime.Now;
	}

	public override void OnLeave( Connection player )
	{
		_bodies.Remove( player.Id.ToString() );
		_excusedUntil.Remove( player.Id.ToString() );
		Forget( player );
	}

	/// <summary>The player left: drop what the check kept about them.</summary>
	public virtual void Forget( Connection player )
	{
	}
}
