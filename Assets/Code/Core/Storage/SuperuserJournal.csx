/// <summary>
/// The write-ahead journal: before a command changes anything, one small file under superuser/journal/ holds its
/// audit intent and the change (<see cref="Commit"/>), written and read back; only then is the change applied and
/// answered. A command whose effects are a module's own writes its intent alone first (<see cref="WriteIntent"/>); the
/// outcome follows as another file (<see cref="End"/>). At startup every file left is replayed in order into the data
/// just loaded (<see cref="Replay"/>): a change already there changes nothing. Files are deleted once every change is
/// saved in the documents (<see cref="Drain"/>, called while nothing is unsaved). Bounded: past
/// <see cref="MaximumFiles"/> waiting files new changes are refused until saves catch up.
/// </summary>
public sealed class SuperuserJournal
{
	public const string Kind = "journal";
	public const int Schema = 1;
	public const string Folder = "superuser/journal";
	public const int MaximumFiles = 256;
	public const int MaximumChanges = 8;
	const int DeletesPerCall = 32;
	const int ReplaysPerCall = 16;

	long _sequence = 1;
	List<string> _waiting = new List<string>();
	List<string> _replay = new List<string>();
	int _replayed;
	List<string> _warnings = new List<string>();
	SuperuserAuditEntry _intent;
	bool _intentWritten;
	int _writes;
	bool _full;

	/// <summary>Files written (or found at startup) whose changes aren't known to be saved yet.</summary>
	public int Waiting => _waiting.Count;

	/// <summary>Changes replayed from the journal at startup.</summary>
	public int Recovered { get; private set; }

