/// <summary>
/// Superuser in Sandbox: Sandbox's admins are owners, a banned player is turned away before loading in, a gag mutes the
/// player in Sandbox's voice mute list on every machine. Lives on Superuser's object, so it exists on every machine.
/// </summary>
public sealed class SuperuserSandboxAdapter : SuperuserGameAdapter, Global.IConnectionEvents
{
	const int MaximumGagged = 256;

	HashSet<string> _silenced = new HashSet<string>();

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

	public void OnConnecting( ConnectingEvent e )
	{
		var state = State();
		if ( state is null || e.Cancelled ) return;
		var reason = state.Refusal( e.Client );
		if ( reason is null ) return;
		e.Cancelled = true;
		e.Reason = reason;
	}

	SuperuserHostState State()
	{
		var host = SuperuserHost.Find( Scene );
		return host is null ? null : host.State;
	}
}
