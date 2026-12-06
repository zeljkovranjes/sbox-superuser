/// <summary>
/// Burning players on the host: the engine's ignite effect (/prefabs/engine/ignite.prefab, the one props use: flames
/// and a <c>FireDamage</c> of 20 per second on the body it sits on) put on a player's body for a while, then put out.
/// </summary>
public sealed class SuperuserPlayerCommandsFires
{
	public const string Prefab = "/prefabs/engine/ignite.prefab";
	public const int MaximumBurning = 64;

	List<string> _ids = new List<string>();
	List<GameObject> _flames = new List<GameObject>();
	List<float> _until = new List<float>();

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
		config.StartEnabled = true;
		var flames = GameObject.Clone( Prefab, config );
		if ( flames is null || !flames.IsValid() ) return "The fire effect couldn't be loaded.";
		flames.Flags = flames.Flags | GameObjectFlags.NotSaved;
		foreach ( var emitter in flames.Components.GetAll<ParticleModelEmitter>( FindMode.EverythingInSelfAndDescendants ) )
			emitter.Target = player.Body;
		if ( Networking.IsActive ) flames.NetworkSpawn();
		_ids.Add( steamId );
		_flames.Add( flames );
		_until.Add( until );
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

	/// <summary>Puts out fires whose time is up or whose body is gone.</summary>
	public void Update()
	{
		for ( var i = _ids.Count - 1; i >= 0; i-- )
			if ( RealTime.Now >= _until[i] || !_flames[i].IsValid() ) RemoveAt( i );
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
		_until.RemoveAt( index );
	}

	int Index( string steamId )
	{
		for ( var i = 0; i < _ids.Count; i++ )
			if ( _ids[i] == steamId ) return i;
		return -1;
	}
}
