/// <summary>
/// One list of a sharded document (the moderation records, the ranks' players, ...), split into files of at most
/// <see cref="MaximumChars"/> characters and <see cref="MaximumItems"/> items, in order. A save walks the list as it is
/// (<see cref="BeginWalk"/>, <see cref="Visit"/> each item with its key and change stamp, <see cref="Keep"/> the text
/// of a new or changed one, <see cref="EndWalk"/>): new items go to the last shard, removed ones leave theirs, a shard
/// past the caps splits and two neighbours that fit together merge. Only shards that changed are written.
/// </summary>
public sealed class SuperuserShardList
{
	/// <summary>Characters per shard: its write and read-back take a few milliseconds on a game server.</summary>
	public const int MaximumChars = 262144;

	public const int MaximumItems = 1000;

	/// <summary>Shards per list: past what the caps of every list allow (merging keeps neighbours over half full).</summary>
	public const int MaximumShards = 1024;

	List<SuperuserShard> _shards = new List<SuperuserShard>();
	Dictionary<string, SuperuserShardSlot> _slots = new Dictionary<string, SuperuserShardSlot>();
	List<SuperuserShardSlot> _added = new List<SuperuserShardSlot>();
	List<SuperuserShard> _dropped = new List<SuperuserShard>();
	SuperuserShardSlot _visited;
	string _problem;
	int _walk;

	/// <summary>"records", "users": the list's name in the manifest and in its files' names.</summary>
	public string Name { get; private set; }

	/// <summary>The id the next new shard gets (ids are never reused).</summary>
	public long Next { get; private set; } = 1;

	public SuperuserShardList( string name )
	{
		if ( !SuperuserKey.IsValid( name ) || name.Contains( "." ) ) throw new Exception( $"'{name}' isn't a list name." );
		Name = name;
	}

	public int Count => _shards.Count;

	public SuperuserShard Shard( int index ) => _shards[index];

	/// <summary>Shards merged away or emptied: their files go once a manifest without them is saved.</summary>
	public List<SuperuserShard> Dropped => _dropped;

	// ---- Loading

	/// <summary>A shard the manifest names, in order. Throws on a duplicate or out-of-range id.</summary>
	public SuperuserShard AddCounted( long id, string copy, long generation )
	{
		if ( id < 1 || _shards.Count >= MaximumShards ) throw new Exception( $"{Name}: shard {id} is out of range." );
		foreach ( var shard in _shards )
			if ( shard.Id == id ) throw new Exception( $"{Name}: shard {id} appears twice." );
		var added = new SuperuserShard( id, copy, generation, false );
		_shards.Add( added );
		Next = Math.Max( Next, id + 1 );
		return added;
	}

	public void UseNext( long next ) => Next = Math.Max( Next, next );

	/// <summary>An item read from <c>shard</c>'s file with its text. False (nothing added) when the key is there already.</summary>
	public bool Loaded( SuperuserShard shard, string key, object item, long stamp, string text )
	{
		if ( _slots.ContainsKey( key ) ) return false;
		var slot = new SuperuserShardSlot( key, item, stamp, _walk );
		slot.Write( text );
		_slots[key] = slot;
		shard.Loaded( slot );
		return true;
	}

	// ---- Saving

	/// <summary>Starts walking the items as they are now; what a failed save staged doesn't count.</summary>
	public void BeginWalk()
	{
		_walk++;
		_added = new List<SuperuserShardSlot>();
		_visited = null;
		_problem = null;
		foreach ( var shard in _shards ) shard.Unstage();
	}

	/// <summary>
	/// An item, in order: its unique key, the object, and a stamp that changes whenever the object does. True when it
	/// is new or changed: then call <see cref="Keep"/> with its text.
	/// </summary>
	public bool Visit( string key, object item, long stamp )
	{
		_visited = null;
		if ( _slots.ContainsKey( key ) )
		{
			var slot = _slots[key];
			if ( slot.Walk == _walk )
			{
				_problem ??= $"{Name}: '{key}' appears twice.";
				return false;
			}

			slot.Seen( _walk );
			if ( slot.Item == item && slot.Stamp == stamp ) return false;
			slot.Update( item, stamp );
			_visited = slot;
			return true;
		}

		var added = new SuperuserShardSlot( key, item, stamp, _walk );
		_slots[key] = added;
		_added.Add( added );
		_visited = added;
		return true;
	}

