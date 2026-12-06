/// <summary>
/// Superuser on the network: one object the host spawns and owns. Players ask the host to run commands
/// (<see cref="Ask"/>, a JSON request) and get private answers back; the host holds every bit of state in
/// <see cref="SuperuserHostState"/> (only on the host), shares what every machine needs as synced strings, and
/// forwards Sandbox's events to the modules. A component, not a system: it survives scripts republishing mid-play.
/// </summary>
public sealed class SuperuserHost : Component, Global.IConnectionEvents, Component.IDamageable.IEvents, Global.ISpawnEvents, IToolActionEvents
{
	/// <summary>Online players' ranks: {"players":[{"steamId","rank","immunity"}]}.</summary>
	[Sync( SyncFlags.FromHost )] public string Ranks { get; set; } = "";

	/// <summary>Online players who are gagged now, comma separated Steam IDs: every machine stops playing their voice.</summary>
	[Sync( SyncFlags.FromHost )] public string Gagged { get; set; } = "";

	SuperuserHostState _state;
	SuperuserClientState _client = new SuperuserClientState();

	/// <summary>The host's state; null on other machines.</summary>
	public SuperuserHostState State => _state;

	/// <summary>What this machine heard from the host (every machine).</summary>
	public SuperuserClientState Client => _client;

	/// <summary>The game's adapter on this object, or null when the game has none.</summary>
	public SuperuserGameAdapter Adapter => GameObject.Components.Get<SuperuserGameAdapter>();

	/// <summary>Whether this machine is the host (or playing alone).</summary>
	public static bool IsHostMachine() => !Networking.IsActive || Networking.IsHost;

	protected override void OnUpdate()
	{
		if ( IsHostMachine() )
		{
			_state ??= new SuperuserHostState();
			if ( Networking.IsActive && !GameObject.Network.Active ) GameObject.NetworkSpawn();
			_state.Update( this );
		}

		_client.Update( this );
	}

	/// <summary>A player's command request (see <see cref="SuperuserRequest"/>); validated, rate limited and answered privately.</summary>
	[Rpc.Host]
	public void Ask( string json )
	{
		if ( _state is null ) return;
		_state.Ask( this, Rpc.Caller, json );
	}

	/// <summary>The host's answer to one of this player's requests (only they receive it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Answer( string json )
	{
		if ( !FromHost() ) return;
		_client.Answered( json );
	}

	/// <summary>The commands this player may run (only they receive it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Catalog( string json )
	{
		if ( !FromHost() ) return;
		_client.Cataloged( json );
	}

	/// <summary>A line for this player's chat box (only they receive it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Notice( string text )
	{
		if ( !FromHost() ) return;
		_client.Noticed( text );
	}

	/// <summary>The host: answers one player.</summary>
	public void SendAnswer( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Answer( json );
	}

	/// <summary>The host: sends one player their command catalog.</summary>
	public void SendCatalog( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Catalog( json );
	}

	/// <summary>The host: a chat line for one player.</summary>
	public void SendNotice( Connection to, string text )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Notice( text );
	}

	static bool FromHost() => Rpc.Caller is null || Rpc.Caller.IsHost;

	public void OnConnecting( ConnectingEvent e )
	{
		if ( _state is not null ) _state.Connecting( this, e );
	}

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( _state is not null ) _state.Modules.Damaging( _state, e );
	}

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		if ( _state is not null ) _state.Modules.Spawning( _state, e );
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( _state is not null ) _state.Modules.Tooling( _state, e );
	}

	/// <summary>The Superuser object in a scene, or null.</summary>
	public static SuperuserHost Find( Scene scene ) => scene is null ? null : scene.GetAllComponents<SuperuserHost>().FirstOrDefault();
}
