/// <summary>
/// Prop protection's networked object, spawned by the module on the host. On the host it holds the state and hears
/// Sandbox's spawn, tool and damage events; on every machine it hooks props (see <see cref="SuperuserPropProtectionHook"/>)
/// and adds buddy options to Sandbox's context menu. A component, so it survives scripts republishing.
/// </summary>
public sealed class SuperuserPropProtectionNet : Component, Global.ISpawnEvents, IToolActionEvents, Component.IDamageable.IEvents, IContextMenuEvent
{
	public const int GuardPhysgun = 1;
	public const int GuardToolgun = 2;
	public const int GuardCarry = 4;

	/// <summary>"actor&gt;owner" Steam ID pairs: online players who may touch another online player's props.</summary>
	[Sync( SyncFlags.FromHost )] public string Allowed { get; set; } = "";

	/// <summary>"owner&gt;buddy" Steam ID pairs of online players.</summary>
	[Sync( SyncFlags.FromHost )] public string Buddies { get; set; } = "";

	/// <summary>Which grabs every machine refuses itself (<see cref="GuardPhysgun"/>, …); 0 while the module is off.</summary>
	[Sync( SyncFlags.FromHost )] public int Guards { get; set; }

	/// <summary>"root id&gt;owner Steam ID" of props whose owner left (Sandbox no longer names an owner for them).</summary>
	[Sync( SyncFlags.FromHost )] public string Departed { get; set; } = "";

	SuperuserPropProtectionState _state;
	SuperuserPropProtectionHooks _hooks = new SuperuserPropProtectionHooks();
	Dictionary<string, string> _departedOwners = new Dictionary<string, string>();
	string _departedRead = "";

	/// <summary>The host's state (null elsewhere).</summary>
	public SuperuserPropProtectionState State => _state;

	public bool IsRunning => _state is not null && _state.Running;

	/// <summary>The module's object in a scene (one queued for destroy doesn't count).</summary>
	public static SuperuserPropProtectionNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserPropProtectionNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	public void Begin( SuperuserPropProtectionBuddies buddies, string buddiesProblem )
	{
		_state ??= new SuperuserPropProtectionState();
		_state.Begin( buddies, buddiesProblem );
	}

	public void End()
	{
		if ( _state is not null ) _state.End();
		Publish( "", "", 0, "" );
	}

	public void Publish( string allowed, string buddies, int guards, string departed )
	{
		if ( Allowed != allowed ) Allowed = allowed;
		if ( Buddies != buddies ) Buddies = buddies;
		if ( Guards != guards ) Guards = guards;
		if ( Departed != departed ) Departed = departed;
	}

	protected override void OnUpdate()
	{
		_hooks.Step( Scene, _state, IsRunning || Guards != 0 );
		if ( IsRunning ) _state.Update( this );
	}

	// ---- Decisions (any machine)

	/// <summary>Whether this player may touch the object in this way: the host's state there, the published pairs elsewhere.</summary>
	public bool MayTouch( Connection actor, GameObject target, int guard )
	{
		if ( target is null ) return true;
		var root = target.Root;
		if ( IsRunning )
		{
			var settings = _state.Settings;
			var on = guard == GuardPhysgun ? settings.GuardPhysgun : guard == GuardToolgun ? settings.GuardToolgun : settings.GuardCarry;
			return !on || _state.MayTouch( actor, _state.Props.Get( root ) );
		}

		if ( (Guards & guard) == 0 || actor is null ) return true;
		var ownable = root.Components.Get<Ownable>();
		var owner = ownable is null ? null : ownable.Owner;
		var ownerId = owner is null ? DepartedOwner( root ) : owner.SteamId.ToString();
		if ( ownerId is null ) return true;
		var actorId = actor.SteamId.ToString();
		return actorId == ownerId || SuperuserPropProtectionRules.Holds( Allowed, actorId, ownerId );
	}

	// The Steam ID of a departed owner of this root, from the published list (read again only when it changed)
	string DepartedOwner( GameObject root )
	{
		var text = Departed ?? "";
		if ( text == "" ) return null;
		if ( text != _departedRead )
		{
			_departedRead = text;
			_departedOwners.Clear();
			var count = 0;
			foreach ( var pair in text.Split( ',' ) )
			{
				if ( ++count > SuperuserPropProtectionRules.MaximumDeparted ) break;
				var at = pair.IndexOf( '>' );
				if ( at > 0 ) _departedOwners[pair.Substring( 0, at )] = pair.Substring( at + 1 );
			}
		}

		var id = root.Id.ToString();
		return _departedOwners.ContainsKey( id ) ? _departedOwners[id] : null;
	}

	public void Handled( GameObject root, bool held )
	{
		if ( IsRunning ) _state.Handled( root, held );
	}

	// ---- Sandbox's events (scene-wide; the spawn, tool and damage ones run on the host)

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		if ( IsRunning && !e.Cancelled ) _state.Spawning( e );
	}

	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( IsRunning ) _state.Spawned( e );
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( IsRunning && !e.Cancelled ) _state.Tooling( e );
	}

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( IsRunning && !e.Cancelled ) _state.Damaging( e );
	}

	// Right-clicking a player offers to add or remove them as a buddy; right-clicking someone's prop names its owner
	public void PopulateContextMenu( IContextMenuEvent.Event e )
	{
		var target = e.Target;
		var local = Connection.Local;
		if ( Guards == 0 || !target.IsValid() || local is null ) return;
		var localId = local.SteamId.ToString();
		var player = target.Components.Get<Player>();
		if ( player is not null )
		{
			var other = player.Network.Owner;
			if ( other is null ) return;
			var otherId = other.SteamId.ToString();
			if ( otherId == localId ) return;
			var buddy = SuperuserPropProtectionRules.Holds( Buddies, localId, otherId );
			var line = (buddy ? "unbuddy " : "buddy ") + otherId;
			e.AddOption( buddy ? "person_remove" : "person_add", buddy ? "Remove buddy" : "Add buddy", () => Superuser.Run( local, line ), 250, true );
			return;
		}

		var ownable = target.Components.Get<Ownable>();
		var owner = ownable is null ? null : ownable.Owner;
		if ( owner is not null && owner.SteamId.ToString() != localId ) e.AddOption( "person", "Owner: " + owner.DisplayName, null, 900, false );
	}
}
