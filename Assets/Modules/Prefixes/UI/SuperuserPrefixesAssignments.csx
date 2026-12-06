/// <summary>
/// The Prefixes page's Ranks and Players lists. Ranks: each rank that has a prefix, with a picker to change it or
/// clear it, and a row to give another rank one (prefixes.manage). Players: the players online with the prefix they
/// wear and their own prefix, picked from the existing ones or "Rank's prefix" to clear it (prefixes.assign; the host
/// refuses players of your rank or higher, and yourself). Every change is a command with Undo.
/// </summary>
public sealed class SuperuserPrefixesAssignments : Sandbox.UI.Panel
{
	public const string None = "-";
	const int MostRows = 64;

	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _add;
	SuperuserTextField _rank;
	SuperuserDropdown _rankPrefix;
	Sandbox.UI.Label _empty;
	bool _players;
	SuperuserPrefixesSeen _seen;
	string _shape = "";

	public SuperuserPrefixesAssignments( bool players )
	{
		_players = players;
		AddClass( "prefixes-assignments" );
		var hint = AddChild( new Sandbox.UI.Label( players
			? "A player's own prefix beats their rank's. You can set it for players below your rank, never your own."
			: "Players wear the prefix of their highest rank that has one, unless they have their own." ) );
		hint.AddClass( "prefixes-quiet" );
		_list = AddChild<Sandbox.UI.Panel>( "prefixes-assign-list" );
		_empty = AddChild( new Sandbox.UI.Label( "" ) );
		_empty.AddClass( "prefixes-quiet" );
		if ( players ) return;
		_add = AddChild<Sandbox.UI.Panel>( "prefixes-assign-add" );
		_rank = _add.AddChild( new SuperuserTextField() );
		_rank.AddClass( "superuser-field" );
		_rank.Placeholder = "Rank, such as vip";
		_rank.MaxLength = 32;
		_rankPrefix = _add.AddChild( new SuperuserDropdown() );
		System.Action give = Give;
		var button = _add.AddChild( new SuperuserButton( "Give the rank this prefix", "secondary", give ) );
		button.Tooltip = "/prefix set --rank <rank> <prefix>";
	}

	/// <summary>Shows what the host last said, rebuilding only when it changed.</summary>
	public void Show( SuperuserPrefixesSeen seen )
	{
		_seen = seen;
		var shape = Shape( seen );
		if ( shape == _shape ) return;
		_shape = shape;
		_list.DeleteChildren( true );
		if ( _players ) Players( seen );
		else Ranks( seen );
	}

	string Shape( SuperuserPrefixesSeen seen )
	{
		var text = new StringBuilder();
		text.Append( seen.Manage ).Append( seen.Assign ).Append( string.Join( ",", seen.Ids ) ).Append( '|' );
		if ( _players )
		{
			for ( var i = 0; i < seen.PlayerIds.Count; i++ ) text.Append( seen.PlayerIds[i] ).Append( seen.PlayerNames[i] ).Append( seen.PlayerOwn[i] ).Append( seen.PlayerWorn[i] );
		}
		else
		{
			for ( var i = 0; i < seen.Ranks.Count; i++ ) text.Append( seen.Ranks[i] ).Append( '=' ).Append( seen.RankPrefixes[i] ).Append( ';' );
		}

		return text.ToString();
	}

	void Ranks( SuperuserPrefixesSeen seen )
	{
		for ( var i = 0; i < seen.Ranks.Count && i < MostRows; i++ )
		{
			var rank = seen.Ranks[i];
			var row = Row( rank, "rank" );
			var picker = Picker( row, seen, seen.RankPrefixes[i], "No prefix" );
			var before = seen.RankPrefixes[i];
			System.Action<string> changed = value => { ChangeRank( rank, before, value ); };
			picker.Changed = changed;
			Enable( picker, seen.Manage, "Giving ranks prefixes needs prefixes.manage." );
		}

		_empty.Text = seen.Ranks.Count == 0 ? "No rank has a prefix." : "";
		_rankPrefix.ClearChoices();
		for ( var i = 0; i < seen.Ids.Count; i++ ) _rankPrefix.Add( seen.Ids[i], seen.Labels[i] );
		if ( seen.Ids.Count > 0 ) _rankPrefix.Set( seen.Ids[0], false );
		_add.SetClass( "hidden", !seen.Manage );
	}

