/// <summary>
/// Everything Superuser knows on the host: the saved data (loaded across frames at start), who is online, the rank
/// resolver, the commands and the staff notices. Lives in <see cref="SuperuserHost"/>'s field on the
/// host only; every request and event reaches it through that component.
/// </summary>
public sealed class SuperuserHostState
{
	const float TrackSeconds = 0.25f;
	const float SyncSeconds = 1f;
	const float SaveRetrySeconds = 5f;
	const float BackupCheckSeconds = 60f;
	const float SlowNoticeSeconds = 5f;
	const int KeptNotices = 20;
	const int NoticesOnJoin = 5;
	const float RefusalAuditSeconds = 60f;
	const int MaximumRefusalKeys = 2048;
	const int StaffOnlyAuditParts = 10;
	const int MaximumAwaiting = 64;
	const int MaximumFlushSaves = 12;

	SuperuserDataStore _store = new SuperuserDataStore();
	SuperuserData _data = new SuperuserData();
	SuperuserDispatcher _dispatcher = new SuperuserDispatcher();
	SuperuserRankResolver _resolver;
	HashSet<string> _runtimeOwners = new HashSet<string>();
	Dictionary<string, Connection> _online = new Dictionary<string, Connection>();
	Dictionary<string, string> _catalogs = new Dictionary<string, string>();
	Dictionary<string, float> _slowNoticed = new Dictionary<string, float>();
	SuperuserRateLimiter _limiter = new SuperuserRateLimiter( 8, 1 );
	List<string> _notices = new List<string>();
	bool _ready;
	bool _catalogsDirty = true;
	float _trackedAt = -100f;
	float _syncedAt = -100f;
	float _saveAt;
	float _backupAt = -100f;
	string _backupDay = "";
	string _saveError = "";
	string _backupError = "";
	Dictionary<string, float> _refusedAt = new Dictionary<string, float>();
	Dictionary<string, int> _refusedSince = new Dictionary<string, int>();
	List<Connection> _awaiting = new List<Connection>();
	List<string> _awaitingKinds = new List<string>();
	List<bool> _awaitingTold = new List<bool>();

	public SuperuserClaim Claim { get; private set; } = new SuperuserClaim();
	public SuperuserData Data => _data;
	public SuperuserStore Store => _store;
	public SuperuserDispatcher Dispatcher => _dispatcher;
	public SuperuserRankResolver Resolver => _resolver;
	public bool IsReady => _ready;

	/// <summary>Now as UTC Unix seconds, the clock every record is on.</summary>
	public static long Now() => SuperuserUtc.Seconds( DateTime.UtcNow );

	public void Update( SuperuserHost host )
	{
		if ( !_ready )
		{
			Load( host );
			return;
		}

		var now = RealTime.Now;
		if ( now - _trackedAt >= TrackSeconds )
		{
			_trackedAt = now;
			Track( host );
		}

		if ( now - _syncedAt >= SyncSeconds )
		{
			_syncedAt = now;
			Sync( host );
		}

		Save( host, now );
		if ( now - _backupAt >= BackupCheckSeconds )
		{
			_backupAt = now;
			Backup( host );
		}

		if ( _data.HasWarnings )
			foreach ( var warning in _data.TakeWarnings() ) NotifyStaff( host, warning );
	}

	// One loading step a frame: every frame stays inside the instruction budget, startup takes a few dozen frames
	void Load( SuperuserHost host )
	{
		if ( !_data.Step( _store, Now() ) ) return;
		_ready = true;
		Rebuild( host );
		SuperuserCommands.Register( this );
		Claim.Begin( this );
		Track( host );
		Log.Info( $"Superuser: ready ({_data.Ranks.Users().Count} ranked players, {_data.Ledger.Count} moderation records, {_data.Owners.Count} saved owners)." );
		foreach ( var warning in _data.TakeWarnings() ) NotifyStaff( host, warning );
	}

	// ---- Players

