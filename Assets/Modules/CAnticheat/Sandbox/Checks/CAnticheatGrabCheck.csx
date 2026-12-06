/// <summary>
/// Physgun and carry: a player's own machine decides what its physgun grabs (the host only asks the object whether it
/// may be moved, then moves it) and what its hand picks up (the host checks reach, sight and weight again and refuses).
/// This check judges each new hold where it starts: the grabbed point against the physgun's range and the map's walls,
/// a pickup against a hand's reach, the walls and the weight limit, and both against the server's rules (what the
/// player may touch, carrying turned off). Blocking stops the physgun moving what it grabbed that way.
/// </summary>
public sealed class CAnticheatGrabCheck : CAnticheatPropCheck
{
	const int MostAsks = 64;
	const int MostPlayers = 256;
	// A hold the host stops asking about for this long has ended (it asks every physics step)
	const double HoldGap = 0.5;
	const int MostCarries = 256;
	// Carries already going when carrying is turned off, or begun before players' games hear of it, are left alone
	const double OffGrace = 2;

	Dictionary<Guid, Guid> _holding = new Dictionary<Guid, Guid>();
	Dictionary<Guid, double> _holdSeen = new Dictionary<Guid, double>();
	Dictionary<Guid, Guid> _blocked = new Dictionary<Guid, Guid>();
	Dictionary<Guid, double> _blockedSeen = new Dictionary<Guid, double>();
	HashSet<Guid> _carryOff = new HashSet<Guid>();
	List<IPhysgunEvent.GrabEvent> _asks = new List<IPhysgunEvent.GrabEvent>();
	List<GameObject> _askRoots = new List<GameObject>();
	List<Connection> _askWho = new List<Connection>();
	List<PlayerCarryEvent> _carries = new List<PlayerCarryEvent>();
	List<GameObject> _carryRoots = new List<GameObject>();
	List<Guid> _gone = new List<Guid>();
	double _offAt = -1;

	public override string Id() => "grab";
	public override string Title() => "Physgun and carry";
	public override string Description() => "Physgun grabs and hand pickups the game can't make: beyond the physgun's range or a hand's reach, through the map's walls, heavier than a hand carries, while carrying is off, or of something the server's rules don't let the player touch. Blocking stops the physgun moving what it grabbed that way; Sandbox already refuses such pickups.";
	public override string Blind() => "Grabs within the slacks, grabs through props, doors and glass (only the map's walls count), grabs from the spawn menu's inspector cursor where its camera is unusual, and what a physgun does once it holds something (Throw speed and Ownership look at that).";

	public override void Define()
	{
		Setting( "range", "integer", "Physgun range slack (units)", "How far past the physgun's own range a grab may start.", 0, 2048, "512", "256", "128", false );
		Setting( "reach", "integer", "Hand reach slack (units)", "How far past a hand's reach a pickup may start: the server sees the player's eyes a moment late.", 16, 512, "160", "96", "64", false );
		Setting( "walls", "bool", "Walls stop grabs", "Flag grabs and pickups of something the map's walls hide from the player's eyes and camera.", 0, 0, "true", "true", "true", false );
		Setting( "walls.slack", "integer", "Wall slack (units)", "How far behind a wall's face the grabbed point may be, for corners and the late view of the player.", 0, 128, "48", "32", "16", true );
	}

	public override void Join( Component hook )
	{
		var props = hook as CAnticheatPropHook;
		if ( props is not null ) props.Grab = this;
	}

	/// <summary>The host checks a physgun's hold before moving it (every physics step): a new hold is judged where it starts.</summary>
	public void Holding( GameObject root, IPhysgunEvent.GrabEvent e )
	{
		var grabber = e.Grabber;
		if ( grabber is null || root is null || !Watching( grabber ) ) return;
		var id = grabber.Id;
		var now = RealTime.Now;
		if ( _blocked.ContainsKey( id ) && _blocked[id] == root.Id )
		{
			_blockedSeen[id] = now;
			e.Cancelled = true;
			return;
		}

		var same = _holding.ContainsKey( id ) && _holding[id] == root.Id && now - _holdSeen[id] < HoldGap;
		if ( !same && _holding.Count >= MostPlayers && !_holding.ContainsKey( id ) ) return;
		_holding[id] = root.Id;
		_holdSeen[id] = now;
		if ( !same ) Started( grabber, root, e, now );
	}

