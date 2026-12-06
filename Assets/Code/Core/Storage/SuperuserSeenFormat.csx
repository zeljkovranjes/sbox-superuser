/// <summary>
/// The seen players file's data (kind "players", schema 1, superuser/players.a.json and .b.json):
/// {"players":[{"id","name","names":[…],"first","last","sessions","playtime","addresses":[…]}]}, names and addresses
/// newest first. A session under way is saved as ended at the save (its playtime so far counted).
/// </summary>
public static class SuperuserSeenFormat
{
	public const string Kind = "players";
	public const int Schema = 1;

	public static JsonObject Write( SuperuserSeenBook book, long now )
	{
		var players = new JsonArray();
		foreach ( var player in book.All() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( player.SteamId );
			json["name"] = JsonValue.Create( player.Name );
			json["names"] = SuperuserJson.TextArray( player.Names() );
			json["first"] = JsonValue.Create( player.First );
			json["last"] = JsonValue.Create( player.Last );
			json["sessions"] = JsonValue.Create( (long)player.Sessions );
			json["playtime"] = JsonValue.Create( player.Playtime + (player.Since > 0 && now > player.Since ? now - player.Since : 0) );
			json["addresses"] = SuperuserJson.TextArray( player.Addresses() );
			players.Add( json );
		}

		var data = new JsonObject();
		data["players"] = players;
		return data;
	}

	public static SuperuserSeenBook Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "players", "players" );
		var book = new SuperuserSeenBook();
		var players = SuperuserJson.Array( data, "players", SuperuserSeenBook.MaximumPlayers, "players" );
		for ( var i = 0; i < players.Count; i++ ) book.Add( Player( SuperuserJson.Item( players, i, $"player {i + 1}" ), $"player {i + 1}" ) );
		return book;
	}

	static SuperuserSeenPlayer Player( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, "id,name,names,first,last,sessions,playtime,addresses", where );
		var sessions = SuperuserJson.Long( json, "sessions", where );
		if ( sessions < 0 || sessions > int.MaxValue ) throw new Exception( $"{where}: 'sessions' is out of range." );
		var player = new SuperuserSeenPlayer( SuperuserJson.Text( json, "id", 20, where ),
			SuperuserJson.Text( json, "name", SuperuserSeenPlayer.MaximumNameLength, where ), SuperuserJson.Long( json, "first", where ),
			SuperuserJson.Long( json, "last", where ), (int)sessions, SuperuserJson.Long( json, "playtime", where ) );
		player.Restore( SuperuserJson.Texts( json, "names", SuperuserSeenPlayer.KeptNames, SuperuserSeenPlayer.MaximumNameLength, where ),
			SuperuserJson.Texts( json, "addresses", SuperuserSeenPlayer.KeptAddresses, SuperuserSeenPlayer.MaximumAddressLength, where ) );
		return player;
	}
}
