/// <summary>
/// Prop protection on the host: who may touch whose props (the owner, their buddies, and ranks above the owner with
/// propprotection.bypass), block-lists per rank, prop-kill and spawn-inside-player guards, and removing the props of
/// players who left. Lives in <see cref="SuperuserPropProtectionNet"/>, which survives scripts republishing.
/// </summary>
public sealed class SuperuserPropProtectionState
{
	public const string Bypass = "propprotection.bypass";
	const float PassSeconds = 0.25f;
	const float DepartureSeconds = 1f;
	const float AimSeconds = 0.1f;
	const float AimDistance = 8192f;
	const float NoticeSeconds = 3f;
	const int MaximumNoticed = 256;
	const int MaximumSpawned = 1024;
	const int MaximumPlayers = 128;

	float _passedAt = -100f;
	float _departedAt = -100f;
	float _aimedAt = -100f;
	bool _shielding;
	SuperuserPropProtectionRules _rules = new SuperuserPropProtectionRules();
	List<SuperuserPropProtectionProp> _passing = new List<SuperuserPropProtectionProp>();
	List<BBox> _bodies = new List<BBox>();
	Dictionary<string, float> _noticedAt = new Dictionary<string, float>();
	HashSet<string> _owners = new HashSet<string>();

	public bool Running { get; private set; }
	public SuperuserPropProtectionSettings Settings { get; private set; } = new SuperuserPropProtectionSettings();
	public SuperuserPropProtectionProps Props { get; private set; } = new SuperuserPropProtectionProps();
	public SuperuserPropProtectionBuddies Buddies { get; private set; } = new SuperuserPropProtectionBuddies();
	public SuperuserPropProtectionDepartures Departures { get; private set; } = new SuperuserPropProtectionDepartures();

	public static long Now() => SuperuserUtc.Seconds( DateTime.UtcNow );

	/// <summary>Why the saved buddy list couldn't be read (buddies can't change then, so it isn't overwritten); null when fine.</summary>
	public string BuddiesProblem { get; private set; }

	public void Begin( SuperuserPropProtectionBuddies buddies, string buddiesProblem )
	{
		Buddies = buddies;
		BuddiesProblem = buddiesProblem;
		Settings.Read();
		Running = true;
		NoteAbsentOwners();
	}

	/// <summary>The module stopped: every prop gets its health back and loses our tags; ownership is kept for a restart.</summary>
	public void End()
	{
		Running = false;
		_shielding = false;
		Props.ReleaseAll();
	}

	public void Update( SuperuserPropProtectionNet net )
	{
		if ( !Running ) return;
		var scene = net.Scene;
		StepShields();
		if ( RealTime.Now - _passedAt >= PassSeconds )
		{
			_passedAt = RealTime.Now;
			StepPassing( scene );
		}

		if ( RealTime.Now - _aimedAt >= AimSeconds )
		{
			_aimedAt = RealTime.Now;
			StepAims( scene );
		}

		if ( RealTime.Now - _departedAt >= DepartureSeconds )
		{
			_departedAt = RealTime.Now;
			CleanDeparted();
		}

		_rules.Sweep( this, net );
	}

	// ---- Who may touch what

	/// <summary>Whether the player may physgun, carry, tool or damage this object.</summary>
	public bool MayTouch( Connection actor, SuperuserPropProtectionProp record )
	{
		if ( record is null || !record.IsOwned ) return true;
		if ( actor is null ) return false;
		var id = actor.SteamId.ToString();
		return id == record.Owner || Buddies.Has( record.Owner, id ) || MayBypass( actor, record.Owner );
	}

	/// <summary>Whether the player outranks the owner (per the immunity rules) and holds propprotection.bypass.</summary>
	public bool MayBypass( Connection actor, string owner ) => Superuser.MayAct( actor, Bypass, owner );

	/// <summary>Whether whoever is behind this attacker (a player, or the owner of a thrown prop) may damage the prop.</summary>
	public bool MayDamage( GameObject attacker, SuperuserPropProtectionProp record )
	{
		var root = attacker.Root;
		var player = root.Components.Get<Player>();
		if ( player is not null ) return MayTouch( player.Network.Owner, record );
		var thrown = Props.Get( root );
		if ( thrown is null || !thrown.IsOwned ) return false;
		if ( thrown.Owner == record.Owner ) return true;
		var thrower = Online( thrown.Owner );
		return thrower is not null && MayTouch( thrower, record );
	}

	// ---- Ownership

	/// <summary>Records an object as this player's (and shields it when damage protection is on).</summary>
	public SuperuserPropProtectionProp Own( GameObject root, Connection owner )
	{
		var record = Props.Ensure( root );
		if ( record is null ) return null;
		var id = owner.SteamId.ToString();
		if ( record.Owner != id )
		{
			record.Owner = id;
			record.OwnerName = owner.DisplayName;
		}

		if ( Settings.GuardDamage ) Props.Shield( record );
		return record;
	}

