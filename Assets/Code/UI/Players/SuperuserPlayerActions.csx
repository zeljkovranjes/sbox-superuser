/// <summary>
/// The actions on one player, under their profile's header: a reason (with your last 8 reasons one click away), a
/// length for bans and gags (30 min, 2 hours, 1 day, 7 days, permanent) and a button per action this admin may use on
/// them, the /command only in each button's tooltip. Every action asks the host through the menu (pending, then the
/// outcome); bans, gags and warnings come with Undo, and only a kick or a permanent ban asks to confirm first. Armed from a
/// right-click ("Ban…"), the reason field takes the keyboard and Enter runs that action.
/// </summary>
public sealed class SuperuserPlayerActions : Sandbox.UI.Panel
{
	const string ReasonsKey = "players/reasons";
	const string LengthKey = "players/length";
	const int MostReasons = 8;
	const int MostReason = 256;
	const int MostActions = 16;
	const string Unknown = "?";

	SuperuserTextField _reason;
	SuperuserIconButton _recent;
	Sandbox.UI.Panel _lengthRow;
	SuperuserSegmented _length;
	Sandbox.UI.Panel _buttons;
	Sandbox.UI.Label _hint;
	Sandbox.UI.Label _refused;
	List<SuperuserButton> _shown = new List<SuperuserButton>();
	List<string> _shownActions = new List<string>();
	List<SuperuserMenuRecord> _restrictions = new List<SuperuserMenuRecord>();
	string _steamId = "";
	string _name = "";
	// The actions shown, joined; Unknown until the host's list came
	string _actionsText = Unknown;
	string _armed = "";

	public SuperuserPlayerActions()
	{
		AddClass( "player-actions" );
		var row = AddChild<Sandbox.UI.Panel>( "player-reason-row" );
		_reason = row.AddChild( new SuperuserTextField() );
		_reason.AddClass( "superuser-field" );
		_reason.AddClass( "player-reason" );
		_reason.Placeholder = SuperuserLocale.Text( "Reason: they see it, and it stays in their history" );
		_reason.MaxLength = MostReason;
		System.Func<string, bool> keys = ReasonKey;
		_reason.Keys = keys;
		System.Action recent = () => { ShowRecent(); };
		_recent = row.AddChild( new SuperuserIconButton( "restore", SuperuserLocale.Text( "Recent reasons" ), "", recent ) );
		_lengthRow = AddChild<Sandbox.UI.Panel>( "player-length-row" );
		_lengthRow.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Length" ) ) ).AddClass( "player-length-label" );
		_length = _lengthRow.AddChild( new SuperuserSegmented() );
		_length.AddClass( "player-length" );
		var presets = SuperuserPlayersText.Presets.Split( ',' );
		for ( int i = 0; i < presets.Length; i++ )
			_length.Add( presets[i], SuperuserPlayersText.PresetName( presets[i] ), "", "For bans and gags" );
		_length.Set( SuperuserUiMemory.Get( LengthKey, "1d" ), false );
		System.Action<string> picked = value => { SuperuserUiMemory.Set( LengthKey, value ); };
		_length.Changed = picked;
		_buttons = AddChild<Sandbox.UI.Panel>( "player-buttons" );
		_refused = AddChild( new Sandbox.UI.Label( "" ) );
		_refused.AddClass( "player-refused" );
		_hint = AddChild( new Sandbox.UI.Label( "" ) );
		_hint.AddClass( "player-hint" );
		Hint( "" );
	}

