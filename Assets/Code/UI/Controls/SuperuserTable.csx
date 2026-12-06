/// <summary>
/// A data table: column headers in mono capitals over the one line a table has, rows of 28px on alternating tones, the
/// row under the mouse a tone lighter, the selected one lighter still. Click a sortable header to sort by it (again:
/// the other way). The owner searches from its own field (<see cref="Search"/>), hands the rows over whenever they
/// change (<see cref="SetRows"/>), and hears <see cref="SelectionChanged"/>, <see cref="RowMenu"/> (right-click: open a
/// <see cref="SuperuserContextMenu"/> at the cursor) and <see cref="RowActivated"/> (double-click). It shows
/// <see cref="PageSize"/> rows a page through a <see cref="SuperuserPager"/>, on a pool of row panels made once; a
/// refresh only sets the text of cells that changed, and a row whose cells changed glows briefly (600ms). A player
/// column (<see cref="AddPlayerColumn"/>) shows the player's avatar before the name.
/// </summary>
public sealed class SuperuserTable : Sandbox.UI.Panel
{
	/// <summary>Rows a page.</summary>
	public const int PageSize = 20;

	Sandbox.UI.Panel _header;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _empty;
	List<Sandbox.UI.Panel> _headerCells = new List<Sandbox.UI.Panel>();
	List<float> _widths = new List<float>();
	List<bool> _rightAligned = new List<bool>();
	List<bool> _sortable = new List<bool>();
	List<bool> _players = new List<bool>();
	List<SuperuserTableRowView> _pool = new List<SuperuserTableRowView>();
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<int> _order = new List<int>();
	// What each key's cells, Steam ids and tones read when last handed over (copies, updated in place), which keys
	// came this time, and which changed
	Dictionary<string, List<string>> _seen = new Dictionary<string, List<string>>();
	Dictionary<string, List<string>> _seenIds = new Dictionary<string, List<string>>();
	Dictionary<string, List<string>> _seenTones = new Dictionary<string, List<string>>();
	HashSet<string> _present = new HashSet<string>();
	HashSet<string> _changed = new HashSet<string>();
	List<string> _gone = new List<string>();
	// The keys in the owner's order last time: a refresh with the same keys in the same order and no changed cells
	// touches nothing
	List<string> _lastKeys = new List<string>();
	bool _filled;
	string _query = "";

	/// <summary>The pager under the rows (hidden while there is one page).</summary>
	public SuperuserPager Pager { get; private set; }

	/// <summary>The selected row's key ("" for none).</summary>
	public string Selected { get; private set; } = "";

	/// <summary>The column it is sorted by (-1: the owner's order) and whether the order is reversed.</summary>
	public int SortColumn { get; private set; } = -1;
	public bool SortDescending { get; private set; }

	/// <summary>What it says with no rows at all.</summary>
	public string Empty { get; set; } = "Nothing here yet";

	/// <summary>Told the selected key ("" when the selection went).</summary>
	public System.Action<string> SelectionChanged { get; set; }

	/// <summary>Told a row's key when it is right-clicked (it is selected first).</summary>
	public System.Action<string> RowMenu { get; set; }

	/// <summary>Told a row's key when it is double-clicked.</summary>
	public System.Action<string> RowActivated { get; set; }

	public SuperuserTable()
	{
		AddClass( "superuser-table" );
		_header = AddChild<Sandbox.UI.Panel>( "table-header" );
		_body = AddChild<Sandbox.UI.Panel>( "table-body" );
		_empty = _body.AddChild( new Sandbox.UI.Label( "" ) );
		_empty.AddClass( "table-empty" );
		Pager = AddChild( new SuperuserPager() );
		System.Action<int> turned = TurnedTo;
		Pager.Changed = turned;
	}

	/// <summary>
	/// Adds a column (before any rows): its title, its width in UI pixels (0: it shares what is left), whether a click
	/// on its header sorts by it, and whether its cells are numbers (right-aligned). Returns its index.
	/// </summary>
	public int AddColumn( string title, float width, bool sortable, bool numbers ) => Column( title, width, sortable, numbers, false );

	/// <summary>
	/// Adds a player column (before any rows): each cell is the player's name after their avatar (the row's
	/// <c>SteamIds</c> entry for the column). Sorts and searches by the name. Returns its index.
	/// </summary>
	public int AddPlayerColumn( string title, float width, bool sortable ) => Column( title, width, sortable, false, true );