	/// <summary>A player finished joining: back within the grace period, their props are theirs again (Sandbox's ownership too, which forgot them when they left).</summary>
	public void Joined( Connection player )
	{
		var id = player.SteamId.ToString();
		if ( !Departures.IsAway( id ) ) return;
		Departures.Returned( id );
		foreach ( var record in Props.OwnedBy( id ) )
		{
			record.OwnerName = player.DisplayName;
			Ownable.Set( record.Root, player );
			if ( Settings.GuardDamage ) Props.Shield( record );
		}
	}

	/// <summary>A player left: their props stay protected, and their grace period starts.</summary>
	public void Left( Connection player )
	{
		var id = player.SteamId.ToString();
		if ( Props.CountOwnedBy( id ) > 0 && !Departures.IsAway( id ) ) Departures.Left( id, Now() );
	}

	// At start: owners who left while the module was off start their grace period now (joins and leaves come as
	// events from then on)
	void NoteAbsentOwners()
	{
		Props.Owners( _owners );
		foreach ( var id in _owners )
			if ( !Departures.IsAway( id ) && Online( id ) is null ) Departures.Left( id, Now() );
	}

	// Grace periods that ran out: the props go, or lose their owner (anyone may touch them), per the setting
	void CleanDeparted()
	{
		foreach ( var id in Departures.TakeDue( Now(), Settings.CleanupSeconds ) )
		{
			var owned = Props.OwnedBy( id );
			if ( owned.Count == 0 ) continue;
			var name = owned[0].OwnerName;
			var minutes = Settings.CleanupSeconds / 60;
			if ( Settings.AfterLeave == SuperuserPropProtectionSettings.AfterLeaveUnlock )
			{
				var unlocked = Props.Disown( id );
				Log.Info( $"Superuser: unlocked {unlocked} props of {name} ({id}), who left {minutes} min ago." );
				continue;
			}

			var removed = Props.Destroy( id );
			Log.Info( $"Superuser: removed {removed} props of {name} ({id}), who left {minutes} min ago." );
		}
	}

	// ---- Damage shield

	void StepShields()
	{
		if ( Settings.GuardDamage )
		{
			_shielding = true;
			Props.StepShields( this );
		}
		else if ( _shielding )
		{
			_shielding = false;
			Props.UnshieldAll();
		}
	}

	// A shielded prop takes no damage at all, so a player allowed to damage it gets it opened (real health) while
	// they aim a weapon at it: their first shot or swing counts like on any prop. Others' hits while it is open are
	// undone (see SuperuserPropProtectionProps).
	void StepAims( Scene scene )
	{
		if ( !Settings.GuardDamage ) return;
		var count = 0;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( ++count > MaximumPlayers ) break;
			if ( !Armed( player ) ) continue;
			var eye = player.EyeTransform;
			var trace = scene.Trace.Ray( eye.Position, eye.Position + eye.Rotation.Forward * AimDistance ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
			if ( !trace.Hit || trace.GameObject is null ) continue;
			var record = Props.Get( trace.GameObject.Root );
			if ( record is not null && record.Shielded && MayTouch( player.Network.Owner, record ) ) Props.Open( record );
		}
	}

	// Holding something that hurts (not the physgun, toolgun or camera)
	static bool Armed( Player player )
	{
		var inventory = player.Components.Get<PlayerInventory>();
		var weapon = inventory is null ? null : inventory.ActiveWeapon;
		return weapon is not null && !(weapon is ScreenWeapon) && !(weapon is CameraWeapon);
	}

	// ---- Spawning

	public void Spawning( Global.ISpawnEvents.SpawnData e )
	{
		var spawner = e.Spawner;
		var player = e.Player;
		if ( spawner is null || player is null ) return;
		string key;
		if ( spawner is PropSpawner || spawner is MountSpawner ) key = SuperuserPropProtectionSettings.BlockedModels;
		else if ( spawner is EntitySpawner || spawner is MountPrefabSpawner ) key = SuperuserPropProtectionSettings.BlockedEntities;
		else return;

		if ( !SuperuserPropProtectionBlocklist.Blocks( Settings.Blocked( key, player ), spawner.Data ) ) return;
		e.Cancelled = true;
		Notice( player, $"You can't spawn {spawner.DisplayName}: it's blocked for your rank." );
	}

	/// <summary>Owns what was spawned, removes blocked models (duplicator pastes included) and ghosts what landed in a player.</summary>
	public void Spawned( Global.ISpawnEvents.PostSpawnData e )
	{
		var player = e.Player;
		var objects = e.Objects;
		if ( player is null || objects is null ) return;
		var models = Settings.Blocked( SuperuserPropProtectionSettings.BlockedModels, player );
		var blocked = 0;
		var count = 0;
		foreach ( var spawned in objects )
		{
			if ( ++count > MaximumSpawned ) break;
			if ( !spawned.IsValid() ) continue;
			var root = spawned.Root;
			if ( HasBlockedModel( root, models ) )
			{
				root.Destroy();
				blocked++;
				continue;
			}

			SuperuserPropProtectionHook.Attach( root );
			var record = Own( root, player );
			if ( record is not null && Settings.GhostSpawns && InsidePlayer( root ) ) record.Ghost = true;
			if ( record is not null && record.Ghost ) SuperuserPropProtectionProps.SetPass( record, true );
		}

		if ( blocked > 0 ) Notice( player, $"{blocked} blocked {(blocked == 1 ? "object was" : "objects were")} removed from what you spawned." );
	}

