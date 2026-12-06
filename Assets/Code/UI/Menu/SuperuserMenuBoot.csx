/// <summary>
/// Gives every machine playing a game scene its admin menu object (<see cref="SuperuserMenu.Ensure"/>), checked once a
/// frame until it exists. Holds nothing: a script reload makes a fresh one that finds the object already there.
/// </summary>
public sealed class SuperuserMenuBoot : GameObjectSystem
{
	GameObject _holder;

	public SuperuserMenuBoot( Scene scene ) : base( scene )
	{
		// The editor's own scene never gets a menu, and its listeners couldn't survive a reload
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Check, "SuperuserMenu" );
	}

	void Check()
	{
		if ( _holder.IsValid() ) return;
		_holder = SuperuserMenu.Ensure( Scene );
	}
}
