/// <summary>
/// What a player can reach and see from where the host sees them, and what the server's rules let them touch: shared by
/// the prop checks. Only the map's walls block sight (the world and anything static); props, players and triggers don't.
/// </summary>
public static class CAnticheatReach
{
	// Third-person cameras sit behind the eyes: the farthest believed, and the step looked along
	const float MostCameraReach = 512f;
	const float CameraStep = 32f;
	const int MostGuns = 256;
	const float FootRadius = 12f;
	const float FloorDepth = 32f;

	/// <summary>The player's Player (null for none, or one that left).</summary>
	public static Player PlayerOf( Connection connection ) => connection is null ? null : Player.FindForConnection( connection );

	/// <summary>The physgun a player's machine controls (null for none).</summary>
	public static Physgun PhysgunOf( Connection connection )
	{
		if ( connection is null ) return null;
		var player = PlayerOf( connection );
		var owned = player is null ? null : player.GameObject.Components.Get<Physgun>( FindMode.EverythingInSelfAndDescendants );
		if ( owned is not null ) return owned;
		var seen = 0;
		foreach ( var gun in Game.ActiveScene.GetAllComponents<Physgun>() )
		{
			if ( ++seen > MostGuns ) return null;
			if ( gun.Network.Owner == connection ) return gun;
		}

		return null;
	}

	/// <summary>Whether the physgun holds or pulls <paramref name="root"/> right now (its synced grab, as the host has it).</summary>
	public static bool Holds( Physgun gun, GameObject root )
	{
		if ( gun is null || root is null ) return false;
		var held = gun._state.GameObject;
		var hovered = gun._stateHovered.GameObject;
		return (held is not null && held.IsValid() && held.Root == root) || (hovered is not null && hovered.IsValid() && hovered.Root == root);
	}

	/// <summary>
	/// Whether <paramref name="point"/> can be seen from the player's eyes, or from anywhere their third-person camera can
	/// sit (behind the eyes along their view), with none of the map's walls more than <paramref name="slack"/> units before it.
	/// </summary>
	public static bool Sees( Player player, Vector3 point, GameObject target, float slack )
	{
		var eye = player.EyeTransform;
		var controller = player.Controller;
		var reach = controller is null ? 0f : Math.Min( controller.CameraOffset.Length, MostCameraReach );
		var back = eye.Rotation.Backward;
		for ( float t = 0; t <= reach + 0.5f; t += CameraStep )
		{
			if ( Clear( player, eye.Position + back * Math.Min( t, reach ), point, target, slack ) ) return true;
		}

		return false;
	}

	/// <summary>The first of the map's walls between the player's eyes and the point ("" when none).</summary>
	public static string Wall( Player player, Vector3 point, GameObject target )
	{
		var result = Trace( player, player.EyeTransform.Position, point, target );
		if ( !result.Hit ) return "";
		return result.GameObject is null ? "the world" : result.GameObject.Name;
	}

	static bool Clear( Player player, Vector3 from, Vector3 to, GameObject target, float slack )
	{
		var result = Trace( player, from, to, target );
		return !result.Hit || result.EndPosition.Distance( to ) <= slack;
	}

	static SceneTraceResult Trace( Player player, Vector3 from, Vector3 to, GameObject target )
	{
		var trace = player.Scene.Trace.Ray( from, to )
			.IgnoreDynamic()
			.WithoutTags( "player", "playercontroller", "trigger", "playerclip", "ragdoll" )
			.IgnoreGameObjectHierarchy( player.GameObject.Root );
		if ( target is not null && target.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( target.Root );
		return trace.Run();
	}

	/// <summary>Whether the server's rules let the player select the object with the toolgun (asked of the object, as Sandbox asks it).</summary>
	public static bool MaySelect( GameObject root, Connection player )
	{
		var ask = new IToolgunEvent.SelectEvent { User = player };
		root.RunEvent<IToolgunEvent>( x => x.OnToolgunSelect( ask ) );
		return !ask.Cancelled;
	}

	/// <summary>The root of what the player stands on (null for nothing, the world or another player).</summary>
	public static GameObject Underfoot( Player player )
	{
		var at = player.WorldPosition;
		var feet = new BBox( new Vector3( -FootRadius, -FootRadius, 0f ), new Vector3( FootRadius, FootRadius, 2f ) );
		var under = player.Scene.Trace.Box( feet, at + Vector3.Up * 4f, at + Vector3.Down * FloorDepth )
			.IgnoreGameObjectHierarchy( player.GameObject.Root )
			.WithoutTags( "trigger", "ragdoll", "player" )
			.Run();
		if ( !under.Hit || under.GameObject is null ) return null;
		var root = under.GameObject.Root;
		return root.Tags.Has( "world" ) ? null : root;
	}

	/// <summary>A short name for an object in a flag ("" for none).</summary>
	public static string Name( GameObject thing ) => thing is null ? "" : thing.Name ?? "";
}