	void Started( Connection grabber, GameObject root, IPhysgunEvent.GrabEvent e, double now )
	{
		var gun = CAnticheatReach.PhysgunOf( grabber );
		var player = CAnticheatReach.PlayerOf( grabber );
		if ( gun is null || player is null ) return;
		var state = gun._state;
		if ( state.GameObject is null || !state.GameObject.IsValid() || state.GameObject.Root != root ) state = gun._stateHovered;
		if ( state.GameObject is null || !state.GameObject.IsValid() || state.GameObject.Root != root ) return;
		// Whether the server's rules refused it is known once every listener has answered (Settle)
		if ( _asks.Count < MostAsks )
		{
			_asks.Add( e );
			_askRoots.Add( root );
			_askWho.Add( grabber );
		}

		var point = state.EndPoint;
		var distance = player.EyeTransform.Position.Distance( point );
		var limit = gun.Range + (float)Number( "range" );
		var name = CAnticheatReach.Name( root );
		var facts = new CAnticheatFacts().Text( "object", name ).Add( "distance (units)", Math.Round( distance ) );
		string reason = null;
		if ( distance > limit )
		{
			facts.Add( "physgun range + slack (units)", Math.Round( limit ) );
			reason = $"grabbed {name} {Math.Round( distance )} units away with the physgun, beyond its reach of {Math.Round( limit )}";
		}
		else if ( Number( "walls" ) >= 0.5 && !Visible( player, point, state.Body, root, (float)Number( "walls.slack" ) ) )
		{
			var wall = CAnticheatReach.Wall( player, point, root );
			facts.Text( "wall", wall );
			reason = $"grabbed {name} with the physgun through a wall ({wall})";
		}

		if ( reason is null ) return;
		if ( !FlagWith( grabber, reason, facts.Json() ) ) return;
		_blocked[grabber.Id] = root.Id;
		_blockedSeen[grabber.Id] = now;
		e.Cancelled = true;
	}

	static bool Visible( Player player, Vector3 point, Rigidbody body, GameObject root, float slack )
	{
		if ( CAnticheatReach.Sees( player, point, root, slack ) ) return true;
		return body is not null && body.IsValid() && CAnticheatReach.Sees( player, body.FindClosestPoint( player.EyeTransform.Position ), root, slack );
	}

	/// <summary>The host checks a hand pickup before moving the object (once, at the pickup): judged in <see cref="Settle"/>.</summary>
	public void Carrying( GameObject root, PlayerCarryEvent e )
	{
		if ( _carries.Count >= MostAsks || e.Player is null || !Watching( e.Player.Network.Owner ) ) return;
		_carries.Add( e );
		_carryRoots.Add( root );
	}

	/// <summary>Once a physics step (<see cref="CAnticheatPropHook"/>): the holds and pickups noted since, now every listener has answered.</summary>
	public void Settle()
	{
		for ( int i = 0; i < _asks.Count; i++ ) Refused( _asks[i], _askRoots[i], _askWho[i] );
		_asks.Clear();
		_askRoots.Clear();
		_askWho.Clear();
		for ( int i = 0; i < _carries.Count; i++ ) Pickup( _carries[i], _carryRoots[i] );
		_carries.Clear();
		_carryRoots.Clear();
	}

	// A new hold the server's rules refused: the player's game refuses the same grab itself, so it never starts one
	void Refused( IPhysgunEvent.GrabEvent e, GameObject root, Connection grabber )
	{
		if ( !e.Cancelled || root is null || !root.IsValid() || !Watching( grabber ) ) return;
		if ( _blocked.ContainsKey( grabber.Id ) && _blocked[grabber.Id] == root.Id ) return;
		// CAnticheat's own "held props aren't floors" refuses, on the host alone, a grab of what the grabber stands on
		var player = CAnticheatReach.PlayerOf( grabber );
		if ( player is null || CAnticheatReach.Underfoot( player ) == root ) return;
		var name = CAnticheatReach.Name( root );
		FlagWith( grabber, $"grabbed {name} with the physgun, which the server's rules don't let them touch", new CAnticheatFacts().Text( "object", name ).Json() );
	}

