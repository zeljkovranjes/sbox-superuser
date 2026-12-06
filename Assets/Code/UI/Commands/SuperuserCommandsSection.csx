/// <summary>
/// Commands: every command this admin may run (the host sends only theirs), Superuser's own first and then each
/// module's under its name, with a search over names and descriptions. Picking one shows its form
/// (<see cref="SuperuserCommandForm"/>) beside the list; what was typed in a form is kept while the admin looks at
/// other commands. A command a module adds appears here with no menu code. Rebuilt only when the list of commands
/// changes; an answer from the host is looked for only while one is out.
/// </summary>
public sealed class SuperuserCommandsSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Commands/SuperuserCommands.scss";
	const string LastKey = "commands/last";
	const int MostCommands = 512;

	Sandbox.UI.Panel _body;
	SuperuserTextField _search;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _detail;
	SuperuserCommandForm _form;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<string> _rowNames = new List<string>();
	List<string> _rowText = new List<string>();
	List<Sandbox.UI.Panel> _headings = new List<Sandbox.UI.Panel>();
	List<int> _headingFirst = new List<int>();
	Dictionary<string, List<string>> _kept = new Dictionary<string, List<string>>();
	string _selected = "";
	string _shape = "";
	string _query = "";
	int _version = -1;

	public override string Id() => "commands";
	public override string Title() => "Commands";
	public override string Icon() => "code";
	public override int Order() => 30;
	public override float PopWidth() => 820f;
	public override float PopHeight() => 560f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( StyleSheetPath );
		body.AddClass( "commands" );
		var columns = body.AddChild<Sandbox.UI.Panel>( "commands-columns" );
		var side = columns.AddChild<Sandbox.UI.Panel>( "commands-side" );
		_search = side.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-field" );
		_search.AddClass( "commands-search" );
		_search.Placeholder = "Search commands";
		_search.MaxLength = 64;
		_list = side.AddChild<Sandbox.UI.Panel>( "commands-list superuser-scroll" );
		// The command bar's key, where commands are: typed anywhere in game, rebound here
		var bar = side.AddChild<Sandbox.UI.Panel>( "commands-bar" );
		bar.AddChild( new Sandbox.UI.Label( "Command bar key" ) ).AddClass( "commands-bar-name" );
		bar.Tooltip = "Press it in game to type a command, with completion. Click the key to change it.";
		bar.TooltipClass = "superuser-tooltip";
		bar.AddChild( new SuperuserCommandBarKeyField() );
		_detail = columns.AddChild<Sandbox.UI.Panel>( "commands-detail superuser-scroll" );
		_selected = SuperuserUiMemory.Get( LastKey, "" );
	}

	public override void Shown()
	{
		_version = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var query = _search.Text ?? "";
		if ( query != _query )
		{
			_query = query;
			Filter();
		}
		var data = SuperuserMenuSections.Data( _body );
		var version = data.Version();
		if ( version == _version ) return;
		_version = version;
		var shape = Shape( data );
		if ( shape != _shape )
		{
			_shape = shape;
			BuildList( data );
			Filter();
			Select( Has( _selected ) ? _selected : FirstName(), true );
		}
		if ( _form is not null && _form.Request != 0 )
		{
			var result = data.Result( _form.Request );
			if ( result is null || result.State != "pending" ) _form.Answered( result );
		}
	}

	// Which commands there are and where they are grouped: a change in it rebuilds the list
	static string Shape( SuperuserMenuData data )
	{
		var commands = data.Commands();
		var shape = new StringBuilder();
		for ( int i = 0; i < commands.Count && i < MostCommands; i++ )
			shape.Append( commands[i].Name ).Append( "|" ).Append( data.CommandInfo( commands[i].Name ).Module ).Append( ";" );
		var modules = data.Modules();
		for ( int i = 0; i < modules.Count; i++ ) shape.Append( modules[i].Id ).Append( "=" ).Append( modules[i].Title ).Append( ";" );
		return shape.ToString();
	}

	public override bool Back()
	{
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}

	public override void Open( string key )
	{
		if ( (key ?? "") == "" ) return;
		_search.Text = "";
		// Asked before the list was first made (the section was just built): it is picked when the list comes
		if ( _rows.Count == 0 )
		{
			_selected = key;
			return;
		}
		if ( Has( key ) ) Select( key, false );
		if ( _form is not null ) _form.FocusFirst();
	}

	// Superuser's own first, then each module's under its title (modules in title order, commands in name order)
	void BuildList( SuperuserMenuData data )
	{
		_list.DeleteChildren( true );
		_rows.Clear();
		_rowNames.Clear();
		_rowText.Clear();
		_headings.Clear();
		_headingFirst.Clear();
		var commands = data.Commands();
		var groups = Groups( data );
		for ( int g = 0; g < groups.Count; g++ )
		{
			var module = groups[g];
			var first = _rows.Count;
			for ( int i = 0; i < commands.Count && i < MostCommands; i++ )
			{
				if ( data.CommandInfo( commands[i].Name ).Module != module ) continue;
				if ( _rows.Count == first ) AddHeading( ModuleTitle( data, module ), first );
				AddRow( commands[i] );
			}
		}
		if ( _rows.Count == 0 ) _list.AddChild( new Sandbox.UI.Label( "No commands you can run." ) ).AddClass( "commands-empty" );
	}

	// The module ids that own a command: "" (Superuser) first, then by title
	static List<string> Groups( SuperuserMenuData data )
	{
		var groups = new List<string>();
		var commands = data.Commands();
		for ( int i = 0; i < commands.Count && i < MostCommands; i++ )
		{
			var module = data.CommandInfo( commands[i].Name ).Module ?? "";
			if ( !groups.Contains( module ) ) groups.Add( module );
		}
		groups.Sort( ( a, b ) => a == "" ? (b == "" ? 0 : -1) : b == "" ? 1 : string.CompareOrdinal( ModuleTitle( data, a ), ModuleTitle( data, b ) ) );
		return groups;
	}

	static string ModuleTitle( SuperuserMenuData data, string module )
	{
		if ( module == "" ) return "Superuser";
		var modules = data.Modules();
		for ( int i = 0; i < modules.Count; i++ )
			if ( modules[i].Id == module ) return modules[i].Title != "" ? modules[i].Title : module;
		return module;
	}

	void AddHeading( string title, int first )
	{
		var heading = _list.AddChild<Sandbox.UI.Panel>( "commands-group" );
		heading.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "commands-group-title" );
		_headings.Add( heading );
		_headingFirst.Add( first );
	}

	void AddRow( SuperuserCommandDescriptor command )
	{
		var name = command.Name;
		var row = _list.AddChild<Sandbox.UI.Panel>( "commands-row" );
		row.AddChild( new Sandbox.UI.Label( SuperuserCommandLine.Title( name ) ) ).AddClass( "commands-row-name" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( command.Description ) ) ).AddClass( "commands-row-text" );
		row.Tooltip = "/" + command.Syntax();
		row.TooltipClass = "superuser-tooltip";
		System.Action pick = () => { Select( name, false ); };
		row.AddEventListener( "onclick", pick );
		_rows.Add( row );
		_rowNames.Add( name );
		_rowText.Add( (name + " " + command.Description).ToLowerInvariant() );
	}

	// Rows whose name or description holds the search; a group's heading only while one of its rows shows
	void Filter()
	{
		var query = _query.Trim().ToLowerInvariant();
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "hidden", query != "" && !_rowText[i].Contains( query ) );
		for ( int h = 0; h < _headings.Count; h++ )
		{
			var end = h + 1 < _headingFirst.Count ? _headingFirst[h + 1] : _rows.Count;
			var any = false;
			for ( int i = _headingFirst[h]; i < end && !any; i++ ) any = !_rows[i].HasClass( "hidden" );
			_headings[h].SetClass( "hidden", !any );
		}
	}

	// The command's form beside the list (what the last one held is kept for when it comes back); made again when
	// the commands changed (<paramref name="remake"/>), as its descriptor may have
	void Select( string name, bool remake )
	{
		if ( _form is not null )
		{
			_kept[_form.CommandName] = _form.Keep();
			if ( _form.CommandName == name && !remake ) return;
		}
		_detail.DeleteChildren( true );
		_form = null;
		_selected = name ?? "";
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "selected", _rowNames[i] == _selected );
		var data = SuperuserMenuSections.Data( _body );
		var command = Find( data, _selected );
		if ( command is null )
		{
			_detail.AddChild( new Sandbox.UI.Label( _rows.Count == 0 ? "" : "Pick a command on the left." ) ).AddClass( "commands-empty" );
			return;
		}
		SuperuserUiMemory.Set( LastKey, _selected );
		var kept = _kept.ContainsKey( _selected ) ? _kept[_selected] : null;
		_form = _detail.AddChild( new SuperuserCommandForm( command, data.CommandInfo( _selected ).Confirm, kept ) );
		SuperuserMotion.FadeIn( _form );
	}

	static SuperuserCommandDescriptor Find( SuperuserMenuData data, string name )
	{
		var commands = data.Commands();
		for ( int i = 0; i < commands.Count && i < MostCommands; i++ )
			if ( commands[i].Name == name ) return commands[i];
		return null;
	}

	bool Has( string name ) => _rowNames.Contains( name ?? "" );

	string FirstName() => _rowNames.Count > 0 ? _rowNames[0] : "";
}
