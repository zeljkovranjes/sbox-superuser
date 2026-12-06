/// <summary>
/// The ranks file's data (kind "ranks", schema 1):
/// {"revision":3,"groups":[{"id","immunity","parents":[],"allow":[],"deny":[]}],"users":[{"steamId","groups":[],"allow":[],"deny":[]}]}.
/// Reading throws an Exception naming the bad field; the result is validated.
/// </summary>
public static class SuperuserRanksFormat
{
	public const string Kind = "ranks";
	public const int Schema = 1;

	public static JsonObject Write( SuperuserRanks ranks )
	{
		var groupArray = new JsonArray();
		foreach ( var group in ranks.Groups() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( group.Id );
			json["immunity"] = JsonValue.Create( group.Immunity );
			json["parents"] = SuperuserJson.TextArray( group.Parents() );
			WriteEntries( json, group.Permissions );
			groupArray.Add( json );
		}

		var userArray = new JsonArray();
		foreach ( var user in ranks.Users() )
		{
			var json = new JsonObject();
			json["steamId"] = JsonValue.Create( user.SteamId );
			json["groups"] = SuperuserJson.TextArray( user.Groups() );
			WriteEntries( json, user.Permissions );
			userArray.Add( json );
		}

		var data = new JsonObject();
		data["revision"] = JsonValue.Create( ranks.Revision );
		data["groups"] = groupArray;
		data["users"] = userArray;
		return data;
	}

	public static SuperuserRanks Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "revision,groups,users", "ranks" );
		var ranks = new SuperuserRanks( SuperuserJson.Long( data, "revision", "ranks" ) );
		var groups = SuperuserJson.Array( data, "groups", SuperuserRanks.MaximumGroups, "ranks" );
		for ( var i = 0; i < groups.Count; i++ )
		{
			var where = $"ranks group {i + 1}";
			var json = SuperuserJson.Item( groups, i, where );
			SuperuserJson.Fields( json, "id,immunity,parents,allow,deny", where );
			var immunity = SuperuserJson.Long( json, "immunity", where );
			if ( immunity < 0 || immunity > SuperuserGroup.MaximumImmunity ) throw new Exception( $"{where}: immunity must be 0-{SuperuserGroup.MaximumImmunity}." );
			var group = new SuperuserGroup( SuperuserJson.Text( json, "id", SuperuserKey.MaximumLength, where ), (int)immunity );
			foreach ( var parent in SuperuserJson.Texts( json, "parents", SuperuserGroup.MaximumParents, SuperuserKey.MaximumLength, where ) ) group.Inherit( parent );
			ReadEntries( json, group.Permissions, where );
			ranks.AddGroup( group );
		}

		var users = SuperuserJson.Array( data, "users", SuperuserRanks.MaximumUsers, "ranks" );
		for ( var i = 0; i < users.Count; i++ )
		{
			var where = $"ranks player {i + 1}";
			var json = SuperuserJson.Item( users, i, where );
			SuperuserJson.Fields( json, "steamId,groups,allow,deny", where );
			var user = new SuperuserRankUser( SuperuserJson.Text( json, "steamId", SuperuserKey.MaximumLength, where ) );
			foreach ( var groupId in SuperuserJson.Texts( json, "groups", SuperuserRankUser.MaximumGroups, SuperuserKey.MaximumLength, where ) ) user.Join( groupId );
			ReadEntries( json, user.Permissions, where );
			ranks.AddUser( user );
		}

		var problem = ranks.Validate();
		if ( problem is not null ) throw new Exception( "ranks: " + problem );
		return ranks;
	}

	static void WriteEntries( JsonObject json, SuperuserPermissionEntries entries )
	{
		var allow = new List<string>();
		var deny = new List<string>();
		foreach ( var key in entries.Keys() )
		{
			if ( entries.Effect( key ) == SuperuserPermissionEffect.Allow ) allow.Add( key );
			else deny.Add( key );
		}

		json["allow"] = SuperuserJson.TextArray( allow );
		json["deny"] = SuperuserJson.TextArray( deny );
	}

	static void ReadEntries( JsonObject json, SuperuserPermissionEntries entries, string where )
	{
		var max = SuperuserPermissionEntries.MaximumEntries;
		foreach ( var key in SuperuserJson.Texts( json, "allow", max, SuperuserKey.MaximumLength, where ) )
			entries.Set( key, SuperuserPermissionEffect.Allow );
		foreach ( var key in SuperuserJson.Texts( json, "deny", max, SuperuserKey.MaximumLength, where ) )
		{
			if ( entries.Effect( key ) != SuperuserPermissionEffect.Unset ) throw new Exception( $"{where}: '{key}' is both allowed and denied." );
			entries.Set( key, SuperuserPermissionEffect.Deny );
		}
	}
}
