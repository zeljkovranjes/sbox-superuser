/// <summary>
/// What CAnticheat needs to know about the players online: each one's rank and immunity (from Superuser's shared
/// rank list, read again only when it changes), who counts as staff (a rank above everyone's default), and their
/// trails for evidence: position and aim sampled a few times a second from each player's controller, shots as they land.
/// </summary>
public sealed class CAnticheatPlayers
{
	const double SampleSeconds = 0.25;
	const int MostPlayers = 256;

	string _ranksText;
	Dictionary<string, string> _ranks = new Dictionary<string, string>();
	Dictionary<string, long> _immunity = new Dictionary<string, long>();
	double _sampledAt = -100;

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

	/// <summary>Samples every player's position and aim into their trail, a few times a second.</summary>
	public void Sample( Scene scene, CAnticheatEvidence evidence )
	{
		var now = RealTime.Now;
		if ( now - _sampledAt < SampleSeconds ) return;
		_sampledAt = now;
		var seen = 0;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
		{
			if ( ++seen > MostPlayers ) return;
			var owner = controller.GameObject.Network.Owner;
			if ( owner is null ) continue;
			var trail = evidence.Trail( owner.SteamId.ToString() );
			if ( trail is null ) continue;
			var at = controller.WorldPosition;
			var aim = controller.EyeAngles;
			trail.Sample( now, at.x, at.y, at.z, aim.pitch, aim.yaw );
		}
	}

	/// <summary>A hit: on the attacking player's trail, who was hit and from how far.</summary>
	public void Shot( CAnticheatEvidence evidence, GameObject victim, GameObject attacker )
	{
		if ( victim is null || attacker is null ) return;
		var owner = attacker.Root.Network.Owner;
		if ( owner is null ) return;
		var trail = evidence.Trail( owner.SteamId.ToString() );
		if ( trail is null ) return;
		var target = victim.Root.Network.Owner;
		var name = target is null ? victim.Root.Name : target.DisplayName;
		trail.Shot( RealTime.Now, name, attacker.WorldPosition.Distance( victim.WorldPosition ) );
	}
}
