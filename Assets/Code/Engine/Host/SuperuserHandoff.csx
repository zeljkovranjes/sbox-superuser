/// <summary>
/// What Superuser hands the next host when the host leaves a player-hosted game (host migration). The host keeps one on
/// an object of its own that is never networked (NetworkMode.Never), so players never receive it; the engine's handoff
/// snapshot, sent only to the successor as the host leaves, is the one snapshot that includes such objects. It points at
/// the host's carried files (<see cref="SuperuserHandoffStore.Carried"/>, the live map: nothing is copied per change).
/// The successor takes it in <see cref="SuperuserHost"/>'s OnBecameHost and removes the object.
/// </summary>
public sealed class SuperuserHandoff : Component
{
	/// <summary>The handoff format (<see cref="SuperuserHandoffFiles.Schema"/>).</summary>
	[Property] public int Schema { get; set; }

	/// <summary>Whether the host's Superuser had loaded and every required file is carried.</summary>
	[Property] public bool Complete { get; set; }

	/// <summary>The players who hosted the game, comma separated (its owners on the next host).</summary>
	[Property] public string Hosts { get; set; } = "";

	/// <summary>Superuser's carried files by data path.</summary>
	[Property] public Dictionary<string, string> Files { get; set; }

	/// <summary>The host: the carrier, made when missing, pointing at what the state would hand over now. Cheap enough for every frame.</summary>
	public static SuperuserHandoff Keep( Scene scene, SuperuserHandoff carrier, SuperuserHostState state )
	{
		if ( carrier is null || carrier.GameObject is null || carrier.GameObject.IsDestroyed ) carrier = Make( scene );
		var handoff = state.Handoff;
		carrier.Schema = SuperuserHandoffFiles.Schema;
		carrier.Files = handoff.Carried;
		carrier.Complete = state.IsReady && handoff.IsComplete;
		carrier.Hosts = state.HandoffHosts;
		return carrier;
	}

	/// <summary>A carrier in the scene other than <c>own</c>: what a previous host handed over, or null.</summary>
	public static SuperuserHandoff Received( Scene scene, SuperuserHandoff own )
	{
		if ( scene is null ) return null;
		foreach ( var carrier in scene.GetAllComponents<SuperuserHandoff>() )
			if ( carrier != own && !carrier.GameObject.IsDestroyed ) return carrier;
		return null;
	}

	// Host-only, kept out of saves and of Sandbox's map cleanup (hidden)
	static SuperuserHandoff Make( Scene scene )
	{
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser handoff";
		holder.NetworkMode = NetworkMode.Never;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		return holder.Components.Create<SuperuserHandoff>();
	}
}
