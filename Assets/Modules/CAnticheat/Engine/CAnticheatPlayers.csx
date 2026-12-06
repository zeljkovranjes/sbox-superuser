/// <summary>
/// What CAnticheat needs to know about the players online: each one's rank and immunity (from Superuser's shared
/// rank list, read again only when it changes), who counts as staff (a rank above everyone's default), and their
/// histories: position, aim and footing each host frame from each player's controller, attacks and claimed hits as they come.
/// </summary>
public sealed class CAnticheatPlayers
{
	const double HookSeconds = 1;
	// Ticks at most 100 a second, so a fast host keeps several seconds in the ring
	const double TickGap = 0.01;
	const float FootRadius = 12f;
	const float GroundReach = 6f;
	const int MostPlayers = 256;

	string _ranksText;
	Dictionary<string, string> _ranks = new Dictionary<string, string>();
	Dictionary<string, long> _immunity = new Dictionary<string, long>();
	double _hookedAt = -100;

	/// <summary>The player's rank id ("" when unknown).</summary>
	public string Rank( Scene scene, string steamId )
	{
		Refresh( scene );
		return steamId is not null && _ranks.ContainsKey( steamId ) ? _ranks[steamId] : "";
	}

	/// <summary>Whether the player holds a rank above the least immunity online: staff, for the name check.</summary>
	public bool IsStaff( Scene scene, string steamId )
	{
		Refresh( scene );
		return steamId is not null && _immunity.ContainsKey( steamId ) && _immunity[steamId] > 0;
	}

	/// <summary>The names of the staff online, but for <paramref name="except"/> (a Steam ID).</summary>
	public List<string> StaffNames( Scene scene, string except )
	{
		var names = new List<string>();
		foreach ( var connection in Connection.All )
		{
			var id = connection.SteamId.ToString();
			if ( id != except && IsStaff( scene, id ) ) names.Add( connection.DisplayName );
		}

		return names;
	}

	void Refresh( Scene scene )
	{
		var host = SuperuserHost.Find( scene );
		var text = host is null ? "" : host.Ranks ?? "";
		if ( text == _ranksText ) return;
		_ranksText = text;
		_ranks.Clear();
		_immunity.Clear();
		if ( text == "" ) return;
		try
		{
			var players = (JsonNode.Parse( text ) as JsonObject)["players"] as JsonArray;
			for ( int i = 0; players is not null && i < players.Count && i < MostPlayers; i++ )
			{
				var player = players[i] as JsonObject;
				if ( player is null ) continue;
				var id = player["steamId"].GetValue<string>();
				_ranks[id] = player["rank"].GetValue<string>();
				_immunity[id] = player["immunity"].GetValue<long>();
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "CAnticheat: the rank list couldn't be read: " + e.Message );
		}
	}

	/// <summary>
	/// Records every player's position, aim and footing into their history, once a host frame, and hooks new players'
	/// weapons (about once a second).
	/// </summary>
	public void Sample( Scene scene, CAnticheatEvidence evidence, CAnticheatModule module )
	{
		var now = RealTime.Now;
		var hook = now - _hookedAt >= HookSeconds;
		if ( hook ) _hookedAt = now;
		var seen = 0;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
		{
			if ( ++seen > MostPlayers ) return;
			var owner = controller.GameObject.Network.Owner;
			if ( owner is null ) continue;
			var history = evidence.History( owner.SteamId.ToString() );
			if ( history is null ) continue;
			if ( hook ) CAnticheatFireHook.Attach( controller.GameObject, module );
			var at = controller.WorldPosition;
			var aim = controller.EyeAngles;
			if ( now - history.TickedAt < TickGap ) continue;
			history.Tick( now, at.x, at.y, at.z, aim.pitch, aim.yaw, Grounded( scene, controller, at ) );
		}
	}

	// Something under the feet within a few units: the world, a prop or another player (never the player's own body)
	static bool Grounded( Scene scene, PlayerController controller, Vector3 at )
	{
		var feet = new BBox( new Vector3( -FootRadius, -FootRadius, 0f ), new Vector3( FootRadius, FootRadius, 2f ) );
		var trace = scene.Trace.Box( feet, at + Vector3.Up * 4f, at + Vector3.Down * GroundReach )
			.IgnoreGameObjectHierarchy( controller.GameObject.Root )
			.WithoutTags( "trigger", "ragdoll" )
			.Run();
		return trace.Hit;
	}

	/// <summary>A hit claimed for the attacking player (from the damage the host is about to apply).</summary>
	public void Hit( CAnticheatEvidence evidence, Connection attacker, string weapon, string victim, Vector3 origin, Vector3 position, float damage, bool head )
	{
		var history = evidence.History( attacker.SteamId.ToString() );
		if ( history is null ) return;
		var direction = (position - origin).Normal;
		history.Fire( RealTime.Now, true, weapon, origin.x, origin.y, origin.z, direction.x, direction.y, direction.z, victim, position.x, position.y, position.z, damage, head );
	}

	/// <summary>An attack the host heard from a player's weapon, along the weapon's aim as the host sees it.</summary>
	public void Attack( CAnticheatEvidence evidence, Connection attacker, string weapon, Ray aim )
	{
		var history = evidence.History( attacker.SteamId.ToString() );
		if ( history is null ) return;
		var o = aim.Position;
		var d = aim.Forward;
		history.Fire( RealTime.Now, false, weapon, o.x, o.y, o.z, d.x, d.y, d.z, "", 0f, 0f, 0f, 0f, false );
	}
}
