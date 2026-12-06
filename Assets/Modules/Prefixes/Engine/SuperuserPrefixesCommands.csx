/// <summary>
/// The Prefixes commands, run on the host:
/// <list type="bullet">
/// <item><c>/prefixes [page]</c>: every prefix, which ranks wear it, how many players have their own;</item>
/// <item><c>/prefix set &lt;player&gt; &lt;prefix&gt;</c>, <c>/prefix clear &lt;player&gt;</c>: a player's own prefix (prefixes.assign,
/// players of a lower rank only, never yourself);</item>
/// <item><c>/prefix set --rank &lt;rank&gt; &lt;prefix&gt;</c>, <c>/prefix clear --rank &lt;rank&gt;</c>, <c>/prefix create &lt;id&gt; [tag]</c>,
/// <c>/prefix delete &lt;id&gt;</c>, <c>/prefix restore &lt;revision&gt;</c> (Undo), <c>/prefix save &lt;id&gt; &lt;token&gt;</c> (the
/// Prefixes page's save): prefixes.manage.</item>
/// </list>
/// Every change is saved (journaled) before it is answered and comes with an Undo; a failed save changes nothing.
/// </summary>
public static class SuperuserPrefixesCommands
{
	public const string RankFlag = "--rank";
	const int ListPageSize = 8;

