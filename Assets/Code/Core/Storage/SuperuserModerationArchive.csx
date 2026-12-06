/// <summary>
/// Where records pruned from the full moderation ledger go (superuser/moderation-archive/2026-12-05, in the moderation
/// format): today's newest part, loaded across frames, appended to and saved whole before the ledger that dropped them,
/// so no history is lost. Parts roll over at <see cref="RecordsPerPart"/> records and at midnight UTC.
/// </summary>
public sealed class SuperuserModerationArchive
{
	public const int RecordsPerPart = 1000;

	string _day = "";
	int _part;
	SuperuserDocumentFile _file;
	SuperuserModerationReader _reader;
	SuperuserModerationLedger _records = new SuperuserModerationLedger();
	List<string> _warnings = new List<string>();
	bool _dirty;

	public bool IsLoading => _reader is not null;
	public bool IsDirty => _dirty;

	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		if ( _file is not null ) warnings.AddRange( _file.TakeWarnings() );
		return warnings;
	}

	public void Open( SuperuserStore store, long now )
	{
		_day = SuperuserUtc.Day( now );
		_part = Math.Max( 0, SuperuserDayParts.LastPart( store, Folder( now ), _day ) );
		_records = new SuperuserModerationLedger();
		_dirty = false;
		_file = File( now );
		_file.Open( store, now );
		_reader = null;
		if ( _file.Document is not null ) _reader = new SuperuserModerationReader( _file.Document.Data );
		else if ( !_file.CanWrite ) NextPart( store, now, $"{_file.Error} The archive goes on in the next part." );
	}

	public bool Step( SuperuserStore store, long now )
	{
		if ( _reader is null ) return true;
		if ( !_reader.Step() ) return false;
		if ( _reader.Error is not null )
		{
			if ( _file.Reject( store, _reader.Error, now ) )
			{
				_reader = new SuperuserModerationReader( _file.Document.Data );
				return false;
			}

			_reader = null;
			NextPart( store, now, $"{_file.PathOf( SuperuserDocumentCopies.CopyA )} can't be read ({_file.Error}); the archive goes on in the next part." );
			return true;
		}

		_records = _reader.Ledger;
		_reader = null;
		return true;
	}

	/// <summary>Adds pruned records (as the ledger handed them over). Null when all were added, else why not.</summary>
	public string Append( SuperuserStore store, List<SuperuserModerationRecord> records, long now )
	{
		if ( IsLoading ) return "The moderation archive is still loading.";
		var day = SuperuserUtc.Day( now );
		if ( day != _day )
		{
			_day = day;
			_part = SuperuserDayParts.LastPart( store, Folder( now ), day );
			var problem = NextPart( store, now, null );
			if ( problem is not null ) return problem;
		}

		foreach ( var record in records )
		{
			if ( _records.Count >= RecordsPerPart )
			{
				var problem = NextPart( store, now, null );
				if ( problem is not null ) return problem;
			}

			var refused = _records.Restore( record );
			if ( refused is not null ) return refused;
			_dirty = true;
		}

		return null;
	}

	public string Flush( SuperuserStore store )
	{
		if ( !_dirty || _file is null ) return null;
		var failed = _file.Save( store, SuperuserModerationFormat.Write( _records ) );
		if ( failed is null ) _dirty = false;
		return failed;
	}

	// Saves the full part first: the records in it are only kept there
	string NextPart( SuperuserStore store, long now, string warning )
	{
		if ( warning is not null ) _warnings.Add( warning );
		var failed = Flush( store );
		if ( failed is not null ) return failed;
		if ( _part + 1 >= SuperuserAuditFormat.MaximumPartsPerDay ) return $"The moderation archive for {_day} is full.";
		_part++;
		_file = File( now );
		_file.Open( store, now );
		_records = new SuperuserModerationLedger();
		_dirty = false;
		return null;
	}

	SuperuserDocumentFile File( long now )
		=> new SuperuserDocumentFile( SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema,
			SuperuserDayParts.Base( SuperuserStoragePaths.ModerationArchiveDay( now, _part ) ) );

	static string Folder( long now ) => SuperuserDayParts.Folder( SuperuserStoragePaths.ModerationArchiveDay( now, 0 ) );
}
