/// <summary>
/// Titles and thumbnails for maps known only by ident (the map being played, favourites, recent maps), asked from
/// sbox.game on this machine with Package.Fetch only for rows on screen, at most <see cref="MostAsking"/> at a time;
/// the engine keeps what it fetched, so asking again is cheap. At most <see cref="MostKept"/> are kept here;
/// <see cref="Drop"/> forgets them and ignores answers still on their way.
/// </summary>
public sealed class SuperuserMapsLookup
{
	const int MostKept = 64;
	const int MostAsking = 4;
	const float TimeoutSeconds = 15f;

	Dictionary<string, SuperuserMapsInfo> _known = new Dictionary<string, SuperuserMapsInfo>();
	List<string> _asking = new List<string>();
	List<float> _askedAt = new List<float>();
	int _generation;

	/// <summary>Goes up whenever an answer arrives.</summary>
	public int Version { get; private set; }

	/// <summary>Requests sent since the page was built.</summary>
	public int Requests { get; private set; }

	/// <summary>The map's info: what sbox.game said, else the ident alone (and it is asked for, when there is room).</summary>
	public SuperuserMapsInfo Get( string ident )
	{
		ident = ident ?? "";
		if ( _known.ContainsKey( ident ) ) return _known[ident];
		if ( SuperuserMapsLists.IsIdent( ident ) && !_asking.Contains( ident ) && _asking.Count < MostAsking )
		{
			_asking.Add( ident );
			_askedAt.Add( RealTime.Now );
			Requests++;
			var task = Fetch( _generation, ident );
		}

		return SuperuserMapsInfo.Unknown( ident );
	}

	/// <summary>Keeps a map sbox.game already described (a search result), so it isn't asked for again.</summary>
	public void Keep( SuperuserMapsInfo info )
	{
		if ( info is null || !info.Known || _known.ContainsKey( info.Ident ) ) return;
		if ( _known.Count >= MostKept ) _known.Clear();
		_known[info.Ident] = info;
	}

	async Task Fetch( int generation, string ident )
	{
		var package = await Package.Fetch( ident, true );
		if ( generation != _generation ) return;
		Answered( ident, package );
	}

	void Answered( string ident, Package package )
	{
		var at = _asking.IndexOf( ident );
		if ( at >= 0 )
		{
			_asking.RemoveAt( at );
			_askedAt.RemoveAt( at );
		}

		var info = package is null ? SuperuserMapsInfo.Unknown( ident ) : SuperuserMapsInfo.From( package );
		info.Ident = ident;
		info.Known = true;
		if ( _known.Count >= MostKept ) _known.Clear();
		_known[ident] = info;
		Version++;
	}

	/// <summary>Once a frame while the page shows: a lookup that never answered frees its place (the ident stays the title).</summary>
	public void Update()
	{
		for ( int i = _asking.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - _askedAt[i] < TimeoutSeconds ) continue;
			_known[_asking[i]] = Answer( _asking[i] );
			_asking.RemoveAt( i );
			_askedAt.RemoveAt( i );
			Version++;
		}
	}

	static SuperuserMapsInfo Answer( string ident )
	{
		var info = SuperuserMapsInfo.Unknown( ident );
		info.Known = true;
		return info;
	}

	public void Drop()
	{
		_generation++;
		_known.Clear();
		_asking.Clear();
		_askedAt.Clear();
		Version++;
	}
}
