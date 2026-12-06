/// <summary>
/// One pooled row panel of a <see cref="SuperuserTable"/>: made once with a label per column and handed a new row's
/// cells as pages turn and data changes. Each label's text is set only when it differs (no rebuild, nothing made per
/// refresh). A click selects its row, a right-click asks the table for the row's menu, a double-click activates it.
/// </summary>
public sealed class SuperuserTableRowView : Sandbox.UI.Panel
{
	SuperuserTable _table;
	List<Sandbox.UI.Label> _cells = new List<Sandbox.UI.Label>();

	/// <summary>The key of the row it shows ("" while it shows none).</summary>
	public string Key { get; private set; } = "";

	public SuperuserTableRowView( SuperuserTable table )
	{
		_table = table;
		AddClass( "table-row" );
	}

	/// <summary>Adds a cell for a column: <paramref name="width"/> UI pixels (0: it shares what is left), right-aligned for numbers.</summary>
	public void AddCell( float width, bool alignRight )
	{
		var cell = AddChild( new Sandbox.UI.Label( "" ) );
		cell.AddClass( "table-cell" );
		SuperuserTable.SizeCell( cell, width, alignRight );
		_cells.Add( cell );
	}

	/// <summary>Shows <paramref name="row"/> (null: none, the panel hides), on the alternate tone when <paramref name="alternate"/>.</summary>
	public void Show( SuperuserTableRow row, bool alternate, bool selected )
	{
		var key = row is null ? "" : row.Key ?? "";
		Key = key;
		SetClass( "hidden", row is null );
		SetClass( "alt", alternate );
		SetClass( "selected", selected );
		if ( row is null ) return;
		for ( int c = 0; c < _cells.Count; c++ )
		{
			var text = row.CellAt( c );
			if ( _cells[c].Text != text ) _cells[c].Text = text;
		}
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		if ( Key != "" ) _table.RowClicked( Key );
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		e.StopPropagation();
		if ( Key != "" ) _table.RowRightClicked( Key );
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( Key != "" ) _table.RowDoubleClicked( Key );
	}
}
