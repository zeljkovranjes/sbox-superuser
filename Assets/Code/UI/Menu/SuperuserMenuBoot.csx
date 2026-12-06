/// <summary>
/// Gives every machine playing a game scene its admin menu object (<see cref="SuperuserMenu.Ensure"/>), checked at the
/// start of each scene tick until it exists, and lets the open menu steer the input there, before the player's
/// controller reads it (<see cref="SuperuserMenu.Steer"/>). An interface the engine calls, not a frame listener: a
/// script reload breaks the delegates the engine holds (Listen callbacks), never an interface call.
/// </summary>
public sealed class SuperuserMenuBoot : GameObjectSystem, Component.ISceneStage
{
	GameObject _holder;
	SuperuserMenu _menu;

	public SuperuserMenuBoot( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( Scene.IsEditor ) return;
		if ( !_holder.IsValid() )
		{
			_holder = SuperuserMenu.Ensure( Scene );
			_menu = null;
		}
		if ( _menu is null && _holder.IsValid() ) _menu = _holder.GetComponent<SuperuserMenu>();
		// Before any component's update: the open menu takes the look (and the movement when frozen) from the player
		if ( _menu is not null && _menu.IsValid() ) _menu.Steer();
	}

	public void End()
	{
	}
}
