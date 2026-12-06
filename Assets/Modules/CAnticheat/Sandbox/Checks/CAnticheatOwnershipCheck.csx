/// <summary>
/// Ownership: what a player's tools do to props is decided by their own machine and carried out by the host. A physgun
/// launches, freezes and unfreezes whatever body the player's game names (the host only asks the object whether that
/// player may), and a toolgun names its targets in its request (Sandbox's tool event doesn't say which). Prop
/// protection refuses others' props where the player picks them, on their own machine, so a modified game can still
/// send the request. This check flags physgun acts on something the player neither holds nor aims at (out of reach,
/// behind the map's walls, or refused by the server's rules), tool results bound to props the player may not select
/// (welds, ropes, thrusters on them), and the remover deleting such a prop. Physgun holds are Physgun and carry's (one
/// flag for one act). Blocking refuses the physgun act and removes what the tool made.
/// </summary>
public sealed class CAnticheatOwnershipCheck : CAnticheatPropCheck
{
	const int MostPlayers = 256;
	const int MostAsks = 64;
	const int MostCreated = 32;
	const int MostJoints = 8;
	const int MostOwned = 4096;
	const float ToolReach = 4096f;
	// A launch or freeze this soon after the physgun last held the object is the end of that hold
	const double HeldSeconds = 1;
	// What a physgun request's asks (one request, one frame) turned out to be
	const int Normal = 0;
	const int Open = 1;
	const int Blocked = 2;

	Dictionary<Guid, double> _burstAt = new Dictionary<Guid, double>();
	Dictionary<Guid, int> _burstKind = new Dictionary<Guid, int>();
	List<IPhysgunEvent.GrabEvent> _asks = new List<IPhysgunEvent.GrabEvent>();
	List<Connection> _askWho = new List<Connection>();
	List<GameObject> _askRoots = new List<GameObject>();
	Dictionary<Guid, bool> _allowed = new Dictionary<Guid, bool>();
	Dictionary<Guid, GameObject> _refusedRoot = new Dictionary<Guid, GameObject>();
	Dictionary<Guid, Connection> _refusedWho = new Dictionary<Guid, Connection>();
	HashSet<Guid> _alreadyGone = new HashSet<Guid>();
	CAnticheatRate _aimed = new CAnticheatRate();
	Connection _toolWho;
	GameObject _toolAim;
	bool _toolAimRefused;
	public override string Id() => "ownership";
	public override string Title() => "Ownership";
	public override string Description() => "Acting on props the player can't reach or may not touch: physgun launches, freezes and unfreezes of something they neither hold nor aim at (out of reach, behind a wall, or refused by the server's rules); welds, ropes and other tool results on props they may not select; the remover deleting such a prop. Blocking refuses the physgun act and removes what the tool made.";
	public override string Blind() => "Tool changes that leave nothing behind (colour, material, size): the server isn't told which prop a tool acted on, so these are only noted when the player aims at a prop they may not touch; anything done to props the server's rules allow, and inspector edits.";

	public override void Define()
	{
		Setting( "reach", "integer", "Physgun range slack (units)", "How far past the physgun's range something it acts on without holding or aiming at it may be.", 0, 2048, "512", "256", "128", false );
		Setting( "walls.slack", "integer", "Wall slack (units)", "How far behind a wall's face a prop the physgun acts on may be.", 0, 128, "48", "32", "16", true );
		Setting( "aimed", "integer", "Tool uses aimed at others' props", "Tool uses while aiming at a prop the player may not touch, in the window below, before a note for review (never an action: the server doesn't know a tool's target).", 1, 50, "5", "3", "2", false );
		Setting( "aimed.window", "integer", "Aimed tool window (s)", "The time over which those tool uses are counted.", 10, 600, "60", "60", "120", true );
	}

	public override void Join( Component hook )
	{
		var props = hook as CAnticheatPropHook;
		if ( props is not null ) props.Ownership = this;
	}

