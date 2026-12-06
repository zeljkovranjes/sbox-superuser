/// <summary>
/// The host's side of Maps: the favourites and recent maps (saved in the module's files), the staff who asked for the
/// state (answered again on every change, while they still hold playercommands.map), and one map change at a time:
/// checked on sbox.game (it must exist and be a map), counted down with chat announcements when asked to, then run as
/// /map or /restart through Superuser's commands as the admin who asked. A countdown lives in memory: a module restart
/// or a script reload drops it (nothing changes).
/// </summary>
public sealed class SuperuserMapsHost
{
	public const string FavouritesFile = "maps.favourites";
	public const string RecentFile = "maps.recent";
	const int MostWatchers = 64;
	const float CheckSeconds = 20f;
	const float LoadingSeconds = 20f;
	const float WarnSeconds = 10f;
	const int MostMapName = 256;

	SuperuserMapsLists _lists = new SuperuserMapsLists();
	SuperuserRateLimiter _limits = new SuperuserRateLimiter( 6, 2 );
	SuperuserMapsChange _change = new SuperuserMapsChange();
	List<Guid> _watchers = new List<Guid>();
	bool _recorded;
	float _recordedAt = -100f;

	/// <summary>Reads the saved favourites and recent maps; a file that can't be read keeps an empty list and is reported.</summary>
	public void Load()
	{
		try
		{
			var favourites = Superuser.ModuleRead( FavouritesFile );
			if ( favourites is not null ) _lists.ReadFavourites( favourites );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser maps: the favourites couldn't be read, there are none for now: " + e.Message );
		}

		try
		{
			var recent = Superuser.ModuleRead( RecentFile );
			if ( recent is not null ) _lists.ReadRecent( recent );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser maps: the recent maps couldn't be read, there are none for now: " + e.Message );
		}
	}

	// ---- Requests from staff

	public void AskState( SuperuserMapsNet net, Connection caller )
	{
		if ( !Allowed( net, caller, false ) ) return;
		Watch( caller );
		net.SendState( caller, State() );
	}

	public void AskChange( SuperuserMapsNet net, Connection caller, string map, int seconds )
	{
		if ( !Allowed( net, caller, true ) ) return;
		Watch( caller );
		map = (map ?? "").Trim();
		var restart = map == "";
		if ( !restart && !SuperuserMapsLists.IsIdent( map ) )
		{
			net.SendRefusal( caller, "That isn't a map's sbox.game ident, such as facepunch.construct." );
			return;
		}

		if ( seconds != 0 && seconds != 10 && seconds != 30 && seconds != 60 )
		{
			net.SendRefusal( caller, "The countdown is none, 10, 30 or 60 seconds." );
			return;
		}

		if ( _change.Stage != "" )
		{
			net.SendRefusal( caller, $"A map change to {_change.Title} is already under way; cancel it first." );
			return;
		}

		var current = CurrentMap();
		if ( restart && current == "" )
		{
			net.SendRefusal( caller, "The map being played can't be told, so it can't be restarted." );
			return;
		}

		_change.Begin( restart ? current : map, restart, seconds, caller );
		if ( restart ) Accepted( net, current );
		else net.Check( _change.Token, map );
		Push( net );
	}

	public void AskCancel( SuperuserMapsNet net, Connection caller )
	{
		if ( !Allowed( net, caller, true ) ) return;
		if ( _change.Stage != "checking" && _change.Stage != "counting" )
		{
			net.SendRefusal( caller, "No map change is waiting to be cancelled." );
			return;
		}

		var counting = _change.Stage == "counting";
		var title = _change.Title;
		_change.Clear();
		if ( counting ) Announce( $"The map change to {title} is cancelled." );
		Log.Info( $"Superuser maps: {caller.DisplayName} cancelled the map change to {title}." );
		Push( net );
	}

	// Permission (playercommands.map, checked on every request) and the per-connection budget
	bool Allowed( SuperuserMapsNet net, Connection caller, bool answer )
	{
		if ( caller is null || !Superuser.Has( caller, SuperuserMapsModule.ChangePermission ) )
		{
			if ( answer && caller is not null ) net.SendRefusal( caller, "You can't change the map: you need playercommands.map." );
			return false;
		}

		if ( _limits.Allow( caller.Id.ToString(), RealTime.Now, 1 ) ) return true;
		if ( answer ) net.SendRefusal( caller, "Too many requests; wait a moment." );
		return false;
	}

