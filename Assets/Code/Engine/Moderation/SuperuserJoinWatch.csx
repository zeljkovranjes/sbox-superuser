/// <summary>
/// Tells staff (holders of admin.players.history) when a returning offender or a flagged account joins: a ban that
/// ended lately, active warning points, recent kicks, a staff link to a banned account, a ban-evasion score, or a
/// module's flag (<see cref="Superuser.JoinAlert"/>, e.g. CAnticheat's). What one frame finds about a player goes out
/// as one notice; later finds (a score a few seconds on) follow as their own. The alert stays for staff's Home and
/// /alerts while the player is online, until dismissed.
/// </summary>
public sealed class SuperuserJoinWatch
{
	public const int MaximumAlerts = 32;

	List<SuperuserJoinAlert> _alerts = new List<SuperuserJoinAlert>();
	// New lines per player not yet told to staff (sent once a frame)
	Dictionary<string, List<string>> _untold = new Dictionary<string, List<string>>();
	// Players whose alert staff already heard (later lines say "more on")
	HashSet<string> _told = new HashSet<string>();

	/// <summary>Goes up whenever an alert is added, grows, is dismissed or goes (the player left).</summary>
	public int Version { get; private set; }

	/// <summary>The alerts of players online now, newest first (a copy).</summary>
	public List<SuperuserJoinAlert> Current() => _alerts.ToList();

	/// <summary>A player joined: what their history and staff decisions say, when the setting is on.</summary>
	public void Joined( SuperuserHostState state, Connection connection, string steamId )
	{
		if ( !Enabled( state ) ) return;
		var now = SuperuserHostState.Now();
		var days = (int)state.Settings.Registry.Number( SuperuserCoreSettings.AlertsDays );
		var lines = SuperuserReturningOffender.Reasons( state.Data.Ledger, state.Data.Punishment.Warnings, steamId, now, days );
		var identity = state.Data.Identities.Find( steamId );
		if ( identity is not null )
			foreach ( var banned in identity.Links().Take( 3 ) )
				lines.Add( $"Linked by staff to {banned}, a banned account." );
		foreach ( var line in lines ) Add( steamId, connection.DisplayName, line, true );
	}

	/// <summary>
	/// Something more about a player online now (a ban-evasion score, a module's flag); <c>tell</c>: staff hear it too
	/// (false when the caller told them already). Null when kept, else why not.
	/// </summary>
	public string Flag( SuperuserHostState state, string steamId, string line, bool tell )
	{
		if ( !Enabled( state ) ) return null;
		var connection = state.FindPlayer( steamId );
		if ( connection is null ) return $"{steamId} isn't online.";
		if ( string.IsNullOrWhiteSpace( line ) ) return "A join alert needs a line of text.";
		Add( steamId, connection.DisplayName, line, tell );
		return null;
	}

	void Add( string steamId, string name, string line, bool tell )
	{
		var alert = Find( steamId );
		if ( alert is null )
		{
			alert = new SuperuserJoinAlert( steamId, name, SuperuserHostState.Now() );
			_alerts.Insert( 0, alert );
			if ( _alerts.Count > MaximumAlerts )
			{
				_untold.Remove( _alerts[MaximumAlerts].SteamId );
				_alerts.RemoveAt( MaximumAlerts );
			}
		}

		if ( !alert.Add( line ) ) return;
		Version++;
		if ( !tell ) return;
		if ( !_untold.ContainsKey( steamId ) ) _untold[steamId] = new List<string>();
		_untold[steamId].Add( alert.Lines().Last() );
	}

	/// <summary>Sends what this frame found, one notice per player.</summary>
	public void Update( SuperuserHostState state, SuperuserHost host )
	{
		if ( _untold.Count == 0 ) return;
		foreach ( var steamId in _untold.Keys.ToList() )
		{
			var alert = Find( steamId );
			if ( alert is null ) continue;
			var head = _told.Contains( steamId ) ? $"Join alert, more on {alert.Name} ({steamId}):" : $"Join alert: {alert.Name} ({steamId}):";
			_told.Add( steamId );
			state.TellHolders( host, SuperuserPermissions.History, head + " " + string.Join( " ", _untold[steamId] ) + $" (/history {steamId})" );
		}

		_untold.Clear();
	}

	/// <summary>The player left: their alert goes.</summary>
	public void Left( string steamId )
	{
		_told.Remove( steamId );
		_untold.Remove( steamId );
		Dismiss( steamId );
	}

	/// <summary>Takes a player's alert off staff's Home; false when they had none.</summary>
	public bool Dismiss( string steamId )
	{
		for ( var i = 0; i < _alerts.Count; i++ )
		{
			if ( _alerts[i].SteamId != steamId ) continue;
			_alerts.RemoveAt( i );
			_untold.Remove( steamId );
			_told.Remove( steamId );
			Version++;
			return true;
		}

		return false;
	}

	/// <summary>The player's alert, or null.</summary>
	public SuperuserJoinAlert Find( string steamId )
	{
		foreach ( var alert in _alerts )
			if ( alert.SteamId == steamId ) return alert;
		return null;
	}

	static bool Enabled( SuperuserHostState state ) => state.Settings.Registry.Value( SuperuserCoreSettings.AlertsJoin ) == "true";
}