	void Pickup( PlayerCarryEvent e, GameObject root )
	{
		var player = e.Player;
		var who = player is null ? null : player.Network.Owner;
		var body = e.Body;
		if ( who is null || body is null || !body.IsValid() || root is null || !root.IsValid() || !Watching( who ) ) return;
		var name = CAnticheatReach.Name( root );
		var facts = new CAnticheatFacts().Text( "object", name );
		var reason = PickupReason( e, player, body, root, name, facts );
		if ( reason is not null ) FlagWith( who, reason, facts.Json() );
	}

	string PickupReason( PlayerCarryEvent e, Player player, Rigidbody body, GameObject root, string name, CAnticheatFacts facts )
	{
		if ( e.Cancelled ) return $"picked up {name}, which the server's rules don't let them touch";
		if ( e.Mass > e.MaxMass + 0.01f )
		{
			facts.Add( "mass (kg)", Math.Round( e.Mass ) ).Add( "most a hand carries (kg)", Math.Round( e.MaxMass ) );
			return $"picked up {name} weighing {Math.Round( e.Mass )} kg, the most a hand carries is {Math.Round( e.MaxMass )} kg";
		}

		var eye = player.EyeTransform.Position;
		var closest = body.FindClosestPoint( eye );
		var distance = eye.Distance( closest );
		var limit = (player.Controller is null ? 0f : player.Controller.ReachLength) + (float)Number( "reach" );
		facts.Add( "distance (units)", Math.Round( distance ) );
		if ( distance > limit )
		{
			facts.Add( "reach + slack (units)", Math.Round( limit ) );
			return $"picked up {name} {Math.Round( distance )} units away, beyond a hand's reach of {Math.Round( limit )}";
		}

		if ( Number( "walls" ) < 0.5 || CAnticheatReach.Sees( player, closest, root, (float)Number( "walls.slack" ) ) ) return null;
		var wall = CAnticheatReach.Wall( player, closest, root );
		facts.Text( "wall", wall );
		return $"picked up {name} through a wall ({wall})";
	}

	public override void Scan( int budget )
	{
		var now = RealTime.Now;
		Expire( _holdSeen, _holding, now, HoldGap * 4 );
		Expire( _blockedSeen, _blocked, now, HoldGap );
		if ( PlayerCarry.AllowCarry )
		{
			_carryOff.Clear();
			_offAt = -1;
			return;
		}

		if ( _offAt < 0 ) _offAt = now;
		var grace = now - _offAt < OffGrace;
		// Carrying turned off: the player's game doesn't pick anything up, so a carry begun since was picked up anyway
		var seen = 0;
		foreach ( var carry in Game.ActiveScene.GetAllComponents<PlayerCarry>() )
		{
			if ( ++seen > MostCarries ) return;
			var who = carry.Network.Owner;
			if ( who is null ) continue;
			if ( !carry.IsCarrying )
			{
				_carryOff.Remove( who.Id );
				continue;
			}

			if ( _carryOff.Contains( who.Id ) || !Watching( who ) ) continue;
			_carryOff.Add( who.Id );
			if ( grace ) continue;
			var name = CAnticheatReach.Name( carry.Held );
			FlagWith( who, $"carried {name} while carrying is turned off", new CAnticheatFacts().Text( "object", name ).Json() );
		}
	}

	// Drops the players whose entry wasn't refreshed for a while
	void Expire( Dictionary<Guid, double> seen, Dictionary<Guid, Guid> values, double now, double seconds )
	{
		_gone.Clear();
		foreach ( var pair in seen )
			if ( now - pair.Value > seconds ) _gone.Add( pair.Key );
		for ( int i = 0; i < _gone.Count; i++ )
		{
			seen.Remove( _gone[i] );
			values.Remove( _gone[i] );
		}
	}

	public override void OnLeave( Connection player )
	{
		_holding.Remove( player.Id );
		_holdSeen.Remove( player.Id );
		_blocked.Remove( player.Id );
		_blockedSeen.Remove( player.Id );
		_carryOff.Remove( player.Id );
	}
}