	public bool HasWarnings => _warnings.Count > 0;

	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		return warnings;
	}

	/// <summary>Finds the files a previous run left, in the order they were written; call <see cref="Replay"/> until it returns true.</summary>
	public void Open( SuperuserStore store )
	{
		_replay = new List<string>();
		foreach ( var name in store.Files( Folder ) )
			if ( name.EndsWith( ".json" ) && _replay.Count < MaximumFiles * 4 ) _replay.Add( name );
		_replay.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		_replayed = 0;
		_waiting = new List<string>();
		foreach ( var name in _replay )
		{
			_waiting.Add( name );
			_sequence = Math.Max( _sequence, Sequence( name ) + 1 );
		}
	}

	/// <summary>Replays a few files into <c>data</c> (loaded, not yet in use); true once all are.</summary>
	public bool Replay( SuperuserStore store, SuperuserData data, long now )
	{
		var end = Math.Min( _replay.Count, _replayed + ReplaysPerCall );
		for ( ; _replayed < end; _replayed++ ) ReplayFile( store, data, _replay[_replayed], now );
		if ( _replayed < _replay.Count ) return false;
		if ( Recovered > 0 ) _warnings.Add( $"Replayed {Recovered} journaled change(s) the last run may not have saved." );
		return true;
	}

	/// <summary>A command that may change something starts: its intent goes into its first journal file.</summary>
	public void Begin( SuperuserAuditEntry intent )
	{
		_intent = intent;
		_intentWritten = false;
		_writes = 0;
	}

	/// <summary>
	/// Writes the change (with the command's intent, the first time) and reads it back. Null when it is in the journal
	/// and may be applied; else why not, and nothing may change.
	/// </summary>
	public string Commit( SuperuserStore store, SuperuserJournalChange change ) => Write( store, change, null );

	/// <summary>Writes the command's intent alone, before a handler whose effects Superuser can't journal runs.</summary>
	public string WriteIntent( SuperuserStore store ) => _intentWritten ? null : Write( store, null, null );

	/// <summary>The command ended: when it wrote to the journal, its outcome follows. A failure is only a warning.</summary>
	public void End( SuperuserStore store, SuperuserAuditEntry outcome )
	{
		var wrote = _writes > 0;
		_intent = null;
		_writes = 0;
		if ( !wrote || outcome is null ) return;
		var failed = Write( store, null, outcome );
		if ( failed is not null ) _warnings.Add( "A command's outcome wasn't journaled (its audit entry still is, once saved): " + failed );
	}

	/// <summary>Every change so far is saved in the documents: deletes a batch of the files waiting.</summary>
	public void Drain( SuperuserStore store )
	{
		var count = Math.Min( DeletesPerCall, _waiting.Count );
		for ( var i = 0; i < count; i++ )
			if ( !store.Delete( Folder + "/" + _waiting[i] ) ) _warnings.Add( $"{Folder}/{_waiting[i]} couldn't be deleted; it is replayed (harmlessly) at the next start." );
		_waiting.RemoveRange( 0, count );
	}

	string Write( SuperuserStore store, SuperuserJournalChange change, SuperuserAuditEntry outcome )
	{
		if ( _waiting.Count >= MaximumFiles )
		{
			if ( !_full ) _warnings.Add( $"The journal holds {MaximumFiles} changes not yet saved: new changes are refused until saving catches up." );
			_full = true;
			return $"{_waiting.Count} changes are still waiting to be saved; try again in a moment.";
		}

		_full = false;
		string text;
		try
		{
			text = Text( change, outcome );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		var name = _sequence.ToString( "D12" ) + ".json";
		var path = Folder + "/" + name;
		_sequence++;
		var failed = store.Write( path, text );
		if ( failed is null && store.Read( path ) != text ) failed = "it didn't read back as written.";
		if ( failed is not null )
		{
			// Never leave a half-written change to be replayed: the command is refused
			if ( !store.Delete( path ) && store.Read( path ) is not null ) _warnings.Add( $"{path} couldn't be removed after a failed write." );
			return $"Couldn't write {path}: {failed}";
		}

		_waiting.Add( name );
		_writes++;
		if ( _intent is not null ) _intentWritten = true;
		return null;
	}

	string Text( SuperuserJournalChange change, SuperuserAuditEntry outcome )
	{
		var data = new JsonObject();
		if ( _intent is not null && !_intentWritten ) data["intent"] = SuperuserAuditFormat.WriteEntry( _intent );
		var changes = new JsonArray();
		if ( change is not null ) changes.Add( change.Write() );
		data["changes"] = changes;
		if ( outcome is not null ) data["outcome"] = SuperuserAuditFormat.WriteEntry( outcome );
		return SuperuserDocumentFormat.Write( new SuperuserDocument( Kind, Schema, _sequence, data ) );
	}

	void ReplayFile( SuperuserStore store, SuperuserData data, string name, long now )
	{
		var path = Folder + "/" + name;
		var read = SuperuserDocumentFormat.Read( store.Read( path ), Kind, Schema );
		// A file that doesn't read was cut short while being written: its command was refused, nothing to replay
		if ( read.Document is null )
		{
			if ( !read.IsMissing ) _warnings.Add( $"Skipped {path}: {read.Error}" );
			return;
		}

		try
		{
			var json = read.Document.Data;
			Audit( store, data, json, "intent", path );
			var changes = SuperuserJson.Array( json, "changes", MaximumChanges, path );
			for ( var i = 0; i < changes.Count; i++ )
			{
				var problem = SuperuserJournalChange.Read( SuperuserJson.Item( changes, i, path ), path ).Apply( data, now );
				if ( problem is null ) Recovered++;
				else _warnings.Add( $"A change in {path} couldn't be replayed: {problem}" );
			}

			Audit( store, data, json, "outcome", path );
		}
		catch ( Exception e )
		{
			_warnings.Add( $"Skipped {path}: {e.Message}" );
		}
	}

	static void Audit( SuperuserStore store, SuperuserData data, JsonObject json, string field, string where )
	{
		if ( json[field] is null ) return;
		var entry = SuperuserAuditFormat.ReadEntry( SuperuserJson.Object( json, field, where ), where );
		if ( data.Audit.Contains( entry.Id, entry.Stage ) ) return;
		var failed = data.Audit.Append( store, entry );
		if ( failed is not null ) throw new Exception( "its audit entry couldn't be added: " + failed );
	}

	static long Sequence( string name )
	{
		var digits = name.Length > 5 ? name.Substring( 0, name.Length - 5 ) : "";
		if ( !SuperuserSteamId.IsDigits( digits ) || digits.Length > 15 ) return 0;
		long value = 0;
		foreach ( var digit in digits ) value = value * 10 + (digit - '0');
		return value;
	}
}
