/// <summary>
/// One change to Superuser's data as the journal holds it: a new moderation record (ban, gag, warning, note, kick), a
/// lifted restriction or removed warning, a player's rank (a group, "player", or "owner"), a module switch, or a change
/// to a module's saved state (settings, presets, files: see <see cref="SuperuserModuleChanges"/>). The same
/// <see cref="Apply"/> makes the change live, right after the journal has it, and again at startup from the journal
/// (<see cref="Replay"/>), where a change already in the data changes nothing. <see cref="Check"/> refuses before
/// anything is written.
/// </summary>
public sealed class SuperuserJournalChange
{
	const string RecordType = "record";
	const string LiftType = "lift";
	const string RankType = "rank";
	const string ModuleType = "module";
	const string GrantType = "grant";
	const string EditType = "edit";

	string _type;
	SuperuserModerationRecord _record;
	string _target;
	SuperuserModerationKind _kind;
	string _recordId;
	string _actor;
	string _reason;
	long _time;
	string _value;
	bool _enabled;
	JsonObject _moduleChange;
	SuperuserRankEdit _edit;

	SuperuserJournalChange( string type, SuperuserModerationRecord record, string target, SuperuserModerationKind kind, string recordId, string actor,
		string reason, long time, string value, bool enabled )
	{
		_type = type;
		_record = record;
		_target = target;
		_kind = kind;
		_recordId = recordId;
		_actor = actor;
		_reason = reason;
		_time = time;
		_value = value;
		_enabled = enabled;
	}

	/// <summary>A record drafted by the ledger (<see cref="SuperuserModerationLedger.DraftLog"/>, <see cref="SuperuserModerationLedger.DraftRestriction"/>).</summary>
	public static SuperuserJournalChange Record( SuperuserModerationRecord record ) =>
		new SuperuserJournalChange( RecordType, record, "", SuperuserModerationKind.Note, "", "", "", 0, "", false );

	/// <summary>Lifting the player's restriction of this kind in force at <c>now</c>.</summary>
	public static SuperuserJournalChange Lift( SuperuserModerationLedger ledger, string target, SuperuserModerationKind kind, string actor, string reason, long now )
	{
		var active = ledger.Active( target, kind, now );
		return new SuperuserJournalChange( LiftType, null, target, kind, active is null ? "" : active.Id, actor, reason, now, "", false );
	}

	/// <summary>Removing one of the player's warnings (by its record id): a lift of kind Warn.</summary>
	public static SuperuserJournalChange Unwarn( string target, string recordId, string actor, string reason, long now ) =>
		new SuperuserJournalChange( LiftType, null, target, SuperuserModerationKind.Warn, recordId, actor, reason, now, "", false );

	/// <summary>The player's rank becomes <c>rank</c>: a group (theirs alone), "player" (no group), or "owner".</summary>
	public static SuperuserJournalChange Rank( string target, string rank ) =>
		new SuperuserJournalChange( RankType, null, target, SuperuserModerationKind.Note, "", "", "", 0, rank, false );

	public static SuperuserJournalChange Module( string id, bool enabled ) =>
		new SuperuserJournalChange( ModuleType, null, "", SuperuserModerationKind.Note, "", "", "", 0, id, enabled );

	/// <summary>
	/// A module permission's default grant, applied once per server: <c>rank</c> ("" for nobody, else a group) is
	/// allowed the key unless it already has an entry for it, and the key is remembered as granted either way.
	/// </summary>
	public static SuperuserJournalChange DefaultGrant( string permission, string rank ) =>
		new SuperuserJournalChange( GrantType, null, permission, SuperuserModerationKind.Note, "", "", "", 0, rank, false );

	/// <summary>A change to a module's settings, presets or files, made by <see cref="SuperuserModuleChanges"/>.</summary>
	public static SuperuserJournalChange ModuleState( JsonObject change )
	{
		var made = new SuperuserJournalChange( SuperuserModuleChanges.SettingType, null, "", SuperuserModerationKind.Note, "", "", "", 0, "", false );
		made._type = SuperuserJson.Text( change, "type", SuperuserKey.MaximumLength, "change" );
		made._moduleChange = change;
		return made;
	}

