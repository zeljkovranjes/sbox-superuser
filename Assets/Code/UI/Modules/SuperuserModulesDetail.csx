/// <summary>
/// One module's details, in place of the table (Escape or the back arrow returns): its name, version, author and
/// source, its state in coloured words and its switch, what it does; then, problems first, its errors, its settings
/// (from the settings object it exposes, one row each, changed on the host with an Undo), the modules it needs and
/// that need it, what it added (commands, permissions, menu sections to open), and its documentation.
/// </summary>
public sealed class SuperuserModulesDetail : Sandbox.UI.Panel
{
	SuperuserModulesSection _section;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _facts;
	Sandbox.UI.Label _state;
	Sandbox.UI.Label _description;
	SuperuserToggle _toggle;
	Sandbox.UI.Panel _scroll;
	Sandbox.UI.Panel _problems;
	Sandbox.UI.Panel _info;
	Sandbox.UI.Panel _settingsHolder;
	SuperuserPropertySection _settings;
	List<SuperuserMenuSettingRow> _settingRows = new List<SuperuserMenuSettingRow>();
	List<string> _settingKeys = new List<string>();
	string _module = "";
	string _settingsShape = "";
	string _tone = "";
	int _stamp = -1;
	bool _other;

	public SuperuserModulesDetail( SuperuserModulesSection section )
	{
		_section = section;
		AddClass( "modules-detail" );
		var head = AddChild<Sandbox.UI.Panel>( "modules-head" );
		System.Action back = () => { _section.Open( "" ); };
		head.AddChild( new SuperuserIconButton( "arrow-left", "Back to all modules", "Esc", back ) );
		var words = head.AddChild<Sandbox.UI.Panel>( "modules-head-words" );
		_title = words.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "modules-title" );
		_facts = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_facts.AddClass( "modules-facts" );
		var switchHolder = head.AddChild<Sandbox.UI.Panel>( "modules-head-switch" );
		_state = switchHolder.AddChild( new Sandbox.UI.Label( "" ) );
		_state.AddClass( "modules-state-words" );
		_toggle = switchHolder.AddChild( new SuperuserToggle() );
		System.Action<bool> flipped = on => { _section.Switched( _module, on ); };
		_toggle.Changed = flipped;
		_scroll = AddChild<Sandbox.UI.Panel>( "modules-scroll" );
		_scroll.AddClass( "superuser-scroll" );
		_description = _scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_description.AddClass( "modules-text" );
		_problems = _scroll.AddChild<Sandbox.UI.Panel>( "modules-info" );
		_settingsHolder = _scroll.AddChild<Sandbox.UI.Panel>( "modules-settings" );
		_info = _scroll.AddChild<Sandbox.UI.Panel>( "modules-info" );
	}

	/// <summary>Opens module <paramref name="id"/>: its details are asked from the host (shown at the next <see cref="Pulse"/>).</summary>
	public void Open( string id )
	{
		if ( id == _module ) return;
		_module = id;
		_other = true;
		_stamp = -1;
		var data = SuperuserMenuSections.Data( this );
		var summary = SuperuserModulesRules.Find( data, id );
		_title.Text = summary is null ? id : summary.Title;
		_facts.Text = "Asking the server";
		_description.Text = "";
		_problems.DeleteChildren( true );
		_info.DeleteChildren( true );
		_settingsHolder.DeleteChildren( true );
		_settingRows.Clear();
		_settingKeys.Clear();
		_settingsShape = "";
	}

	/// <summary>The data changed: the module's details (asked again when its list changed) and its settings show it.</summary>
	public void Pulse( SuperuserMenuData data )
	{
		if ( _module == "" ) return;
		var query = new SuperuserMenuQuery();
		query.List = "module";
		query.Key = _module;
		var page = data.Page( query );
		if ( page is not null && page.State == "failed" ) _facts.Text = page.Problem;
		var module = page is null || page.State != "ok" || page.Items.Count == 0 ? null : page.Items[0] as SuperuserMenuModule;
		if ( module is not null && page.Stamp != _stamp )
		{
			_stamp = page.Stamp;
			Show( data, module );
		}
		if ( _settingsShape != "" || _other ) ShowSettings( data, _module, _other );
		_other = false;
	}

	void Show( SuperuserMenuData data, SuperuserMenuModule module )
	{
		_title.Text = module.Title != "" ? module.Title : module.Id;
		_facts.Text = "Version " + module.Version + ", by " + module.Author + ", " + (module.Source == "workshop" ? "from another addon on the Workshop" : "comes with Superuser");
		_description.Text = module.Description;
		_state.Text = SuperuserModulesRules.StateWords( module );
		var tone = SuperuserModulesRules.Tone( module );
		if ( _tone != "" ) _state.RemoveClass( _tone );
		_state.AddClass( tone );
		_tone = tone;
		_toggle.Set( module.Enabled, false );
		_toggle.SetClass( "hidden", !data.Has( SuperuserPermissions.ModulesManage ) );
		_problems.DeleteChildren( true );
		_info.DeleteChildren( true );
		Problems( module );
		SuperuserModulesParts.Needs( _info, data, module );
		SuperuserModulesParts.Added( _info, this, module );
		SuperuserModulesParts.Docs( _info, this, module );
	}

	/// <summary>The switch back to <paramref name="on"/> for module <paramref name="id"/> (the admin kept it on).</summary>
	public void ShowSwitch( string id, bool on )
	{
		if ( id == _module ) _toggle.Set( on, false );
	}

	// Why it failed and its errors, in red, before anything else
	void Problems( SuperuserMenuModule module )
	{
		if ( module.Problem == "" && module.Errors.Count == 0 ) return;
		var part = SuperuserModulesParts.Part( _problems, "Problems" );
		if ( module.Problem != "" ) SuperuserModulesParts.Line( part, module.Problem, "error" );
		for ( int i = 0; i < module.Errors.Count && i < 16; i++ ) SuperuserModulesParts.Line( part, module.Errors[i], "error" );
	}

	// Its settings: rows made once (again only when its set of settings changes), values refreshed in place
	void ShowSettings( SuperuserMenuData data, string id, bool other )
	{
		var settings = data.Settings();
		var shape = id;
		for ( int i = 0; i < settings.Count && i < 512; i++ )
			if ( settings[i].Section == id ) shape += "|" + settings[i].Key;
		if ( other || shape != _settingsShape || _settingRows.Count == 0 && shape != id )
		{
			_settingsShape = shape;
			Rebuild( settings, id );
			return;
		}
		for ( int i = 0; i < _settingRows.Count; i++ )
		{
			var setting = Setting( settings, _settingKeys[i] );
			if ( setting is not null ) _settingRows[i].Show( setting.Value );
		}
	}

	void Rebuild( List<SuperuserMenuSetting> settings, string id )
	{
		_settingsHolder.DeleteChildren( true );
		_settingRows.Clear();
		_settingKeys.Clear();
		_settings = null;
		for ( int i = 0; i < settings.Count && i < 512; i++ )
		{
			if ( settings[i].Section != id ) continue;
			if ( _settings is null ) _settings = _settingsHolder.AddChild( new SuperuserPropertySection( "Settings", true ) );
			var keeper = Keeper( SuperuserMenuSettingRow.Make( settings[i], _settings ) );
			if ( keeper is null ) continue;
			_settingRows.Add( keeper );
			_settingKeys.Add( settings[i].Key );
		}
	}

	// The SuperuserMenuSettingRow inside a setting's property row (it takes new values from the host)
	static SuperuserMenuSettingRow Keeper( SuperuserPropertyRow row )
	{
		foreach ( var child in row.Children )
			if ( child is SuperuserMenuSettingRow keeper ) return keeper;
		return null;
	}

	static SuperuserMenuSetting Setting( List<SuperuserMenuSetting> settings, string key )
	{
		for ( int i = 0; i < settings.Count && i < 512; i++ )
			if ( settings[i].Key == key ) return settings[i];
		return null;
	}
}
