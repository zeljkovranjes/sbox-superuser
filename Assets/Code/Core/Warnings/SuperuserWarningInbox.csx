/// <summary>
/// The warnings players haven't seen yet, by Steam ID, oldest first: a warning is added when given and removed once the
/// player's machine confirms it showed it, so a player warned while offline (or who left before it arrived) sees it
/// when they next join. Kept as {"players":[{"steamId","records":[…]}]} (Superuser's file warnings.inbox). Bounded:
/// <see cref="MaximumPerPlayer"/> a player (the oldest dropped), <see cref="MaximumPlayers"/> players (the player
/// whose oldest warning is oldest dropped).
/// </summary>
public sealed class SuperuserWarningInbox
{
	public const int MaximumPlayers = 4000;
	public const int MaximumPerPlayer = 16;
	const string Where = "warnings.inbox";

	List<string> _players = new List<string>();
	List<List<string>> _records = new List<List<string>>();

	/// <summary>Goes up on every change (to tell whether it needs saving).</summary>
	public int Version { get; private set; }

	public int Count => _players.Count;

	/// <summary>The warning ids waiting for a player, oldest first (a copy; empty for none).</summary>
	public List<string> For( string steamId )
	{
		var index = _players.IndexOf( steamId ?? "" );
		return index < 0 ? new List<string>() : _records[index].ToList();
	}

	/// <summary>Adds a warning for a player (false when it was already there or the ids are malformed).</summary>
	public bool Add( string steamId, string recordId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) || !SuperuserModerationRecord.IsId( recordId ) ) return false;
		var index = _players.IndexOf( steamId );
		if ( index < 0 )
		{
			if ( _players.Count >= MaximumPlayers )
			{
				_players.RemoveAt( 0 );
				_records.RemoveAt( 0 );
			}

			_players.Add( steamId );
			_records.Add( new List<string>() );
			index = _players.Count - 1;
		}

		var records = _records[index];
		if ( records.Contains( recordId ) ) return false;
		records.Add( recordId );
		if ( records.Count > MaximumPerPlayer ) records.RemoveAt( 0 );
		Version++;
		return true;
	}

	/// <summary>Removes these warnings of a player; true when any was there.</summary>
	public bool Remove( string steamId, List<string> recordIds )
	{
		var index = _players.IndexOf( steamId ?? "" );
		if ( index < 0 || recordIds is null ) return false;
		var removed = 0;
		foreach ( var id in recordIds )
			if ( _records[index].Remove( id ) ) removed++;
		if ( _records[index].Count == 0 )
		{
			_players.RemoveAt( index );
			_records.RemoveAt( index );
		}

		if ( removed > 0 ) Version++;
		return removed > 0;
	}

	public JsonObject Write()
	{
		var players = new JsonArray();
		for ( var i = 0; i < _players.Count; i++ )
		{
			var player = new JsonObject();
			player["steamId"] = JsonValue.Create( _players[i] );
			player["records"] = SuperuserJson.TextArray( _records[i] );
			players.Add( player );
		}

		var json = new JsonObject();
		json["players"] = players;
		return json;
	}

	/// <summary>Reads the file's object; throws naming the bad field.</summary>
	public static SuperuserWarningInbox Read( JsonObject json )
	{
		var where = Where;
		SuperuserJson.Fields( json, "players", where );
		var inbox = new SuperuserWarningInbox();
		var players = SuperuserJson.Array( json, "players", MaximumPlayers, where );
		for ( var i = 0; i < players.Count; i++ )
		{
			var at = $"{where} player {i + 1}";
			var player = SuperuserJson.Item( players, i, at );
			SuperuserJson.Fields( player, "steamId,records", at );
			var steamId = SuperuserJson.Text( player, "steamId", SuperuserKey.MaximumLength, at );
			foreach ( var id in SuperuserJson.Texts( player, "records", MaximumPerPlayer, SuperuserModerationRecord.MaximumIdLength, at ) )
				if ( !inbox.Add( steamId, id ) ) throw new Exception( $"{at}: '{id}' is malformed or listed twice." );
		}

		inbox.Version = 0;
		return inbox;
	}
}
