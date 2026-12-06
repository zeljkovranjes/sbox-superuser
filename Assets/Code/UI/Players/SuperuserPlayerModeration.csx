/// <summary>
/// A profile's Moderation section: the ban and gag in force (each with how long is left and Lift when this admin may),
/// the warning points counting now, the history as a table 20 a page (Kind coloured: red ban and kick, amber gag and
/// warning; a kick says "Intent only" until the host confirms it), and the staff notes 20 a page with a field to add
/// one. History and notes are asked from the host only while the section is open.
/// </summary>
public sealed class SuperuserPlayerModeration : Sandbox.UI.Panel
{
	SuperuserPropertySection _section;
	Sandbox.UI.Panel _restrictions;
	Sandbox.UI.Label _points;
	SuperuserPlayerList _history;
	SuperuserTable _table;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	SuperuserPlayerList _notes;
	Sandbox.UI.Panel _noteRow;
	SuperuserTextField _note;
	string _steamId = "";
	string _name = "";

	/// <summary>Told when the section opens or closes (the profile asks for what it shows then).</summary>
	public System.Action Toggled { get; set; }

	public SuperuserPlayerModeration()
	{
		AddClass( "player-moderation" );
		_section = AddChild( new SuperuserPropertySection( "Moderation", true ) );
		System.Action<SuperuserPropertySection> toggled = section => { if ( Toggled is not null ) Toggled.Invoke(); };
		_section.Toggled = toggled;
		var into = _section.Content;
		Heading( into, "In force" );
		_restrictions = into.AddChild<Sandbox.UI.Panel>( "player-restrictions" );
		_points = into.AddChild( new Sandbox.UI.Label( "" ) );
		_points.AddClass( "player-points" );
		Heading( into, "History" );
		_history = into.AddChild( new SuperuserPlayerList( "history", "Nothing on record." ) );
		_history.KeepsRows = true;
		_table = _history.Rows.AddChild( new SuperuserTable() );
		_table.AddClass( "player-history" );
		_table.AddColumn( "Kind", 84f, false, false );
		_table.AddColumn( "When", 104f, false, true );
		_table.AddColumn( "Length", 112f, false, false );
		_table.AddColumn( "Reason", 0f, false, false );
		_table.AddPlayerColumn( "By", 120f, false );
		System.Action<SuperuserMenuPage> history = page => { History( page ); };
		_history.Filled = history;
		Heading( into, "Notes" );
		_notes = into.AddChild( new SuperuserPlayerList( "notes", "No notes." ) );
		System.Action<SuperuserMenuPage> notes = page => { Notes( page ); };
		_notes.Filled = notes;
		BuildNote( into );
	}

	void BuildNote( Sandbox.UI.Panel into )
	{
		_noteRow = into.AddChild<Sandbox.UI.Panel>( "player-note-row" );
		_note = _noteRow.AddChild( new SuperuserTextField() );
		_note.AddClass( "superuser-field" );
		_note.AddClass( "player-note" );
		_note.Placeholder = "A note for staff: the player isn't told";
		_note.MaxLength = 256;
		System.Func<string, bool> keys = NoteKey;
		_note.Keys = keys;
		System.Action add = () => { AddNote(); };
		var button = _noteRow.AddChild( new SuperuserButton( "Add note", "secondary", add ) );
		button.Tooltip = SuperuserPlayersText.ActionHint( "note" ) + "\n/note <steamid> <text>";
	}

