/// <summary>
/// Superuser in Sandbox: Sandbox's admins are owners, a banned player is turned away before loading in, a gag mutes the
/// player in Sandbox's voice mute list on every machine, and Sandbox's spawn, tool, physgun and carry events reach the
/// modules. Lives on Superuser's object, so it exists on every machine.
/// </summary>
public sealed class SuperuserSandboxAdapter : SuperuserGameAdapter, Global.IConnectionEvents, Global.ISpawnEvents, IToolActionEvents, Global.IAdminEvents
{
	const float WatchSeconds = 1f;
	const int MaximumGagged = 256;

	HashSet<string> _silenced = new HashSet<string>();
	SuperuserSandboxGrabs _grabs = new SuperuserSandboxGrabs();
	float _watchedAt = -100f;
	SuperuserSandboxSettingsCache _settings = new SuperuserSandboxSettingsCache();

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

	public override string GameSettings() => SuperuserSandboxSettings.List( _settings );

	public override string ChangeGameSetting( Connection caller, string key, string value ) => SuperuserSandboxSettings.Change( _settings, key, value );

	// A setting changed through Sandbox's own settings page (or its console) rather than Superuser: logged in the audit.
	// Superuser's own change only marks that Sandbox took it (set audits it).
	public void OnAdminActionDone( AdminActionEvent e )
	{
		if ( e.Action != AdminAction.ChangeSetting ) return;
		_settings.Text = null;
		SuperuserSandboxSettings.Saw( _settings, e.Setting, e.Value );
		if ( _settings.Applying is not null && _settings.Applying == e.Setting )
		{
			_settings.Applied = true;
			return;
		}

		var state = State();
		if ( state is null || !state.IsReady ) return;
		var actor = e.Caller is null ? SuperuserRankResolver.Console : SuperuserHostState.PlayerId( e.Caller ) ?? SuperuserRankResolver.Console;
		var name = e.Caller is null ? "Console" : e.Caller.DisplayName;
		state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, actor, name, "set", $"{e.Setting} {e.Value}", null, "success",
			$"{e.Setting} set to {e.Value} from Sandbox's settings page." );
	}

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
}
