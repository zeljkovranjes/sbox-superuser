/// <summary>
/// A prefixed name drawn live with its effects: a rich label that follows a preview line of
/// <see cref="SuperuserPrefixesView"/> (drawn in the same frame budget as the players' prefixes), updated only when the
/// line changed. Shows plain text until it is given a line.
/// </summary>
public sealed class SuperuserPrefixesPreview : Sandbox.UI.Label
{
	SuperuserPrefixesEntry _entry;
	int _serial = -1;
	int _stamp = -1;

	public SuperuserPrefixesPreview()
	{
		AddClass( "prefixes-preview" );
		IsRich = true;
	}

	/// <summary>Follows <paramref name="entry"/> (null: shows <paramref name="plain"/> as it is).</summary>
	public void Follow( SuperuserPrefixesEntry entry, string plain )
	{
		_entry = entry;
		_serial = -1;
		_stamp = -1;
		if ( entry is not null ) return;
		IsRich = false;
		Text = plain ?? "";
	}

	public override void Tick()
	{
		var entry = _entry;
		if ( entry is null || entry.Stamp == 0 || (entry.Serial == _serial && entry.Stamp == _stamp) ) return;
		_serial = entry.Serial;
		_stamp = entry.Stamp;
		IsRich = true;
		Text = entry.Markup;
	}
}