	public static void Register()
	{
		var actions = new List<string> { "set", "clear", "create", "delete", "save", "restore" };
		Superuser.Command( new SuperuserCommandDescriptor( "prefix", SuperuserPrefixesModule.AssignPermission,
				"Give a player or a rank a prefix, or take it away; admins also create, delete and restore prefixes.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "set, clear, create, delete, save or restore.", actions ) )
			.Argument( SuperuserArgumentDescriptor.Text( "target", "A player (name or Steam ID), --rank, or a prefix id." ) )
			.Argument( SuperuserArgumentDescriptor.Text( "value", "The prefix id, or the rank after --rank." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Remainder( "more", "The prefix id after --rank <rank>, or the rest of a tag." ).Optional() ) );
		Superuser.Command( new SuperuserCommandDescriptor( "prefixes", SuperuserPrefixesModule.AssignPermission,
				"List the server's prefixes and who wears them.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Integer( "page", "Which page of 8." ).Between( 1, 100 ).Optional() ) );
	}

	public static void List( SuperuserPrefixesHost host )
	{
		var catalog = host.Book.Catalog;
		var prefixes = catalog.Prefixes();
		var pages = Math.Max( 1, (prefixes.Count + ListPageSize - 1) / ListPageSize );
		var page = (int)Math.Clamp( Superuser.HasArg( "page" ) ? Superuser.ArgInteger( "page" ) : 1, 1, pages );
		Superuser.Reply( $"Prefixes, page {page} of {pages} ({prefixes.Count} in all, {catalog.Users().Count} players have their own):" );
		var groups = catalog.Groups();
		for ( var i = (page - 1) * ListPageSize; i < prefixes.Count && i < page * ListPageSize; i++ )
		{
			var prefix = prefixes[i];
			var ranks = new List<string>();
			foreach ( var rank in groups.Keys )
				if ( groups[rank] == prefix.Id ) ranks.Add( rank );
			ranks.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
			var worn = ranks.Count == 0 ? "no rank" : "ranks " + string.Join( ", ", ranks );
			Superuser.Reply( $"{prefix.Id}: {prefix.Format( prefix.Name )} ({worn})" );
		}

		if ( prefixes.Count == 0 ) Superuser.Reply( "There are no prefixes yet." );
	}

	public static void Run( SuperuserPrefixesHost host, Connection caller )
	{
		var refused = host.Refusal();
		if ( refused is not null )
		{
			Superuser.Refuse( "failed", refused );
			return;
		}

		var action = Superuser.ArgText( "action" ).ToLowerInvariant();
		var target = Superuser.ArgText( "target" );
		var rank = target == RankFlag;
		if ( (action == "set" || action == "clear") && !rank )
		{
			SuperuserPrefixesPlayerCommands.Run( host, caller, action == "set" );
			return;
		}

		if ( !Manager( caller ) ) return;
		if ( action == "set" || action == "clear" ) RankPrefix( host, action == "set" );
		else if ( action == "create" ) Create( host, target );
		else if ( action == "delete" ) Change( host, target, "delete", null );
		else if ( action == "save" ) Save( host, caller, target );
		else Restore( host, target );
	}

	static bool Manager( Connection caller )
	{
		if ( caller is null || Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission ) ) return true;
		Superuser.Refuse( "denied", "You can't do that: making prefixes and giving them to ranks needs prefixes.manage." );
		return false;
	}

	static string Value( string name ) => Superuser.HasArg( name ) ? Superuser.ArgText( name ).Trim() : "";

	// /prefix set --rank <rank> <prefix>, /prefix clear --rank <rank>
	static void RankPrefix( SuperuserPrefixesHost host, bool set )
	{
		var rank = Value( "value" ).ToLowerInvariant();
		var id = Value( "more" ).ToLowerInvariant();
		if ( rank == "" || (set && id == "") )
		{
			Superuser.Refuse( "invalid", set ? "Usage: /prefix set --rank <rank> <prefix>" : "Usage: /prefix clear --rank <rank>" );
			return;
		}

		if ( !set && id != "" )
		{
			Superuser.Refuse( "invalid", "Usage: /prefix clear --rank <rank>" );
			return;
		}

		if ( !Superuser.IsRank( rank ) )
		{
			Superuser.Refuse( "notfound", $"There is no rank called '{rank}'." );
			return;
		}

		var catalog = host.Book.Catalog;
		var before = catalog.GroupPrefix( rank );
		if ( set && catalog.Find( id ) is null )
		{
			Superuser.Refuse( "notfound", $"There is no prefix called '{id}'. /prefixes lists them." );
			return;
		}

		if ( before == (set ? id : null) )
		{
			Superuser.Refuse( "nochange", set ? $"The {rank} rank already wears {id}." : $"The {rank} rank has no prefix." );
			return;
		}

		var catalogBefore = SuperuserPrefixesFormat.WriteCatalog( catalog );
		var historyBefore = host.Book.WriteHistory();
		catalog.AssignGroup( rank, set ? id : null );
		if ( !Saved( host, false, catalogBefore, historyBefore ) ) return;
		Superuser.Reply( set ? $"The {rank} rank now wears {Shown( catalog, id )}." : $"The {rank} rank wears no prefix now." );
		Superuser.Undo( before is null ? $"prefix clear {RankFlag} {rank}" : $"prefix set {RankFlag} {rank} {before}" );
	}

	// /prefix create <id> [tag]: a plain prefix, the tag [ID] unless given
	static void Create( SuperuserPrefixesHost host, string target )
	{
		var id = target.Trim().ToLowerInvariant();
		if ( host.Book.Catalog.Find( id ) is not null )
		{
			Superuser.Refuse( "conflict", $"There is already a prefix called '{id}'." );
			return;
		}

		var tag = (Value( "value" ) + " " + Value( "more" )).Trim();
		SuperuserPrefix prefix;
		try
		{
			prefix = new SuperuserPrefix( id, id.ToUpperInvariant(), tag == "" ? "[" + id.ToUpperInvariant() + "]" : tag, null, null, null, null );
		}
		catch ( Exception e )
		{
			Superuser.Refuse( "invalid", e.Message );
			return;
		}

		Change( host, id, "create", prefix );
	}

	// /prefix save <id> <token>: what the Prefixes page checked and staged for this caller
	static void Save( SuperuserPrefixesHost host, Connection caller, string target )
	{
		var token = Value( "value" );
		var callerId = caller is null ? "" : caller.SteamId.ToString();
		var prefix = host.TakeStaged( token, callerId );
		if ( prefix is null || prefix.Id != target.Trim() )
		{
			Superuser.Refuse( "invalid", "A prefix is saved from the Prefixes page, which checks it first." );
			host.StagedAnswer( token, "Not saved: the save didn't match what the page sent.", 0 );
			return;
		}

		var revision = Change( host, prefix.Id, "save", prefix );
		host.StagedAnswer( token, revision > 0 ? $"Saved {prefix.Format( prefix.Name )}." : "Not saved: the prefix couldn't be written.", revision );
	}

	static void Restore( SuperuserPrefixesHost host, string target )
	{
		if ( !SuperuserArgumentParser.IsInteger( target ) )
		{
			Superuser.Refuse( "invalid", "Usage: /prefix restore <revision>" );
			return;
		}

		Change( host, "", "restore " + target, null );
	}

	// Saves, deletes or restores through the book, saves the files, answers with an Undo; the revision (0: refused)
	static long Change( SuperuserPrefixesHost host, string id, string what, SuperuserPrefix prefix )
	{
		var book = host.Book;
		var catalogBefore = SuperuserPrefixesFormat.WriteCatalog( book.Catalog );
		var historyBefore = book.WriteHistory();
		long revision;
		try
		{
			revision = what == "delete" ? book.Delete( id.Trim().ToLowerInvariant() )
				: what.StartsWith( "restore" ) ? book.Restore( SuperuserArgumentParser.ReadInteger( what.Substring( 8 ) ) )
				: book.Save( prefix );
		}
		catch ( Exception e )
		{
			host.Revert( catalogBefore, historyBefore );
			host.LastText = e.Message;
			Superuser.Refuse( "invalid", e.Message );
			return 0;
		}

		if ( !Saved( host, true, catalogBefore, historyBefore ) ) return 0;
		var done = Done( host.Book, what, id, revision );
		host.LastRevision = revision;
		host.LastText = done;
		Superuser.Reply( done );
		Superuser.Undo( "prefix restore " + revision );
		return revision;
	}

	static string Done( SuperuserPrefixesBook book, string what, string id, long revision )
	{
		var changed = book.Revision( revision );
		var name = changed is null ? id : changed.Id;
		var prefix = book.Catalog.Find( name );
		if ( what == "delete" ) return $"Deleted the prefix {name}; its wearers went back to their rank's prefix.";
		if ( what == "create" ) return $"Created the prefix {name}: {Shown( book.Catalog, name )}.";
		if ( what == "save" ) return $"Saved the prefix {name}: {Shown( book.Catalog, name )}.";
		return prefix is null ? $"Removed the prefix {name} again." : $"Put the prefix {name} back: {Shown( book.Catalog, name )}.";
	}

	/// <summary>Saves the files; false (and refused, nothing changed) when they couldn't be written.</summary>
	public static bool Saved( SuperuserPrefixesHost host, bool history, string catalogBefore, string historyBefore )
	{
		var problem = host.Persist( history, catalogBefore, historyBefore );
		if ( problem is null ) return true;
		host.LastText = "Not saved: " + problem;
		Superuser.Refuse( "failed", host.LastText );
		return false;
	}

	/// <summary>A prefix as it reads in a reply: its tag, or its id when it has no tag.</summary>
	public static string Shown( SuperuserPrefixCatalog catalog, string id )
	{
		var prefix = catalog.Find( id );
		return prefix is null || prefix.Tag == "" ? id : prefix.Tag;
	}
}
