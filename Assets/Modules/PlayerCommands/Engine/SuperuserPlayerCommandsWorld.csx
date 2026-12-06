/// <summary>
/// The player commands' state on the host: held (frozen and jailed) players, god mode, fires, return points, spawns,
/// slays waiting for spawn protection to end, who may join and the schedule. Enforced ten times a second: held players
/// who left their spot are put back, cages that were removed are built again.
/// </summary>
public sealed class SuperuserPlayerCommandsWorld
{
	public const int MaximumAnnouncement = 300;
	public const int MaximumHeld = 128;
	public const int MaximumReturns = 256;
	public const float SlayWaitSeconds = 35f;
	const float EnforceSeconds = 0.1f;
	const float ScheduleSeconds = 1f;
	const float CorrectSeconds = 0.5f;
	const float FreezeSlack = 24f;

	Dictionary<string, SuperuserPlayerCommandsHeld> _held = new Dictionary<string, SuperuserPlayerCommandsHeld>();
	HashSet<string> _god = new HashSet<string>();
	Dictionary<string, Vector3> _returns = new Dictionary<string, Vector3>();
	Dictionary<string, float> _slays = new Dictionary<string, float>();
	Dictionary<string, string> _watching = new Dictionary<string, string>();
	Dictionary<string, float> _respawns = new Dictionary<string, float>();
	string _slaying = "";
	bool _heldChanged = true;
	float _enforcedAt = -100f;
	float _scheduledAt = -100f;

	public SuperuserPlayerCommandsFires Fires { get; private set; } = new SuperuserPlayerCommandsFires();
	public SuperuserPlayerCommandsSpawns Spawns { get; private set; } = new SuperuserPlayerCommandsSpawns();
	public SuperuserPlayerCommandsServer Server { get; private set; } = new SuperuserPlayerCommandsServer();

	public void Update( SuperuserPlayerCommandsNet net )
	{
		if ( _heldChanged )
		{
			_heldChanged = false;
			net.Held = HeldText();
		}

		if ( RealTime.Now - _enforcedAt >= EnforceSeconds )
		{
			_enforcedAt = RealTime.Now;
			Enforce( net );
			Fires.Update();
			Slays();
			Respawns( net );
		}

		if ( RealTime.Now - _scheduledAt >= ScheduleSeconds )
		{
			_scheduledAt = RealTime.Now;
			Server.Tick( net );
		}
	}

	/// <summary>The object is going away: cages and fires go with it, nobody stays held.</summary>
	public void Release( SuperuserPlayerCommandsNet net )
	{
		foreach ( var held in _held.Values )
			if ( held.Cage.IsValid() ) held.Cage.Destroy();
		_held.Clear();
		Fires.Clear();
		net.Held = "";
	}

	// ---- Held players

	public SuperuserPlayerCommandsHeld Held( string steamId ) => _held.ContainsKey( steamId ) ? _held[steamId] : null;

	public bool IsFrozen( string steamId ) => _held.ContainsKey( steamId ) && _held[steamId].Frozen;

	public bool IsJailed( string steamId ) => _held.ContainsKey( steamId ) && _held[steamId].Jailed;

	/// <summary>The player's hold, made when missing; null when too many players are held already.</summary>
	public SuperuserPlayerCommandsHeld Hold( string steamId )
	{
		if ( _held.ContainsKey( steamId ) ) return _held[steamId];
		if ( _held.Count >= MaximumHeld ) return null;
		var held = new SuperuserPlayerCommandsHeld( steamId );
		_held[steamId] = held;
		return held;
	}

	/// <summary>Call after changing a hold: shares it, and forgets holds that hold nothing any more.</summary>
	public void HeldChanged( SuperuserPlayerCommandsHeld held )
	{
		if ( !held.Frozen && !held.Jailed )
		{
			if ( held.Cage.IsValid() ) held.Cage.Destroy();
			_held.Remove( held.SteamId );
		}

		_heldChanged = true;
	}

	// Held players who left their spot (noclip, a push, a respawn, a modified client) are put back, at most twice a second each
	void Enforce( SuperuserPlayerCommandsNet net )
	{
		foreach ( var held in _held.Values )
		{
			if ( held.Jailed && !held.Cage.IsValid() ) held.Cage = SuperuserPlayerCommandsCage.Build( net.Scene, held.Cell, held.SteamId );
			var connection = SuperuserPlayerCommandsBodies.Find( held.SteamId );
			var body = SuperuserPlayerCommandsBodies.Body( connection );
			if ( body is null || RealTime.Now - held.CorrectedAt < CorrectSeconds ) continue;
			var position = body.WorldPosition;
			var away = held.Frozen ? position.Distance( held.FreezeSpot ) > FreezeSlack : !SuperuserPlayerCommandsCage.Contains( held.Cell, position );
			if ( !away ) continue;
			held.CorrectedAt = RealTime.Now;
			net.SendMove( connection, held.Anchor, 0f, false );
		}
	}