	void Players( SuperuserPrefixesSeen seen )
	{
		for ( var i = 0; i < seen.PlayerIds.Count && i < MostRows; i++ )
		{
			var steamId = seen.PlayerIds[i];
			var row = Row( seen.PlayerNames[i], "player" );
			var worn = row.AddChild( new Sandbox.UI.Label( seen.PlayerWorn[i] == "" ? "no prefix" : "wears " + seen.LabelOf( seen.PlayerWorn[i] ) ) );
			worn.AddClass( "prefixes-quiet" );
			var own = seen.PlayerOwn[i];
			var picker = Picker( row, seen, own, "Rank's prefix" );
			System.Action<string> changed = value => { ChangePlayer( steamId, own, value ); };
			picker.Changed = changed;
			var self = Connection.Local is not null && Connection.Local.SteamId.ToString() == steamId;
			Enable( picker, seen.Assign && !self, self ? "Players can't set their own prefix." : "Setting players' prefixes needs prefixes.assign." );
		}

		_empty.Text = seen.PlayerIds.Count == 0 ? "Nobody is online." : "";
	}

	Sandbox.UI.Panel Row( string title, string kind )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "prefixes-assign-row" );
		row.SetClass( "alt", _list.ChildrenCount % 2 == 0 );
		var label = SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( title ) ) );
		label.AddClass( kind == "rank" ? "prefixes-assign-rank" : "prefixes-assign-name" );
		return row;
	}

	static SuperuserDropdown Picker( Sandbox.UI.Panel row, SuperuserPrefixesSeen seen, string current, string noneLabel )
	{
		var picker = row.AddChild( new SuperuserDropdown() );
		picker.AddClass( "prefixes-assign-picker" );
		picker.Add( None, noneLabel );
		for ( var i = 0; i < seen.Ids.Count; i++ ) picker.Add( seen.Ids[i], seen.Labels[i] );
		picker.Set( current == "" ? None : current, false );
		return picker;
	}

	static void Enable( SuperuserDropdown picker, bool on, string why )
	{
		picker.SetClass( "disabled", !on );
		picker.Style.PointerEvents = on ? Sandbox.UI.PointerEvents.All : Sandbox.UI.PointerEvents.None;
		if ( !on ) picker.Tooltip = why;
	}

	void ChangeRank( string rank, string before, string value )
	{
		var line = value == None ? $"prefix clear --rank {rank}" : $"prefix set --rank {rank} {value}";
		var undo = before == "" ? $"prefix clear --rank {rank}" : $"prefix set --rank {rank} {before}";
		SuperuserMenuSections.Change( this, line, "", undo );
	}

	void ChangePlayer( string steamId, string before, string value )
	{
		var line = value == None ? $"prefix clear {steamId}" : $"prefix set {steamId} {value}";
		var undo = before == "" ? $"prefix clear {steamId}" : $"prefix set {steamId} {before}";
		SuperuserMenuSections.Change( this, line, "", undo );
	}

	void Give()
	{
		var rank = (_rank.Text ?? "").Trim().ToLowerInvariant();
		var prefix = _rankPrefix.Value;
		if ( rank == "" || prefix == "" ) return;
		var before = "";
		for ( var i = 0; _seen is not null && i < _seen.Ranks.Count; i++ )
			if ( _seen.Ranks[i] == rank ) before = _seen.RankPrefixes[i];
		ChangeRank( rank, before, prefix );
		_rank.Text = "";
	}
}
