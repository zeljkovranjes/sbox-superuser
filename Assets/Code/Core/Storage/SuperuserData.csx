/// <summary>
/// Everything Superuser keeps on the host's disk, loaded across frames (<see cref="Step"/>, one stage or one reader
/// step per call, inside the instruction budget) and saved a kind at a time (<see cref="SaveNext"/>; the large ones
/// over several calls). A kind that can't be loaded runs on its defaults and is never saved over (its error becomes a
/// staff warning). Records pruned from the moderation ledger go to a new archive file before the ledger that dropped
/// them is saved, and are forgotten only once both are written.
/// </summary>
public sealed class SuperuserData
{
	const int Done = 9;
	const int MaximumRejects = 40;
	const int Kinds = 6;

	SuperuserDocumentFile _ownersFile = SuperuserDocumentFile.OfKind( SuperuserOwnersFormat.Kind, SuperuserOwnersFormat.Schema );
	SuperuserDocumentFile _ranksFile = SuperuserDocumentFile.OfKind( SuperuserRanksFormat.Kind, SuperuserRanksFormat.Schema );
	SuperuserDocumentFile _moderationFile = SuperuserDocumentFile.OfKind( SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema );
	SuperuserDocumentFile _punishmentFile = SuperuserDocumentFile.OfKind( SuperuserPunishmentFormat.Kind, SuperuserPunishmentFormat.Schema );
	SuperuserDocumentFile _modulesFile = SuperuserDocumentFile.OfKind( SuperuserModulesFormat.Kind, SuperuserModulesFormat.Schema );
	SuperuserRanksReader _ranksReader;
	SuperuserModerationReader _moderationReader;
	List<string> _warnings = new List<string>();
	int _stage;
	int _cursor;
	string _archivePath;
	SuperuserModerationSave _moderationSave;
	long _moderationStarted;
	long _savesStarted;
	bool _ownersDirty;
	bool _ranksDirty;
	bool _moderationDirty;
	bool _punishmentDirty;
	bool _modulesDirty;
	bool _importPending;

	public SuperuserOwners Owners { get; private set; } = new SuperuserOwners();
	public SuperuserRanks Ranks { get; private set; } = SuperuserDefaultRanks.Create();
	public SuperuserModerationLedger Ledger { get; private set; } = new SuperuserModerationLedger();
	public SuperuserPunishmentSettings Punishment { get; private set; } = SuperuserDefaultPunishment.Create();
	public SuperuserModuleSwitches Modules { get; private set; } = new SuperuserModuleSwitches();
	public SuperuserAuditLog Audit { get; private set; } = new SuperuserAuditLog();

	public bool IsLoaded => _stage >= Done;

	public bool IsDirty => _ownersDirty || _ranksDirty || _moderationDirty || _moderationSave is not null || _punishmentDirty || _modulesDirty
		|| Audit.IsDirty;

	public void MarkOwners() => _ownersDirty = true;
	public void MarkRanks() => _ranksDirty = true;
	public void MarkModeration() => _moderationDirty = true;
	public void MarkPunishment() => _punishmentDirty = true;
	public void MarkModules() => _modulesDirty = true;

	/// <summary>Whether <see cref="TakeWarnings"/> has anything (checked every frame without allocating).</summary>
	public bool HasWarnings => _warnings.Count > 0 || _ownersFile.HasWarnings || _ranksFile.HasWarnings || _moderationFile.HasWarnings
		|| _punishmentFile.HasWarnings || _modulesFile.HasWarnings || Audit.HasWarnings;

