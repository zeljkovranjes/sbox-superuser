/// <summary>
/// Modules: every module installed on the server in a table (switch, name and what it does, author, version, where it
/// comes from, its state in coloured words with the reason when it failed, what it added), the failed ones first. A
/// row opens the module's details (<see cref="SuperuserModulesDetail"/>). Turning one off that others need warns
/// first. Rows are made once per module and refreshed in place when the data changes.
/// </summary>
public sealed class SuperuserModulesSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Modules/SuperuserModules.scss";

	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _list;
	SuperuserTextField _search;
	Sandbox.UI.Label _summary;
	Sandbox.UI.Panel _rowsPanel;
	Sandbox.UI.Label _empty;
	SuperuserModulesDetail _detail;
	Dictionary<string, SuperuserModulesRow> _rows = new Dictionary<string, SuperuserModulesRow>();
	List<string> _gone = new List<string>();
	string _typed = "";
	string _open = "";
	int _shownVersion = -1;

	public override string Id() => "modules";
	public override string Title() => "Modules";
	public override string Icon() => "module";
	public override int Order() => 60;
	public override string Permission() => SuperuserPermissions.ModulesManage;
	public override float PopWidth() => 900f;
	public override float PopHeight() => 520f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( StyleSheetPath );
		body.AddClass( "modules" );
		_list = body.AddChild<Sandbox.UI.Panel>( "modules-list" );
		var bar = _list.AddChild<Sandbox.UI.Panel>( "modules-bar" );
		var well = bar.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		well.AddClass( "modules-search" );
		SuperuserIcons.Add( well, "search" );
		_search = well.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-search" );
		_search.Placeholder = "Search modules";
		_search.MaxLength = 64;
		_summary = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_summary.AddClass( "modules-summary" );
		BuildTable();
		_detail = body.AddChild( new SuperuserModulesDetail( this ) );
		_detail.AddClass( "hidden" );
	}

	void BuildTable()
	{
		var table = _list.AddChild<Sandbox.UI.Panel>( "superuser-table" );
		table.AddClass( "modules-table" );
		var header = table.AddChild<Sandbox.UI.Panel>( "table-header" );
		Header( header, "On", "modules-switch" );
		Header( header, "Module", "grow" );
		Header( header, "Author", "modules-author" );
		Header( header, "Version", "modules-version" );
		Header( header, "Source", "modules-source" );
		Header( header, "State", "modules-state" );
		Header( header, "Added", "modules-added" );
		_rowsPanel = table.AddChild<Sandbox.UI.Panel>( "table-body" );
		_empty = _rowsPanel.AddChild( new Sandbox.UI.Label( "" ) );
		_empty.AddClass( "table-empty" );
	}

	static void Header( Sandbox.UI.Panel header, string title, string kind )
	{
		var cell = header.AddChild<Sandbox.UI.Panel>( "header-cell" );
		cell.AddClass( kind );
		cell.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "header-title" );
	}

	public override void Shown()
	{
		_shownVersion = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		var typed = _search.Text ?? "";
		var version = data.Version();
		if ( version == _shownVersion && typed == _typed ) return;
		_shownVersion = version;
		_typed = typed;
		ShowRows( data );
		if ( _open != "" ) _detail.TakeIn( data, _open );
	}

	// Failed modules first, then the rest in the server's order; the search hides rows that don't match
	void ShowRows( SuperuserMenuData data )
	{
		var modules = data.Modules();
		var query = _typed.Trim().ToLowerInvariant();
		var may = data.Has( SuperuserPermissions.ModulesManage );
		var shown = 0;
		var failed = 0;
		var running = 0;
		var at = 0;
		for ( int pass = 0; pass < 2; pass++ )
		{
			for ( int i = 0; i < modules.Count && i < SuperuserModulesRules.MostModules; i++ )
			{
				var module = modules[i];
				var bad = SuperuserModulesRules.State( module ) == "failed";
				if ( bad != (pass == 0) ) continue;
				if ( pass == 0 ) failed++;
				if ( module.Running ) running++;
				var row = Row( module.Id );
				_rowsPanel.SetChildIndex( row, at++ );
				var match = query == "" || Matches( module, query );
				row.SetClass( "hidden", !match );
				if ( match ) row.Show( module, shown++ % 2 == 1, may );
			}
		}
		Forget( modules );
		_empty.Text = modules.Count == 0 ? "No modules are installed" : "No modules match \"" + query + "\"";
		_empty.SetClass( "hidden", shown > 0 );
		_summary.Text = Summary( modules.Count, running, failed );
		_summary.SetClass( "error", failed > 0 );
	}

	static string Summary( int total, int running, int failed )
	{
		var text = total + (total == 1 ? " module, " : " modules, ") + running + " running";
		return failed == 0 ? text : text + ", " + failed + " failed";
	}

	static bool Matches( SuperuserMenuModule module, string query )
		=> module.Title.ToLowerInvariant().Contains( query ) || module.Id.Contains( query )
			|| module.Author.ToLowerInvariant().Contains( query ) || module.Description.ToLowerInvariant().Contains( query );

	SuperuserModulesRow Row( string id )
	{
		if ( _rows.ContainsKey( id ) ) return _rows[id];
		var row = _rowsPanel.AddChild( new SuperuserModulesRow( this, id ) );
		_rows[id] = row;
		return row;
	}

	// Rows of modules no longer installed go
	void Forget( List<SuperuserMenuModule> modules )
	{
		if ( _rows.Count <= modules.Count ) return;
		_gone.Clear();
		foreach ( var id in _rows.Keys )
			if ( SuperuserModulesRules.Find( SuperuserMenuSections.Data( _body ), id ) is null ) _gone.Add( id );
		for ( int i = 0; i < _gone.Count; i++ )
		{
			_rows[_gone[i]].Delete( true );
			_rows.Remove( _gone[i] );
		}
	}

	/// <summary>A row's switch was flipped: on or off on the host (off asks first when other modules need it).</summary>
	public void Switched( string id, bool on )
	{
		var data = SuperuserMenuSections.Data( _body );
		var module = SuperuserModulesRules.Find( data, id );
		if ( module is null ) return;
		System.Action kept = () => { KeptOn( id ); };
		SuperuserModulesRules.Switch( _body, data, module, on, kept );
	}

	void KeptOn( string id )
	{
		if ( _rows.ContainsKey( id ) ) _rows[id].ShowSwitch( true );
		_detail.ShowSwitch( id, true );
	}

	/// <summary>Opens module <paramref name="key"/>'s details ("" back to the table).</summary>
	public override void Open( string key )
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		_open = SuperuserModulesRules.Find( data, key ?? "" ) is null ? "" : key;
		_list.SetClass( "hidden", _open != "" );
		_detail.SetClass( "hidden", _open == "" );
		if ( _open != "" ) _detail.TakeIn( data, _open );
	}

	/// <summary>Escape: the details close, then the search clears.</summary>
	public override bool Back()
	{
		if ( _body is null ) return false;
		if ( _open != "" )
		{
			Open( "" );
			return true;
		}
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}
}