	void Watch( Connection caller )
	{
		if ( _watchers.Contains( caller.Id ) ) return;
		if ( _watchers.Count >= MostWatchers ) _watchers.RemoveAt( 0 );
		_watchers.Add( caller.Id );
	}

	// ---- The check on sbox.game, the countdown and the change

	/// <summary>sbox.game answered the check numbered <paramref name="token"/> (null: no such package, or no answer).</summary>
	public void Checked( SuperuserMapsNet net, int token, Package package )
	{
		if ( _change.Stage != "checking" || token != _change.Token ) return;
		var caller = Online( _change.By );
		var type = package is null ? "" : package.TypeName ?? "";
		var kind = type == "" ? "" : " (it's a " + type + ")";
		var refusal = package is null ? $"{_change.Map} isn't on sbox.game, or sbox.game couldn't be reached. Nothing changed."
			: type != "map" ? $"{_change.Map} isn't a map on sbox.game{kind}. Nothing changed." : null;
		if ( refusal is not null )
		{
			_change.Clear();
			if ( caller is not null ) net.SendRefusal( caller, refusal );
			Push( net );
			return;
		}

		Accepted( net, string.IsNullOrEmpty( package.Title ) ? _change.Map : package.Title );
		Push( net );
	}

	void Accepted( SuperuserMapsNet net, string title )
	{
		_change.Count( title, RealTime.Now );
		if ( _change.Seconds == 0 )
		{
			Run( net );
			return;
		}

		Announce( _change.Restart ? $"The server restarts in {_change.Seconds} s: everyone reloads." : $"The map changes to {title} in {_change.Seconds} s: everyone reloads." );
	}

	/// <summary>Every frame: the map being played joins the recent maps once, a check that took too long gives up, and the countdown runs.</summary>
	public void Tick( SuperuserMapsNet net )
	{
		Record( net );
		var stage = _change.Stage;
		if ( stage == "" ) return;
		var now = RealTime.Now;
		if ( stage == "checking" && now - _change.StartedAt > CheckSeconds ) Gave( net, "sbox.game didn't answer in time. Nothing changed." );
		else if ( stage == "loading" && now - _change.StartedAt > LoadingSeconds ) Gave( net, "" );
		else if ( stage == "counting" ) Count( net, now );
	}

	void Count( SuperuserMapsNet net, float now )
	{
		var left = _change.At - now;
		if ( left <= 0f )
		{
			Run( net );
			return;
		}

		if ( !_change.Warned && _change.Seconds > WarnSeconds && left <= WarnSeconds )
		{
			_change.Warned = true;
			Announce( _change.Restart ? "The server restarts in 10 s." : $"The map changes to {_change.Title} in 10 s." );
		}
	}

	// A check or a load that went quiet: stop waiting (the reason goes to the admin who asked)
	void Gave( SuperuserMapsNet net, string reason )
	{
		var caller = Online( _change.By );
		_change.Clear();
		if ( reason != "" && caller is not null ) net.SendRefusal( caller, reason );
		Push( net );
	}

	// The countdown is over: /map or /restart as the admin who asked, if they are still here and still allowed
	void Run( SuperuserMapsNet net )
	{
		var caller = Online( _change.By );
		var title = _change.Title;
		if ( caller is null || !Superuser.Has( caller, SuperuserMapsModule.ChangePermission ) )
		{
			_change.Clear();
			Announce( $"The map change to {title} is cancelled: the admin who asked for it left or lost the permission." );
			Push( net );
			return;
		}

		var line = _change.Restart ? "restart" : "map " + _change.Map;
		_change.Loading( RealTime.Now );
		Push( net );
		try
		{
			Superuser.Run( caller, line );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Superuser maps: /{line} couldn't run: {e.Message}" );
			_change.Clear();
			net.SendRefusal( caller, $"/{line} couldn't run: {e.Message}" );
			Push( net );
		}
	}

	static void Announce( string text )
	{
		var told = 0;
		foreach ( var player in Connection.All )
		{
			if ( ++told > 1024 ) return;
			Superuser.Notify( player, text );
		}
	}

	// ---- Favourites (/favouritemap, /unfavouritemap) and recent maps

