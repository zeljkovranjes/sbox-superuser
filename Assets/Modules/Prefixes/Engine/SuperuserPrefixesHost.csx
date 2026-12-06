/// <summary>
/// The host's side of Prefixes: the server's prefixes and who wears which (<see cref="SuperuserPrefixesBook"/>, saved in
/// the module files prefixes.catalog and prefixes.history), the display every machine draws (worked out again when a
/// prefix or assignment changes, a player joins or leaves, a setting changes, or a player's ranks change: those are
/// read again once a second), and the Prefixes page's state for the staff who asked (sent again on every change).
/// Every change is a command (/prefix …: permission, rank, journal, audit, Undo, see <see cref="SuperuserPrefixesCommands"/>);
/// the editor's save is checked here first and handed to /prefix save under a one-time token.
/// </summary>
public sealed class SuperuserPrefixesHost
{
	public const string CatalogFile = "prefixes.catalog";
	public const string HistoryFile = "prefixes.history";
	const float PollSeconds = 1f;
	const int MostWatchers = 32;
	const int MostStaged = 16;
	const float StagedSeconds = 30f;
	const int MostSaveLength = 16384;
	const int MostDisplayLength = 200000;
	const int MostOnline = 256;

	SuperuserPrefixesBook _book = SuperuserPrefixesBook.Starter();
	SuperuserPrefixesSettings _settings = new SuperuserPrefixesSettings();
	SuperuserRateLimiter _limits = new SuperuserRateLimiter( 8, 2 );
	Dictionary<string, string> _worn = new Dictionary<string, string>();
	List<Guid> _watchers = new List<Guid>();
	Dictionary<Guid, int> _watchPage = new Dictionary<Guid, int>();
	Dictionary<string, SuperuserPrefix> _staged = new Dictionary<string, SuperuserPrefix>();
	Dictionary<string, string> _stagedBy = new Dictionary<string, string>();
	Dictionary<string, float> _stagedAt = new Dictionary<string, float>();
	Dictionary<string, string> _stagedAnswer = new Dictionary<string, string>();
	Dictionary<string, long> _stagedRevision = new Dictionary<string, long>();
	bool _dirty = true;
	bool _locked;
	bool _trimmedLogged;
	float _polledAt = -100f;

	/// <summary>Why prefixes can't be changed now (the saved file couldn't be read), or "".</summary>
	public string Problem { get; private set; } = "";

	public SuperuserPrefixesBook Book => _book;

	/// <summary>The revision the last prefix change made (0: it was refused), and its words, for answers to the page.</summary>
	public long LastRevision { get; set; }
	public string LastText { get; set; } = "";

	/// <summary>Reads the saved prefixes (the starter ones when there are none yet) and their history, and the settings.</summary>
	public void Load()
	{
		try
		{
			var text = Superuser.ModuleRead( CatalogFile );
			if ( text is not null ) _book = new SuperuserPrefixesBook( SuperuserPrefixesFormat.ReadCatalog( text ) );
		}
		catch ( Exception e )
		{
			// Keep the file as it is: a change now would write over prefixes that only couldn't be read
			_locked = true;
			Problem = "The saved prefixes couldn't be read (" + e.Message + "); nothing can be changed until the file is fixed.";
			Log.Warning( "Superuser prefixes: " + Problem );
		}

		try
		{
			var history = Superuser.ModuleRead( HistoryFile );
			if ( history is not null ) _book.ReadHistory( history );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser prefixes: the undo history couldn't be read, older changes can't be undone: " + e.Message );
		}

		ReadSettings();
	}

	/// <summary>Takes the module's settings again (at load and when one changed).</summary>
	public void ReadSettings()
	{
		_settings.BodyTag = Superuser.SettingBool( SuperuserPrefixesModule.BodyTagSetting );
		_settings.Distance = (long)Math.Clamp( Superuser.SettingNumber( SuperuserPrefixesModule.DistanceSetting ),
			SuperuserPrefixesSettings.LeastDistance, SuperuserPrefixesSettings.MostDistance );
		_settings.Scoreboard = Superuser.SettingBool( SuperuserPrefixesModule.ScoreboardSetting );
		_settings.Nameplates = Superuser.SettingBool( SuperuserPrefixesModule.NameplatesSetting );
		_dirty = true;
	}

	/// <summary>Something that changes what players wear happened: the display is worked out again this frame.</summary>
	public void Changed() => _dirty = true;

	/// <summary>Every frame on the host: once a second who wears what is read again (ranks change without telling); on a change the display goes out.</summary>
	public void Tick( SuperuserPrefixesNet net )
	{
		var now = RealTime.Now;
		if ( now - _polledAt >= PollSeconds )
		{
			_polledAt = now;
			if ( Poll() ) _dirty = true;
			Expire( now );
		}

		if ( !_dirty ) return;
		_dirty = false;
		Poll();
		Publish( net );
		Push( net );
	}