	/// <summary>A physgun launch, freeze or unfreeze the player's machine asked for: judged on the first object the request names.</summary>
	public void Acting( GameObject root, IPhysgunEvent.GrabEvent e )
	{
		var grabber = e.Grabber;
		if ( grabber is null || root is null || !Watching( grabber ) ) return;
		var id = grabber.Id;
		var frame = (double)Time.Now;
		if ( _burstAt.ContainsKey( id ) && _burstAt[id] == frame )
		{
			var kind = _burstKind[id];
			if ( kind == Blocked ) e.Cancelled = true;
			else if ( kind == Open ) Keep( e, grabber, root );
			return;
		}

		if ( !_burstAt.ContainsKey( id ) && _burstAt.Count >= MostPlayers ) return;
		_burstAt[id] = frame;
		var gun = CAnticheatReach.PhysgunOf( grabber );
		// What the physgun holds or aims at, or held a moment ago (an unfreeze also reaches what that is welded to)
		_burstKind[id] = Normal;
		var props = Hook as CAnticheatPropHook;
		if ( gun is null || CAnticheatReach.Holds( gun, root ) || (props is not null && props.HeldLately( grabber, root, HeldSeconds )) ) return;
		_burstKind[id] = Open;
		Keep( e, grabber, root );
		var facts = new CAnticheatFacts();
		var reason = Remote( grabber, gun, root, facts );
		if ( reason is null || !FlagWith( grabber, reason, facts.Json() ) ) return;
		_burstKind[id] = Blocked;
		e.Cancelled = true;
	}

	string Remote( Connection grabber, Physgun gun, GameObject root, CAnticheatFacts facts )
	{
		var player = CAnticheatReach.PlayerOf( grabber );
		if ( player is null ) return null;
		var body = root.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
		var eye = player.EyeTransform.Position;
		var point = body is null ? root.WorldPosition : body.FindClosestPoint( eye );
		var distance = eye.Distance( point );
		var limit = gun.Range + (float)Number( "reach" );
		var name = CAnticheatReach.Name( root );
		facts.Text( "object", name ).Add( "distance (units)", Math.Round( distance ) );
		if ( distance > limit )
		{
			facts.Add( "physgun range + slack (units)", Math.Round( limit ) );
			return $"used the physgun on {name} {Math.Round( distance )} units away without holding or aiming at it, beyond its reach of {Math.Round( limit )}";
		}

		if ( CAnticheatReach.Sees( player, point, root, (float)Number( "walls.slack" ) ) ) return null;
		var wall = CAnticheatReach.Wall( player, point, root );
		facts.Text( "wall", wall );
		return $"used the physgun on {name} behind a wall ({wall}) without holding or aiming at it";
	}

	void Keep( IPhysgunEvent.GrabEvent e, Connection grabber, GameObject root )
	{
		if ( _asks.Count >= MostAsks ) return;
		_asks.Add( e );
		_askWho.Add( grabber );
		_askRoots.Add( root );
	}

	/// <summary>Once a physics step: a standalone physgun request whose every ask the server's rules refused acted only on what the player may not touch.</summary>
	public void Settle()
	{
		if ( _asks.Count == 0 ) return;
		for ( int i = 0; i < _asks.Count; i++ )
		{
			var id = _askWho[i].Id;
			if ( _burstKind.ContainsKey( id ) && _burstKind[id] == Blocked ) continue;
			if ( !_asks[i].Cancelled ) _allowed[id] = true;
			else if ( !_allowed.ContainsKey( id ) )
			{
				_allowed[id] = false;
				_refusedRoot[id] = _askRoots[i];
				_refusedWho[id] = _askWho[i];
			}
		}

		foreach ( var id in _refusedWho.Keys )
		{
			if ( _allowed[id] ) continue;
			var name = CAnticheatReach.Name( _refusedRoot[id] );
			FlagWith( _refusedWho[id], $"used the physgun on {name}, which the server's rules don't let them touch", new CAnticheatFacts().Text( "object", name ).Json() );
		}

		_asks.Clear();
		_askWho.Clear();
		_askRoots.Clear();
		_allowed.Clear();
		_refusedRoot.Clear();
		_refusedWho.Clear();
	}

	/// <summary>A tool action starts on the host (inside the player's request): what the player aims at, as the host sees it.</summary>
	public void Tooling( IToolActionEvents.ActionData e )
	{
		_toolWho = null;
		_toolAim = null;
		_toolAimRefused = false;
		_alreadyGone.Clear();
		var who = e.Player;
		var player = CAnticheatReach.PlayerOf( who );
		if ( player is null || !Watching( who ) ) return;
		_toolWho = who;
		if ( e.Tool is RemoverTool ) NoteDestroyed( player.Scene );
		var eye = player.EyeTransform;
		var hit = player.Scene.Trace.Ray( eye.Position, eye.Position + eye.Forward * ToolReach )
			.IgnoreGameObjectHierarchy( player.GameObject.Root )
			.WithoutTags( "player", "trigger" )
			.Run();
		if ( !hit.Hit || hit.GameObject is null ) return;
		var root = hit.GameObject.Root;
		if ( root.Tags.Has( "world" ) || root.Components.Get<Player>() is not null ) return;
		_toolAim = root;
		_toolAimRefused = !CAnticheatReach.MaySelect( root, who );
		if ( !_toolAimRefused ) return;
		var window = Number( "aimed.window" );
		var count = _aimed.Hit( who.Id.ToString(), RealTime.Now, window );
		if ( count < Number( "aimed" ) ) return;
		var tool = e.Tool is null ? "toolgun" : e.Tool.Name;
		var facts = new CAnticheatFacts().Text( "tool", tool ).Text( "aimed at", CAnticheatReach.Name( root ) ).Add( "uses", count ).Add( "in (s)", window );
		Note( who, $"used the {tool} {count} times in {window} s while aiming at props the server's rules don't let them touch", facts.Json() );
	}