	/// <summary>Runs /favouritemap (<paramref name="add"/>) or /unfavouritemap: saved before it is answered, with Undo.</summary>
	public void Favourite( SuperuserMapsNet net, string map, bool add )
	{
		map = (map ?? "").Trim().ToLowerInvariant();
		if ( !SuperuserMapsLists.IsIdent( map ) )
		{
			Superuser.Refuse( "invalid", $"'{map}' isn't a map's sbox.game ident, such as facepunch.construct." );
			return;
		}

		var outcome = add ? _lists.AddFavourite( map ) : (_lists.RemoveFavourite( map ) ? "removed" : "missing");
		if ( outcome == "exists" || outcome == "missing" )
		{
			Superuser.Refuse( "nochange", add ? $"{map} is already a favourite." : $"{map} isn't a favourite." );
			return;
		}

		if ( outcome == "full" )
		{
			Superuser.Refuse( "conflict", $"At most {SuperuserMapsLists.MostFavourites} maps can be favourites; take one off first." );
			return;
		}

		var unsaved = Superuser.ModuleWrite( FavouritesFile, _lists.WriteFavourites() );
		if ( unsaved is not null )
		{
			if ( add ) _lists.RemoveFavourite( map );
			else _lists.AddFavourite( map );
			Superuser.Refuse( "storage", "Not saved: " + unsaved );
			return;
		}

		Superuser.Reply( add ? $"Added {map} to the favourite maps." : $"Took {map} off the favourite maps." );
		Superuser.Undo( (add ? "unfavouritemap " : "favouritemap ") + map );
		Push( net );
	}

	// Once a second until it is known: the map being played goes to the front of the recent maps
	void Record( SuperuserMapsNet net )
	{
		if ( _recorded || RealTime.Now - _recordedAt < 1f ) return;
		_recordedAt = RealTime.Now;
		var map = CurrentMap();
		if ( map == "" ) return;
		_recorded = true;
		if ( !SuperuserMapsLists.IsIdent( map ) || !_lists.Loaded( map ) ) return;
		var unsaved = Superuser.ModuleWrite( RecentFile, _lists.WriteRecent() );
		if ( unsaved is not null ) Log.Warning( "Superuser maps: the recent maps couldn't be saved: " + unsaved );
		Push( net );
	}

	// ---- The state staff see

	/// <summary>{"map","favourites","recent","change":{"stage","map","title","restart","left","by"}}; change is absent when none is under way.</summary>
	string State()
	{
		var root = new JsonObject();
		var map = CurrentMap();
		root["map"] = JsonValue.Create( map.Length > MostMapName ? "" : map );
		root["favourites"] = SuperuserJson.TextArray( _lists.Favourites() );
		root["recent"] = SuperuserJson.TextArray( _lists.Recent() );
		if ( _change.Stage != "" )
		{
			var change = new JsonObject();
			change["stage"] = JsonValue.Create( _change.Stage );
			change["map"] = JsonValue.Create( _change.Map );
			change["title"] = JsonValue.Create( _change.Title );
			change["restart"] = JsonValue.Create( _change.Restart );
			change["left"] = JsonValue.Create( _change.Stage == "counting" ? Math.Max( 0, (int)Math.Ceiling( _change.At - RealTime.Now ) ) : 0 );
			change["by"] = JsonValue.Create( _change.ByName );
			root["change"] = change;
		}

		return root.ToJsonString();
	}

	// Everyone who asked and may still see it gets the new state; the others are forgotten
	void Push( SuperuserMapsNet net )
	{
		if ( _watchers.Count == 0 ) return;
		var json = State();
		for ( int i = _watchers.Count - 1; i >= 0; i-- )
		{
			var watcher = Online( _watchers[i] );
			if ( watcher is null || !Superuser.Has( watcher, SuperuserMapsModule.ChangePermission ) )
			{
				_watchers.RemoveAt( i );
				continue;
			}

			net.SendState( watcher, json );
		}
	}

	static Connection Online( Guid id )
	{
		var seen = 0;
		foreach ( var player in Connection.All )
		{
			if ( ++seen > 1024 ) break;
			if ( player.Id.Equals( id ) ) return player;
		}

		return null;
	}

	/// <summary>
	/// The map being played (an sbox.game ident when it was loaded from one), without a version; "" when it can't be
	/// told: the scene's map instance that loads the launch map, else any map instance.
	/// </summary>
	public static string CurrentMap()
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return "";
		var name = "";
		foreach ( var instance in scene.GetAllComponents<MapInstance>() )
		{
			if ( string.IsNullOrEmpty( instance.MapName ) ) continue;
			if ( name == "" || instance.UseMapFromLaunch ) name = instance.MapName;
			if ( instance.UseMapFromLaunch ) break;
		}

		var hash = name.IndexOf( '#' );
		return hash < 0 ? name : name.Substring( 0, hash );
	}
}
