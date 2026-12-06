/// <summary>
/// One save of the moderation ledger spread over several calls (one a frame), so no frame serializes or writes the
/// whole file at once: the records pruned since the last save go to their archive file first (serialized a batch a
/// call, then written and read back), then the ledger (serialized a batch a call, written on one call, read back on
/// the next). It saves the ledger as it was when the save began, records changed in place since included; anything
/// changed meanwhile is saved by the next save.
/// </summary>
public sealed class SuperuserModerationSave
{
	/// <summary>Records serialized per call: about 4 ms of script work at the longest reasons.</summary>
	public const int RecordsPerStep = 400;

	const int Archiving = 0;
	const int Building = 1;
	const int Writing = 2;
	const int Verifying = 3;
	const int Finished = 4;

	SuperuserDocumentFile _file;
	List<SuperuserModerationRecord> _pruned;
	List<SuperuserModerationRecord> _records;
	List<string> _texts = new List<string>();
	SuperuserStagedText _archive;
	SuperuserStagedText _ledger;
	string _archivePath;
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
				case Building: Build( _records, Writing ); return null;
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

	// Serializes the pruned records a batch a call; once all are, writes and reads back the archive
	string Archive( SuperuserStore store )
	{
		if ( _texts.Count < _pruned.Count )
		{
			Build( _pruned, Archiving );
			return null;
		}

		var text = _archive.Join( _texts );
		var failed = store.Write( _archivePath, text );
		if ( failed is null && store.Read( _archivePath ) != text ) failed = $"{_archivePath} didn't read back as written.";
		if ( failed is not null ) return "Couldn't archive pruned moderation records, so the moderation file wasn't saved: " + failed;
		_texts = new List<string>();
		_stage = Building;
		return null;
	}

	// One batch of records serialized; moves on to the next stage after the last
	void Build( List<SuperuserModerationRecord> list, int next )
	{
		var end = Math.Min( list.Count, _texts.Count + RecordsPerStep );
		for ( var i = _texts.Count; i < end; i++ ) _texts.Add( SuperuserModerationFormat.RecordText( list[i] ) );
		if ( _texts.Count == list.Count ) _stage = next;
	}

	string Write( SuperuserStore store )
	{
		var failed = _file.Write( store, _ledger.Join( _texts ), _generation );
		if ( failed is not null ) return "Couldn't save the moderation: " + failed;
		_texts = null;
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