	/// <summary>
	/// Shows the actions for this player (only those in <paramref name="actions"/>, the host's list for this admin); the
	/// buttons are rebuilt only when that list changed. A different player clears the reason and the armed action.
	/// </summary>
	public void Set( string steamId, string name, List<string> actions, string refused, List<SuperuserMenuRecord> restrictions )
	{
		if ( steamId != _steamId ) Clear( steamId );
		_name = name ?? "";
		_restrictions = restrictions ?? new List<SuperuserMenuRecord>();
		var list = actions ?? new List<string>();
		var text = string.Join( ",", list );
		if ( text == _actionsText ) return;
		_actionsText = text;
		Buttons( list );
		var none = list.Count == 0;
		_refused.Text = none ? SuperuserLocale.Text( "You can't act on this player" ) + ((refused ?? "") != "" ? ": " + refused : ".") : "";
		_refused.SetClass( "hidden", !none );
		_reason.Parent.SetClass( "hidden", none || list.Count == 1 && list[0] == "note" );
		_lengthRow.SetClass( "hidden", !list.Contains( "ban" ) && !list.Contains( "banip" ) && !list.Contains( "gag" ) );
		if ( _armed == "" ) return;
		if ( list.Contains( _armed ) )
		{
			// Armed before the player's actions came: the reason field takes the keyboard now that it shows
			_reason.Focus();
			return;
		}
		Hint( "You can't " + SuperuserPlayersText.ActionName( _armed ).ToLowerInvariant() + " this player." );
		_armed = "";
	}

	/// <summary>Another player (or none) is on the way: no buttons until their actions come, the reason and the armed action go.</summary>
	public void Clear( string steamId )
	{
		_steamId = steamId ?? "";
		_reason.Text = "";
		_reason.RemoveClass( "invalid" );
		_armed = "";
		_actionsText = Unknown;
		_buttons.DeleteChildren( true );
		_shown.Clear();
		_shownActions.Clear();
		Hint( "" );
	}

	// A button per action (the note has its own field in the profile), the destructive ones red
	void Buttons( List<string> actions )
	{
		_buttons.DeleteChildren( true );
		_shown.Clear();
		_shownActions.Clear();
		for ( int i = 0; i < actions.Count && i < MostActions; i++ )
		{
			var action = actions[i];
			if ( action == "note" ) continue;
			var kind = action == "kick" || action == "ban" || action == "banip" ? "destructive" : "secondary";
			System.Action run = () => { Run( action ); };
			var button = _buttons.AddChild( new SuperuserButton( SuperuserPlayersText.ActionName( action ), kind, run ) );
			button.Tooltip = SuperuserPlayersText.ActionHint( action ) + "\n/" + SuperuserPlayersText.Command( action, _steamId, "<length>", "<reason>" );
			button.SetClass( "armed", action == _armed );
			_shown.Add( button );
			_shownActions.Add( action );
		}
	}

	/// <summary>Arms <paramref name="action"/> from a right-click: the reason field takes the keyboard and Enter runs it.</summary>
	public void Arm( string action )
	{
		_armed = action ?? "";
		for ( int i = 0; i < _shown.Count; i++ ) _shown[i].SetClass( "armed", _shownActions[i] == _armed );
		if ( _armed == "" ) return;
		if ( _shownActions.IndexOf( _armed ) < 0 && _actionsText != Unknown )
		{
			Hint( "You can't " + SuperuserPlayersText.ActionName( _armed ).ToLowerInvariant() + " this player." );
			_armed = "";
			return;
		}
		Hint( SuperuserPlayersText.ActionName( _armed ) + ": type a reason, then press Enter." );
		_reason.Focus();
	}

	/// <summary>Escape: an armed action is put down; false when none was.</summary>
	public bool Disarm()
	{
		if ( _armed == "" ) return false;
		Arm( "" );
		Hint( "" );
		return true;
	}

	void Hint( string text )
	{
		_hint.Text = text ?? "";
		_hint.SetClass( "hidden", (text ?? "") == "" );
	}

	bool ReasonKey( string button )
	{
		if ( button != "enter" ) return false;
		if ( _armed != "" ) Run( _armed );
		return true;
	}

