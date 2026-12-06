/// <summary>
/// Every ban, mute, gag, warning, note and kick on the server, oldest first. A player has at most one active
/// restriction of each kind. When full, the oldest record that isn't an active restriction makes room and waits in
/// <see cref="TakePruned"/> for the store to archive it, so no history is lost. Active restrictions may fill all but
/// <see cref="Headroom"/> places, so warnings, notes and kicks always find room. Every method that changes it returns
/// null on success or the reason it refused, in plain words.
/// </summary>
public sealed class SuperuserModerationLedger
{
	public const int MaximumRecords = 5000;
	public const int PageSize = 20;

	/// <summary>Places kept free of active restrictions, for warnings, notes and kicks.</summary>
	public const int Headroom = 500;

	/// <summary>Pruned records waiting to be archived; past this, changes are refused until the store takes them.</summary>
	public const int MaximumPruned = 1000;

	List<SuperuserModerationRecord> _records = new List<SuperuserModerationRecord>();
	HashSet<string> _ids = new HashSet<string>();

	// Newest restriction per player, one table per restriction kind (Ban, TextMute, VoiceGag): lookups don't allocate
	List<Dictionary<string, SuperuserModerationRecord>> _latest = new List<Dictionary<string, SuperuserModerationRecord>>
	{
		new Dictionary<string, SuperuserModerationRecord>(),
		new Dictionary<string, SuperuserModerationRecord>(),
		new Dictionary<string, SuperuserModerationRecord>(),
	};

	List<SuperuserModerationRecord> _pruned = new List<SuperuserModerationRecord>();

	public int Count => _records.Count;

	/// <summary>
	/// The records pruned to make room since the last call, oldest first; the store appends them to an archive day
	/// file before saving the ledger.
	/// </summary>
	public List<SuperuserModerationRecord> TakePruned()
	{
		var pruned = _pruned;
		_pruned = new List<SuperuserModerationRecord>();
		return pruned;
	}

	/// <summary>
	/// Bans, mutes or gags a player from <c>now</c> for <c>duration</c> (or permanently). <c>template</c> is the
	/// punishment template it came from, or empty.
	/// </summary>
	public string Restrict( string id, SuperuserModerationKind kind, string target, string actor, string reason, string template,
		SuperuserDuration duration, long now )
	{
		if ( !SuperuserModerationRecord.IsRestrictionKind( kind ) ) return "Only bans, mutes and gags take a duration.";
		if ( duration is null ) return "A duration is required.";
		var expires = duration.IsPermanent ? 0 : now + duration.Seconds;
		if ( !duration.IsPermanent && (duration.Seconds > SuperuserUtc.MaximumSeconds || expires > SuperuserUtc.MaximumSeconds) )
			return "That duration is too long; use perm.";

		var current = Active( target, kind, now );
		if ( current is not null ) return $"{target} is already {Verb( kind )} {Until( current )}.";
		var active = ActiveCount( now );
		if ( active >= MaximumRecords - Headroom )
			return $"{active} bans, mutes and gags are in force, the most the history keeps; lift some or let them expire.";
		var record = new SuperuserModerationRecord( id, kind, target, actor, reason, now, expires );
		record.Classify( template, 0 );
		return Append( record, now );
	}

	/// <summary>Records a warning (with its points), a staff note or a kick (points 0).</summary>
	public string Log( string id, SuperuserModerationKind kind, string target, string actor, string reason, string template, int points, long now )
	{
		if ( SuperuserModerationRecord.IsRestrictionKind( kind ) ) return "Bans, mutes and gags need a duration.";
		var record = new SuperuserModerationRecord( id, kind, target, actor, reason, now, 0 );
		record.Classify( template, points );
		return Append( record, now );
	}

	/// <summary>How many times the player was punished from this template after <c>since</c>; lifted ones don't count.</summary>
	public int Offences( string target, string template, long since )
	{
		var count = 0;
		foreach ( var record in _records )
			if ( record.Target == target && record.Template == template && record.Created > since && !record.IsRevoked ) count++;
		return count;
	}

	/// <summary>The player's warning points from warnings made after <c>since</c>.</summary>
	public int WarningPoints( string target, long since )
	{
		var points = 0;
		foreach ( var record in _records )
			if ( record.Target == target && record.Kind == SuperuserModerationKind.Warn && record.Created > since ) points += record.Points;
		return points;
	}

	/// <summary>Lifts a player's active restriction of this kind; the record stays in their history.</summary>
	public string Lift( string target, SuperuserModerationKind kind, string actor, string reason, long now )
	{
		var current = Active( target, kind, now );
		if ( current is null ) return $"{target} isn't {Verb( kind )}.";
		if ( actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !SuperuserModerationRecord.IsReason( reason ) ) return $"A reason of 1-{SuperuserModerationRecord.MaximumReasonLength} printable characters is required.";
		current.Revoke( actor, reason, now );
		return null;
	}