	void Track( SuperuserHost host )
	{
		var seen = new HashSet<string>();
		foreach ( var connection in Connection.All )
		{
			var key = connection.Id.ToString();
			seen.Add( key );
			if ( _online.ContainsKey( key ) ) continue;
			_online[key] = connection;
			Joined( host, connection );
		}

		foreach ( var key in _online.Keys.ToList() )
		{
			if ( seen.Contains( key ) ) continue;
			var left = _online[key];
			_online.Remove( key );
			Left( left );
		}

		var owners = RuntimeOwners( host.Adapter );
		if ( !owners.SetEquals( _runtimeOwners ) )
		{
			_runtimeOwners = owners;
			Rebuild( host );
		}

	}

	void Joined( SuperuserHost host, Connection connection )
	{
		_catalogsDirty = true;
		var id = PlayerId( connection );
		if ( id is null ) return;
		if ( Has( id, SuperuserPermissions.AuditRead ) )
			foreach ( var notice in _notices.Skip( Math.Max( 0, _notices.Count - NoticesOnJoin ) ) ) host.SendNotice( connection, "Superuser: " + notice );
	}

	void Left( Connection connection )
	{
		var key = connection.Id.ToString();
		_limiter.Forget( key );
		_catalogs.Remove( key );
		_slowNoticed.Remove( key );
		_catalogsDirty = true;
	}

	// The host of a listen server and everyone the game counts as an admin are owners while online
	HashSet<string> RuntimeOwners( SuperuserGameAdapter adapter )
	{
		var owners = new HashSet<string>();
		foreach ( var connection in Connection.All )
		{
			var id = PlayerId( connection );
			if ( id is not null && (connection.IsHost || (adapter is not null && adapter.IsGameAdmin( connection ))) ) owners.Add( id );
		}

		return owners;
	}

	/// <summary>A connection's Steam ID when it is a player (not a dedicated server itself); else null.</summary>
	public static string PlayerId( Connection connection )
	{
		if ( connection is null || connection.IsDedicatedServer ) return null;
		var id = connection.SteamId.ToString();
		return SuperuserSteamId.IsValid( id ) ? id : null;
	}

	/// <summary>The online player with this Steam ID, or null.</summary>
	public Connection FindPlayer( string steamId )
	{
		foreach ( var connection in _online.Values )
			if ( PlayerId( connection ) == steamId ) return connection;
		return null;
	}

	/// <summary>The online players' connections (a copy).</summary>
	public List<Connection> Players()
	{
		var players = new List<Connection>();
		foreach ( var connection in _online.Values )
			if ( PlayerId( connection ) is not null ) players.Add( connection );
		return players;
	}

