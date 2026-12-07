/// <summary>
/// One player's profile, online or not: a header (64px avatar, name, rank with its prefix, their states as icons, when
/// last seen, Steam ID, and who lent them the game when it is family-shared), the actions this admin may use on them,
/// then sections that fold: Moderation (bans and gags in force, warning points, history and notes 20 a page), Linked
/// accounts (the ban-evasion score with its evidence, and the alts 20 a page), Anticheat flags (only when an
/// anticheat module reports them), Activity (first and last seen, sessions, playtime, earlier names) and Connection
/// (addresses, only for admins with admin.players.ip). Shown in place in the Players section or in a window of its
/// own. The head comes from the host's "profile" list; each section's lists are asked for only while it is open, a
/// page at a time; everything is rebuilt only when its page's answer moved.
/// </summary>
public sealed class SuperuserPlayerProfile : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Players/SuperuserPlayers.scss";
	const float TickSeconds = 30f;
	// CAnticheat's own list of a player's flags and the permission to read it; the section shows only while the module
	// runs and the admin has it (no Superuser screen names a module's types)
	const string FlagsList = "canticheat.flags";
	const string FlagsPermission = "canticheat.view";

	bool _windowed;
	SuperuserMenuData _data;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	SuperuserMenuProfile _head;
	List<string> _states = new List<string>();
	int _version = -1;
	int _stamp = -1;
	float _tickedAt = -100f;
	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _rank;
	SuperuserTableIconCell _stateIcons;
	Sandbox.UI.Label _state;
	Sandbox.UI.Label _id;
	Sandbox.UI.Panel _family;
	SuperuserPlayerActions _actions;
	Sandbox.UI.Label _loading;
	Sandbox.UI.Panel _sections;
	SuperuserPlayerModeration _moderation;
	SuperuserPropertySection _linkedSection;
	Sandbox.UI.Label _score;
	SuperuserPlayerList _evidence;
	SuperuserPlayerList _linked;
	SuperuserPropertySection _flagsSection;
	SuperuserPlayerList _flags;
	SuperuserPropertySection _activity;
	SuperuserPropertySection _connectionSection;
	SuperuserPlayerList _addresses;

	/// <summary>Tells views apart (script objects can't be compared).</summary>
	public int Key { get; private set; }

	/// <summary>The player shown ("" for none).</summary>
	public string SteamId => _query.Key;

	/// <summary>In place: back to the list (the header's back icon, Escape) and into a window of its own (the pop-out icon).</summary>
	public System.Action BackTo { get; set; }
	public System.Action PopOutTo { get; set; }

	/// <summary>Told a Steam ID to show (a linked account, the family-share lender).</summary>
	public System.Action<string> OpenOther { get; set; }

	public SuperuserPlayerProfile( bool windowed )
	{
		_windowed = windowed;
		_query.List = "profile";
		Key = System.Guid.NewGuid().GetHashCode();
		StyleSheet.Load( StyleSheetPath );
		AddClass( "player-profile" );
		SetClass( "windowed", windowed );
		BuildHeader();
		_actions = AddChild( new SuperuserPlayerActions() );
		_loading = AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Loading player" ) ) );
		_loading.AddClass( "player-loading" );
		_sections = AddChild<Sandbox.UI.Panel>( "player-sections superuser-scroll" );
		System.Action again = () => { _version = -1; };
		_moderation = _sections.AddChild( new SuperuserPlayerModeration() );
		_moderation.Toggled = again;
		BuildLinked( again );
		_flagsSection = Section( "Anticheat flags", true, again );
		_flags = _flagsSection.Content.AddChild( new SuperuserPlayerList( FlagsList, SuperuserLocale.Text( "No flags." ) ) );
		_flags.KeyPrefix = "player:";
		System.Action<SuperuserMenuPage> flags = page => { Flags( page ); };
		_flags.Filled = flags;
		_activity = Section( "Activity", false, again );
		_connectionSection = Section( "Connection", false, again );
		_connectionSection.SetTip( SuperuserLocale.Text( "Only staff with admin.players.ip see this." ) );
		_addresses = _connectionSection.Content.AddChild( new SuperuserPlayerList( "addresses", SuperuserLocale.Text( "No address known." ) ) );
		System.Action<SuperuserMenuPage> addresses = page => { Addresses( page ); };
		_addresses.Filled = addresses;
	}

	SuperuserPropertySection Section( string title, bool open, System.Action again )
	{
		var section = _sections.AddChild( new SuperuserPropertySection( title, open ) );
		System.Action<SuperuserPropertySection> toggled = s => { again.Invoke(); };
		section.Toggled = toggled;
		return section;
	}

	void BuildLinked( System.Action again )
	{
		_linkedSection = Section( "Linked accounts", true, again );
		_linkedSection.SetTip( "Only staff with admin.evasion.review see this." );
		var into = _linkedSection.Content;
		_score = Line( into, SuperuserLocale.Text( "Ban-evasion score" ), "" );
		_evidence = into.AddChild( new SuperuserPlayerList( "evidence", "" ) );
		System.Action<SuperuserMenuPage> evidence = page => { Evidence( page ); };
		_evidence.Filled = evidence;
		_linked = into.AddChild( new SuperuserPlayerList( "linked", SuperuserLocale.Text( "No linked accounts." ) ) );
		System.Action<SuperuserMenuPage> linked = page => { Linked( page ); };
		_linked.Filled = linked;
	}

	void BuildHeader()
	{
		var header = AddChild<Sandbox.UI.Panel>( "player-header" );
		if ( !_windowed )
		{
			System.Action back = () => { if ( BackTo is not null ) BackTo.Invoke(); };
			header.AddChild( new SuperuserIconButton( "arrow-left", SuperuserLocale.Text( "Back to the players" ), "Esc", back ) ).AddClass( "player-back" );
		}
		_avatar = header.AddChild( new SuperuserAvatar() );
		_avatar.AddClass( "large" );
		var words = header.AddChild<Sandbox.UI.Panel>( "player-words" );
		_name = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "profile-name" );
		var line = words.AddChild<Sandbox.UI.Panel>( "player-line" );
		_rank = line.AddChild( new Sandbox.UI.Label( "" ) );
		_rank.AddClass( "player-rank" );
		_stateIcons = line.AddChild( new SuperuserTableIconCell() );
		_stateIcons.AddClass( "player-states" );
		_state = line.AddChild( new Sandbox.UI.Label( "" ) );
		_state.AddClass( "player-state" );
		var ids = words.AddChild<Sandbox.UI.Panel>( "player-line" );
		_id = ids.AddChild( new Sandbox.UI.Label( "" ) );
		_id.AddClass( "player-id" );
		System.Action copy = () => { SuperuserPlayerMenu.Copy( this, SuperuserLocale.Text( "Steam ID" ), SteamId ); };
		ids.AddChild( new SuperuserIconButton( "copy", SuperuserLocale.Text( "Copy Steam ID" ), "", copy ) ).AddClass( "player-copy" );
		_family = words.AddChild<Sandbox.UI.Panel>( "player-family" );
		if ( _windowed ) return;
		header.AddChild<Sandbox.UI.Panel>( "player-header-spacer" );
		System.Action popOut = () => { if ( PopOutTo is not null ) PopOutTo.Invoke(); };
		header.AddChild( new SuperuserIconButton( "pop-out", "Pop out: this player in a window of their own", "", popOut ) );
	}

	/// <summary>Shows the player with <paramref name="steamId"/> ("" for none), each list from its first page.</summary>
	public void Show( string steamId )
	{
		var id = steamId ?? "";
		_query.Key = id;
		_head = null;
		_version = -1;
		_stamp = -1;
		_avatar.Show( id );
		_name.Text = id;
		_rank.Text = "";
		_state.Text = "";
		_stateIcons.Set( "", "", "" );
		_id.Text = id;
		_family.DeleteChildren( true );
		_loading.SetClass( "hidden", false );
		_sections.SetClass( "hidden", true );
		_actions.Clear( id );
		_actions.SetClass( "hidden", true );
		_moderation.Show( id );
		_evidence.Show( id );
		_linked.Show( id );
		_flags.Show( id );
		_addresses.Show( id );
		Title( SuperuserLocale.Text( "Player" ) );
	}

	void Title( string title )
	{
		var window = Parent is null ? null : Parent.Parent as SuperuserWindow;
		if ( window is not null ) window.Title = title;
	}

	/// <summary>Arms an action from a right-click (reason first, then Enter).</summary>
	public void Arm( string action )
	{
		_actions.Arm( action );
	}

	/// <summary>Escape inside the profile: an armed action is put down first; false when there was nothing to put down.</summary>
	public bool Back() => _actions.Disarm();

	public override void Tick()
	{
		base.Tick();
		if ( _query.Key == "" ) return;
		if ( _data is null )
		{
			if ( SuperuserMenuSections.Root( this ) is null ) return;
			_data = SuperuserMenuSections.Data( this );
		}
		var version = _data.Version();
		if ( version != _version )
		{
			_version = version;
			Refresh();
		}
		if ( RealTime.Now - _tickedAt >= TickSeconds ) State();
	}

	// The head first; each open section's lists once the head is in
	void Refresh()
	{
		var page = _data.Page( _query );
		if ( page is null ) return;
		if ( page.Stamp != _stamp && page.State != "pending" )
		{
			_stamp = page.Stamp;
			var head = page.Items.Count > 0 ? page.Items[0] as SuperuserMenuProfile : null;
			if ( head is null ) Failed( page.Problem );
			else Fill( head );
		}
		if ( _head is null ) return;
		_moderation.Refresh( _data );
		var linked = _linkedSection.IsOpen;
		_evidence.Refresh( _data, linked && _head.EvasionScore >= 0 );
		_linked.Refresh( _data, linked && _head.LinkedCount >= 0 );
		var flagged = FlagsShown();
		_flagsSection.SetClass( "hidden", !flagged );
		_flags.Refresh( _data, _flagsSection.IsOpen && flagged );
		_addresses.Refresh( _data, _connectionSection.IsOpen && _head.AddressCount >= 0 );
	}

	void Failed( string problem )
	{
		_loading.Text = problem != "" ? problem : "The server couldn't send this player.";
	}

	void Fill( SuperuserMenuProfile head )
	{
		_head = head;
		_loading.SetClass( "hidden", true );
		_sections.SetClass( "hidden", false );
		_name.Text = head.Name != "" ? head.Name : SuperuserLocale.Text( "Unknown player" );
		_rank.Text = SuperuserPlayersText.Rank( head.Prefix, head.RankTitle, head.RankEndsTicks, System.DateTime.UtcNow.Ticks );
		_rank.Tooltip = SuperuserPlayersText.RankTip( head.RankEndsTicks );
		_rank.TooltipClass = "superuser-tooltip";
		State();
		Family( head );
		_actions.Set( head.SteamId, head.Name, head.Actions, head.Refused, head.Restrictions );
		_actions.SetClass( "hidden", false );
		_moderation.Fill( head );
		Score( head );
		_linkedSection.SetClass( "hidden", head.LinkedCount < 0 && head.EvasionScore < 0 );
		Activity( head );
		_connectionSection.SetClass( "hidden", head.AddressCount < 0 );
		Title( head.Name != "" ? head.Name : head.SteamId );
	}

	// Their states as icons (banned, gagged, flagged, offline) and, beside them, ping or when last seen; twice a minute
	void State()
	{
		_tickedAt = RealTime.Now;
		var head = _head;
		if ( head is null ) return;
		var now = System.DateTime.UtcNow.Ticks;
		var player = new SuperuserMenuPlayer();
		for ( int i = 0; i < head.Restrictions.Count; i++ )
		{
			var record = head.Restrictions[i];
			if ( record.Kind == "ban" )
			{
				player.Banned = true;
				player.BanEndsTicks = record.ExpiresTicks;
				player.BanBy = record.ActorName;
			}
			if ( record.Kind != "gag" ) continue;
			player.Gagged = true;
			player.GagEndsTicks = record.ExpiresTicks;
			player.GagBy = record.ActorName;
		}
		player.Flag = head.EvasionScore >= AlertScore( head ) ? "Ban-evasion score " + head.EvasionScore : "";
		player.LeftTicks = head.LastSeenTicks;
		SuperuserPlayersText.States( _states, player, !head.Online, now );
		_stateIcons.Set( _states[0], _states[1], _states[2] );
		_state.Text = head.Online ? head.Ping + " ms" : head.LastSeenTicks > 0 ? SuperuserLocale.Text( "Last seen" ) + " " + SuperuserMenuTime.Ago( head.LastSeenTicks ) : SuperuserLocale.Text( "Never seen here" );
		_state.Tooltip = head.Online ? SuperuserLocale.Text( "Ping" ) : SuperuserPlayersText.Utc( head.LastSeenTicks );
	}

	void Family( SuperuserMenuProfile head )
	{
		_family.DeleteChildren( true );
		if ( head.FamilyOwner == "" ) return;
		_family.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Game lent by" ) ) ).AddClass( "player-family-words" );
		var lender = _family.AddChild<Sandbox.UI.Panel>( "player-link" );
		lender.AddChild( new SuperuserAvatar() ).Show( head.FamilyOwner );
		var who = head.FamilyOwnerName != "" ? head.FamilyOwnerName : head.FamilyOwner;
		lender.AddChild( new Sandbox.UI.Label( who ) ).AddClass( "player-link-name" );
		lender.Tooltip = "Family sharing: their Steam account lent this player the game\n" + head.FamilyOwner;
		var owner = head.FamilyOwner;
		System.Action open = () => { Other( owner ); };
		lender.AddEventListener( "onclick", open );
	}

	void Other( string steamId )
	{
		var open = OpenOther;
		if ( open is not null ) open.Invoke( steamId );
	}

	// The ban-evasion score: red at the alert score or more, amber above 0, green at 0; its evidence is a list of its own
	void Score( SuperuserMenuProfile head )
	{
		var scored = head.EvasionScore >= 0;
		_score.Parent.SetClass( "hidden", !scored );
		if ( !scored ) return;
		var alert = AlertScore( head );
		_score.Text = head.EvasionScore <= 100 ? SuperuserLocale.Format( "{0} of {1}", head.EvasionScore.ToString(), "100" ) : head.EvasionScore.ToString();
		_score.SetClass( "error", head.EvasionScore >= alert );
		_score.SetClass( "warn", head.EvasionScore > 0 && head.EvasionScore < alert );
		_score.SetClass( "ok", head.EvasionScore == 0 );
		_score.Tooltip = "Staff are alerted at " + alert + " (Settings, Ban evasion).";
	}

	int AlertScore( SuperuserMenuProfile head )
	{
		const int DefaultThreshold = 50;
		if ( head.EvasionThreshold > 0 ) return head.EvasionThreshold;
		var settings = _data is null ? null : _data.Settings();
		for ( int i = 0; settings is not null && i < settings.Count; i++ )
		{
			if ( settings[i].Key != SuperuserCoreSettings.EvasionThreshold ) continue;
			var value = 0;
			var text = settings[i].Value ?? "";
			for ( int c = 0; c < text.Length && c < 4 && text[c] >= '0' && text[c] <= '9'; c++ ) value = value * 10 + (text[c] - '0');
			return value > 0 ? value : DefaultThreshold;
		}
		return DefaultThreshold;
	}

	void Evidence( SuperuserMenuPage page )
	{
		var into = _evidence.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var evidence = page.Items[i] as SuperuserMenuEvidence;
			if ( evidence is null ) continue;
			var row = into.AddChild<Sandbox.UI.Panel>( "player-evidence" );
			row.AddChild( new Sandbox.UI.Label( "+" + evidence.Points ) ).AddClass( "player-evidence-points" );
			var words = row.AddChild<Sandbox.UI.Panel>( "player-evidence-words" );
			SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( evidence.Signal ) ) ).AddClass( "player-evidence-signal" );
			SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( evidence.Detail ) ) ).AddClass( "player-evidence-detail" );
		}
	}

	void Linked( SuperuserMenuPage page )
	{
		var into = _linked.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var linked = page.Items[i] as SuperuserMenuLinked;
			if ( linked is not null ) LinkedRow( into, linked );
		}
	}

	// A method of its own: an `as` cast and a lambda in one method fail Breen's IL generation (String to Breen.Value)
	void LinkedRow( Sandbox.UI.Panel into, SuperuserMenuLinked linked )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-linked" );
		row.AddChild( new SuperuserAvatar() ).Show( linked.SteamId );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( linked.Name != "" ? linked.Name : linked.SteamId ) ) ).AddClass( "player-linked-name" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( linked.Why ) ) ).AddClass( "player-linked-why" );
		var state = row.AddChild( new SuperuserTableIconCell() );
		state.AddClass( "player-states" );
		state.Set( linked.Banned ? "ban" : "", linked.Banned ? "error" : "", linked.Banned ? SuperuserLocale.Text( "Banned" ) : "" );
		row.Tooltip = SuperuserLocale.Format( "Open {0}", linked.SteamId );
		var id = linked.SteamId;
		System.Action open = () => { Other( id ); };
		row.AddEventListener( "onclick", open );
	}

	bool FlagsShown()
	{
		if ( !_data.Has( FlagsPermission ) ) return false;
		var modules = _data.Modules();
		for ( int i = 0; i < modules.Count; i++ )
			if ( modules[i].Id == "canticheat" ) return modules[i].Running;
		return false;
	}

	// CAnticheat's flags as it sends them (JsonObject: check title, reason, at, action); a click opens the flag's evidence there
	void Flags( SuperuserMenuPage page )
	{
		var into = _flags.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var flag = page.Items[i] as JsonObject;
			if ( flag is not null ) FlagRow( into, flag );
		}
	}

	// A method of its own: an `as` cast and a lambda in one method fail Breen's IL generation (String to Breen.Value)
	void FlagRow( Sandbox.UI.Panel into, JsonObject flag )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-flag" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( Text( flag, "checkTitle" ) ) ) ) ).AddClass( "player-flag-check" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( Text( flag, "reason" ) ) ) ).AddClass( "player-flag-detail" );
		var ticks = flag["at"] is null ? 0L : 621355968000000000L + flag["at"].GetValue<long>() * 10000000L;
		var when = row.AddChild( new Sandbox.UI.Label( SuperuserMenuTime.Ago( ticks ) ) );
		when.AddClass( "player-flag-when" );
		var action = Text( flag, "action" );
		when.Tooltip = SuperuserPlayersText.Utc( ticks ) + (action != "" ? "\nAction: " + action : "");
		var id = Text( flag, "id" );
		row.Tooltip = "Open this flag's evidence in CAnticheat";
		System.Action open = () => { SuperuserMenuSections.Go( this, "canticheat", "flag:" + id ); };
		row.AddEventListener( "onclick", open );
	}

	static string Text( JsonObject json, string key )
	{
		var node = json[key];
		return node is null ? "" : node.ToString();
	}

	void Addresses( SuperuserMenuPage page )
	{
		var into = _addresses.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			// Addresses come as text: ToString reads one without a cast to string
			var item = page.Items[i];
			if ( item is null ) continue;
			var address = item.ToString();
			Line( into, SuperuserLocale.Text( i == 0 && page.Query.Page == 0 ? "Last known" : "Earlier" ), address );
		}
	}

	void Activity( SuperuserMenuProfile head )
	{
		var into = _activity.Content;
		into.DeleteChildren( true );
		if ( head.FirstSeenTicks == 0 && head.Sessions == 0 )
		{
			Quiet( into, "Never seen on this server. You can still ban, warn or add a note by Steam ID." );
			return;
		}
		Line( into, SuperuserLocale.Text( "First seen" ), SuperuserMenuTime.Ago( head.FirstSeenTicks ) ).Tooltip = SuperuserPlayersText.Utc( head.FirstSeenTicks );
		Line( into, SuperuserLocale.Text( "Last seen" ), head.Online ? SuperuserLocale.Text( "Now" ) : SuperuserMenuTime.Ago( head.LastSeenTicks ) ).Tooltip = SuperuserPlayersText.Utc( head.LastSeenTicks );
		Line( into, SuperuserLocale.Text( "Sessions" ), head.Sessions.ToString() );
		Line( into, SuperuserLocale.Text( "Playtime" ), SuperuserPlayersText.Span( head.PlaytimeMinutes ) );
		if ( head.Names.Count > 0 ) Line( into, SuperuserLocale.Text( "Earlier names" ), string.Join( ", ", head.Names ) );
	}

	/// <summary>A fact: its name and its value (returned, to colour or give a tooltip).</summary>
	public static Sandbox.UI.Label Line( Sandbox.UI.Panel into, string name, string value )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-fact" );
		row.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "player-fact-name" );
		var label = SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( value ?? "" ) ) );
		label.AddClass( "player-fact-value" );
		return label;
	}

	/// <summary>A quiet line saying there is nothing (secondary text).</summary>
	public static void Quiet( Sandbox.UI.Panel into, string text )
	{
		into.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "player-quiet" );
	}
}
