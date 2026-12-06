/// <summary>
/// Honeypots: an object the host spawns while the honeypot check is on, named like a server's admin tools, whose
/// network calls are named like what a cheat menu looks for (god mode, noclip, give, console commands, convars,
/// becoming admin). Nothing in the game, Superuser or its modules ever calls them; a player's machine that does was
/// made to by something that searched the game's network calls for them. Each call is kept on the host for the check
/// (<see cref="Trips"/>), with the caller and what was asked. (Scripts can't declare real console commands or convars:
/// the engine refuses them, so the traps are network calls named like them.)
/// </summary>
public sealed class CAnticheatHoneypot : Component
{
	public const int MostQueued = 256;
	const int MostArgument = 64;

	List<Connection> _callers = new List<Connection>();
	List<string> _calls = new List<string>();

	public int Dropped { get; private set; }

	[Rpc.Host]
	public void SetGodMode( bool enabled )
	{
		Trip( "SetGodMode", enabled ? "true" : "false" );
	}

	[Rpc.Host]
	public void SetNoclip( bool enabled )
	{
		Trip( "SetNoclip", enabled ? "true" : "false" );
	}

	[Rpc.Host]
	public void SetHealth( float health )
	{
		Trip( "SetHealth", float.IsFinite( health ) ? Math.Round( health ).ToString() : "?" );
	}

	[Rpc.Host]
	public void GiveWeapon( string weapon )
	{
		Trip( "GiveWeapon", weapon );
	}

	[Rpc.Host]
	public void GiveAll()
	{
		Trip( "GiveAll", "" );
	}

	[Rpc.Host]
	public void RunConsoleCommand( string command )
	{
		Trip( "RunConsoleCommand", command );
	}

	[Rpc.Host]
	public void SetConVar( string name, string value )
	{
		Trip( "SetConVar", (name ?? "") + " " + (value ?? "") );
	}

	[Rpc.Host]
	public void SetAdmin( bool enabled )
	{
		Trip( "SetAdmin", enabled ? "true" : "false" );
	}

	[Rpc.Host]
	public void KillAll()
	{
		Trip( "KillAll", "" );
	}

	void Trip( string call, string argument )
	{
		var caller = Rpc.Caller;
		if ( !Networking.IsHost || caller is null || caller.IsHost ) return;
		if ( _calls.Count >= MostQueued )
		{
			Dropped++;
			return;
		}

		argument = argument ?? "";
		if ( argument.Length > MostArgument ) argument = argument.Substring( 0, MostArgument );
		_callers.Add( caller );
		_calls.Add( call + "(" + argument + ")" );
	}

	/// <summary>Calls not yet judged.</summary>
	public int Trips => _calls.Count;

	public Connection Caller( int index ) => _callers[index];

	/// <summary>The call as made: "GiveWeapon(rpg)".</summary>
	public string Call( int index ) => _calls[index];

	/// <summary>Forgets the first <paramref name="count"/> calls (judged).</summary>
	public void Take( int count )
	{
		count = Math.Min( count, _calls.Count );
		if ( count <= 0 ) return;
		_callers.RemoveRange( 0, count );
		_calls.RemoveRange( 0, count );
	}

	public static CAnticheatHoneypot Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var trap in scene.GetAllComponents<CAnticheatHoneypot>() )
			if ( !trap.GameObject.IsDestroyed ) return trap;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static CAnticheatHoneypot Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null || scene is null || !Networking.IsActive ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Admin Tools";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var trap = holder.Components.Create<CAnticheatHoneypot>();
		holder.NetworkSpawn( true, null );
		return trap;
	}

	public static void Remove( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) existing.GameObject.Destroy();
	}
}