	/// <summary>The text of the item just visited.</summary>
	public void Keep( string text )
	{
		var slot = _visited;
		_visited = null;
		if ( slot is null || text is null ) return;
		if ( slot.Shard is null )
		{
			slot.Write( text );
			return;
		}

		if ( slot.Text == text ) return;
		slot.Shard.Changed( slot.Text.Length, text.Length );
		slot.Write( text );
	}

	/// <summary>Every item was visited: lays the shards out anew. Null when done, else why the list can't be saved.</summary>
	public string EndWalk()
	{
		if ( _problem is not null ) return _problem;
		foreach ( var shard in _shards )
			foreach ( var slot in shard.RemoveUnseen( _walk ) ) _slots.Remove( slot.Key );
		Append();
		Split();
		Merge();
		_added = new List<SuperuserShardSlot>();
		return _shards.Count > MaximumShards ? $"{Name} would need more than {MaximumShards} files." : null;
	}

	// New items in the order seen, at the end
	void Append()
	{
		var tail = _shards.Count > 0 ? _shards[_shards.Count - 1] : null;
		foreach ( var slot in _added )
		{
			if ( tail is null || (tail.Count > 0 && !tail.Fits( slot.Text.Length + 1, 1 )) )
			{
				tail = NewShard();
				_shards.Add( tail );
			}

			tail.Add( slot );
		}
	}

	// A shard past the caps (an item grew) hands its tail to a new shard right after it
	void Split()
	{
		for ( var i = 0; i < _shards.Count && _shards.Count <= MaximumShards; i++ )
		{
			var shard = _shards[i];
			if ( shard.Count <= 1 || shard.Fits( 0, 0 ) ) continue;
			var rest = NewShard();
			shard.Split( rest );
			_shards.Insert( i + 1, rest );
		}
	}

	// Neighbours that fit in one file become one; empty shards go
	void Merge()
	{
		for ( var i = 0; i < _shards.Count; )
		{
			var shard = _shards[i];
			if ( shard.Count == 0 )
			{
				Drop( i );
				continue;
			}

			if ( i + 1 < _shards.Count && shard.Fits( _shards[i + 1].Chars, _shards[i + 1].Count ) )
			{
				shard.Take( _shards[i + 1] );
				Drop( i + 1 );
				continue;
			}

			i++;
		}
	}

	void Drop( int index )
	{
		var shard = _shards[index];
		_shards.RemoveAt( index );
		if ( shard.Copy != "" || shard.IsStaged ) _dropped.Add( shard );
	}

	SuperuserShard NewShard()
	{
		var shard = new SuperuserShard( Next, "", 0, true );
		Next++;
		return shard;
	}

	/// <summary>The next shard this save must still write, or null when all are written.</summary>
	public SuperuserShard NextUnwritten()
	{
		foreach ( var shard in _shards )
			if ( shard.IsDirty && !shard.IsStaged ) return shard;
		return null;
	}

	/// <summary>The manifest saved: written shards count, dropped ones are forgotten (the caller deletes their files).</summary>
	public void Committed()
	{
		foreach ( var shard in _shards ) shard.Commit();
		_dropped = new List<SuperuserShard>();
	}

	/// <summary>This list in the manifest: {"next":4,"shards":[{"id","copy","generation","items"}]}.</summary>
	public JsonObject Refs()
	{
		var shards = new JsonArray();
		foreach ( var shard in _shards )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( shard.Id );
			json["copy"] = JsonValue.Create( shard.ManifestCopy );
			json["generation"] = JsonValue.Create( shard.ManifestGeneration );
			json["items"] = JsonValue.Create( shard.Count );
			shards.Add( json );
		}

		var refs = new JsonObject();
		refs["next"] = JsonValue.Create( Next );
		refs["shards"] = shards;
		return refs;
	}
}
