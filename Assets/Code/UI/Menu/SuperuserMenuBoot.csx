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
		// Under the loading screen (scene systems are made there): the menu's heaviest types compile now on machines
		// that had the menu before, so the first build in play is short. Players who never had it pay nothing
		if ( scene.IsEditor || !FileSystem.Data.FileExists( "superuser/ui.json" ) ) return;
		var started = System.DateTime.UtcNow.Ticks;
		// A whole throwaway menu, every section built once: a type's methods compile on their first call, not with
		// the type, so only running them moves the cost here (measured: a constructor alone left 360 ms steps in play)
		var data = new SuperuserMenuData();
		data.SetAccess( true, true, null );
		var root = new SuperuserMenuRoot();
		root.Data = data;
		for ( int i = 0; i < 48 && !root.Built; i++ ) root.Prepare();
		for ( int i = 0; i < 32 && root.Prewarm(); i++ )
		{
		}
		root.Delete( true );
		Log.Info( "Superuser menu: prewarmed while loading in " + ((System.DateTime.UtcNow.Ticks - started) / 10000.0).ToString( "0" ) + " ms" );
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
