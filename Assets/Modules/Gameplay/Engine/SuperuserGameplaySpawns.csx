/// <summary>
/// What a spawn is (a weapon, an NPC, a vehicle, a dupe, a prop or another entity, and whether it comes from the
/// Workshop) and whether the player's rank may spawn it, from the spawner Sandbox is about to use.
/// </summary>
public static class SuperuserGameplaySpawns
{
	// Objects, components and values a dupe may hold for its contents check
	const int MaximumDupeNodes = 65536;

	/// <summary>Why the player may not spawn this, or null when they may.</summary>
	public static string Refusal( Connection player, ISpawner spawner )
	{
		var kind = Kind( spawner );
		if ( kind == "weapon" )
		{
			var name = SuperuserGameplayHooks.WeaponName( spawner.Prefab );
			var allowed = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsAllowed, player );
			var denied = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsDenied, player );
			if ( !SuperuserGameplayNames.Allows( name, allowed, denied ) ) return $"You can't use the {name} here.";
		}
		else if ( !Superuser.SettingBoolFor( Key( kind ), player ) ) return $"You can't spawn {Plural( kind )} here.";
		var dupe = spawner as DuplicatorSpawner;
		var inside = dupe is null || kind != "dupe" ? null : DupeRefusal( player, dupe );
		if ( inside == "large" ) return "That dupe is too large to check here.";
		if ( inside is not null ) return $"That dupe holds {Plural( inside )}, which you can't spawn here.";

		if ( IsCloud( spawner ) && !Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnCloud, player ) )
			return "You can't spawn Workshop content here.";
		return null;
	}

	/// <summary>weapon, npc, vehicle, dupe, prop or entity.</summary>
	public static string Kind( ISpawner spawner )
	{
		if ( spawner is DuplicatorSpawner ) return "dupe";
		var kind = PrefabKind( spawner.Prefab );
		if ( kind is not null ) return kind;
		return spawner is PropSpawner || spawner is MountSpawner ? "prop" : "entity";
	}

	// weapon, npc or vehicle by what the prefab carries; null for anything else (or no prefab)
	static string PrefabKind( GameObject prefab )
	{
		if ( prefab is null ) return null;
		if ( prefab.Components.Get<BaseCombatWeapon>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "weapon";
		if ( prefab.Components.Get<BaseNpc>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "npc";
		if ( prefab.Components.Get<FourWheelVehicle>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "vehicle";
		return null;
	}

	// Downloaded from the Workshop: a package ident rather than a file of the game or a mounted game, or a dupe that
	// installs Workshop packages for its objects
	static bool IsCloud( ISpawner spawner )
	{
		if ( spawner is MountPrefabSpawner || spawner is MountSpawner ) return false;
		var dupe = spawner as DuplicatorSpawner;
		if ( dupe is not null ) return dupe.Dupe is not null && dupe.Dupe.Packages is not null && dupe.Dupe.Packages.Count > 0;
		return !string.IsNullOrEmpty( spawner.FullIdent );
	}

	// A dupe brings what it holds: each component type its objects carry ("__type") is checked against the switch of
	// its kind, and so is each prefab its objects are instances of ("__Prefab"). Read from the parsed objects, so escaped
	// names can't hide them. Null when every kind is allowed, else the first refused kind ("large" past the bound)
	static string DupeRefusal( Connection player, DuplicatorSpawner dupe )
	{
		var objects = dupe.Dupe is null ? null : dupe.Dupe.Objects;
		if ( objects is null ) return null;
		var stack = new List<JsonNode>();
		var seen = new HashSet<string>();
		stack.Add( objects );
		var pushed = 1;
		while ( stack.Count > 0 )
		{
			var node = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			var array = node as JsonArray;
			if ( array is not null )
			{
				foreach ( var item in array )
				{
					if ( item is null ) continue;
					if ( ++pushed > MaximumDupeNodes ) return "large";
					stack.Add( item );
				}

				continue;
			}

			var obj = node as JsonObject;
			if ( obj is null ) continue;
			var kind = DupeKind( Text( obj["__type"] ) ?? "" );
			if ( kind is not null && !Superuser.SettingBoolFor( Key( kind ), player ) ) return kind;
			var prefab = obj["__Prefab"];
			var path = prefab is JsonObject ? Text( prefab["Path"] ) : Text( prefab );
			if ( path is not null && seen.Add( path ) )
			{
				kind = PrefabKind( GameObject.GetPrefab( path ) );
				if ( kind is not null && kind != "weapon" && !Superuser.SettingBoolFor( Key( kind ), player ) ) return kind;
			}

			foreach ( var field in obj )
			{
				if ( field.Value is null || field.Value is JsonValue ) continue;
				if ( ++pushed > MaximumDupeNodes ) return "large";
				stack.Add( field.Value );
			}
		}

		return null;
	}

	// A JSON value's text (a string's without quotes or escapes), or null for objects, arrays and missing names
	static string Text( JsonNode node )
	{
		var value = node as JsonValue;
		return value is null ? null : value.ToString();
	}

	static string DupeKind( string type )
	{
		if ( type.EndsWith( "FourWheelVehicle" ) ) return "vehicle";
		if ( type.EndsWith( "Npc" ) ) return "npc";
		if ( type.EndsWith( ".Prop" ) || type == "Prop" ) return "prop";
		if ( type.EndsWith( "Entity" ) ) return "entity";
		return null;
	}

	static string Key( string kind )
	{
		if ( kind == "npc" ) return SuperuserGameplaySettings.SpawnNpcs;
		if ( kind == "vehicle" ) return SuperuserGameplaySettings.SpawnVehicles;
		if ( kind == "dupe" ) return SuperuserGameplaySettings.SpawnDupes;
		if ( kind == "prop" ) return SuperuserGameplaySettings.SpawnProps;
		return SuperuserGameplaySettings.SpawnEntities;
	}

	static string Plural( string kind )
	{
		if ( kind == "npc" ) return "NPCs";
		if ( kind == "entity" ) return "entities";
		return kind + "s";
	}
}
