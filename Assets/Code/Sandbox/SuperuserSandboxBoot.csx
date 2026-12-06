/// <summary>
/// Sandbox: spawns Superuser's networked object, with <see cref="SuperuserHost"/> and the Sandbox adapter, on the host
/// when the first player arrives (the listen host's own join, or the first to connect to a dedicated server) and again
/// after a save load replaces the scene while players stay connected.
/// </summary>
public sealed class SuperuserSandboxBoot : GameObjectSystem, Global.IConnectionEvents, Global.ISaveEvents
{
	public SuperuserSandboxBoot( Scene scene ) : base( scene )
	{
	}

	public void OnConnecting( ConnectingEvent e ) => Spawn();

	public void OnPlayerJoined( PlayerData playerData ) => Spawn();

	public void AfterLoad( string filename ) => Spawn();

	void Spawn()
	{
		if ( Scene.IsEditor || !SuperuserHost.IsHostMachine() || SuperuserHost.Find( Scene ) is not null ) return;
		var holder = Scene.CreateObject( true );
		holder.Name = "Superuser";
		// Hidden: Sandbox's whole-map cleanup skips hidden objects, so the cleanup leaves Superuser running
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		holder.Components.Create<SuperuserHost>();
		holder.Components.Create<SuperuserSandboxAdapter>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
	}
}
