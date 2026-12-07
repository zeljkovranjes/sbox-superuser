/// <summary>
/// A profile's Moderation section: the ban and gag in force (each with how long is left and Lift when this admin may),
/// the warning points counting now, the history as a table 20 a page (Kind coloured: red ban and kick, amber gag and
/// warning; a kick says "Intent only" until the host confirms it), and the staff notes 20 a page with a field to add
/// one. History and notes are asked from the host only while the section is open.
/// </summary>
public sealed class SuperuserPlayerModeration : Sandbox.UI.Panel
{
	const int MostRestrictions = 4;
	const int HistoryColumns = 6;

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
		Heading( into, SuperuserLocale.Text( "In force" ) );
		_restrictions = into.AddChild<Sandbox.UI.Panel>( "player-restrictions" );
		_points = into.AddChild( new Sandbox.UI.Label( "" ) );
		_points.AddClass( "player-points" );
		Heading( into, SuperuserLocale.Text( "History" ) );
		_history = into.AddChild( new SuperuserPlayerList( "history", SuperuserLocale.Text( "Nothing on record." ) ) );
		_history.KeepsRows = true;
		_table = _history.Rows.AddChild( new SuperuserTable() );
		_table.AddClass( "player-history" );
		_table.AddColumn( SuperuserLocale.Text( "ID" ), 76f, false, false );
		_table.AddColumn( SuperuserLocale.Text( "Kind" ), 84f, false, false );
		_table.AddColumn( SuperuserLocale.Text( "When" ), 104f, false, true );
		_table.AddColumn( SuperuserLocale.Text( "Length" ), 112f, false, false );
		_table.AddColumn( SuperuserLocale.Text( "Reason" ), 0f, false, false );
		_table.AddPlayerColumn( SuperuserLocale.Text( "By" ), 120f, false );
		System.Action<SuperuserMenuPage> history = page => { History( page ); };
		_history.Filled = history;
		Heading( into, SuperuserLocale.Text( "Notes" ) );
		_notes = into.AddChild( new SuperuserPlayerList( "notes", SuperuserLocale.Text( "No notes." ) ) );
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
		var button = _noteRow.AddChild( new SuperuserButton( SuperuserLocale.Text( "Add note" ), "secondary", add ) );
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
		if ( head.Restrictions.Count == 0 ) SuperuserPlayerProfile.Quiet( _restrictions, SuperuserLocale.Text( "No ban or gag in force." ) );
		var now = System.DateTime.UtcNow.Ticks;
		var data = SuperuserMenuSections.Data( this );
		for ( int i = 0; i < head.Restrictions.Count && i < MostRestrictions; i++ )
		{
			var row = _restrictions.AddChild<Sandbox.UI.Panel>( "player-restriction" );
			AddRestrictionRow( row, head, data, head.Restrictions[i], now );
		}
	}

	void AddRestrictionRow( Sandbox.UI.Panel row, SuperuserMenuProfile head, SuperuserMenuData data, SuperuserMenuRecord record, long now )
	{
		var kind = row.AddChild( new Sandbox.UI.Label( SuperuserPlayersText.KindName( record.Kind ) ) );
		kind.AddClass( "player-kind" );
		var tone = SuperuserPlayersText.KindTone( record.Kind );
		kind.SetClass( "error", tone == "red" );
		kind.SetClass( "warn", tone == "amber" );
		if ( record.Ip )
		{
			var ip = row.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "IP" ) ) );
			ip.AddClass( "player-restriction-ip" );
			ip.Tooltip = "IP ban: also keeps out players joining from their network address.";
			ip.TooltipClass = "superuser-tooltip";
		}
		if ( record.ShortId != "" )
		{
			var id = row.AddChild( new Sandbox.UI.Label( "#" + record.ShortId ) );
			id.AddClass( "player-restriction-id" );
			id.Tooltip = "Punishment ID: " + record.Id;
			id.TooltipClass = "superuser-tooltip";
		}
		var left = row.AddChild( new Sandbox.UI.Label( SuperuserPlayersText.Left( record.ExpiresTicks, now ) ) );
		left.AddClass( "player-left" );
		left.Tooltip = record.ExpiresTicks > 0 ? "Ends " + SuperuserPlayersText.Utc( record.ExpiresTicks ) : "Until someone lifts it";
		var edited = record.Edits is not null && record.Edits.Count > 0;
		var reason = SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( edited ? record.Reason + " (edited)" : record.Reason ) ) );
		reason.AddClass( "player-restriction-reason" );
		reason.Tooltip = ReasonTip( record );
		reason.TooltipClass = "superuser-tooltip";
		ActorTag( row, record.ActorSteamId, record.ActorName );
		var lift = record.Kind == "ban" ? "unban" : "ungag";
		if ( CanLift( head, data, record, lift ) ) LiftButton( row, record, lift );
	}

	static bool CanLift( SuperuserMenuProfile head, SuperuserMenuData data, SuperuserMenuRecord record, string lift )
	{
		if ( !head.Actions.Contains( lift ) ) return false;
		if ( lift != "unban" || data.Has( SuperuserPermissions.Unban ) ) return true;
		return data.Has( SuperuserPermissions.UnbanOwn ) && !record.Policy && data.SteamId() != "" && record.ActorSteamId == data.SteamId();
	}

	void LiftButton( Sandbox.UI.Panel row, SuperuserMenuRecord record, string lift )
	{
		var line = lift + " " + _steamId;
		var undo = SuperuserPlayersText.Command( record.Kind, _steamId, SuperuserPlayerActions.Remaining( record.ExpiresTicks ), record.Reason );
		var done = (lift == "unban" ? "Unbanned " : "Ungagged ") + _name;
		System.Action run = () => { SuperuserMenuSections.Change( this, line, done, undo ); };
		var button = row.AddChild( new SuperuserButton( SuperuserLocale.Text( "Lift" ), "ghost", run ) );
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
		for ( int c = 0; c < HistoryColumns; c++ )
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
		row.Cells[0] = record.ShortId != "" ? "#" + record.ShortId : "";
		row.Tips[0] = record.Id != "" ? "Punishment ID: " + record.Id : "";
		row.Cells[1] = SuperuserPlayersText.KindName( record.Kind ) + (record.Ip ? " (IP)" : "");
		var tone = SuperuserPlayersText.KindTone( record.Kind );
		row.Tones[1] = tone == "red" ? "error" : tone == "amber" ? "warn" : "";
		row.Tips[1] = KindTip( record );
		row.Cells[2] = SuperuserMenuTime.Ago( record.CreatedTicks );
		row.Tips[2] = SuperuserPlayersText.Utc( record.CreatedTicks );
		row.Cells[3] = Length( record, now );
		row.Tones[3] = record.State == "active" || record.Kind == "kick" ? "warn" : "muted";
		row.Tips[3] = LengthTip( record );
		var edited = record.Edits is not null && record.Edits.Count > 0;
		row.Cells[4] = edited ? record.Reason + " (edited)" : record.Reason;
		row.Tips[4] = ReasonTip( record );
		row.Cells[5] = record.ActorName;
		row.SteamIds[5] = record.ActorSteamId;
	}

	// A ban or gag: active ("in 2h 14m"), expired or revoked; a removed warning says Revoked; a kick: only its intent is on record
	static string Length( SuperuserMenuRecord record, long now )
	{
		if ( record.Kind == "kick" ) return SuperuserLocale.Text( "Intent only" );
		var revoked = record.State == "revoked" || record.State == "lifted";
		if ( record.Kind == "warn" ) return revoked ? SuperuserLocale.Text( "Revoked" ) : record.Points > 1 ? record.Points + " points" : "";
		if ( record.Kind != "ban" && record.Kind != "gag" ) return "";
		if ( revoked ) return SuperuserLocale.Text( "Revoked" );
		if ( record.State == "expired" ) return SuperuserLocale.Text( "Expired" );
		return SuperuserPlayersText.Left( record.ExpiresTicks, now );
	}

	static string KindTip( SuperuserMenuRecord record )
	{
		if ( record.Ip && record.Policy ) return "IP ban made by the warning policy.";
		if ( record.Ip ) return "IP ban: also keeps out players joining from their network address.";
		if ( record.Policy ) return "Made by the warning policy.";
		return "";
	}

	static string LengthTip( SuperuserMenuRecord record )
	{
		if ( record.Kind == "kick" ) return "Kick intent; its outcome is in the logs.";
		if ( record.ExpiresTicks <= 0 ) return "";
		return (record.State == "expired" ? "Ended " : "Ends ") + SuperuserPlayersText.Utc( record.ExpiresTicks );
	}

	static string ReasonTip( SuperuserMenuRecord record )
	{
		var edits = record.Edits;
		if ( edits is null || edits.Count == 0 ) return record.Reason;
		var lines = new List<string> { record.Reason };
		for ( int i = 0; i < edits.Count && i < SuperuserModerationRecord.MaximumEdits; i++ )
			lines.Add( SuperuserModerationMenu.FormatEdit( edits[i].Field, edits[i].From, edits[i].To, edits[i].ActorName ) );
		return string.Join( "\n", lines );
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
