/// <summary>
/// Everything Superuser keeps on the host's disk, loaded across frames (<see cref="Step"/>, one stage or one reader
/// step per call, inside the instruction budget) and saved one kind per call (<see cref="SaveNext"/>). A kind that
/// can't be loaded runs on its defaults and is never saved over (its error becomes a staff warning). Records pruned
/// from the moderation ledger reach the archive before the ledger that dropped them is saved.
/// </summary>
public sealed class SuperuserData
{
	const int Done = 11;
	const int MaximumRejects = 40;

	SuperuserDocumentFile _ownersFile = SuperuserDocumentFile.OfKind( SuperuserOwnersFormat.Kind, SuperuserOwnersFormat.Schema );
	SuperuserDocumentFile _ranksFile = SuperuserDocumentFile.OfKind( SuperuserRanksFormat.Kind, SuperuserRanksFormat.Schema );
	SuperuserDocumentFile _moderationFile = SuperuserDocumentFile.OfKind( SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema );
	SuperuserDocumentFile _punishmentFile = SuperuserDocumentFile.OfKind( SuperuserPunishmentFormat.Kind, SuperuserPunishmentFormat.Schema );
	SuperuserDocumentFile _modulesFile = SuperuserDocumentFile.OfKind( SuperuserModulesFormat.Kind, SuperuserModulesFormat.Schema );
	SuperuserRanksReader _ranksReader;
	SuperuserModerationReader _moderationReader;
	List<SuperuserModerationRecord> _unarchived = new List<SuperuserModerationRecord>();
	List<string> _warnings = new List<string>();
	int _stage;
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
	public SuperuserModerationArchive Archive { get; private set; } = new SuperuserModerationArchive();

	public bool IsLoaded => _stage >= Done;

	public bool IsDirty => _ownersDirty || _ranksDirty || _moderationDirty || _punishmentDirty || _modulesDirty || Audit.IsDirty || Archive.IsDirty;

	public void MarkOwners() => _ownersDirty = true;
	public void MarkRanks() => _ranksDirty = true;
	public void MarkModeration() => _moderationDirty = true;
	public void MarkPunishment() => _punishmentDirty = true;
	public void MarkModules() => _modulesDirty = true;

	/// <summary>Everything that fell back or can't be saved since the last call, for a staff notice.</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		foreach ( var file in Files() ) warnings.AddRange( file.TakeWarnings() );
		warnings.AddRange( Audit.TakeWarnings() );
		warnings.AddRange( Archive.TakeWarnings() );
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
			case 5: LoadPunishment( store, now ); break;
			case 6: LoadModules( store, now ); break;
			case 7: Audit.Open( store, now ); break;
			case 8: if ( !Audit.Step( store, now ) ) return false; break;
			case 9: Archive.Open( store, now ); break;
			case 10: if ( !Archive.Step( store, now ) ) return false; Unsaveable(); break;
			default: return true;
		}

		_stage++;
		return IsLoaded;
	}

	/// <summary>
	/// Saves the next changed kind (archive before the ledger, the audit log last). Null when it saved or nothing
	/// needed saving, else why it failed: the kind stays changed and is tried again on a later call.
	/// </summary>
	public string SaveNext( SuperuserStore store, long now )
	{
		if ( !IsLoaded ) return null;
		if ( _moderationDirty && (_unarchived.Count > 0 || Archive.IsDirty || PrunedWaiting()) ) return SaveArchive( store, now );
		if ( _moderationDirty ) return Save( store, _moderationFile, SuperuserModerationFormat.Write( Ledger ), "moderation" );
		if ( _ownersDirty ) return SaveOwners( store );
		if ( _ranksDirty ) return Save( store, _ranksFile, SuperuserRanksFormat.Write( Ranks ), "ranks" );
		if ( _punishmentDirty ) return Save( store, _punishmentFile, SuperuserPunishmentFormat.Write( Punishment ), "punishment settings" );
		if ( _modulesDirty ) return Save( store, _modulesFile, SuperuserModulesFormat.Write( Modules ), "module switches" );
		var failed = Audit.Flush( store );
		return failed is null ? null : "Couldn't save the audit log: " + failed;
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

	bool PrunedWaiting()
	{
		_unarchived.AddRange( Ledger.TakePruned() );
		return _unarchived.Count > 0;
	}

	string SaveArchive( SuperuserStore store, long now )
	{
		if ( _unarchived.Count > 0 )
		{
			var refused = Archive.Append( store, _unarchived, now );
			if ( refused is not null ) return "Couldn't archive pruned moderation records: " + refused;
			_unarchived = new List<SuperuserModerationRecord>();
		}

		var failed = Archive.Flush( store );
		return failed is null ? null : "Couldn't save the moderation archive: " + failed;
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
		string kind = file.Kind;
		switch ( kind )
		{
			case "moderation": _moderationDirty = false; break;
			case "owners": _ownersDirty = false; break;
			case "ranks": _ranksDirty = false; break;
			case "punishment": _punishmentDirty = false; break;
			case "modules": _modulesDirty = false; break;
		}

		return null;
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
