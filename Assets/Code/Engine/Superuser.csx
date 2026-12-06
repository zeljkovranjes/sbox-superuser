/// <summary>
/// Superuser for module code. On the host: register commands and permissions (in Start), read a command's arguments
/// and reply (in OnCommand), cancel the event being handled, check ranks, run commands and message players. On a
/// player's machine only <see cref="Run"/> works: it asks the host, which checks everything again.
/// </summary>
public static class Superuser
{
	/// <summary>Runs a command line on the host as <c>caller</c> (null: the server console) and answers them privately. Elsewhere it asks the host as the local player.</summary>
	public static void Run( Connection caller, string line )
	{
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is null ) throw new Exception( "Superuser isn't running in this scene." );
		if ( host.State is null )
		{
			host.Ask( SuperuserRequest.Write( Guid.NewGuid().ToString(), line ?? "" ) );
			return;
		}

		var result = SuperuserCommandRunner.Run( host.State, host, caller, line );
		if ( caller is null ) Log.Info( "Superuser: " + result.Message );
		else host.SendAnswer( caller, SuperuserCommandRunner.ResultJson( "", result ) );
	}

	/// <summary>Registers a command of the module being started; its permission must be Superuser's or the module's own.</summary>
	public static void Command( SuperuserCommandDescriptor command )
	{
		var state = State();
		var owner = state.Modules.Registering;
		if ( owner == "" ) throw new Exception( "Register commands in your module's Start()." );
		if ( command is null || !state.IsPermission( command.Permission ) )
			throw new Exception( $"/{command?.Name}: register its permission '{command?.Permission}' first with Superuser.Permission." );
		var problem = state.Dispatcher.Register( command, owner, false );
		if ( problem is not null ) throw new Exception( problem );
	}

	/// <summary>Registers a permission key of the module being started: &lt;module id&gt;.&lt;name&gt;, denied until a rank grants it.</summary>
	public static void Permission( string key )
	{
		var state = State();
		var owner = state.Modules.Registering;
		if ( owner == "" ) throw new Exception( "Register permissions in your module's Start()." );
		var problem = state.RegisterPermission( owner, key );
		if ( problem is not null ) throw new Exception( problem );
	}

	/// <summary>Adds a line to the answer of the command being run.</summary>
	public static void Reply( string text ) => Invocation().Reply( text );

	/// <summary>
	/// The command being run didn't do what was asked: <c>outcome</c> is an audit outcome other than success (nochange,
	/// invalid, notfound, unsupported, cancelled, failed, conflict, ...; anything else is recorded as failed) and
	/// <c>text</c> says why in plain words. The audit and the answer carry it; the first refusal counts.
	/// </summary>
	public static void Refuse( string outcome, string text )
	{
		Invocation().Refuse( outcome, text );
	}

	/// <summary>A command line (no / prefix) that undoes what the command being run did; the admin's Undo runs it. Several may be given.</summary>
	public static void Undo( string line )
	{
		Invocation().Undo( line );
	}

	public static bool HasArg( string name ) => Invocation().Arguments.Has( name );
	public static string ArgText( string name ) => Invocation().Arguments.Text( name );
	public static long ArgInteger( string name ) => Invocation().Arguments.Integer( name );
	public static double ArgNumber( string name ) => Invocation().Arguments.Number( name );
	public static bool ArgBoolean( string name ) => Invocation().Arguments.Boolean( name );

	/// <summary>A duration argument in seconds; 0 when permanent.</summary>
	public static long ArgSeconds( string name ) => Invocation().Arguments.Duration( name ).Seconds;

	/// <summary>The Steam ID a player argument named.</summary>
	public static string ArgPlayer( string name ) => Invocation().Arguments.Player( name );

	/// <summary>The online player a player argument named, or null when they aren't online.</summary>
	public static Connection ArgConnection( string name ) => State().FindPlayer( ArgPlayer( name ) );

	/// <summary>Cancels the event being handled (damage, spawn, tool, physgun, carry).</summary>
	public static void Cancel() => State().Cancel();

	/// <summary>Whether the player holds a permission (exact key).</summary>
	public static bool Has( Connection player, string permission )
	{
		var id = SuperuserHostState.PlayerId( player );
		return id is not null && State().Has( id, permission );
	}

	/// <summary>Whether the actor may use a permission against the player with this Steam ID (rank and immunity).</summary>
	public static bool MayAct( Connection actor, string permission, string target )
	{
		var id = SuperuserHostState.PlayerId( actor );
		var state = State();
		return id is not null && state.Resolver is not null && state.Resolver.MayAct( id, permission, target ).IsAllowed;
	}

	/// <summary>A line in the player's chat box.</summary>
	public static void Notify( Connection player, string text )
	{
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is not null && host.State is not null ) host.State.Notify( host, player, text );
	}

	/// <summary>Physgun grabs and hand pickups of this object reach the modules, where the game has them (players are always watched).</summary>
	public static void Watch( GameObject target )
	{
		State();
		var host = SuperuserHost.Find( Game.ActiveScene );
		var adapter = host.Adapter;
		if ( adapter is not null ) adapter.Watch( target );
	}

	static SuperuserHostState State()
	{
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is null || host.State is null ) throw new Exception( "This part of Superuser runs on the host only." );
		return host.State;
	}

	static SuperuserInvocation Invocation()
	{
		var invocation = State().Invocation;
		if ( invocation is null ) throw new Exception( "Command arguments and replies only exist while your module's OnCommand runs." );
		return invocation;
	}
}
