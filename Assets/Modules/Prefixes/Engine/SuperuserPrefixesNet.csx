/// <summary>
/// Prefixes on the network: one object the host spawns while the module runs. <see cref="Display"/> (synced from the
/// host) tells every machine what to draw: the display settings, the prefixes worn by players online and who wears
/// which; each machine with a screen draws it (<see cref="View"/>). Staff ask the host for the Prefixes page's state
/// (<see cref="AskState"/>) and save a prefix from the editor (<see cref="AskSave"/>); the host checks each request
/// (rate, permission, values) in <see cref="Host"/> and answers only the staff member who asked.
/// </summary>
public sealed class SuperuserPrefixesNet : Component
{
	SuperuserPrefixesHost _host;
	SuperuserPrefixesView _view;
	bool _halted;
	SuperuserPrefixesSeen _seen = new SuperuserPrefixesSeen();

	/// <summary>The display every machine draws (JSON, <see cref="SuperuserPrefixesFormat.WriteDisplay"/>); only the host writes it.</summary>
	[Sync( SyncFlags.FromHost )] public string Display { get; set; } = "";

	/// <summary>The host's state (made on first use); null on other machines.</summary>
	public SuperuserPrefixesHost Host
	{
		get
		{
			if ( _host is not null || _halted || !SuperuserHost.IsHostMachine() ) return _host;
			_host = new SuperuserPrefixesHost();
			_host.Load();
			return _host;
		}
	}

	/// <summary>What this machine draws; null on a dedicated server, which has no screen.</summary>
	public SuperuserPrefixesView View
	{
		get
		{
			if ( _view is not null || _halted ) return _view;
			var local = Connection.Local;
			if ( local is not null && local.IsDedicatedServer ) return null;
			_view = new SuperuserPrefixesView();
			return _view;
		}
	}

	/// <summary>What this staff member heard from the host for the Prefixes page.</summary>
	public SuperuserPrefixesSeen Seen => _seen;

	protected override void OnUpdate()
	{
		var host = Host;
		if ( host is not null ) host.Tick( this );
		var view = View;
		if ( view is not null ) view.Tick( Display ?? "" );
	}

	protected override void OnDestroy()
	{
		Halt();
	}

	/// <summary>The module stopped: the inserted prefixes and body tags go, and no new state is made on this object.</summary>
	public void Halt()
	{
		_halted = true;
		_host = null;
		var view = _view;
		_view = null;
		if ( view is not null ) view.Stop();
	}

	// ---- Staff to the host

	/// <summary>Sends this staff member the Prefixes page's state (prefixes page <paramref name="page"/>, 0 first) now and on every change.</summary>
	[Rpc.Host]
	public void AskState( int page )
	{
		var host = Host;
		if ( host is not null ) host.AskState( this, Caller(), page );
	}

	/// <summary>Saves a prefix from the editor (<see cref="SuperuserPrefixesFormat.PrefixJson"/> as text): checked, then run as /prefix save.</summary>
	[Rpc.Host]
	public void AskSave( string json )
	{
		var host = Host;
		if ( host is not null ) host.AskSave( this, Caller(), json );
	}

	/// <summary>Deletes a prefix from the page, run as /prefix delete; answered with the revision that undoes it.</summary>
	[Rpc.Host]
	public void AskDelete( string id )
	{
		var host = Host;
		if ( host is not null ) host.AskDelete( this, Caller(), id );
	}

	static Connection Caller() => Rpc.Caller ?? Connection.Local;

	// ---- The host to one staff member

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Told( string json )
	{
		if ( !FromHost() ) return;
		_seen.Told( json );
	}

	/// <summary>How a save from the editor went: <paramref name="ok"/>, the words, and the revision that undoes it (0 none).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Answered( bool ok, string text, long revision )
	{
		if ( !FromHost() ) return;
		_seen.Answered( ok, text, revision );
	}

	public void SendState( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Told( json );
	}

	public void SendAnswer( Connection to, bool ok, string text, long revision )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Answered( ok, text, revision );
	}

	static bool FromHost() => Rpc.Caller is null || Rpc.Caller.IsHost;

	/// <summary>The object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserPrefixesNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserPrefixesNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static SuperuserPrefixesNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser prefixes";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserPrefixesNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
		return net;
	}
}