	int Column( string title, float width, bool sortable, bool numbers, bool player )
	{
		var index = _headerCells.Count;
		if ( index >= SuperuserUiLimits.MostColumns || _pool.Count > 0 ) return -1;
		var cell = _header.AddChild<Sandbox.UI.Panel>( "header-cell" );
		SizeCell( cell, width, numbers );
		cell.SetClass( "sortable", sortable );
		cell.SetClass( "player", player );
		cell.AddChild( new Sandbox.UI.Label( title ?? "" ) ).AddClass( "header-title" );
		SuperuserIcons.Add( cell, "chevron-down" ).AddClass( "sort-mark" );
		System.Action sort = () => HeaderClicked( index );
		cell.AddEventListener( "onclick", sort );
		_headerCells.Add( cell );
		_widths.Add( width );
		_rightAligned.Add( numbers );
		_sortable.Add( sortable );
		_players.Add( player );
		return index;
	}

	/// <summary>A cell's width (0: it grows) and alignment, shared by headers and rows.</summary>
	public static void SizeCell( Sandbox.UI.Panel cell, float width, bool alignRight )
	{
		if ( width > 0f )
		{
			cell.Style.Width = Sandbox.UI.Length.Pixels( width );
			cell.Style.FlexShrink = 0f;
		}
		else cell.AddClass( "grow" );
		cell.SetClass( "right", alignRight );
	}

	/// <summary>
	/// The rows to show now (the owner's list, kept by reference until the next call; at most
	/// <see cref="SuperuserUiLimits.MostTableRows"/>). Rows whose cells changed since the last call glow; the page,
	/// sort, search and selection stay.
	/// </summary>
	public void SetRows( List<SuperuserTableRow> rows )
	{
		_rows = rows ?? new List<SuperuserTableRow>();
		var moved = Compare();
		var wasFilled = _filled;
		_filled = true;
		if ( wasFilled && !moved && _changed.Count == 0 ) return;
		Rearrange();
	}

	// Which rows are new or changed since the last SetRows (none the first time); forgets the keys that went. True
	// when the keys or their order changed
	bool Compare()
	{
		_present.Clear();
		_changed.Clear();
		var count = Math.Min( _rows.Count, SuperuserUiLimits.MostTableRows );
		var moved = count != _lastKeys.Count;
		for ( int i = 0; i < count; i++ )
		{
			var row = _rows[i];
			var key = row is null ? null : row.Key;
			if ( !moved && key != _lastKeys[i] ) moved = true;
			if ( key is null || !_present.Add( key ) ) continue;
			if ( !_seen.ContainsKey( row.Key ) )
			{
				_seen[row.Key] = new List<string>( row.Cells ?? new List<string>() );
				_seenIds[row.Key] = new List<string>( row.SteamIds ?? new List<string>() );
				_seenTones[row.Key] = new List<string>( row.Tones ?? new List<string>() );
				if ( _filled ) _changed.Add( row.Key );
				continue;
			}
			if ( Kept( row ) ) continue;
			_changed.Add( row.Key );
		}
		Forget();
		if ( moved ) KeepKeys( count );
		return moved;
	}

	// Whether the row reads as last time; when not, remembers how it reads now
	bool Kept( SuperuserTableRow row )
	{
		var cells = _seen[row.Key];
		var ids = _seenIds[row.Key];
		var tones = _seenTones[row.Key];
		if ( SuperuserTableView.SameCells( cells, row.Cells ) && SuperuserTableView.SameCells( ids, row.SteamIds )
			&& SuperuserTableView.SameCells( tones, row.Tones ) ) return true;
		Copy( cells, row.Cells );
		Copy( ids, row.SteamIds );
		Copy( tones, row.Tones );
		return false;
	}

	static void Copy( List<string> kept, List<string> now )
	{
		kept.Clear();
		if ( now is not null ) kept.AddRange( now );
	}

	void KeepKeys( int count )
	{
		_lastKeys.Clear();
		for ( int i = 0; i < count; i++ ) _lastKeys.Add( _rows[i] is null ? null : _rows[i].Key );
	}

	void Forget()
	{
		// Every key that came is in _seen, so equal counts mean none went: an unchanged refresh walks nothing
		if ( _seen.Count == _present.Count ) return;
		_gone.Clear();
		foreach ( var key in _seen.Keys ) if ( !_present.Contains( key ) ) _gone.Add( key );
		for ( int i = 0; i < _gone.Count; i++ )
		{
			_seen.Remove( _gone[i] );
			_seenIds.Remove( _gone[i] );
			_seenTones.Remove( _gone[i] );
		}
	}

