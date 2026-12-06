/// <summary>
/// Everything Superuser knows on the host: the saved data (loaded across frames at start), who is online, the rank
/// resolver, the commands, the modules and the staff notices. Lives in <see cref="SuperuserHost"/>'s field on the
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
	const int MaximumModulePermissions = 2048;

	SuperuserDataStore _store = new SuperuserDataStore();
	SuperuserData _data = new SuperuserData();
	SuperuserJournal _journal = new SuperuserJournal();
	bool _journalOpen;
	SuperuserAnsweredRequests _answered = new SuperuserAnsweredRequests();
	SuperuserDispatcher _dispatcher = new SuperuserDispatcher();
	SuperuserRankResolver _resolver;
	List<string> _modulePermissions = new List<string>();
	List<string> _modulePermissionOwners = new List<string>();
	HashSet<string> _runtimeOwners = new HashSet<string>();
	Dictionary<string, Connection> _online = new Dictionary<string, Connection>();
	Dictionary<string, string> _catalogs = new Dictionary<string, string>();
	Dictionary<string, float> _slowNoticed = new Dictionary<string, float>();
	SuperuserRateLimiter _limiter = new SuperuserRateLimiter( 8, 1 );
	HashSet<string> _gagged = new HashSet<string>();
	List<string> _notices = new List<string>();
	SuperuserInvocation _invocation;
	bool _cancelled;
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
	List<long> _awaitingSince = new List<long>();
	List<bool> _awaitingTold = new List<bool>();

	public SuperuserModules Modules { get; private set; } = new SuperuserModules();
	public SuperuserClaim Claim { get; private set; } = new SuperuserClaim();
	public SuperuserData Data => _data;
	public SuperuserStore Store => _store;
	public SuperuserJournal Journal => _journal;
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
			Modules.Scan( this, host );
		}

		Save( host, now );
		// Every change so far is in the documents: the journal files that held them can go
		if ( !_data.IsDirty && _journal.Waiting > 0 ) _journal.Drain( _store );
		if ( now - _backupAt >= BackupCheckSeconds )
		{
			_backupAt = now;
			Backup( host );
		}

		if ( _data.HasWarnings )
			foreach ( var warning in _data.TakeWarnings() ) NotifyStaff( host, warning );
		if ( _journal.HasWarnings )
			foreach ( var warning in _journal.TakeWarnings() ) NotifyStaff( host, warning );
	}

	// One loading step a frame: every frame stays inside the instruction budget, startup takes a few dozen frames.
	// Then the journal: what the last run changed but hadn't saved yet is replayed before anything else happens.
	void Load( SuperuserHost host )
	{
		if ( !_data.Step( _store, Now() ) ) return;
		if ( !_journalOpen )
		{
			_journal.Open( _store );
			_journalOpen = true;
			return;
		}

		if ( !_journal.Replay( _store, _data, Now() ) ) return;
		_ready = true;
		Rebuild( host );
		SuperuserCommands.Register( this );
		Claim.Begin( this );
		Track( host );
		Modules.Scan( this, host );
		Log.Info( $"Superuser: ready ({_data.Ranks.Users().Count} ranked players, {_data.Ledger.Count} moderation records, {_data.Owners.Count} saved owners)." );
		foreach ( var warning in _data.TakeWarnings() ) NotifyStaff( host, warning );
		foreach ( var warning in _journal.TakeWarnings() ) NotifyStaff( host, warning );
		if ( _journal.Recovered > 0 ) InformStaff( host, $"Replayed {_journal.Recovered} journaled change(s) the last run may not have saved." );
	}

	// ---- Players

	// A player counts as online once fully connected: before that their machine doesn't have Superuser's object yet,
	// so the catalog and notices sent on joining would be lost
	void Track( SuperuserHost host )
	{
		var seen = new HashSet<string>();
		foreach ( var connection in Connection.All )
		{
			if ( !connection.IsActive && !connection.IsHost ) continue;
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

		Modules.WatchPlayers( host );
	}

	void Joined( SuperuserHost host, Connection connection )
	{
		_catalogsDirty = true;
		var id = PlayerId( connection );
		if ( id is null ) return;
		var ban = _data.Ledger.Active( id, SuperuserModerationKind.Ban, Now() );
		if ( ban is not null && !connection.IsHost )
		{
			Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, id, connection.DisplayName, "join", "", new List<string> { id }, "denied", BanText( ban ) );
			connection.Kick( BanText( ban ) );
			return;
		}

		var gag = _data.Ledger.Active( id, SuperuserModerationKind.VoiceGag, Now() );
		if ( gag is not null ) Notify( host, connection, "You are gagged " + Until( gag ) + ": " + gag.Reason + ". Other players can't hear your voice." );
		if ( Has( id, SuperuserPermissions.AuditRead ) )
			foreach ( var notice in _notices.Skip( Math.Max( 0, _notices.Count - NoticesOnJoin ) ) ) host.SendNotice( connection, "Superuser: " + notice );
		Modules.Join( this, connection );
	}

	void Left( Connection connection )
	{
		var key = connection.Id.ToString();
		_limiter.Forget( key );
		_answered.Forget( key );
		_catalogs.Remove( key );
		_slowNoticed.Remove( key );
		_catalogsDirty = true;
		if ( PlayerId( connection ) is not null ) Modules.Leave( this, connection );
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

	/// <summary>Makes a new resolver over the current ranks, saved and runtime owners and every registered permission.</summary>
	public void Rebuild( SuperuserHost host )
	{
		var owners = new SuperuserOwners();
		foreach ( var id in _data.Owners.Ids() ) owners.Add( id );
		foreach ( var id in _runtimeOwners )
			if ( owners.Count < SuperuserOwners.MaximumOwners ) owners.Add( id );
		var known = SuperuserPermissions.All();
		foreach ( var key in _modulePermissions )
			if ( !known.Contains( key ) ) known.Add( key );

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

	/// <summary>Whether the actor is an owner (saved, or the host or a Sandbox admin while online) or the console.</summary>
	public bool IsOwner( string actor ) => actor == SuperuserRankResolver.Console || (_resolver is not null && _resolver.RankGroup( actor ) == SuperuserGroup.OwnerId);

	/// <summary>Registers a module's permission key. Null when registered, else why not.</summary>
	public string RegisterPermission( string owner, string key )
	{
		if ( !SuperuserKey.IsValid( key ) || !key.StartsWith( owner + "." ) ) return $"Permission '{key}' must be a lowercase key starting with '{owner}.'.";
		if ( _modulePermissions.Contains( key ) ) return null;
		if ( _modulePermissions.Count >= MaximumModulePermissions ) return $"At most {MaximumModulePermissions} module permissions.";
		_modulePermissions.Add( key );
		_modulePermissionOwners.Add( owner );
		return null;
	}

	public bool IsPermission( string key ) => SuperuserPermissions.All().Contains( key ) || _modulePermissions.Contains( key );

	public void UnregisterPermissions( string owner )
	{
		for ( var i = _modulePermissions.Count - 1; i >= 0; i-- )
		{
			if ( _modulePermissionOwners[i] != owner ) continue;
			_modulePermissions.RemoveAt( i );
			_modulePermissionOwners.RemoveAt( i );
		}
	}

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

		SyncGags( host );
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

	// Gags start and end (lifted or expired) with a line to the player; every machine reads the list
	void SyncGags( SuperuserHost host )
	{
		var now = Now();
		var gagged = new HashSet<string>();
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is null ) continue;
			if ( _data.Ledger.Active( id, SuperuserModerationKind.VoiceGag, now ) is not null ) gagged.Add( id );
			else if ( _gagged.Contains( id ) ) Notify( host, connection, "Your gag has ended: other players can hear your voice again." );
		}

		_gagged = gagged;
		var ids = gagged.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var text = string.Join( ",", ids );
		if ( host.Gagged != text ) host.Gagged = text;
	}

	/// <summary>A gag changed: the list is sent again within the frame.</summary>
	public void GagsChanged( SuperuserHost host ) => SyncGags( host );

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

		if ( _answered.Seen( key, request.Id ) )
		{
			// The same request again (a client retrying after a lost answer) runs once; another line under its id doesn't run
			var again = _answered.AnswerFor( key, request.Id, request.Line );
			host.SendAnswer( caller, again ?? SuperuserCommandRunner.AnswerJson( request.Id, "invalid", "That request id was already used for another command." ) );
			return;
		}

		var result = SuperuserCommandRunner.Run( this, host, caller, request.Line );
		var answer = SuperuserCommandRunner.AnswerJson( request.Id, result.Outcome, result.Message );
		_answered.Remember( key, request.Id, request.Line, answer );
		host.SendAnswer( caller, answer );
	}

	/// <summary>Someone is joining: a banned player is turned away before they load in.</summary>
	public void Connecting( SuperuserHost host, ConnectingEvent e )
	{
		var id = _ready ? PlayerId( e.Client ) : null;
		if ( id is null ) return;
		var ban = _data.Ledger.Active( id, SuperuserModerationKind.Ban, Now() );
		if ( ban is null ) return;
		e.Cancelled = true;
		e.Reason = BanText( ban );
		Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, id, e.Client.DisplayName, "join", "", new List<string> { id }, "denied", e.Reason );
	}

	public static string BanText( SuperuserModerationRecord ban ) => $"You are banned {Until( ban )}: {ban.Reason}";

	/// <summary>"permanently" or "until 2026-12-06 14:00 UTC".</summary>
	public static string Until( SuperuserModerationRecord record ) => record.Expires == 0 ? "permanently" : "until " + SuperuserUtc.Text( record.Expires );

	// ---- Module calls: the command being run, and the event being forwarded

	public SuperuserInvocation Invocation => _invocation;

	public void BeginInvocation( SuperuserInvocation invocation ) => _invocation = invocation;

	public void EndInvocation() => _invocation = null;

	public void BeginEvent() => _cancelled = false;

	/// <summary>Whether a module cancelled the event since <see cref="BeginEvent"/>.</summary>
	public bool Cancelled => _cancelled;

	public void Cancel() => _cancelled = true;

	// ---- Audit, notices, saving

	/// <summary>
	/// Makes a change durable before it happens: checked, written to the journal with the command's audit intent and
	/// read back, then applied. Null when applied; else the refusal to answer with ("Not saved: …" when the journal
	/// couldn't be written), and nothing changed.
	/// </summary>
	public SuperuserCommandResult Commit( SuperuserJournalChange change )
	{
		var now = Now();
		var problem = change.Check( _data, now );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		var unsaved = _journal.Commit( _store, change );
		if ( unsaved is not null ) return SuperuserCommandResult.Refused( "failed", "Not saved: " + unsaved );
		problem = change.Apply( _data, now );
		return problem is null ? null : SuperuserCommandResult.Refused( "failed", problem );
	}

	/// <summary>Adds an audit entry (returned, or null when it couldn't be); a failure becomes a warning, never a failed command.</summary>
	public SuperuserAuditEntry Audit( string id, SuperuserAuditStage stage, string actor, string actorName, string command, string arguments, List<string> targets,
		string outcome, string message )
	{
		string failed;
		SuperuserAuditEntry entry = null;
		try
		{
			entry = SuperuserAuditEntry.Create( id, stage, Now(), actor, actorName, command, arguments, targets, outcome, message );
			failed = _data.Audit.Append( _store, entry );
		}
		catch ( Exception e )
		{
			failed = e.Message;
		}

		if ( failed is null ) return entry;
		Log.Warning( "Superuser: an audit entry wasn't logged: " + failed );
		return null;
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
			_awaitingSince.Add( _data.SavesStarted );
			_awaitingTold.Add( false );
		}
	}

	// Only a save begun after the change holds it: an earlier one still under way says nothing about it
	void Confirm( SuperuserHost host, string kind, string failed )
	{
		for ( var i = _awaiting.Count - 1; i >= 0; i-- )
		{
			if ( _awaitingKinds[i] != kind || _data.LastSaveStarted <= _awaitingSince[i] ) continue;
			if ( failed is null )
			{
				Notify( host, _awaiting[i], $"Saved ({kind})." );
				_awaiting.RemoveAt( i );
				_awaitingKinds.RemoveAt( i );
				_awaitingSince.RemoveAt( i );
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
		if ( _data.IsDirty ) Log.Warning( "Superuser: some changes couldn't be saved before the server stopped; the journal replays them at the next start." );
		for ( var i = 0; i < SuperuserJournal.MaximumFiles && !_data.IsDirty && _journal.Waiting > 0; i++ ) _journal.Drain( _store );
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
