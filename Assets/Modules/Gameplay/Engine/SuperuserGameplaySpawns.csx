/// <summary>
/// What a spawn is (a weapon, an NPC, a vehicle, a dupe, a prop or another entity, and whether it comes from the
/// Workshop) and whether the player's rank may spawn it, from the spawner Sandbox is about to use.
/// </summary>
public static class SuperuserGameplaySpawns
{
	const int MaximumDupeTypes = 4096;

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
		if ( inside is not null ) return $"That dupe holds {Plural( inside )}, which you can't spawn here.";

		if ( IsCloud( spawner ) && !Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnCloud, player ) )
			return "You can't spawn Workshop content here.";
		return null;
	}

	/// <summary>weapon, npc, vehicle, dupe, prop or entity.</summary>
	public static string Kind( ISpawner spawner )
	{
		if ( spawner is DuplicatorSpawner ) return "dupe";
		var prefab = spawner.Prefab;
		if ( prefab is not null )
		{
			if ( prefab.Components.Get<BaseCombatWeapon>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "weapon";
			if ( prefab.Components.Get<BaseNpc>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "npc";
			if ( prefab.Components.Get<FourWheelVehicle>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "vehicle";
		}

		return spawner is PropSpawner || spawner is MountSpawner ? "prop" : "entity";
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

	// A dupe brings what it holds: each component type its objects carry ("__type" in the saved objects) is checked
	// against the switch of its kind. Null when every kind is allowed, else the first refused kind.
	static string DupeRefusal( Connection player, DuplicatorSpawner dupe )
	{
		var json = dupe.Json ?? "";
		var at = 0;
		for ( var i = 0; i < MaximumDupeTypes; i++ )
		{
			at = json.IndexOf( "\"__type\"", at );
			if ( at < 0 ) return null;
			var open = json.IndexOf( '"', json.IndexOf( ':', at ) + 1 );
			var close = open < 0 ? -1 : json.IndexOf( '"', open + 1 );
			if ( close < 0 ) return null;
			var kind = DupeKind( json.Substring( open + 1, close - open - 1 ) );
			at = close + 1;
			if ( kind is not null && !Superuser.SettingBoolFor( Key( kind ), player ) ) return kind;
		}

		return null;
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
