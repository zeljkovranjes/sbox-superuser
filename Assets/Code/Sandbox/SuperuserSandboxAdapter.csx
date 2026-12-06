/// <summary>
/// Superuser in Sandbox: Sandbox's admins are owners, a banned player is turned away before loading in, a gag mutes the
/// player in Sandbox's voice mute list on every machine, Sandbox's spawn, tool, physgun and carry events reach the
/// modules, and Sandbox's cleanups leave Superuser's own objects alone. Lives on Superuser's object, so it exists on
/// every machine.
/// </summary>
public sealed class SuperuserSandboxAdapter : SuperuserGameAdapter, Global.IConnectionEvents, Global.ISpawnEvents, IToolActionEvents, ICleanupEvents
{
	const float WatchSeconds = 1f;
	const int MaximumGagged = 256;
	// How far up from a cleaned-up object its ancestors are checked for Superuser's tag
	const int MaximumTagDepth = 64;

	HashSet<string> _silenced = new HashSet<string>();
	SuperuserSandboxGrabs _grabs = new SuperuserSandboxGrabs();
	float _watchedAt = -100f;

	public override bool IsGameAdmin( Connection connection ) => Permissions.Has( connection, Permissions.Admin );

	public override bool CanGag() => true;

	// Mutes gagged players in Sandbox's voice mute list, and unmutes only those this machine muted for a gag
	public override void Silence( string gagged )
	{
		var ids = gagged == "" ? new List<string>() : gagged.Split( ',' ).Take( MaximumGagged ).ToList();
		var local = Connection.Local is null ? "" : Connection.Local.SteamId.ToString();
		foreach ( var connection in Connection.All )
		{
			var id = connection.SteamId.ToString();
			if ( id == local ) continue;
			var muted = SandboxVoice.IsMuted( connection.SteamId );
			if ( ids.Contains( id ) )
			{
				if ( muted ) continue;
				SandboxVoice.Mute( connection.SteamId );
				_silenced.Add( id );
			}
			else if ( _silenced.Contains( id ) )
			{
				if ( muted ) SandboxVoice.Mute( connection.SteamId );
				_silenced.Remove( id );
			}
		}
	}

	public override void Watch( GameObject target ) => SuperuserSandboxGrabHook.Attach( target );

	// Every machine hooks every player's body (Sandbox asks the grabber's machine and the grabbed player's); the host
	// also works out which player grabs the modules refuse
	protected override void OnUpdate()
	{
		var host = SuperuserHost.Find( Scene );
		if ( host is null ) return;
		if ( RealTime.Now - _watchedAt >= WatchSeconds )
		{
			_watchedAt = RealTime.Now;
			foreach ( var player in Scene.GetAllComponents<Player>() ) SuperuserSandboxGrabHook.Attach( player.GameObject );
		}

		if ( host.State is not null && host.State.IsReady ) _grabs.Sweep( host.State, host );
	}

	public void OnConnecting( ConnectingEvent e )
	{
		var state = State();
		if ( state is null || e.Cancelled ) return;
		var reason = state.Refusal( e.Client );
		if ( reason is null ) return;
		e.Cancelled = true;
		e.Reason = reason;
	}

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		var state = State();
		if ( state is not null && !e.Cancelled && state.Modules.Spawning( state, e.Player ) ) e.Cancelled = true;
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		var state = State();
		var tool = e.Tool is null ? null : e.Tool.GameObject;
		if ( state is not null && !e.Cancelled && state.Modules.Tooling( state, e.Player, tool ) ) e.Cancelled = true;
	}

	SuperuserHostState State()
	{
		var host = SuperuserHost.Find( Scene );
		return host is null ? null : host.State;
	}

	// Whole-map and per-player cleanups: Superuser's and the modules' own objects (tagged, or under a tagged object)
	// stay; the cleanup itself always goes ahead
	public void OnCleaningUp( CleanupEvent e )
	{
		if ( e.Objects is null ) return;
		for ( var i = e.Objects.Count - 1; i >= 0; i-- )
		{
			if ( IsOwn( e.Objects[i] ) ) e.Objects.RemoveAt( i );
		}
	}

	static bool IsOwn( GameObject target )
	{
		var current = target;
		for ( var depth = 0; depth < MaximumTagDepth && current is not null; depth++ )
		{
			if ( current.Tags.Has( SuperuserTags.Own ) ) return true;
			current = current.Parent;
		}

		return false;
	}
}