	/// <summary>A change to the rank definitions (owners): a group's definition, a player's direct entry, a rank limit.</summary>
	public static SuperuserJournalChange Edit( SuperuserRankEdit edit )
	{
		var change = new SuperuserJournalChange( EditType, null, "", SuperuserModerationKind.Note, "", "", "", 0, "", false );
		change._edit = edit;
		return change;
	}

	/// <summary>Why <see cref="Apply"/> would refuse in <c>data</c> now, or null; changes nothing.</summary>
	public string Check( SuperuserData data, long now )
	{
		if ( _moduleChange is not null ) return _type == SuperuserModuleChanges.DataType ? null : SuperuserModuleChanges.Check( _moduleChange, data );
		switch ( _type )
		{
			case RecordType:
				return WriteProblem( data ) ?? (data.Ledger.Contains( _record.Id ) ? $"Record {_record.Id} already exists." : null);
			case LiftType:
				return WriteProblem( data ) ?? (_recordId == "" ? $"{_target} has nothing to lift." : _kind == SuperuserModerationKind.Warn
					? data.Ledger.CheckUnwarn( _target, _recordId, _actor, _reason )
					: data.Ledger.CheckLift( _target, _kind, _actor, _reason, now ));
			case RankType: return WriteProblem( data ) ?? CheckRank( data );
			case GrantType: return WriteProblem( data ) ?? CheckGrant( data );
			case EditType: return _edit.Check( data );
		}

		return WriteProblem( data ) ?? (SuperuserKey.IsValid( _value ) ? null : $"Module id '{_value}' must be a lowercase key.");
	}

	/// <summary>
	/// Why a kind this change touches can't be saved now (a newer Superuser's file, or no good copy), or null. A change
	/// is never applied where it couldn't be saved: a live command is refused, a replayed one stays in the journal.
	/// </summary>
	public string WriteProblem( SuperuserData data )
	{
		switch ( _type )
		{
			case RecordType:
			case LiftType:
				return data.WriteProblem( SuperuserModerationFormat.Kind );
			case RankType: return RankWriteProblem( data );
			case GrantType: return data.WriteProblem( SuperuserRanksFormat.Kind );
			case EditType: return _edit.WriteProblem( data );
		}

		if ( _moduleChange is not null )
			return _type == SuperuserModuleChanges.DataType ? DataWriteProblem( data ) : data.Settings.WriteProblem( SuperuserModuleChanges.Module( _moduleChange, "change" ) );
		return data.WriteProblem( SuperuserModulesFormat.Kind );
	}

	string DataWriteProblem( SuperuserData data )
	{
		var name = SuperuserJson.Text( _moduleChange, "name", SuperuserKey.MaximumLength, "change" );
		return data.ModuleData.WriteProblem( SuperuserModuleChanges.Module( _moduleChange, "change" ), name );
	}

	// An owner change touches the owners; anything but "owner" touches the ranks
	string RankWriteProblem( SuperuserData data )
	{
		var owner = _value == SuperuserGroup.OwnerId || data.Owners.Contains( _target );
		return (owner ? data.WriteProblem( SuperuserOwnersFormat.Kind ) : null)
			?? (_value == SuperuserGroup.OwnerId ? null : data.WriteProblem( SuperuserRanksFormat.Kind ));
	}

