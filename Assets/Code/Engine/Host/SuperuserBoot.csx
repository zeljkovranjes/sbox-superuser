/// <summary>Spawns Superuser's networked object when the host starts a game scene.</summary>
public sealed class SuperuserBoot : GameObjectSystem, ISceneStartup
{
	public SuperuserBoot( Scene scene ) : base( scene )
	{
	}

	public void OnHostInitialize()
	{
		if ( Scene.IsEditor || SuperuserHost.Find( Scene ) is not null ) return;
		var holder = new GameObject( true, "Superuser" );
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		holder.Components.Create<SuperuserHost>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
	}
}