	/// <summary>Adds a record read from storage, as it was (no "already active" check; the newest one counts).</summary>
	public string Restore( SuperuserModerationRecord record )
	{
		if ( record is null ) return "The record is missing.";
		var problem = record.Problem();
		if ( problem is not null ) return $"Record {record.Id}: {problem}";
		if ( _ids.Contains( record.Id ) ) return $"Record {record.Id} appears twice.";
		if ( _records.Count >= MaximumRecords ) return $"More than {MaximumRecords} moderation records.";
		Add( record );
		return null;
	}

	/// <summary>The player's restriction of this kind in force at <c>now</c>, or null. Doesn't allocate.</summary>
	public SuperuserModerationRecord Active( string target, SuperuserModerationKind kind, long now )
	{
		if ( target is null || !SuperuserModerationRecord.IsRestrictionKind( kind ) ) return null;
		var table = _latest[(int)kind];
		if ( !table.ContainsKey( target ) ) return null;
		var record = table[target];
		return record.IsActive( now ) ? record : null;
	}

	/// <summary>A player's history, newest first, <see cref="PageSize"/> per page.</summary>
	public SuperuserModerationPage History( string target, int page )
	{
		var matches = new List<SuperuserModerationRecord>();
		for ( var i = _records.Count - 1; i >= 0; i-- )
			if ( _records[i].Target == target ) matches.Add( _records[i] );
		return Paged( matches, page );
	}

	/// <summary>Restrictions of one kind in force at <c>now</c> (the Bans list), newest first.</summary>
	public SuperuserModerationPage ActiveList( SuperuserModerationKind kind, long now, int page )
	{
		var matches = new List<SuperuserModerationRecord>();
		for ( var i = _records.Count - 1; i >= 0; i-- )
			if ( _records[i].Kind == kind && _records[i].IsActive( now ) ) matches.Add( _records[i] );
		return Paged( matches, page );
	}

	/// <summary>Every record, oldest first (a copy, for saving).</summary>
	public List<SuperuserModerationRecord> All() => _records.ToList();

	string Append( SuperuserModerationRecord record, long now )
	{
		var problem = record.Problem();
		if ( problem is not null ) return problem;
		if ( _ids.Contains( record.Id ) ) return $"Record {record.Id} already exists.";
		if ( _records.Count >= MaximumRecords && _pruned.Count >= MaximumPruned )
			return "The moderation history is full and its pruned records haven't been archived yet.";
		if ( _records.Count >= MaximumRecords && !DropOldestInactive( now ) )
			return $"The moderation history is full: {MaximumRecords} active restrictions.";
		Add( record );
		return null;
	}

	// Records arrive in the order they were made (appends, and Restore in file order), so the newest is the latest
	// even when the clock stepped back between two of them
	void Add( SuperuserModerationRecord record )
	{
		_records.Add( record );
		_ids.Add( record.Id );
		if ( record.IsRestriction ) _latest[(int)record.Kind][record.Target] = record;
	}

	bool DropOldestInactive( long now )
	{
		for ( var i = 0; i < _records.Count; i++ )
		{
			var record = _records[i];
			if ( record.IsActive( now ) ) continue;
			_records.RemoveAt( i );
			_ids.Remove( record.Id );
			if ( record.IsRestriction && _latest[(int)record.Kind].ContainsKey( record.Target ) && _latest[(int)record.Kind][record.Target].Id == record.Id )
				_latest[(int)record.Kind].Remove( record.Target );
			_pruned.Add( record );
			return true;
		}

		return false;
	}

	int ActiveCount( long now )
	{
		var active = 0;
		foreach ( var record in _records )
			if ( record.IsActive( now ) ) active++;
		return active;
	}

	static SuperuserModerationPage Paged( List<SuperuserModerationRecord> matches, int page )
	{
		var pageCount = Math.Max( 1, (matches.Count + PageSize - 1) / PageSize );
		var index = Math.Clamp( page, 0, pageCount - 1 );
		var records = matches.Skip( index * PageSize ).Take( PageSize ).ToList();
		return new SuperuserModerationPage( records, index, pageCount, matches.Count );
	}

	static string Until( SuperuserModerationRecord record )
		=> record.Expires == 0 ? "permanently" : "until " + SuperuserUtc.Text( record.Expires );

	static string Verb( SuperuserModerationKind kind )
	{
		if ( kind == SuperuserModerationKind.Ban ) return "banned";
		if ( kind == SuperuserModerationKind.TextMute ) return "muted";
		return "gagged";
	}
}