	/// <summary>A tool action finished: what it made must not be bound to props the player may not select, and the remover must not have deleted one.</summary>
	public void Tooled( IToolActionEvents.PostActionData e )
	{
		var who = e.Player;
		var aim = _toolAim;
		var aimRefused = _toolAimRefused;
		var started = _toolWho is not null && who is not null && _toolWho.Id == who.Id;
		_toolWho = null;
		_toolAim = null;
		_toolAimRefused = false;
		if ( !started || !Watching( who ) ) return;
		var tool = e.Tool is null ? "toolgun" : e.Tool.Name;
		var created = e.CreatedObjects;
		var refused = created is null ? null : BoundRefused( created, who );
		if ( refused is not null )
		{
			var name = CAnticheatReach.Name( refused );
			var facts = new CAnticheatFacts().Text( "tool", tool ).Text( "object", name ).Add( "objects made", created.Count );
			if ( !FlagWith( who, $"used the {tool} on {name}, which the server's rules don't let them touch", facts.Json() ) ) return;
			for ( int i = 0; i < created.Count && i < MostCreated; i++ )
				if ( created[i] is not null && created[i].IsValid() ) created[i].Destroy();
			return;
		}

		if ( !(e.Tool is RemoverTool) ) return;
		var target = aimRefused && aim is not null && aim.IsDestroyed ? aim : NewlyRemoved( who );
		_alreadyGone.Clear();
		if ( target is null ) return;
		var removed = CAnticheatReach.Name( target );
		FlagWith( who, $"removed {removed} with the remover, which the server's rules don't let them touch", new CAnticheatFacts().Text( "object", removed ).Json() );
	}

	void NoteDestroyed( Scene scene )
	{
		var seen = 0;
		foreach ( var own in scene.GetAllComponents<Ownable>() )
		{
			if ( ++seen > MostOwned ) return;
			var root = own.GameObject.Root;
			if ( root.IsDestroyed ) _alreadyGone.Add( root.Id );
		}
	}

	GameObject NewlyRemoved( Connection who )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return null;
		var seen = 0;
		foreach ( var own in scene.GetAllComponents<Ownable>() )
		{
			if ( ++seen > MostOwned ) return null;
			var root = own.GameObject.Root;
			if ( !root.IsDestroyed || _alreadyGone.Contains( root.Id ) ) continue;
			if ( !root.Tags.Has( "world" ) && root.Components.Get<Player>() is null && !CAnticheatReach.MaySelect( root, who ) ) return root;
		}

		return null;
	}

	// The first prop a tool's results are bound to (parented to, or jointed to) that the player may not select
	GameObject BoundRefused( List<GameObject> created, Connection who )
	{
		for ( int i = 0; i < created.Count && i < MostCreated; i++ )
		{
			var made = created[i];
			if ( made is null || !made.IsValid() ) continue;
			if ( made.Root != made && Refuses( made.Root, created, who ) ) return made.Root;
			var joints = 0;
			foreach ( var joint in made.Components.GetAll<Joint>( FindMode.EverythingInSelfAndDescendants ) )
			{
				if ( ++joints > MostJoints ) break;
				var other = joint.Body;
				if ( other is not null && other.IsValid() && Refuses( other.Root, created, who ) ) return other.Root;
			}
		}

		return null;
	}

	bool Refuses( GameObject root, List<GameObject> created, Connection who )
	{
		if ( root.Tags.Has( "world" ) || root.Components.Get<Player>() is not null ) return false;
		for ( int i = 0; i < created.Count && i < MostCreated; i++ )
			if ( created[i] == root ) return false;
		return !CAnticheatReach.MaySelect( root, who );
	}

	public override void OnLeave( Connection player )
	{
		_burstAt.Remove( player.Id );
		_burstKind.Remove( player.Id );
		_aimed.Forget( player.Id.ToString() );
		var props = Hook as CAnticheatPropHook;
		if ( props is not null ) props.Forget( player );
	}
}