	/// <summary>Everything that fell back or can't be saved since the last call, for a staff notice.</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		foreach ( var file in Files() ) warnings.AddRange( file.TakeWarnings() );
		warnings.AddRange( Audit.TakeWarnings() );
		return warnings;
	}

	/// <summary>Loads a little more; true once everything is loaded.</summary>
	public bool Step( SuperuserStore store, long now )
	{
		switch ( _stage )
		{
			case 0: LoadOwners( store, now ); break;
			case 1: _ranksFile.Open( store, now ); _ranksReader = RanksReader(); break;
			case 2: if ( !StepRanks( store, now ) ) return false; break;
			case 3: _moderationFile.Open( store, now ); _moderationReader = ModerationReader(); break;
			case 4: if ( !StepModeration( store, now ) ) return false; break;
			case 5: LoadPunishment( store, now ); Ledger.UseWindows( Punishment ); break;
			case 6: LoadModules( store, now ); break;
			case 7: Audit.Open( store, now ); break;
			case 8: if ( !Audit.Step( store, now ) ) return false; Unsaveable(); break;
			default: return true;
		}

		_stage++;
		return IsLoaded;
	}

	/// <summary>
	/// Saves the next changed kind, taking turns so one that keeps failing never holds back the others (the audit log
	/// included). The moderation ledger and the audit log save over several calls (one a frame), so no frame holds a
	/// whole large file. A kind that can't be written at all (no good copy, or a newer Superuser's) isn't tried: its
	/// change is dropped with a warning. Null when it went well or nothing needed saving, else why it failed: the kind
	/// stays changed and is tried again on a later turn. <see cref="LastKind"/> names a kind whose save just ended.
	/// </summary>
	public string SaveNext( SuperuserStore store, long now )
	{
		LastKind = "";
		if ( !IsLoaded ) return null;
		for ( var turn = 0; turn < Kinds; turn++ )
		{
			var kind = (_cursor + turn) % Kinds;
			if ( !IsChanged( kind ) ) continue;
			_cursor = (kind + 1) % Kinds;
			return SaveKind( store, kind, now );
		}

		return null;
	}

	/// <summary>The kinds with unsaved changes, the audit log aside: moderation, owners, ranks, punishment, modules.</summary>
	public List<string> ChangedKinds()
	{
		var kinds = new List<string>();
		for ( var kind = 0; kind < Kinds - 1; kind++ )
			if ( IsMarked( kind ) ) kinds.Add( FileOf( kind ).Kind );
		return kinds;
	}

	/// <summary>
	/// The kind whose save ended (written and read back, or failed) in the last <see cref="SaveNext"/>: moderation,
	/// owners, ranks, punishment, modules or audit; "" when that call only moved a save along, or nothing needed saving.
	/// </summary>
	public string LastKind { get; private set; } = "";

	/// <summary>How many saves have begun: a change made now is in every save numbered above it.</summary>
	public long SavesStarted => _savesStarted;

	/// <summary>The number of the save <see cref="LastKind"/> names: it holds every change made before <see cref="SavesStarted"/> reached it.</summary>
	public long LastSaveStarted { get; private set; }

	// Changed, or a save of it under way
	bool IsChanged( int kind ) => kind == 0 ? _moderationDirty || _moderationSave is not null : IsMarked( kind );

	bool IsMarked( int kind )
	{
		switch ( kind )
		{
			case 0: return _moderationDirty;
			case 1: return _ownersDirty;
			case 2: return _ranksDirty;
			case 3: return _punishmentDirty;
			case 4: return _modulesDirty;
		}

		return Audit.IsDirty;
	}

	string SaveKind( SuperuserStore store, int kind, long now )
	{
		if ( kind == 5 )
		{
			LastKind = "audit";
			var failed = Audit.SaveStep( store );
			return failed is null ? null : "Couldn't save the audit log: " + failed;
		}

		var file = FileOf( kind );
		if ( !file.CanWrite )
		{
			Ended( file.Kind, ++_savesStarted );
			Clear( file.Kind );
			if ( kind == 0 ) _moderationSave = null;
			_warnings.Add( $"A change to the {file.Kind} data wasn't saved: Superuser won't write it ({file.Error})" );
			return null;
		}

		if ( kind == 0 ) return SaveModeration( store, now );
		Ended( file.Kind, ++_savesStarted );
		switch ( kind )
		{
			case 1: return SaveOwners( store );
			case 2: return Save( store, _ranksFile, SuperuserRanksFormat.Write( Ranks ), "ranks" );
			case 3: return Save( store, _punishmentFile, SuperuserPunishmentFormat.Write( Punishment ), "punishment settings" );
		}

		return Save( store, _modulesFile, SuperuserModulesFormat.Write( Modules ), "module switches" );
	}

	void Ended( string kind, long started )
	{
		LastKind = kind;
		LastSaveStarted = started;
	}

	/// <summary>Why a change to this kind (moderation, owners, ranks, punishment, modules) couldn't be saved, or null.</summary>
	public string WriteProblem( string kind )
	{
		for ( var index = 0; index < Kinds - 1; index++ )
		{
			var file = FileOf( index );
			if ( file.Kind == kind ) return file.CanWrite ? null : $"Superuser won't write the {kind} data ({file.Error})";
		}

		return $"There is no '{kind}' data.";
	}

	SuperuserDocumentFile FileOf( int kind )
	{
		switch ( kind )
		{
			case 0: return _moderationFile;
			case 1: return _ownersFile;
			case 2: return _ranksFile;
			case 3: return _punishmentFile;
		}

		return _modulesFile;
	}

	/// <summary>Writes the day's backup of every loaded kind and drops backups past their retention. Null when done, else the first problem.</summary>
	public string Backup( SuperuserStore store, string day )
	{
		string problem = null;
		foreach ( var file in Files() )
		{
			if ( file.Text is null ) continue;
			var failed = SuperuserBackups.Write( store, day, file.Name, file.Text );
			problem ??= failed is null ? null : $"Couldn't back up {file.Name}: {failed}";
		}

		return problem ?? SuperuserBackups.Prune( store );
	}

	List<SuperuserDocumentFile> Files() => new List<SuperuserDocumentFile> { _ownersFile, _ranksFile, _moderationFile, _punishmentFile, _modulesFile };

	// One step of the ledger's save (see SuperuserModerationSave); its flag is cleared when the save begins, so a change
	// made during it is saved by the next one. Pruned records go first to an archive file named after the generation
	// about to be saved, taken by the first save that has some to archive and kept until a save succeeds (a retry
	// after midnight rewrites the same file); they are forgotten only once that ledger is saved too.
	string SaveModeration( SuperuserStore store, long now )
	{
		if ( _moderationSave is null )
		{
			_moderationDirty = false;
			_moderationStarted = ++_savesStarted;
			if ( _archivePath is null && Ledger.PendingPruned().Count > 0 )
				_archivePath = SuperuserStoragePaths.ModerationArchive( now, _moderationFile.NextGeneration );
			try
			{
				_moderationSave = new SuperuserModerationSave( Ledger, _moderationFile, _archivePath );
			}
			catch ( Exception e )
			{
				_moderationDirty = true;
				Ended( SuperuserModerationFormat.Kind, _moderationStarted );
				return "Couldn't save the moderation: " + e.Message;
			}
		}

		var save = _moderationSave;
		var failed = save.Step( store );
		if ( failed is null && !save.IsDone ) return null;
		_moderationSave = null;
		Ended( SuperuserModerationFormat.Kind, _moderationStarted );
		if ( failed is not null )
		{
			_moderationDirty = true;
			return failed;
		}

		_archivePath = null;
		if ( save.Archived == 0 ) return null;
		var refused = Ledger.ConfirmArchived( save.Archived );
		return refused is null ? null : "The moderation archive couldn't be confirmed: " + refused;
	}

	string SaveOwners( SuperuserStore store )
	{
		var failed = Save( store, _ownersFile, SuperuserOwnersFormat.Write( Owners ), "owners" );
		if ( failed is null && _importPending && store.Delete( SuperuserStoragePaths.OwnersImport ) ) _importPending = false;
		return failed;
	}

	// Saves one kind and clears its changed flag on success
	string Save( SuperuserStore store, SuperuserDocumentFile file, JsonObject data, string what )
	{
		var failed = file.Save( store, data );
		if ( failed is not null ) return $"Couldn't save the {what}: {failed}";
		Clear( file.Kind );
		return null;
	}

	void Clear( string kind )
	{
		switch ( kind )
		{
			case "moderation": _moderationDirty = false; break;
			case "owners": _ownersDirty = false; break;
			case "ranks": _ranksDirty = false; break;
			case "punishment": _punishmentDirty = false; break;
			case "modules": _modulesDirty = false; break;
		}
	}

	void LoadOwners( SuperuserStore store, long now )
	{
		_ownersFile.Open( store, now );
		for ( var i = 0; i < MaximumRejects && _ownersFile.Document is not null; i++ )
		{
			try
			{
				Owners = SuperuserOwnersFormat.Read( _ownersFile.Document.Data );
				break;
			}
			catch ( Exception e )
			{
				_ownersFile.Reject( store, e.Message, now );
			}
		}

		Import( store );
	}

	// A hand-written superuser/owners.json (the owners envelope) is added to the owners and removed once saved
	void Import( SuperuserStore store )
	{
		var text = store.Read( SuperuserStoragePaths.OwnersImport );
		if ( text is null ) return;
		var read = SuperuserDocumentFormat.Read( text, SuperuserOwnersFormat.Kind, SuperuserOwnersFormat.Schema );
		try
		{
			if ( read.Document is null ) throw new Exception( read.Error );
			var added = 0;
			foreach ( var id in SuperuserOwnersFormat.Read( read.Document.Data ).Ids() )
			{
				if ( Owners.Contains( id ) ) continue;
				Owners.Add( id );
				added++;
			}

			_ownersDirty = true;
			_importPending = true;
			_warnings.Add( $"Added {added} owner(s) from {SuperuserStoragePaths.OwnersImport}." );
		}
		catch ( Exception e )
		{
			_warnings.Add( $"{SuperuserStoragePaths.OwnersImport} wasn't imported ({e.Message}); it was left as it is." );
		}
	}

	SuperuserRanksReader RanksReader() => _ranksFile.Document is null ? null : new SuperuserRanksReader( _ranksFile.Document.Data );

	SuperuserModerationReader ModerationReader() => _moderationFile.Document is null ? null : new SuperuserModerationReader( _moderationFile.Document.Data );

	bool StepRanks( SuperuserStore store, long now )
	{
		if ( _ranksReader is null ) return true;
		if ( !_ranksReader.Step() ) return false;
		if ( _ranksReader.Error is null ) Ranks = _ranksReader.Ranks;
		else if ( _ranksFile.Reject( store, _ranksReader.Error, now ) )
		{
			_ranksReader = RanksReader();
			return false;
		}

		_ranksReader = null;
		return true;
	}

	bool StepModeration( SuperuserStore store, long now )
	{
		if ( _moderationReader is null ) return true;
		if ( !_moderationReader.Step() ) return false;
		if ( _moderationReader.Error is null ) Ledger = _moderationReader.Ledger;
		else if ( _moderationFile.Reject( store, _moderationReader.Error, now ) )
		{
			_moderationReader = ModerationReader();
			return false;
		}

		_moderationReader = null;
		return true;
	}

	void LoadPunishment( SuperuserStore store, long now )
	{
		_punishmentFile.Open( store, now );
		for ( var i = 0; i < MaximumRejects && _punishmentFile.Document is not null; i++ )
		{
			try
			{
				Punishment = SuperuserPunishmentFormat.Read( _punishmentFile.Document.Data );
				return;
			}
			catch ( Exception e )
			{
				_punishmentFile.Reject( store, e.Message, now );
			}
		}
	}

	void LoadModules( SuperuserStore store, long now )
	{
		_modulesFile.Open( store, now );
		for ( var i = 0; i < MaximumRejects && _modulesFile.Document is not null; i++ )
		{
			try
			{
				Modules = SuperuserModulesFormat.Read( _modulesFile.Document.Data );
				return;
			}
			catch ( Exception e )
			{
				_modulesFile.Reject( store, e.Message, now );
			}
		}
	}

	// A kind left without a good copy runs on its defaults and refuses every save: say so once
	void Unsaveable()
	{
		foreach ( var file in Files() )
			if ( !file.CanWrite ) _warnings.Add( $"Superuser is running without saved {file.Kind} data and won't save it: {file.Error}" );
	}
}
