/// <summary>
/// Burning players on the host: the engine's ignite effect (/prefabs/engine/ignite.prefab, the flames props get) on a
/// player's body for a while, then put out. The prefab's own <c>FireDamage</c> is taken off: on a player it measured
/// about 75 damage in half a second, a kill rather than a burn. Burning does <see cref="DamagePerSecond"/>, tagged
/// fire and burn like the engine's, in steps of <see cref="DamageSeconds"/>.
/// </summary>
public sealed class SuperuserPlayerCommandsFires
{
	public const string Prefab = "/prefabs/engine/ignite.prefab";
	public const int MaximumBurning = 64;
	public const float DamagePerSecond = 10f;
	public const float DamageSeconds = 0.5f;

	List<string> _ids = new List<string>();
	List<GameObject> _flames = new List<GameObject>();
	List<Player> _bodies = new List<Player>();
	List<float> _until = new List<float>();
	List<float> _hurtAt = new List<float>();

	public bool IsBurning( string steamId ) => Index( steamId ) >= 0;

	/// <summary>Sets the player alight until <c>seconds</c> from now (longer if already burning). Null when lit, else why not.</summary>
	public string Ignite( Player player, string steamId, float seconds )
	{
		var until = RealTime.Now + seconds;
		var index = Index( steamId );
		if ( index >= 0 )
		{
			_until[index] = MathF.Max( _until[index], until );
			return null;
		}

		if ( _ids.Count >= MaximumBurning ) return $"At most {MaximumBurning} players can burn at once.";
		var config = new CloneConfig();
		config.Parent = player.GameObject;
		config.Transform = new Transform( Vector3.Zero );
		config.StartEnabled = false;
		var flames = GameObject.Clone( Prefab, config );
		if ( flames is null || !flames.IsValid() ) return "The fire effect couldn't be loaded.";
		flames.Flags = flames.Flags | GameObjectFlags.NotSaved;
		foreach ( var damage in flames.Components.GetAll<FireDamage>( FindMode.EverythingInSelfAndDescendants ).ToList() ) damage.Destroy();
		foreach ( var emitter in flames.Components.GetAll<ParticleModelEmitter>( FindMode.EverythingInSelfAndDescendants ) )
			emitter.Target = player.Body;
		flames.Enabled = true;
		if ( Networking.IsActive ) flames.NetworkSpawn();
		_ids.Add( steamId );
		_flames.Add( flames );
		_bodies.Add( player );
		_until.Add( until );
		_hurtAt.Add( RealTime.Now );
		return null;
	}

	/// <summary>Puts the player out; false when they weren't burning.</summary>
	public bool Extinguish( string steamId )
	{
		var index = Index( steamId );
		if ( index < 0 ) return false;
		RemoveAt( index );
		return true;
	}

	/// <summary>Burns, and puts out fires whose time is up or whose body is gone.</summary>
	public void Update()
	{
		for ( var i = _ids.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now >= _until[i] || !_flames[i].IsValid() || !_bodies[i].IsValid() )
			{
				RemoveAt( i );
				continue;
			}

			if ( RealTime.Now - _hurtAt[i] < DamageSeconds ) continue;
			_hurtAt[i] = RealTime.Now;
			var body = _bodies[i];
			var burn = new DamageInfo( DamagePerSecond * DamageSeconds, null, null );
			burn.Tags.Add( "fire" );
			burn.Tags.Add( "burn" );
			body.OnDamage( burn );
		}
	}

	public void Clear()
	{
		for ( var i = _ids.Count - 1; i >= 0; i-- ) RemoveAt( i );
	}

	void RemoveAt( int index )
	{
		if ( _flames[index].IsValid() ) _flames[index].Destroy();
		_ids.RemoveAt( index );
		_flames.RemoveAt( index );
		_bodies.RemoveAt( index );
		_until.RemoveAt( index );
		_hurtAt.RemoveAt( index );
	}

	int Index( string steamId )
	{
		for ( var i = 0; i < _ids.Count; i++ )
			if ( _ids[i] == steamId ) return i;
		return -1;
	}
}
