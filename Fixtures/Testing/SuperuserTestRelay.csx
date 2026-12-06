/// <summary>
/// Dev-only (outside Assets/, never shipped): lets a test on the host make a joined player's own machine run a
/// Superuser command through the real network path, and report what that machine heard back.
/// </summary>
public sealed class SuperuserTestRelay : Component
{
	/// <summary>The host asks the player named <c>name</c> to run <c>line</c> as themself.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Do( string name, string line )
	{
		if ( Networking.IsHost || Connection.Local is null || Connection.Local.DisplayName != name ) return;
		Superuser.Run( Connection.Local, line );
	}

	/// <summary>The host asks the player named <c>name</c> what they heard; they answer with <see cref="Report"/>.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Ask( string name, string question )
	{
		if ( Networking.IsHost || Connection.Local is null || Connection.Local.DisplayName != name ) return;
		var host = SuperuserHost.Find( Scene );
		var answers = host is null ? "no host" : string.Join( " | ", host.Client.Answers() );
		var muted = new List<string>();
		foreach ( var connection in Connection.All )
			if ( SandboxVoice.IsMuted( connection.SteamId ) ) muted.Add( connection.DisplayName );
		var catalog = host is null ? "" : host.Client.Catalog;
		Report( $"{question}: answers=[{answers}] muted=[{string.Join( ",", muted )}] catalog={catalog.Length} ranks={host?.Ranks} gagged={host?.Gagged}" );
	}

	[Rpc.Host]
	public void Report( string text )
	{
		Log.Info( $"[relay {Rpc.Caller?.DisplayName}] {text}" );
	}
}
