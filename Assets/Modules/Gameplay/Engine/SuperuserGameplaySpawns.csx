/// <summary>
/// What a spawn is (a weapon, an NPC, a vehicle, a dupe, a prop or another entity, and whether it comes from the
/// Workshop) and whether the player's rank may spawn it, from the spawner Sandbox is about to use.
/// </summary>
public static class SuperuserGameplaySpawns
{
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

	// Downloaded from the Workshop: a package ident rather than a file of the game or a mounted game
	static bool IsCloud( ISpawner spawner )
	{
		if ( spawner is MountPrefabSpawner || spawner is MountSpawner ) return false;
		return !string.IsNullOrEmpty( spawner.FullIdent );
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
