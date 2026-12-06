/// <summary>
/// Maps: the Server section's Maps page. Staff with playercommands.map browse sbox.game's maps (on their own machine),
/// see the map being played, the server's favourites and its recent maps, and change the map or restart it: the host
/// checks the map on sbox.game, counts down with an announcement when asked to, then runs /map or /restart as the
/// admin (the player commands module's own permission, audit and reload). Owners keep the favourites
/// (/favouritemap, /unfavouritemap); the last ten maps loaded are remembered by the host.
/// </summary>
public sealed class SuperuserMapsModule : SuperuserModule
{
	/// <summary>Keeps the server's favourite maps.</summary>
	public const string FavouritesPermission = "maps.favourites";

	/// <summary>Changes the map or restarts it: the player commands module's key, which /map and /restart check again.</summary>
	public const string ChangePermission = "playercommands.map";

	public override string Id() => "maps";
	public override string Title() => "Maps";
	public override string Description() => "Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";
	public override string Requires() => "playercommands";

	public override void Start()
	{
		Superuser.Permission( FavouritesPermission, "Map favourites", "Add and remove the server's favourite maps.", "" );
		Superuser.Command( new SuperuserCommandDescriptor( "favouritemap", FavouritesPermission, "Add a map to the server's favourites.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Text( "map", "The map's package, such as facepunch.construct." ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "unfavouritemap", FavouritesPermission, "Take a map off the server's favourites.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Text( "map", "The map's package, such as facepunch.construct." ) ) );
		var net = SuperuserMapsNet.Ensure( Game.ActiveScene );
		if ( net.Host is null ) throw new Exception( "Maps start only on the host." );
	}

	public override void Stop()
	{
		var net = SuperuserMapsNet.Find( Game.ActiveScene );
		if ( net is not null ) net.GameObject.Destroy();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserMapsNet.Ensure( Game.ActiveScene );
		var host = net.Host;
		if ( host is null )
		{
			Superuser.Refuse( "unsupported", "Maps are still starting; try again in a moment." );
			return;
		}

		host.Favourite( net, Superuser.ArgText( "map" ), command == "favouritemap" );
	}
}