	/// <summary>The online players, as player arguments can name them.</summary>
	public List<SuperuserPlayerCandidate> Candidates()
	{
		var players = new List<SuperuserPlayerCandidate>();
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is not null ) players.Add( new SuperuserPlayerCandidate( id, connection.DisplayName ) );
		}

		return players;
	}

	/// <summary>"Name (Steam ID)" for an online player, else the Steam ID.</summary>
	public string Who( string steamId )
	{
		var connection = FindPlayer( steamId );
		return connection is null ? steamId : $"{connection.DisplayName} ({steamId})";
	}

	// ---- Ranks

	/// <summary>Makes a new resolver over the current ranks and the saved and runtime owners.</summary>
	public void Rebuild( SuperuserHost host )
	{
		var owners = new SuperuserOwners();
		foreach ( var id in _data.Owners.Ids() ) owners.Add( id );
		foreach ( var id in _runtimeOwners )
			if ( owners.Count < SuperuserOwners.MaximumOwners ) owners.Add( id );
		var known = SuperuserPermissions.All();

		try
		{
			_resolver = new SuperuserRankResolver( _data.Ranks, owners, known, false );
		}
		catch ( Exception e )
		{
			NotifyStaff( host, "The ranks couldn't be applied, the previous ones stay: " + e.Message );
			_resolver ??= new SuperuserRankResolver( SuperuserDefaultRanks.Create(), owners, known, false );
		}

		_catalogsDirty = true;
	}

	public bool Has( string actor, string permission ) => _resolver is not null && _resolver.Explain( actor, permission ).IsAllowed;

	/// <summary>The commands or ranks changed: every player's catalog is sent again where it differs.</summary>
	public void CatalogsChanged() => _catalogsDirty = true;

	// ---- Shared state

	void Sync( SuperuserHost host )
	{
		if ( _catalogsDirty )
		{
			_catalogsDirty = false;
			foreach ( var connection in _online.Values ) SendCatalog( host, connection );
			var ranks = RanksJson();
			if ( host.Ranks != ranks ) host.Ranks = ranks;
		}

	}

	void SendCatalog( SuperuserHost host, Connection connection )
	{
		var id = PlayerId( connection );
		if ( id is null ) return;
		var json = SuperuserCatalog.Write( _resolver, _dispatcher, id );
		var key = connection.Id.ToString();
		if ( _catalogs.ContainsKey( key ) && _catalogs[key] == json ) return;
		_catalogs[key] = json;
		host.SendCatalog( connection, json );
	}

	string RanksJson()
	{
		var players = new JsonArray();
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is null ) continue;
			var json = new JsonObject();
			json["steamId"] = JsonValue.Create( id );
			json["rank"] = JsonValue.Create( _resolver.RankGroup( id ) );
			json["immunity"] = JsonValue.Create( _resolver.Immunity( id ) );
			players.Add( json );
		}

		var root = new JsonObject();
		root["players"] = players;
		return root.ToJsonString();
	}

	// ---- Requests

	/// <summary>A player's request from the network: rate limited, validated, run, answered privately.</summary>
	public void Ask( SuperuserHost host, Connection caller, string json )
	{
		if ( caller is null ) return;
		var key = caller.Id.ToString();
		if ( !_limiter.Allow( key, RealTime.Now, 1 ) )
		{
			if ( _slowNoticed.ContainsKey( key ) && RealTime.Now - _slowNoticed[key] < SlowNoticeSeconds ) return;
			_slowNoticed[key] = RealTime.Now;
			host.SendAnswer( caller, SuperuserCommandRunner.AnswerJson( "", "cancelled", "You're sending commands too fast; wait a moment." ) );
			return;
		}

		var request = SuperuserRequest.Parse( json );
		if ( request.Error is not null )
		{
			host.SendAnswer( caller, SuperuserCommandRunner.AnswerJson( "", "invalid", "That request couldn't be read: " + request.Error ) );
			return;
		}

		var result = SuperuserCommandRunner.Run( this, host, caller, request.Line );
		host.SendAnswer( caller, SuperuserCommandRunner.AnswerJson( request.Id, result.Outcome, result.Message ) );
	}

	// ---- Audit, notices, saving

	/// <summary>Adds an audit entry; a failure becomes a staff notice, never a failed command.</summary>
	public void Audit( string id, SuperuserAuditStage stage, string actor, string actorName, string command, string arguments, List<string> targets,
		string outcome, string message )
	{
		string failed;
		try
		{
			var entry = SuperuserAuditEntry.Create( id, stage, Now(), actor, actorName, command, arguments, targets, outcome, message );
			failed = _data.Audit.Append( _store, entry );
		}
		catch ( Exception e )
		{
			failed = e.Message;
		}

		if ( failed is not null ) Log.Warning( "Superuser: an audit entry wasn't logged: " + failed );
	}

	/// <summary>
	/// Audits a refusal (no permission, a banned player joining) at most once a minute per key, with how many were left
	/// out since, and never in the day's last parts, which stay for staff actions.
	/// </summary>
	public void AuditRefusal( string key, string actor, string actorName, string command, string arguments, List<string> targets, string message )
	{
		if ( _data.Audit.Part >= SuperuserAuditFormat.MaximumPartsPerDay - StaffOnlyAuditParts ) return;
		var now = RealTime.Now;
		if ( _refusedAt.ContainsKey( key ) && now - _refusedAt[key] < RefusalAuditSeconds )
		{
			_refusedSince[key] = (_refusedSince.ContainsKey( key ) ? _refusedSince[key] : 0) + 1;
			return;
		}

		if ( _refusedAt.Count >= MaximumRefusalKeys )
		{
			_refusedAt.Clear();
			_refusedSince.Clear();
		}

		var skipped = _refusedSince.ContainsKey( key ) ? _refusedSince[key] : 0;
		_refusedAt[key] = now;
		_refusedSince[key] = 0;
		var more = skipped > 0 ? $" ({skipped} more like it in the last minute)" : "";
		Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, actor, actorName, command, arguments, targets, "denied", message + more );
	}

	/// <summary>A chat line for one player.</summary>
	public void Notify( SuperuserHost host, Connection connection, string text )
	{
		if ( connection is not null ) host.SendNotice( connection, text );
	}

	/// <summary>A problem for staff: logged as a warning, sent to every online player who reads the audit, kept for staff who join later.</summary>
	public void NotifyStaff( SuperuserHost host, string text )
	{
		Log.Warning( "Superuser: " + text );
		TellStaff( host, text );
	}

	/// <summary>News for staff (no problem): logged as information, sent and kept like <see cref="NotifyStaff"/>.</summary>
	public void InformStaff( SuperuserHost host, string text )
	{
		Log.Info( "Superuser: " + text );
		TellStaff( host, text );
	}

	void TellStaff( SuperuserHost host, string text )
	{
		_notices.Add( text );
		if ( _notices.Count > KeptNotices ) _notices.RemoveAt( 0 );
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is not null && Has( id, SuperuserPermissions.AuditRead ) ) host.SendNotice( connection, "Superuser: " + text );
		}
	}

	void Save( SuperuserHost host, float now )
	{
		if ( !_data.IsDirty || now < _saveAt ) return;
		var failed = _data.SaveNext( _store, Now() );
		Confirm( host, _data.LastKind, failed );
		if ( failed is null )
		{
			_saveError = "";
			return;
		}

		_saveAt = now + SaveRetrySeconds;
		if ( failed == _saveError ) return;
		_saveError = failed;
		NotifyStaff( host, failed + " Trying again every few seconds; changes are kept until then." );
	}

	/// <summary>The caller's change is in memory; they hear "Saved." once each changed kind is on disk, or why not yet.</summary>
	public void AwaitSave( Connection caller )
	{
		if ( caller is null ) return;
		foreach ( var kind in _data.ChangedKinds() )
		{
			if ( _awaiting.Count >= MaximumAwaiting ) return;
			_awaiting.Add( caller );
			_awaitingKinds.Add( kind );
			_awaitingTold.Add( false );
		}
	}

	void Confirm( SuperuserHost host, string kind, string failed )
	{
		for ( var i = _awaiting.Count - 1; i >= 0; i-- )
		{
			if ( _awaitingKinds[i] != kind ) continue;
			if ( failed is null )
			{
				Notify( host, _awaiting[i], $"Saved ({kind})." );
				_awaiting.RemoveAt( i );
				_awaitingKinds.RemoveAt( i );
				_awaitingTold.RemoveAt( i );
			}
			else if ( !_awaitingTold[i] )
			{
				_awaitingTold[i] = true;
				Notify( host, _awaiting[i], $"Not saved yet: {failed} Superuser keeps trying; the change holds until a restart." );
			}
		}
	}

	/// <summary>Saves what is still unsaved right away (the host object is going away), a bounded number of times.</summary>
	public void Flush()
	{
		if ( !_ready ) return;
		for ( var i = 0; i < MaximumFlushSaves && _data.IsDirty; i++ ) _data.SaveNext( _store, Now() );
		if ( _data.IsDirty ) Log.Warning( "Superuser: some changes couldn't be saved before the server stopped." );
	}

	void Backup( SuperuserHost host )
	{
		var day = SuperuserUtc.Day( Now() );
		if ( day == _backupDay ) return;
		var problem = _data.Backup( _store, day );
		if ( problem is null )
		{
			_backupDay = day;
			_backupError = "";
			return;
		}

		if ( problem == _backupError ) return;
		_backupError = problem;
		NotifyStaff( host, problem );
	}
}