	// "steamid mode x y z" with positions in tenths of a unit, ';' between players
	string HeldText()
	{
		var parts = new List<string>();
		foreach ( var held in _held.Values )
		{
			var mode = held.Frozen && held.Jailed ? "b" : held.Frozen ? "f" : "j";
			var at = held.Anchor;
			parts.Add( $"{held.SteamId} {mode} {Tenths( at.x )} {Tenths( at.y )} {Tenths( at.z )}" );
		}

		return string.Join( ";", parts );
	}

	static string Tenths( float value ) => ((long)MathF.Round( value * 10f )).ToString();

	// ---- God mode, damage and slays

	public bool IsGod( string steamId ) => _god.Contains( steamId );

	/// <summary>Turns god mode on or off; false when it already was.</summary>
	public bool SetGod( string steamId, bool on ) => on ? _god.Add( steamId ) : _god.Remove( steamId );

	/// <summary>Whether damage to this player is stopped (god mode, except while an admin slays them).</summary>
	public bool Shields( string steamId ) => _god.Contains( steamId ) && _slaying != steamId;

	/// <summary>Kills the player now with damage nothing of ours stops; false when they survived it.</summary>
	public bool Slay( Player body, string steamId )
	{
		_slaying = steamId;
		try
		{
			body.OnDamage( new DamageInfo( 1000000f, null, null ) );
		}
		finally
		{
			_slaying = "";
		}

		return !body.IsValid() || body.Health < 1f;
	}

	/// <summary>Slays the player once their spawn protection ends (gives up after <see cref="SlayWaitSeconds"/>).</summary>
	public void SlayLater( string steamId )
	{
		_slays[steamId] = RealTime.Now + SlayWaitSeconds;
	}

	public bool IsSlayWaiting( string steamId ) => _slays.ContainsKey( steamId );

	void Slays()
	{
		if ( _slays.Count == 0 ) return;
		foreach ( var steamId in _slays.Keys.ToList() )
		{
			var body = SuperuserPlayerCommandsBodies.Body( SuperuserPlayerCommandsBodies.Find( steamId ) );
			if ( RealTime.Now > _slays[steamId] || body is null ) _slays.Remove( steamId );
			else if ( !body.IsSpawnProtected && Slay( body, steamId ) ) _slays.Remove( steamId );
		}
	}

	/// <summary>
	/// Respawns a living player: their body goes now and the new one comes once it is gone (Sandbox's own Respawn, called
	/// while the old body still exists, finds it and spawns nothing). A slay waiting for them is dropped.
	/// </summary>
	public void RespawnSoon( Player body, string steamId )
	{
		_slays.Remove( steamId );
		body.GameObject.Destroy();
		_respawns[steamId] = RealTime.Now + 5f;
	}

	void Respawns( SuperuserPlayerCommandsNet net )
	{
		if ( _respawns.Count == 0 ) return;
		var manager = net.Scene.GetSystem<GameManager>();
		foreach ( var steamId in _respawns.Keys.ToList() )
		{
			var connection = SuperuserPlayerCommandsBodies.Find( steamId );
			if ( connection is null || manager is null || RealTime.Now > _respawns[steamId] )
			{
				_respawns.Remove( steamId );
				continue;
			}

			var old = Player.FindForConnection( connection );
			if ( old is not null && old.IsValid() && !old.GameObject.IsDestroyed ) continue;
			_respawns.Remove( steamId );
			if ( manager.Respawn( connection ) is null ) Log.Warning( $"Superuser player commands: Sandbox didn't respawn {connection.DisplayName}." );
		}
	}

	// ---- Return points

	public void RememberReturn( string steamId, Vector3 position )
	{
		if ( !_returns.ContainsKey( steamId ) && _returns.Count >= MaximumReturns ) _returns.Remove( _returns.Keys.First() );
		_returns[steamId] = position;
	}

	public bool HasReturn( string steamId ) => _returns.ContainsKey( steamId );

	/// <summary>The point the player was at before their last teleport, forgotten once taken.</summary>
	public Vector3 TakeReturn( string steamId )
	{
		var point = _returns[steamId];
		_returns.Remove( steamId );
		return point;
	}

	// ---- Spectating

	/// <summary>Whom this admin is spectating, or "".</summary>
	public string Watching( string adminId ) => _watching.ContainsKey( adminId ) ? _watching[adminId] : "";

	/// <summary>Records whom an admin spectates ("" for nobody).</summary>
	public void SetWatching( string adminId, string targetId )
	{
		if ( targetId == "" ) _watching.Remove( adminId );
		else if ( _watching.ContainsKey( adminId ) || _watching.Count < MaximumReturns ) _watching[adminId] = targetId;
	}

	// ---- Joining and spawning

	public string JoinRefusal( Connection client ) => Server.JoinRefusal( client );

	public void Spawned( Connection player, List<GameObject> objects )
	{
		Spawns.Add( SuperuserPlayerCommandsBodies.Id( player ), objects );
	}
}
