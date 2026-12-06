/// <summary>
/// The Gameplay module's game events on the host (next to <see cref="SuperuserGameplayNet"/>, never networked): damage
/// scaling and protection, health and armour on spawn, starting weapons, the weapon lists on pickup, what each rank may
/// spawn and which toolgun modes it may use. A refused player is told why, at most once every few seconds per reason.
/// </summary>
public sealed class SuperuserGameplayHooks : Component, Component.IDamageable.IEvents, Global.IPlayerEvents, Global.ISpawnEvents, IToolActionEvents, Global.IExplosionEvents
{
	const float NoticeSeconds = 3f;
	const int MaximumNotices = 512;
	const int MaximumLoadout = 32;
	const int MaximumChain = 64;

	Dictionary<string, float> _toldAt = new Dictionary<string, float>();
	// The attackers of the player blasts going off right now, innermost last (cleared when a frame left one behind)
	List<GameObject> _chain;
	float _chainAt;

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() ) return;
		var victim = Owner( e.Victim );
		if ( victim is null ) return;
		var attacker = Owner( e.Instigator );
		var net = SuperuserGameplayNet.Find( Scene );
		if ( attacker is not null && attacker != victim && net is not null && net.Refuses( attacker, e.Victim, SuperuserGameplaySettings.ProtectDamage ) )
		{
			e.Cancelled = true;
			return;
		}

		var tags = e.DamageInfo.Tags;
		var source = 1f;
		if ( attacker is not null && attacker != victim ) source = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.PvpScale, victim );
		else if ( tags.Has( "fall" ) ) source = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.FallScale, victim );
		else if ( IsNpc( e.Instigator ) ) source = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.NpcScale, victim );
		var overall = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.DamageScale, victim );
		var head = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.HeadshotScale, victim );
		e.AcceptedDamage = SuperuserGameplayDamage.Scaled( e.AcceptedDamage, overall, source, tags.Has( "head" ), head );
	}

	// An explosion nobody is named for counts as a player's when it is their dynamite or explosive prop (by owner), or
	// when it goes off inside a blast of theirs (an unowned dynamite or grenade their explosion set off, in the same
	// call), so damage protection, the "from players" scale and Sandbox's own PvP switch apply to it. Explosions with no
	// player anywhere in the chain stay the world's
	public void OnExplode( ExplosionEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() ) return;
		_chain ??= new List<GameObject>();
		if ( _chain.Count > 0 && _chainAt != Time.Now ) _chain.Clear();
		if ( !e.Attacker.IsValid() ) e.Attacker = OwnerPlayer( e.Source );
		if ( !e.Attacker.IsValid() && _chain.Count > 0 ) e.Attacker = _chain[_chain.Count - 1];
		if ( Blamed( e.Attacker ) is null || _chain.Count >= MaximumChain ) return;
		_chain.Add( e.Attacker );
		_chainAt = Time.Now;
	}

	// After a player's blast: what it set moving (map props, gibs of what it broke) counts as thrown by them for
	// Sandbox's throw memory, so a prop it flings into someone is their hit, not the world's
	public void OnExploded( ExplosionEvent e, GameObject explosion )
	{
		if ( !SuperuserHost.IsHostMachine() || _chain is null || _chain.Count == 0 || e.Attacker != _chain[_chain.Count - 1] ) return;
		_chain.RemoveAt( _chain.Count - 1 );
		var player = Blamed( e.Attacker );
		if ( player is null ) return;
		var roots = new HashSet<GameObject>();
		foreach ( var go in Scene.FindInPhysics( new Sphere( e.Position, e.Radius ) ) )
		{
			if ( go is null || !go.IsValid() || !roots.Add( go.Root ) ) continue;
			var body = go.Root.Components.Get<Rigidbody>( FindMode.EnabledInSelfAndDescendants );
			if ( body is null || !body.MotionEnabled || go.Root.Components.Get<Player>( FindMode.EnabledInSelfAndDescendants ) is not null ) continue;
			DamageBlame.Blame( go.Root, player );
		}
	}

	GameObject OwnerPlayer( GameObject source )
	{
		if ( source is null || !source.IsValid() ) return null;
		var ownable = source.Components.Get<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
		var owner = ownable is null ? null : ownable.Owner;
		if ( owner is null ) return null;
		foreach ( var player in Scene.GetAllComponents<Player>() )
			if ( player.Network.Owner == owner ) return player.GameObject;
		return null;
	}

	// The player behind an attacker (themself, their vehicle, what they hold or threw), or null
	static Player Blamed( GameObject attacker )
	{
		if ( attacker is null || !attacker.IsValid() ) return null;
		var blame = new DamageInfo();
		blame.Attacker = attacker;
		var player = DamageBlame.Find( blame );
		return player is not null && player.IsValid() ? player : null;
	}

	// A player set an unowned explosive prop alight (their dynamite, a shot, a blast they're credited with): its fire
	// names them from here on, so its explosion is theirs too (see SuperuserGameplayBurn). Checked every tick: the
	// engine's fire first hits 0.1 s after it starts, and that hit clears the prop's attacker
	protected override void OnFixedUpdate()
	{
		if ( !SuperuserHost.IsHostMachine() ) return;
		foreach ( var fire in Scene.GetAllComponents<FireDamage>() )
		{
			if ( !fire.Enabled ) continue;
			var prop = fire.Components.Get<Prop>( FindMode.Enabled | FindMode.InSelf | FindMode.InAncestors );
			if ( prop is null || !prop.IsExplosive || !prop.LastAttacker.IsValid() ) continue;
			var ownable = prop.Components.Get<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
			if ( ownable is not null && ownable.Owner is not null ) continue;
			var player = Blamed( prop.LastAttacker );
			if ( player is null ) continue;
			SuperuserGameplayBurn.Take( fire, player.GameObject );
		}
	}

	public void OnPlayerSpawned( Player player )
	{
		if ( !SuperuserHost.IsHostMachine() || player is null || !player.IsValid() ) return;
		var owner = player.Network.Owner;
		if ( owner is null ) return;
		var maxHealth = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxHealth, owner, 100000 );
		if ( maxHealth > 0 || SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxArmour, owner, 100000 ) > 0 )
			SuperuserGameplayOriginals.Of( player.GameObject ).RememberMaxima( player );
		var spawnHealth = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.SpawnHealth, owner, 100000 );
		if ( maxHealth > 0 ) player.MaxHealth = maxHealth;
		if ( maxHealth > 0 || spawnHealth > 0 ) player.Health = spawnHealth > 0 ? Math.Min( spawnHealth, player.MaxHealth ) : player.MaxHealth;
		var maxArmour = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxArmour, owner, 100000 );
		var spawnArmour = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.SpawnArmour, owner, 100000 );
		if ( maxArmour > 0 ) player.MaxArmour = maxArmour;
		if ( spawnArmour > 0 ) player.Armour = Math.Min( spawnArmour, player.MaxArmour );
	}

	/// <summary>
	/// The host, once a second and after max health or armour changed: each player's maximums follow their rank's
	/// settings, back to the game's own at 0 (also after a rank change), with health and armour kept within them.
	/// </summary>
	public static void Cap( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var owner = player.Network.Owner;
			if ( owner is null ) continue;
			var maxHealth = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxHealth, owner, 100000 );
			var maxArmour = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxArmour, owner, 100000 );
			var originals = player.Components.Get<SuperuserGameplayOriginals>();
			if ( originals is null && maxHealth == 0 && maxArmour == 0 ) continue;
			originals ??= SuperuserGameplayOriginals.Of( player.GameObject );
			originals.RememberMaxima( player );
			Limit( player, maxHealth > 0 ? maxHealth : originals.MaxHealth, maxArmour > 0 ? maxArmour : originals.MaxArmour );
		}
	}

	/// <summary>The host, when the module stops: every player's maximums go back to the game's own.</summary>
	public static void RestoreMaxima( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var originals = player.Components.Get<SuperuserGameplayOriginals>();
			if ( originals is not null && originals.HasMaxima ) Limit( player, originals.MaxHealth, originals.MaxArmour );
		}
	}

	static void Limit( Player player, float maxHealth, float maxArmour )
	{
		if ( player.MaxHealth != maxHealth ) player.MaxHealth = maxHealth;
		if ( player.Health > player.MaxHealth ) player.Health = player.MaxHealth;
		if ( player.MaxArmour != maxArmour ) player.MaxArmour = maxArmour;
		if ( player.Armour > player.MaxArmour ) player.Armour = player.MaxArmour;
	}

	/// <summary>The host, after a weapon list changed: weapons players hold that their rank may no longer use are taken away.</summary>
	public static void StripWeapons( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var owner = player.Network.Owner;
			var inventory = player.Components.Get<PlayerInventory>();
			if ( owner is null || inventory is null ) continue;
			foreach ( var weapon in inventory.Weapons.ToList() )
				if ( weapon is not null && !WeaponAllowed( owner, WeaponName( weapon.GameObject ) ) ) weapon.DestroyGameObject();
		}
	}

	public void OnPlayerLoadout( PlayerLoadoutEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null ) return;
		var owner = e.Player.Network.Owner;
		var names = SuperuserGameplayNames.List( Superuser.SettingFor( SuperuserGameplaySettings.Loadout, owner ) );
		var items = names.Count == 0 ? (e.Items ?? new List<GameObject>()) : Prefabs( names );
		var kept = new List<GameObject>();
		foreach ( var item in items )
			if ( item is not null && kept.Count < MaximumLoadout && WeaponAllowed( owner, WeaponName( item ) ) ) kept.Add( item );
		e.Items = kept;
	}

	public void OnPlayerPickup( PlayerPickupEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null || e.Weapon is null ) return;
		var owner = e.Player.Network.Owner;
		var name = WeaponName( e.Weapon.GameObject );
		if ( WeaponAllowed( owner, name ) ) return;
		e.Cancelled = true;
		Tell( owner, "weapon", $"You can't use the {name} here." );
	}

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null || e.Spawner is null ) return;
		var refusal = SuperuserGameplaySpawns.Refusal( e.Player, e.Spawner );
		if ( refusal is null ) return;
		e.Cancelled = true;
		Tell( e.Player, "spawn", refusal );
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null || e.Tool is null ) return;
		var name = SuperuserGameplayNames.Normal( ToolName( e.Tool ) );
		var allowed = Superuser.SettingFor( SuperuserGameplaySettings.ToolsAllowed, e.Player );
		var denied = Superuser.SettingFor( SuperuserGameplaySettings.ToolsDenied, e.Player );
		if ( SuperuserGameplayNames.Allows( name, allowed, denied ) ) return;
		e.Cancelled = true;
		Tell( e.Player, "tool", $"You can't use the {name} tool here." );
	}

	/// <summary>A toolgun mode's name: its type's name ("RemoverTool").</summary>
	public static string ToolName( ToolMode tool )
	{
		var type = tool.TypeDescription;
		return type is null ? "" : type.ToString();
	}

	static bool WeaponAllowed( Connection owner, string name )
	{
		var allowed = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsAllowed, owner );
		var denied = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsDenied, owner );
		return SuperuserGameplayNames.Allows( name, allowed, denied );
	}

	/// <summary>A weapon's name from its object or prefab ("m4a1").</summary>
	public static string WeaponName( GameObject weapon )
	{
		if ( weapon is null ) return "";
		var source = weapon.PrefabInstanceSource;
		return SuperuserGameplayNames.Normal( string.IsNullOrEmpty( source ) ? weapon.Name : source );
	}

	// The prefabs a loadout names: a path as written, a short name as weapons/<name>/<name>.prefab; 'none' is no weapons
	static List<GameObject> Prefabs( List<string> names )
	{
		var prefabs = new List<GameObject>();
		if ( names.Contains( "none" ) ) return prefabs;
		foreach ( var name in names )
		{
			var prefab = Sandbox.GameObject.GetPrefab( $"weapons/{name}/{name}.prefab" );
			if ( prefab is null ) Log.Warning( $"Superuser Gameplay: no weapon '{name}' (weapons/{name}/{name}.prefab) for the starting weapons." );
			else prefabs.Add( prefab );
		}

		return prefabs;
	}

	static Connection Owner( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return null;
		var player = target.Components.Get<Player>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
		return player is null ? null : player.Network.Owner;
	}

	static bool IsNpc( GameObject target ) => target is not null && target.IsValid()
		&& target.Components.Get<BaseNpc>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors ) is not null;

	void Tell( Connection player, string reason, string text )
	{
		var key = SuperuserHostState.PlayerId( player ) + "|" + reason;
		if ( _toldAt.ContainsKey( key ) && RealTime.Now - _toldAt[key] < NoticeSeconds ) return;
		if ( _toldAt.Count >= MaximumNotices ) _toldAt.Clear();
		_toldAt[key] = RealTime.Now;
		Superuser.Notify( player, text );
	}
}