	static void Heading( Sandbox.UI.Panel into, string text )
	{
		into.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "player-subheading" );
	}

	/// <summary>Whether the section is open (its lists are asked for only then).</summary>
	public bool IsOpen => _section.IsOpen;

	/// <summary>Empties it for another player (the note typed goes).</summary>
	public void Show( string steamId )
	{
		_steamId = steamId ?? "";
		_note.Text = "";
		_restrictions.DeleteChildren( true );
		_points.SetClass( "hidden", true );
		_history.Show( _steamId );
		_notes.Show( _steamId );
		_rows.Clear();
		_table.SetRows( _rows );
		_table.SetClass( "hidden", true );
	}

	/// <summary>Shows the head's part: the restrictions in force, the warning points, and whether a note may be added.</summary>
	public void Fill( SuperuserMenuProfile head )
	{
		_name = head.Name != "" ? head.Name : head.SteamId;
		Restrictions( head );
		_points.Text = head.WarningPoints > 0 ? "Warning points counting now: " + head.WarningPoints : "";
		_points.SetClass( "warn", head.WarningPoints > 0 );
		_points.SetClass( "hidden", _points.Text == "" );
		_noteRow.SetClass( "hidden", !head.Actions.Contains( "note" ) );
	}

	/// <summary>On a data change: history and notes are asked for while the section is open.</summary>
	public void Refresh( SuperuserMenuData data )
	{
		_history.Refresh( data, IsOpen );
		_notes.Refresh( data, IsOpen );
	}

	void Restrictions( SuperuserMenuProfile head )
	{
		_restrictions.DeleteChildren( true );
		if ( head.Restrictions.Count == 0 ) SuperuserPlayerProfile.Quiet( _restrictions, "No ban or gag in force." );
		var now = System.DateTime.UtcNow.Ticks;
		for ( int i = 0; i < head.Restrictions.Count && i < 4; i++ )
		{
			var record = head.Restrictions[i];
			var row = _restrictions.AddChild<Sandbox.UI.Panel>( "player-restriction" );
			var kind = row.AddChild( new Sandbox.UI.Label( SuperuserPlayersText.KindName( record.Kind ) ) );
			kind.AddClass( "player-kind" );
			var tone = SuperuserPlayersText.KindTone( record.Kind );
			kind.SetClass( "error", tone == "red" );
			kind.SetClass( "warn", tone == "amber" );
			var left = row.AddChild( new Sandbox.UI.Label( SuperuserPlayersText.Left( record.ExpiresTicks, now ) ) );
			left.AddClass( "player-left" );
			left.Tooltip = record.ExpiresTicks > 0 ? "Ends " + SuperuserPlayersText.Utc( record.ExpiresTicks ) : "Until someone lifts it";
			SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( record.Reason ) ) ).AddClass( "player-restriction-reason" );
			ActorTag( row, record.ActorSteamId, record.ActorName );
			var lift = record.Kind == "ban" ? "unban" : "ungag";
			if ( head.Actions.Contains( lift ) ) LiftButton( row, record, lift );
		}
	}

	void LiftButton( Sandbox.UI.Panel row, SuperuserMenuRecord record, string lift )
	{
		var line = lift + " " + _steamId;
		var undo = SuperuserPlayersText.Command( record.Kind, _steamId, SuperuserPlayerActions.Remaining( record.ExpiresTicks ), record.Reason );
		var done = (lift == "unban" ? "Unbanned " : "Ungagged ") + _name;
		System.Action run = () => { SuperuserMenuSections.Change( this, line, done, undo ); };
		var button = row.AddChild( new SuperuserButton( "Lift", "ghost", run ) );
		button.Tooltip = SuperuserPlayersText.ActionHint( lift ) + " Undo puts it back for what was left.\n/" + line;
	}

	// One page of history from the host, shown whole by the table (at most 20)
	void History( SuperuserMenuPage page )
	{
		var now = System.DateTime.UtcNow.Ticks;
		var count = 0;
		for ( int i = 0; i < page.Items.Count && count < SuperuserMenuPage.PageSize; i++ )
		{
			var record = page.Items[i] as SuperuserMenuRecord;
			if ( record is null ) continue;
			if ( count >= _rows.Count ) _rows.Add( NewRow() );
			Row( _rows[count], record, now );
			count++;
		}
		while ( _rows.Count > count ) _rows.RemoveAt( _rows.Count - 1 );
		_table.SetRows( _rows );
		_table.SetClass( "hidden", count == 0 );
	}

	static SuperuserTableRow NewRow()
	{
		var row = new SuperuserTableRow();
		for ( int c = 0; c < 5; c++ )
		{
			row.Cells.Add( "" );
			row.SortKeys.Add( null );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}
		return row;
	}

	static void Row( SuperuserTableRow row, SuperuserMenuRecord record, long now )
	{
		row.Key = record.Id;
		row.Cells[0] = SuperuserPlayersText.KindName( record.Kind );
		var tone = SuperuserPlayersText.KindTone( record.Kind );
		row.Tones[0] = tone == "red" ? "error" : tone == "amber" ? "warn" : "";
		row.Cells[1] = SuperuserMenuTime.Ago( record.CreatedTicks );
		row.Tips[1] = SuperuserPlayersText.Utc( record.CreatedTicks );
		row.Cells[2] = Length( record, now );
		row.Tones[2] = record.State == "active" || record.Kind == "kick" ? "warn" : "muted";
		row.Tips[2] = record.Kind == "kick" ? "Kick intent; its outcome is in the logs." : record.ExpiresTicks > 0 ? "Ends " + SuperuserPlayersText.Utc( record.ExpiresTicks ) : "";
		row.Cells[3] = record.Reason;
		row.Tips[3] = record.Reason;
		row.Cells[4] = record.ActorName;
		row.SteamIds[4] = record.ActorSteamId;
	}

	// A ban or gag: active ("in 2h 14m"), expired or lifted; a removed warning says so; a kick: only its intent is on record
	static string Length( SuperuserMenuRecord record, long now )
	{
		if ( record.Kind == "kick" ) return "Intent only";
		if ( record.Kind == "warn" ) return record.State == "lifted" ? "Removed" : record.Points > 1 ? record.Points + " points" : "";
		if ( record.Kind != "ban" && record.Kind != "gag" ) return "";
		if ( record.State == "lifted" ) return "Lifted";
		if ( record.State == "expired" ) return "Expired";
		return SuperuserPlayersText.Left( record.ExpiresTicks, now );
	}

	void Notes( SuperuserMenuPage page )
	{
		var into = _notes.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var note = page.Items[i] as SuperuserMenuRecord;
			if ( note is null ) continue;
			var row = into.AddChild<Sandbox.UI.Panel>( "player-note-line" );
			row.AddChild( new Sandbox.UI.Label( note.Reason ) ).AddClass( "player-note-text" );
			var by = ActorTag( row, note.ActorSteamId, note.ActorName + ", " + SuperuserMenuTime.Ago( note.CreatedTicks ) );
			by.Tooltip = SuperuserPlayersText.Utc( note.CreatedTicks );
		}
	}

	/// <summary>Who did it: their avatar, then the words.</summary>
	Sandbox.UI.Panel ActorTag( Sandbox.UI.Panel row, string steamId, string words )
	{
		var by = row.AddChild<Sandbox.UI.Panel>( "player-by" );
		by.AddChild( new SuperuserAvatar() ).Show( steamId );
		SuperuserText.Clip( by.AddChild( new Sandbox.UI.Label( words ) ) ).AddClass( "player-by-words" );
		return by;
	}

	bool NoteKey( string button )
	{
		if ( button != "enter" ) return false;
		AddNote();
		return true;
	}

	void AddNote()
	{
		var text = (_note.Text ?? "").Trim();
		if ( text == "" || _steamId == "" )
		{
			_note.Focus();
			return;
		}
		var request = SuperuserMenuSections.Change( this, "note " + _steamId + " " + text, "Note added to " + _name, "" );
		if ( request != 0 ) _note.Text = "";
	}
}