	/// <summary>Makes the change and marks what it changed for saving. Null when done or already in place, else why not.</summary>
	public string Apply( SuperuserData data, long now )
	{
		try
		{
			if ( _moduleChange is not null )
				return _type == SuperuserModuleChanges.DataType ? "A module file is written by its store (Replay)." : SuperuserModuleChanges.Apply( _moduleChange, data );
			switch ( _type )
			{
				case RecordType: return ApplyRecord( data, now );
				case LiftType: return ApplyLift( data );
				case RankType: return ApplyRank( data );
				case GrantType: return ApplyGrant( data );
				case EditType: return _edit.Apply( data );
			}

			data.Modules.Set( _value, _enabled );
			data.MarkModules();
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Applies it again at startup from the journal: module files are written to the store, the rest as <see cref="Apply"/>.</summary>
	public string Replay( SuperuserStore store, SuperuserData data, long now )
	{
		if ( _moduleChange is null || _type != SuperuserModuleChanges.DataType ) return Apply( data, now );
		try
		{
			return SuperuserModuleChanges.ReplayData( _moduleChange, store, data, now );
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	string ApplyRecord( SuperuserData data, long now )
	{
		if ( data.Ledger.Contains( _record.Id ) ) return null;
		var problem = data.Ledger.Admit( _record, now );
		if ( problem is null ) data.MarkModeration();
		return problem;
	}

	// Only the record lifted then, and only while it is still in force as it was then
	string ApplyLift( SuperuserData data )
	{
		if ( _kind == SuperuserModerationKind.Warn ) return ApplyUnwarn( data );
		var active = data.Ledger.Active( _target, _kind, _time );
		if ( active is null || active.Id != _recordId ) return null;
		var problem = data.Ledger.Lift( _target, _kind, _actor, _reason, _time );
		if ( problem is null ) data.MarkModeration();
		return problem;
	}

	// Once per key; a group that already has an entry for it (an owner's allow or deny) keeps it. Adding an entry
	// leaves the rank graph as valid as it was; the cap on remembered keys is checked before (CheckGrant).
	string ApplyGrant( SuperuserData data )
	{
		var ranks = data.Ranks;
		if ( ranks.IsDefaulted( _target ) ) return null;
		ranks.MarkDefaulted( _target );
		var group = _value == "" ? null : ranks.Group( _value );
		var room = group is not null && group.Permissions.Count < SuperuserPermissionEntries.MaximumEntries;
		if ( room && group.Permissions.Effect( _target ) == SuperuserPermissionEffect.Unset ) group.Permissions.Set( _target, SuperuserPermissionEffect.Allow );
		data.MarkRanks();
		return ranks.Validate();
	}

	string CheckGrant( SuperuserData data )
	{
		if ( !SuperuserKey.IsValid( _target ) ) return $"Permission '{_target}' must be a lowercase key.";
		if ( data.Ranks.IsDefaulted( _target ) || data.Ranks.DefaultedCount < SuperuserRanks.MaximumDefaulted ) return null;
		return $"At most {SuperuserRanks.MaximumDefaulted} default grants are remembered.";
	}

	// Only a warning still counting: removed already (a replay) changes nothing
	string ApplyUnwarn( SuperuserData data )
	{
		var warning = data.Ledger.Warning( _target, _recordId );
		if ( warning is null || warning.IsRevoked ) return null;
		var problem = data.Ledger.Unwarn( _target, _recordId, _actor, _reason, _time );
		if ( problem is null ) data.MarkModeration();
		return problem;
	}

	// Whether the rank change fits (its kinds can be saved: see WriteProblem)
	string CheckRank( SuperuserData data )
	{
		if ( _value == SuperuserGroup.OwnerId )
			return data.Owners.Contains( _target ) || data.Owners.Count < SuperuserOwners.MaximumOwners ? null : $"At most {SuperuserOwners.MaximumOwners} owners.";
		if ( data.Owners.Contains( _target ) && data.Owners.Count == 1 ) return "The last owner can't be removed.";
		if ( _value != SuperuserRanks.PlayerGroup && data.Ranks.Group( _value ) is null ) return $"There is no rank '{_value}'.";
		if ( _value != SuperuserRanks.PlayerGroup && data.Ranks.User( _target ) is null && data.Ranks.Users().Count >= SuperuserRanks.MaximumUsers )
			return $"At most {SuperuserRanks.MaximumUsers} stored players.";
		return null;
	}

	// The player keeps only the new group ("player" means none) and stops being an owner; owner adds them to the owners
	string ApplyRank( SuperuserData data )
	{
		if ( _value == SuperuserGroup.OwnerId )
		{
			if ( data.Owners.Contains( _target ) ) return null;
			data.Owners.Add( _target );
			data.MarkOwners();
			return null;
		}

		var problem = Assign( data.Ranks, _target, _value );
		if ( problem is not null ) return problem;
		data.MarkRanks();
		if ( !data.Owners.Contains( _target ) ) return null;
		data.Owners.Remove( _target );
		data.MarkOwners();
		return null;
	}

	// A failed change leaves the player's groups as they were
	static string Assign( SuperuserRanks ranks, string target, string rank )
	{
		var user = ranks.User( target );
		if ( user is null )
		{
			if ( rank == SuperuserRanks.PlayerGroup ) return null;
			user = new SuperuserRankUser( target );
			ranks.AddUser( user );
		}

		var previous = user.Groups();
		foreach ( var group in previous ) user.Leave( group );
		if ( rank != SuperuserRanks.PlayerGroup ) user.Join( rank );
		var problem = ranks.Validate();
		if ( problem is null ) return null;
		foreach ( var group in user.Groups() ) user.Leave( group );
		foreach ( var group in previous ) user.Join( group );
		ranks.Validate();
		return problem;
	}

	public JsonObject Write()
	{
		if ( _moduleChange is not null ) return (JsonObject)_moduleChange.DeepClone();
		var json = new JsonObject();
		json["type"] = JsonValue.Create( _type );
		if ( _type == RecordType ) json["record"] = SuperuserJson.Parse( SuperuserModerationFormat.RecordText( _record ) );
		if ( _type == LiftType )
		{
			json["target"] = JsonValue.Create( _target );
			json["kind"] = JsonValue.Create( SuperuserModerationFormat.KindName( _kind ) );
			json["record"] = JsonValue.Create( _recordId );
			json["actor"] = JsonValue.Create( _actor );
			json["reason"] = JsonValue.Create( _reason );
			json["time"] = JsonValue.Create( _time );
		}

		if ( _type == RankType || _type == GrantType ) json["target"] = JsonValue.Create( _target );
		if ( _type == RankType || _type == ModuleType || _type == GrantType ) json["value"] = JsonValue.Create( _value );
		if ( _type == ModuleType ) json["enabled"] = JsonValue.Create( _enabled ? 1 : 0 );
		if ( _type == EditType ) json["edit"] = _edit.Write();
		return json;
	}

	/// <summary>Reads a change the journal holds; throws naming what is wrong.</summary>
	public static SuperuserJournalChange Read( JsonObject json, string where )
	{
		var length = SuperuserModerationRecord.MaximumReasonLength;
		var type = SuperuserJson.Text( json, "type", SuperuserKey.MaximumLength, where );
		switch ( type )
		{
			case RecordType: return Record( SuperuserModerationFormat.ReadRecord( SuperuserJson.Object( json, "record", where ), where ) );
			case LiftType:
				return new SuperuserJournalChange( LiftType, null, SuperuserJson.Text( json, "target", length, where ),
					SuperuserModerationFormat.KindOf( SuperuserJson.Text( json, "kind", length, where ), where ),
					SuperuserJson.Text( json, "record", SuperuserModerationRecord.MaximumIdLength, where ), SuperuserJson.Text( json, "actor", length, where ),
					SuperuserJson.Text( json, "reason", length, where ), SuperuserJson.Long( json, "time", where ), "", false );
			case RankType: return Rank( SuperuserJson.Text( json, "target", length, where ), SuperuserJson.Text( json, "value", SuperuserKey.MaximumLength, where ) );
			case GrantType: return DefaultGrant( SuperuserJson.Text( json, "target", SuperuserKey.MaximumLength, where ), SuperuserJson.Text( json, "value", SuperuserKey.MaximumLength, where ) );
			case ModuleType: return Module( SuperuserJson.Text( json, "value", SuperuserKey.MaximumLength, where ), SuperuserJson.Long( json, "enabled", where ) == 1 );
			case "setting":
			case "preset":
			case "data": return ModuleState( SuperuserModuleChanges.Read( json, where ) );
			case EditType: return Edit( SuperuserRankEdit.Read( SuperuserJson.Object( json, "edit", where ), where ) );
		}

		throw new Exception( $"{where}: unknown change '{type}'." );
	}
}
