/// <summary>
/// The audit log being written: today's newest part, loaded across frames (<see cref="Step"/>), then appended to and
/// saved as a whole part (<see cref="Flush"/>), rolling over to the next part when one is full and to a new file at
/// midnight UTC. A part that can't be read is left as it is and logging goes on in the next part.
/// </summary>
public sealed class SuperuserAuditLog
{
	string _day = "";
	int _part;
	SuperuserDocumentFile _file;
	SuperuserAuditReader _reader;
	List<SuperuserAuditEntry> _entries = new List<SuperuserAuditEntry>();
	List<string> _warnings = new List<string>();
	bool _dirty;

	public bool IsLoading => _reader is not null;

	/// <summary>Entries waiting for <see cref="Flush"/>.</summary>
	public bool IsDirty => _dirty;

	/// <summary>The part being written (0-99); staff actions keep the last ones to themselves.</summary>
	public int Part => _part;

	public bool HasWarnings => _warnings.Count > 0 || (_file is not null && _file.HasWarnings);

	/// <summary>What went wrong reading or rolling over since the last call, for a staff notice.</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		if ( _file is not null ) warnings.AddRange( _file.TakeWarnings() );
		return warnings;
	}

	/// <summary>Opens the newest part of the UTC day <c>now</c> falls on; call <see cref="Step"/> each frame until it returns true.</summary>
	public void Open( SuperuserStore store, long now )
	{
		_day = SuperuserUtc.Day( now );
		_part = Math.Max( 0, SuperuserDayParts.LastPart( store, SuperuserDayParts.Folder( SuperuserStoragePaths.AuditDay( now, 0 ) ), _day ) );
		_entries = new List<SuperuserAuditEntry>();
		_dirty = false;
		OpenPart( store, now );
	}

	/// <summary>Reads some of the part; true once it is loaded (or given up for the next part).</summary>
	public bool Step( SuperuserStore store, long now )
	{
		if ( _reader is null ) return true;
		if ( !_reader.Step() ) return false;
		if ( _reader.Error is not null )
		{
			if ( _file.Reject( store, _reader.Error, now ) )
			{
				_reader = new SuperuserAuditReader( _file.Document.Data, _day );
				return false;
			}

			_reader = null;
			NextPart( store, now, $"{_file.PathOf( SuperuserDocumentCopies.CopyA )} can't be read ({_file.Error}); the log goes on in the next part." );
			return true;
		}

		_entries = _reader.Entries;
		if ( _reader.Skipped > 0 )
			_warnings.Add( $"{_reader.Skipped} damaged entries of the {_day} audit log were left out: {string.Join( " ", _reader.Problems )}" );
		_reader = null;
		return true;
	}

	/// <summary>Adds an entry, rolling over as needed. Null when it was added, else why it couldn't be.</summary>
	public string Append( SuperuserStore store, SuperuserAuditEntry entry )
	{
		if ( IsLoading ) return "The audit log is still loading.";
		var day = SuperuserUtc.Day( entry.Time );
		if ( day != _day )
		{
			// A new day (or a clock that jumped): save the old day, start after whatever this one already has
			var unsaved = Flush( store );
			if ( unsaved is not null ) return unsaved;
			_day = day;
			_part = SuperuserDayParts.LastPart( store, SuperuserDayParts.Folder( SuperuserStoragePaths.AuditDay( entry.Time, 0 ) ), day );
			var problem = NextPart( store, entry.Time, null );
			if ( problem is not null ) return problem;
		}

		if ( _entries.Count >= SuperuserAuditFormat.MaximumEntriesPerFile )
		{
			var problem = NextPart( store, entry.Time, null );
			if ( problem is not null ) return problem;
		}

		_entries.Add( entry );
		_dirty = true;
		return null;
	}

	/// <summary>Saves the current part when it changed. Null when saved (or nothing to save), else why not.</summary>
	public string Flush( SuperuserStore store )
	{
		if ( !_dirty || _file is null ) return null;
		var failed = _file.Save( store, SuperuserAuditFormat.Write( _day, _entries ) );
		if ( failed is null ) _dirty = false;
		return failed;
	}

	void OpenPart( SuperuserStore store, long now )
	{
		_file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, SuperuserDayParts.Base( SuperuserStoragePaths.AuditDay( now, _part ) ) );
		_file.Open( store, now );
		_reader = null;
		if ( _file.Document is not null ) _reader = new SuperuserAuditReader( _file.Document.Data, _day );
		else if ( !_file.CanWrite ) NextPart( store, now, $"{_file.Error} The log goes on in the next part." );
	}

	// Saves the current part, then starts the part after _part with no entries; the time is any second of the day
	string NextPart( SuperuserStore store, long time, string warning )
	{
		if ( warning is not null ) _warnings.Add( warning );
		var failed = Flush( store );
		if ( failed is not null ) return failed;
		if ( _part + 1 >= SuperuserAuditFormat.MaximumPartsPerDay ) return $"The audit log for {_day} is full ({SuperuserAuditFormat.MaximumPartsPerDay} parts).";
		_part++;
		_file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, SuperuserDayParts.Base( SuperuserStoragePaths.AuditDay( time, _part ) ) );
		_file.Open( store, time );
		_entries = new List<SuperuserAuditEntry>();
		_dirty = false;
		return null;
	}
}