	// Who wears which prefix now; true when it differs from the last time
	bool Poll()
	{
		var worn = new Dictionary<string, string>();
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > MostOnline ) break;
			if ( connection.IsDedicatedServer ) continue;
			var steamId = connection.SteamId.ToString();
			if ( !SuperuserSteamId.IsValid( steamId ) ) continue;
			var id = Wears( connection, steamId );
			if ( id is not null ) worn[steamId] = id;
		}

		var same = worn.Count == _worn.Count;
		foreach ( var steamId in worn.Keys )
			if ( same && (!_worn.ContainsKey( steamId ) || _worn[steamId] != worn[steamId]) ) same = false;
		_worn = worn;
		return !same;
	}

	/// <summary>The prefix id a player wears: their own, else that of the first of their ranks that has one; null for none.</summary>
	public string Wears( Connection connection, string steamId )
	{
		var catalog = _book.Catalog;
		var own = catalog.UserPrefix( steamId );
		if ( own is not null ) return own;
		var ranks = Superuser.RanksOf( connection );
		if ( ranks is null ) return null;
		foreach ( var rank in ranks )
		{
			var id = catalog.GroupPrefix( rank );
			if ( id is not null ) return id;
		}

		return null;
	}

	void Publish( SuperuserPrefixesNet net )
	{
		var worn = new List<SuperuserPrefix>();
		var ids = new HashSet<string>();
		foreach ( var steamId in _worn.Keys )
		{
			var prefix = _book.Catalog.Find( _worn[steamId] );
			if ( prefix is not null && ids.Add( prefix.Id ) ) worn.Add( prefix );
		}

		var text = SuperuserPrefixesFormat.WriteDisplay( _settings, worn, _worn );
		if ( text.Length > MostDisplayLength ) text = Trimmed( worn );
		if ( net.Display != text ) net.Display = text;
	}

	// Too much effect code is worn at once for one synced value: the effects go, the tags stay
	string Trimmed( List<SuperuserPrefix> worn )
	{
		if ( !_trimmedLogged ) Log.Warning( "Superuser prefixes: the prefixes worn now hold too much effect code to send; they show without effects." );
		_trimmedLogged = true;
		var plain = new List<SuperuserPrefix>();
		foreach ( var prefix in worn )
			plain.Add( new SuperuserPrefix( prefix.Id, prefix.Name, prefix.Tag, prefix.Template, null, null, prefix.Palette.Hex() ) );
		return SuperuserPrefixesFormat.WriteDisplay( _settings, plain, _worn );
	}

	// ---- Changes (from SuperuserPrefixesCommands)

	/// <summary>Why nothing may change now, or null.</summary>
	public string Refusal() => _locked ? Problem : null;

	/// <summary>
	/// Saves the catalog (and the history when <paramref name="history"/>), journaled with A/B copies. On a failure the
	/// book goes back to <paramref name="catalogBefore"/> / <paramref name="historyBefore"/> and the reason comes back.
	/// </summary>
	public string Persist( bool history, string catalogBefore, string historyBefore )
	{
		var problem = history ? Superuser.ModuleWrite( HistoryFile, _book.WriteHistory() ) : null;
		if ( problem is null ) problem = Superuser.ModuleWrite( CatalogFile, SuperuserPrefixesFormat.WriteCatalog( _book.Catalog ) );
		if ( problem is null )
		{
			_dirty = true;
			return null;
		}

		Revert( catalogBefore, historyBefore );
		return problem;
	}

	/// <summary>Puts the book back as it was before a change that failed.</summary>
	public void Revert( string catalogBefore, string historyBefore )
	{
		var book = new SuperuserPrefixesBook( SuperuserPrefixesFormat.ReadCatalog( catalogBefore ) );
		book.ReadHistory( historyBefore );
		_book = book;
	}

	// ---- The editor's save: checked here, then run as /prefix save <id> <token> as the staff member

	public void AskSave( SuperuserPrefixesNet net, Connection caller, string json )
	{
		if ( !Allowed( net, caller ) ) return;
		if ( !Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission ) )
		{
			net.SendAnswer( caller, false, "You can't edit prefixes: you need prefixes.manage.", 0 );
			return;
		}

		var problem = json is null || json.Length > MostSaveLength ? "The prefix is too large to save." : null;
		SuperuserPrefix prefix = null;
		if ( problem is null )
		{
			try
			{
				prefix = SuperuserPrefixesFormat.PrefixFromText( json );
				problem = Mistake( "tag", prefix.TagStyle ) ?? Mistake( "name", prefix.NameStyle );
			}
			catch ( Exception e )
			{
				problem = e.Message;
			}
		}

		if ( problem is not null )
		{
			net.SendAnswer( caller, false, "Not saved: " + problem, 0 );
			return;
		}

		Stage( net, caller, prefix );
	}

	static string Mistake( string part, SuperuserPrefixStyle style )
	{
		var problem = style.Problem();
		return problem is null ? null : $"the {part} effect has a mistake ({problem}).";
	}

	void Stage( SuperuserPrefixesNet net, Connection caller, SuperuserPrefix prefix )
	{
		if ( _staged.Count >= MostStaged ) Expire( float.MaxValue );
		var token = Guid.NewGuid().ToString().Substring( 0, 8 );
		_staged[token] = prefix;
		_stagedBy[token] = caller.SteamId.ToString();
		_stagedAt[token] = RealTime.Now;
		try
		{
			Superuser.Run( caller, $"prefix save {prefix.Id} {token}" );
		}
		catch ( Exception e )
		{
			_stagedAnswer[token] = "Not saved: " + e.Message;
		}

		var saved = _stagedRevision.ContainsKey( token );
		var answer = _stagedAnswer.ContainsKey( token ) ? _stagedAnswer[token] : "Not saved: the save was refused.";
		net.SendAnswer( caller, saved, answer, saved ? _stagedRevision[token] : 0 );
		Forget( token );
	}

	/// <summary>/prefix save: the prefix staged under <paramref name="token"/> by this caller, or null (taken once).</summary>
	public SuperuserPrefix TakeStaged( string token, string callerId )
	{
		if ( token is null || !_staged.ContainsKey( token ) || _stagedBy[token] != callerId ) return null;
		var prefix = _staged[token];
		_staged.Remove( token );
		return prefix;
	}

	/// <summary>How /prefix save went for a staged token, for the editor's answer.</summary>
	public void StagedAnswer( string token, string text, long revision )
	{
		if ( token is null || !_stagedBy.ContainsKey( token ) ) return;
		_stagedAnswer[token] = text;
		if ( revision > 0 ) _stagedRevision[token] = revision;
	}

	void Expire( float now )
	{
		var old = new List<string>();
		foreach ( var token in _stagedAt.Keys )
			if ( now - _stagedAt[token] > StagedSeconds ) old.Add( token );
		foreach ( var token in old ) Forget( token );
	}

	void Forget( string token )
	{
		_staged.Remove( token );
		_stagedBy.Remove( token );
		_stagedAt.Remove( token );
		_stagedAnswer.Remove( token );
		_stagedRevision.Remove( token );
	}

	/// <summary>The page's Delete: run as /prefix delete as the staff member, answered with the revision that undoes it.</summary>
	public void AskDelete( SuperuserPrefixesNet net, Connection caller, string id )
	{
		if ( !Allowed( net, caller ) ) return;
		id = (id ?? "").Trim();
		var refusal = !Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission ) ? "You can't delete prefixes: you need prefixes.manage."
			: _book.Catalog.Find( id ) is null ? $"There is no prefix called '{id}'."
			: Refusal();
		if ( refusal is not null )
		{
			net.SendAnswer( caller, false, refusal, 0 );
			return;
		}

		LastRevision = 0;
		LastText = "The prefix couldn't be deleted.";
		try
		{
			Superuser.Run( caller, "prefix delete " + id );
		}
		catch ( Exception e )
		{
			LastText = "The prefix couldn't be deleted: " + e.Message;
		}

		net.SendAnswer( caller, LastRevision > 0, LastText, LastRevision );
	}

	// ---- The Prefixes page's state, for staff who asked

	public void AskState( SuperuserPrefixesNet net, Connection caller, int page )
	{
		if ( !Allowed( net, caller ) ) return;
		if ( !IsStaff( caller ) )
		{
			net.SendAnswer( caller, false, "You can't see the prefixes page: you need prefixes.assign or prefixes.manage.", 0 );
			return;
		}

		if ( !_watchers.Contains( caller.Id ) )
		{
			if ( _watchers.Count >= MostWatchers ) _watchers.RemoveAt( 0 );
			_watchers.Add( caller.Id );
		}

		_watchPage[caller.Id] = Math.Clamp( page, 0, SuperuserPrefixCatalog.MaximumPrefixes );
		net.SendState( caller, SuperuserPrefixesState.Write( this, caller, _watchPage[caller.Id] ) );
	}

	// Every watcher still online and still staff gets the state again
	void Push( SuperuserPrefixesNet net )
	{
		for ( var i = _watchers.Count - 1; i >= 0; i-- )
		{
			var connection = Connection.Find( _watchers[i] );
			if ( connection is null || !IsStaff( connection ) )
			{
				_watchPage.Remove( _watchers[i] );
				_watchers.RemoveAt( i );
				continue;
			}

			net.SendState( connection, SuperuserPrefixesState.Write( this, connection, _watchPage[_watchers[i]] ) );
		}
	}

	static bool IsStaff( Connection caller ) =>
		Superuser.Has( caller, SuperuserPrefixesModule.AssignPermission ) || Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission );

	bool Allowed( SuperuserPrefixesNet net, Connection caller )
	{
		if ( caller is null ) return false;
		return _limits.Allow( caller.Id.ToString(), RealTime.Now, 1 );
	}

	/// <summary>A player left: their request budget goes.</summary>
	public void Left( Connection player )
	{
		if ( player is not null ) _limits.Forget( player.Id.ToString() );
		_dirty = true;
	}
}
