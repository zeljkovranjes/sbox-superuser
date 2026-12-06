/// <summary>
/// Gives every machine playing a game scene its command bar object (<see cref="SuperuserCommandBar.Ensure"/>), checked
/// once a frame until it exists. Holds nothing: a script reload makes a fresh one that finds the object already there.
/// </summary>
public sealed class SuperuserCommandBarBoot : GameObjectSystem
{
	GameObject _holder;

	public SuperuserCommandBarBoot( Scene scene ) : base( scene )
	{
		// The editor's own scene never gets a bar, and its listeners couldn't survive a reload
		if ( scene.IsEditor ) return;
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Check, "SuperuserCommandBar" );
	}

	void Check()
	{
		if ( _holder.IsValid() ) return;
		_holder = SuperuserCommandBar.Ensure( Scene );
	}
}
