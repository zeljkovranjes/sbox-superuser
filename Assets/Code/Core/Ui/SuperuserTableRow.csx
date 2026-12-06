/// <summary>
/// One row a table shows (<c>SuperuserTable.SetRows</c>): a key unique in its table (a Steam id, a ban id), the text
/// of each cell in column order and, optionally, a sort key per cell (a time as ticks, a size in bytes; empty: the
/// cells sort by their text). Plain data, engine-free.
/// </summary>
public sealed class SuperuserTableRow
{
	public string Key { get; set; } = "";
	public List<string> Cells { get; set; } = new List<string>();
	public List<string> SortKeys { get; set; } = new List<string>();

	/// <summary>The text cell <paramref name="column"/> sorts by: its sort key when it has one, else its text; "" past the end.</summary>
	public string SortKeyAt( int column )
	{
		if ( column < 0 ) return "";
		if ( SortKeys is not null && column < SortKeys.Count && SortKeys[column] is not null ) return SortKeys[column];
		return Cells is not null && column < Cells.Count ? Cells[column] ?? "" : "";
	}

	/// <summary>The text of cell <paramref name="column"/>; "" past the end.</summary>
	public string CellAt( int column ) => Cells is not null && column >= 0 && column < Cells.Count ? Cells[column] ?? "" : "";
}
