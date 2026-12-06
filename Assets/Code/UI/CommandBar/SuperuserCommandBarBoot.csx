/// <summary>
/// Gives every machine playing a game scene its command bar object (<see cref="SuperuserCommandBar.Ensure"/>), checked
/// at the start of each scene tick until it exists. An interface the engine calls, not a frame listener: a script
/// reload breaks the delegates the engine holds (Listen callbacks), never an interface call. Holds only the object it made.
/// </summary>
public sealed class SuperuserCommandBarBoot : GameObjectSystem, Component.ISceneStage
{
	GameObject _holder;

	public SuperuserCommandBarBoot( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( _holder.IsValid() || Scene.IsEditor ) return;
		_holder = SuperuserCommandBar.Ensure( Scene );
	}

	public void End()
	{
	}
}
