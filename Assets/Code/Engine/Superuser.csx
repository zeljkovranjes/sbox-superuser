/// <summary>
/// Superuser for other code. On the host: run commands, check ranks and message players. On a player's machine only
/// <see cref="Run"/> works: it asks the host, which checks everything again.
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
		else host.SendAnswer( caller, SuperuserCommandRunner.AnswerJson( "", result.Outcome, result.Message ) );
	}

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

	static SuperuserHostState State()
	{
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is null || host.State is null ) throw new Exception( "This part of Superuser runs on the host only." );
		return host.State;
	}

}