	// Kick, gag, warn and ban need a reason; a kick and a permanent ban ask first; the rest run now with Undo. A screenshot
	// takes the reason if one is typed and opens the viewer.
	void Run( string action )
	{
		var reason = (_reason.Text ?? "").Trim();
		if ( action == "screenshot" || action == "screenshots" )
		{
			SuperuserPlayerMenu.Shot( this, action, _steamId, action == "screenshot" ? reason : "" );
			return;
		}
		if ( reason == "" && action != "unban" && action != "ungag" )
		{
			_reason.AddClass( "invalid" );
			_reason.Focus();
			Hint( "Type a reason first: they see it, and it stays in their history." );
			return;
		}
		_reason.RemoveClass( "invalid" );
		var length = SuperuserPlayersText.TakesLength( action ) ? _length.Value : "";
		var line = SuperuserPlayersText.Command( action, _steamId, length, reason );
		var who = _name != "" ? _name : _steamId;
		if ( action == "kick" || (action == "ban" || action == "banip") && length == "perm" )
		{
			var title = action == "kick" ? "Kick " + who + "?" : action == "banip" ? "IP ban " + who + " permanently?" : "Ban " + who + " permanently?";
			var text = action == "kick"
				? who + " is disconnected now and sees: \"" + reason + "\". They can join again."
				: action == "banip"
					? who + " and their network address can't join again until someone lifts the ban. They see: \"" + reason + "\"."
					: who + " can't join again until someone lifts the ban. They see: \"" + reason + "\".";
			var confirm = SuperuserLocale.Text( action == "kick" ? "Kick" : action == "banip" ? "IP ban permanently" : "Ban permanently" );
			System.Action confirmed = () => { Send( action, line, reason, length ); };
			SuperuserModal.Confirm( this, title, text, confirm, confirmed );
			return;
		}
		Send( action, line, reason, length );
	}

	void Send( string action, string line, string reason, string length )
	{
		var request = SuperuserMenuSections.Change( this, line, "", Undo( action, length ) );
		if ( request == 0 ) return;
		if ( reason != "" ) Remember( reason );
		_reason.Text = "";
		_armed = "";
		for ( int i = 0; i < _shown.Count; i++ ) _shown[i].RemoveClass( "armed" );
		Hint( "" );
	}

	// What undoes it: a ban or gag is lifted; a lifted one is put back for what was left of it; a warning's comes from the
	// host (it names the warning's id); notes and kicks stay
	string Undo( string action, string length )
	{
		if ( action == "ban" || action == "banip" ) return "unban " + _steamId;
		if ( action == "gag" ) return "ungag " + _steamId;
		if ( action != "unban" && action != "ungag" ) return "";
		var kind = action == "unban" ? "ban" : "gag";
		for ( int i = 0; i < _restrictions.Count; i++ )
		{
			var record = _restrictions[i];
			if ( record.Kind != kind ) continue;
			return SuperuserPlayersText.Command( kind, _steamId, Remaining( record.ExpiresTicks ), record.Reason );
		}
		return "";
	}

	/// <summary>What is left of a restriction ending at <paramref name="ticks"/>, as a length the host reads ("95m", "perm").</summary>
	public static string Remaining( long ticks )
	{
		if ( ticks <= 0 ) return "perm";
		var minutes = (ticks - System.DateTime.UtcNow.Ticks + 600000000L - 1) / 600000000L;
		return Math.Max( 1L, minutes ) + "m";
	}

	// Your last reasons, newest first (on this machine, superuser/ui.json)
	static List<string> Reasons()
	{
		var kept = SuperuserUiMemory.Get( ReasonsKey, "" );
		var list = new List<string>();
		if ( kept == "" ) return list;
		var parts = kept.Split( '\n' );
		for ( int i = 0; i < parts.Length && list.Count < MostReasons; i++ )
			if ( parts[i].Trim() != "" ) list.Add( parts[i].Trim() );
		return list;
	}

	static void Remember( string reason )
	{
		var list = Reasons();
		list.Remove( reason );
		list.Insert( 0, reason );
		while ( list.Count > MostReasons ) list.RemoveAt( list.Count - 1 );
		SuperuserUiMemory.Set( ReasonsKey, string.Join( "\n", list ) );
	}

	void ShowRecent()
	{
		var reasons = Reasons();
		var menu = SuperuserContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( SuperuserLocale.Text( "Recent reasons" ) );
		if ( reasons.Count == 0 )
		{
			menu.Add( "", SuperuserLocale.Text( "None yet" ), "", false, SuperuserLocale.Text( "Reasons you use are kept here (the last 8)." ), null );
			return;
		}
		for ( int i = 0; i < reasons.Count; i++ )
		{
			var reason = reasons[i];
			System.Action use = () =>
			{
				_reason.Text = reason;
				_reason.RemoveClass( "invalid" );
				_reason.Focus();
			};
			menu.Add( "", reason, "", true, "", use );
		}
	}
}
