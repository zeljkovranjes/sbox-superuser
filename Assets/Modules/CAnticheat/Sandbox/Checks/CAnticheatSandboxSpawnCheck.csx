/// <summary>
/// Shared base of the Sandbox checks that watch what players spawn and build (spawn guard, visual tampering); not a
/// check itself (no id). Puts a <see cref="CAnticheatSpawnHook"/> on CAnticheat's object, which hands it Sandbox's
/// spawn events and the objects tools create, while CAnticheat runs.
/// </summary>
public class CAnticheatSandboxSpawnCheck : CAnticheatCheck
{
	CAnticheatSpawnHook _hook;

	/// <summary>A player is about to spawn something; set <c>e.Cancelled</c> to stop it.</summary>
	public virtual void Spawning( Global.ISpawnEvents.SpawnData e )
	{
	}

	/// <summary>A player spawned these objects.</summary>
	public virtual void Spawned( Global.ISpawnEvents.PostSpawnData e )
	{
	}

	/// <summary>A player's tool made these objects.</summary>
	public virtual void Made( Connection player, List<GameObject> objects )
	{
	}

	/// <summary>Called each tick after the hook is in place: the check's own periodic work.</summary>
	public virtual void Scan( int budget )
	{
	}

	public override void OnTick( int budget )
	{
		if ( _hook is null || !_hook.IsValid() )
		{
			var home = Home();
			if ( home is null ) return;
			_hook = home.Components.Create<CAnticheatSpawnHook>();
			_hook.Flags = _hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
			_hook.Check = this;
		}

		Scan( budget );
	}

	public override void OnStop()
	{
		if ( _hook is not null && _hook.IsValid() ) _hook.Destroy();
		_hook = null;
	}

	/// <summary>How a spawn's content can be trusted: "dupe" (a player's saved build), "cloud" (a package from sbox.game) or "local" (the game's own).</summary>
	public static string Source( ISpawner spawner )
	{
		if ( spawner is DuplicatorSpawner ) return "dupe";
		return string.IsNullOrEmpty( spawner?.FullIdent ) ? "local" : "cloud";
	}
}
