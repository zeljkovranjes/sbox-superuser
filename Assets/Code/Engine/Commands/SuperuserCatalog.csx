/// <summary>
/// The commands one player may run, as sent to their client for the command bar and autocomplete:
/// {"rank":"moderator","commands":[{"name","syntax","description","aliases":[...],"arguments":[...help lines]}]}.
/// </summary>
public static class SuperuserCatalog
{
	public static string Write( SuperuserRankResolver resolver, SuperuserDispatcher dispatcher, string steamId )
	{
		var commands = new JsonArray();
		foreach ( var command in dispatcher.Catalog( resolver, steamId ) )
		{
			var json = new JsonObject();
			json["name"] = JsonValue.Create( command.Name );
			json["syntax"] = JsonValue.Create( command.Syntax() );
			json["description"] = JsonValue.Create( command.Description );
			json["aliases"] = SuperuserJson.TextArray( command.Aliases );
			json["arguments"] = SuperuserJson.TextArray( command.ArgumentHelp() );
			commands.Add( json );
		}

		var root = new JsonObject();
		root["rank"] = JsonValue.Create( resolver.RankGroup( steamId ) );
		root["commands"] = commands;
		return root.ToJsonString();
	}
}
