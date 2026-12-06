/// <summary>
/// One save of the moderation ledger spread over several calls (one a frame), so no frame serializes, joins, writes
/// and reads back the whole file at once: the records pruned since the last save go to their archive file first
/// (serialized a batch a call, written, then read back on the next call), then the ledger (serialized a batch a call,
/// joined, written, read back, a call each). It saves the ledger as it was when the save began, records changed in
/// place since included; anything changed meanwhile is saved by the next save.
/// </summary>
public sealed class SuperuserModerationSave
{
	/// <summary>Records serialized per call: about 3 ms of script work at long reasons.</summary>
	public const int RecordsPerStep = 400;

	const int Archiving = 0;
	const int ArchiveVerifying = 1;
	const int Building = 2;
	const int Joining = 3;
	const int Writing = 4;
	const int Verifying = 5;
	const int Finished = 6;

	SuperuserDocumentFile _file;
	List<SuperuserModerationRecord> _pruned;
	List<SuperuserModerationRecord> _records;
	List<string> _texts = new List<string>();
	SuperuserStagedText _archive;
	SuperuserStagedText _ledger;
	string _archivePath;
	string _text;
	long _generation;
	int _stage;

	/// <summary>
	/// Starts a save of <c>ledger</c> into <c>file</c>, its pending pruned records into <c>archivePath</c> (named for
	/// <see cref="SuperuserDocumentFile.NextGeneration"/>). Throws when the file can't be saved.
	/// </summary>
	public SuperuserModerationSave( SuperuserModerationLedger ledger, SuperuserDocumentFile file, string archivePath )
	{
		_file = file;
		_pruned = ledger.PendingPruned();
		_records = ledger.All();
		_archivePath = archivePath;
		_generation = file.NextGeneration;
		_ledger = new SuperuserStagedText( file.Envelope( SuperuserModerationFormat.Outline( ledger.Tallies() ) ) );
		if ( _pruned.Count > 0 )
			_archive = new SuperuserStagedText( SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserModerationFormat.Kind,
				SuperuserModerationFormat.Schema, _generation, SuperuserModerationFormat.ArchiveOutline() ) ) );
		_stage = _pruned.Count > 0 ? Archiving : Building;
	}

	/// <summary>True once the ledger is written and read back.</summary>
	public bool IsDone => _stage == Finished;

	/// <summary>How many pending pruned records this save archived (forget that many once it is done).</summary>
	public int Archived => _pruned.Count;

	/// <summary>Does the next part. Null when it went well (see <see cref="IsDone"/>), else why it failed: start a new save.</summary>
	public string Step( SuperuserStore store )
	{
		try
		{
			switch ( _stage )
			{
				case Archiving: return Archive( store );
				case ArchiveVerifying: return VerifyArchive( store );
				case Building: Build( _records, Joining ); return null;
				case Joining: Join(); return null;
				case Writing: return Write( store );
				case Verifying: return Verify( store );
			}
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		return null;
	}

	// Serializes the pruned records a batch a call; once all are, writes the archive
	string Archive( SuperuserStore store )
	{
		if ( _texts.Count < _pruned.Count )
		{
			Build( _pruned, Archiving );
			return null;
		}

		_text = _archive.Join( _texts );
		_texts = new List<string>();
		var failed = store.Write( _archivePath, _text );
		if ( failed is not null ) return ArchiveFailed( failed );
		_stage = ArchiveVerifying;
		return null;
	}

	string VerifyArchive( SuperuserStore store )
	{
		var text = _text;
		_text = null;
		if ( store.Read( _archivePath ) != text ) return ArchiveFailed( $"{_archivePath} didn't read back as written." );
		_stage = Building;
		return null;
	}

	static string ArchiveFailed( string why ) => "Couldn't archive pruned moderation records, so the moderation file wasn't saved: " + why;

	// One batch of records serialized; moves on to the next stage after the last
	void Build( List<SuperuserModerationRecord> list, int next )
	{
		var end = Math.Min( list.Count, _texts.Count + RecordsPerStep );
		for ( var i = _texts.Count; i < end; i++ ) _texts.Add( SuperuserModerationFormat.RecordText( list[i] ) );
		if ( _texts.Count == list.Count ) _stage = next;
	}

	void Join()
	{
		_text = _ledger.Join( _texts );
		_texts = null;
		_stage = Writing;
	}

	string Write( SuperuserStore store )
	{
		var text = _text;
		_text = null;
		var failed = _file.Write( store, text, _generation );
		if ( failed is not null ) return "Couldn't save the moderation: " + failed;
		_stage = Verifying;
		return null;
	}

	string Verify( SuperuserStore store )
	{
		var failed = _file.Verify( store );
		if ( failed is not null ) return "Couldn't save the moderation: " + failed;
		_stage = Finished;
		return null;
	}
}