	/// <summary>Shows only the rows with a cell containing <paramref name="query"/> (ignoring case; "" shows all), from the first page.</summary>
	public void Search( string query )
	{
		var trimmed = (query ?? "").Trim().ToLowerInvariant();
		if ( trimmed == _query ) return;
		_query = trimmed;
		Pager.Set( 0, Pager.Count );
		Rearrange();
	}

	/// <summary>Sorts by <paramref name="column"/> (-1: the owner's order), reversed when <paramref name="descending"/>.</summary>
	public void SortBy( int column, bool descending )
	{
		SortColumn = column >= 0 && column < _headerCells.Count ? column : -1;
		SortDescending = descending;
		for ( int i = 0; i < _headerCells.Count; i++ )
		{
			_headerCells[i].SetClass( "sorted", i == SortColumn );
			_headerCells[i].SetClass( "descending", i == SortColumn && descending );
		}
		Rearrange();
	}

	void HeaderClicked( int column )
	{
		if ( column < 0 || column >= _sortable.Count || !_sortable[column] ) return;
		SortBy( column, column == SortColumn && !SortDescending );
	}

	// The order for the rows, search and sort now; the page held to the pages there are
	void Rearrange()
	{
		_order = SuperuserTableView.Arrange( _rows, _query, SortColumn, SortDescending );
		Pager.Set( Pager.Page, SuperuserTableView.PageCount( _order.Count, PageSize ) );
		Show();
	}

	void TurnedTo( int page ) => Show();

	// The current page on the pooled rows: only texts that differ are set; changed rows glow once
	void Show()
	{
		EnsurePool();
		var first = Pager.Page * PageSize;
		for ( int i = 0; i < _pool.Count; i++ )
		{
			var at = first + i;
			var row = at < _order.Count ? _rows[_order[at]] : null;
			var view = _pool[i];
			view.Show( row, i % 2 == 1, row is not null && row.Key == Selected );
			if ( row is not null && _changed.Contains( row.Key ) ) SuperuserMotion.Glow( view );
		}
		_changed.Clear();
		var none = _order.Count == 0;
		_empty.SetClass( "hidden", !none );
		if ( none ) _empty.Text = _query != "" ? "No matches for \"" + _query + "\"" : Empty;
	}

	// The row panels, made once (after the columns are known)
	void EnsurePool()
	{
		for ( int i = _pool.Count; i < PageSize; i++ )
		{
			var view = _body.AddChild( new SuperuserTableRowView( this ) );
			for ( int c = 0; c < _widths.Count; c++ ) view.AddCell( _widths[c], _rightAligned[c], _players[c] );
			_pool.Add( view );
		}
	}

	/// <summary>Selects the row with <paramref name="key"/> ("" for none) and tells <see cref="SelectionChanged"/> when it changed.</summary>
	public void Select( string key )
	{
		key = key ?? "";
		if ( key == Selected ) return;
		Selected = key;
		for ( int i = 0; i < _pool.Count; i++ ) _pool[i].SetClass( "selected", key != "" && _pool[i].Key == key );
		var changed = SelectionChanged;
		if ( changed is not null ) changed( key );
	}

	/// <summary>A row was clicked (<see cref="SuperuserTableRowView"/>).</summary>
	public void RowClicked( string key ) => Select( key );

	/// <summary>A row was right-clicked: it is selected, then the owner opens its menu.</summary>
	public void RowRightClicked( string key )
	{
		Select( key );
		var menu = RowMenu;
		if ( menu is not null ) menu( key );
	}

	/// <summary>A row was double-clicked.</summary>
	public void RowDoubleClicked( string key )
	{
		var activated = RowActivated;
		if ( activated is not null ) activated( key );
	}

	/// <summary>Up, Down (the selection along the page), Left and Right (pages); true when it used the key.</summary>
	public bool Key( string button )
	{
		if ( button == "left" || button == "right" ) return Pager.Key( button );
		if ( button != "up" && button != "down" ) return false;
		var first = Pager.Page * PageSize;
		var last = Math.Min( first + PageSize, _order.Count ) - 1;
		if ( last < first ) return false;
		var at = -1;
		for ( int i = first; i <= last && at < 0; i++ ) if ( _rows[_order[i]].Key == Selected ) at = i;
		var next = at < 0 ? first : Math.Clamp( at + (button == "down" ? 1 : -1), first, last );
		Select( _rows[_order[next]].Key );
		return true;
	}
}