	static bool HasBlockedModel( GameObject root, List<string> models )
	{
		if ( models.Count == 0 ) return false;
		foreach ( var body in root.Components.GetAll<Prop>( FindMode.EverythingInSelfAndDescendants ) )
		{
			var model = body.Model;
			if ( model is not null && SuperuserPropProtectionBlocklist.Blocks( models, model.ResourcePath ) ) return true;
		}

		return false;
	}

	// ---- Tools

	/// <summary>
	/// Tools blocked for the player's rank are refused here, on the host. Which object a tool acts on isn't part of
	/// Sandbox's tool event: others' props are refused when the tool selects them (the prop's hook, on the player's
	/// machine, from the eyes or the inspector cursor alike, and on the host for its own player).
	/// </summary>
	public void Tooling( IToolActionEvents.ActionData e )
	{
		var player = e.Player;
		var tool = e.Tool;
		if ( player is null || tool is null ) return;
		var type = tool.TypeDescription is null ? "" : tool.TypeDescription.ToString();
		if ( !SuperuserPropProtectionBlocklist.BlocksTool( Settings.Blocked( SuperuserPropProtectionSettings.BlockedTools, player ), type ) ) return;
		e.Cancelled = true;
		Notice( player, $"The {tool.Name} tool is blocked for your rank." );
	}

	// ---- Prop kills and passing through players

	/// <summary>A physgun or hand let go of (or took) an object; prop kills count while held and for a while after.</summary>
	public void Handled( GameObject root, bool held )
	{
		var record = Props.Ensure( root );
		if ( record is null ) return;
		record.Held = held;
		if ( !held ) record.DroppedAt = RealTime.Now;
		if ( held && Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillPassThrough ) SuperuserPropProtectionProps.SetPass( record, true );
	}

	/// <summary>An object hitting a player: no damage when a player held or threw it recently (or Sandbox blames one).</summary>
	public void Damaging( Component.IDamageable.DamageEvent e )
	{
		if ( Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillOff ) return;
		var victim = e.Victim;
		var info = e.DamageInfo;
		if ( !victim.IsValid() || info is null || victim.Components.Get<Player>() is null || !info.Tags.Has( "impact" ) ) return;
		var attacker = info.Attacker;
		if ( !attacker.IsValid() ) return;
		var root = attacker.Root;
		if ( root.Components.Get<Player>() is not null ) return;
		var record = Props.Get( root );
		var handled = record is not null && (record.Held || RealTime.Now - record.DroppedAt < Settings.PropKillWindow);
		var instigator = e.Instigator;
		var blamed = instigator.IsValid() && instigator.Id != victim.Id && instigator.Components.Get<Player>() is not null;
		if ( handled || blamed ) e.Cancelled = true;
	}

	void StepPassing( Scene scene )
	{
		Props.Passing( _passing );
		if ( _passing.Count == 0 ) return;
		Bodies( scene );
		var passThrough = Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillPassThrough;
		foreach ( var record in _passing )
		{
			if ( !record.Root.IsValid() ) continue;
			if ( record.Ghost && !Overlaps( record.Root.GetBounds() ) ) record.Ghost = false;
			var recent = record.Held || RealTime.Now - record.DroppedAt < Settings.PropKillWindow;
			SuperuserPropProtectionProps.SetPass( record, (record.Ghost && Settings.GhostSpawns) || (passThrough && recent) );
		}
	}

	bool InsidePlayer( GameObject root )
	{
		Bodies( root.Scene );
		return Overlaps( root.GetBounds() );
	}

	void Bodies( Scene scene )
	{
		_bodies.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( _bodies.Count >= MaximumPlayers ) break;
			_bodies.Add( player.GameObject.GetBounds() );
		}
	}

	bool Overlaps( BBox box )
	{
		foreach ( var body in _bodies )
		{
			if ( box.Mins.x <= body.Maxs.x && box.Maxs.x >= body.Mins.x && box.Mins.y <= body.Maxs.y && box.Maxs.y >= body.Mins.y
				&& box.Mins.z <= body.Maxs.z && box.Maxs.z >= body.Mins.z ) return true;
		}

		return false;
	}

	// ---- Helpers

	/// <summary>A chat line for the player, at most one every few seconds (refusals can repeat every frame).</summary>
	public void Notice( Connection player, string text )
	{
		var id = player.SteamId.ToString();
		if ( _noticedAt.ContainsKey( id ) && RealTime.Now - _noticedAt[id] < NoticeSeconds ) return;
		if ( _noticedAt.Count >= MaximumNoticed ) _noticedAt.Clear();
		_noticedAt[id] = RealTime.Now;
		Superuser.Notify( player, text );
	}

	public static Connection Online( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return connection;
		return null;
	}
}
