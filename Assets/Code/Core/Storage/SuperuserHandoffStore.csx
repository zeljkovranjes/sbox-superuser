/// <summary>
/// The host's store with what it would hand a successor: every file <see cref="SuperuserHandoffFiles.IsCarried"/> names,
/// as last read or written here (so the same state a restart would load: the documents plus the journal), kept in
/// <see cref="Carried"/> as reads and writes happen. Nothing is copied when the game changes host: the handoff carries
/// this map as it is. Off (<c>carrying</c> false, on a dedicated server, which never hands over) it only passes through.
/// </summary>
public sealed class SuperuserHandoffStore : SuperuserStore
{
	SuperuserStore _inner;
	bool _carrying;
	int _optionalChars;
	HashSet<string> _leftOut = new HashSet<string>();

	public SuperuserHandoffStore( SuperuserStore inner, bool carrying )
	{
		if ( inner is null ) throw new Exception( "A store to wrap is required." );
		_inner = inner;
		_carrying = carrying;
	}

	/// <summary>Carried files by data path (the live map the handoff sends; never null).</summary>
	public Dictionary<string, string> Carried { get; private set; } = new Dictionary<string, string>();

	/// <summary>Module files left out because module files passed their share (or the file cap).</summary>
	public int LeftOut => _leftOut.Count;

	/// <summary>False once a required file couldn't be carried (past <see cref="SuperuserHandoffFiles.MaximumFiles"/>): the handoff would be partial.</summary>
	public bool IsComplete { get; private set; } = true;

	/// <summary>Whether this store keeps what it would hand over.</summary>
	public bool IsCarrying => _carrying;

	public override string Read( string path )
	{
		var text = _inner.Read( path );
		if ( _carrying && text is not null ) Keep( path, text );
		return text;
	}

	public override string Write( string path, string text )
	{
		var failed = _inner.Write( path, text );
		if ( _carrying && failed is null && text is not null ) Keep( path, text );
		return failed;
	}

	public override bool Delete( string path )
	{
		var done = _inner.Delete( path );
		if ( _carrying && done ) Forget( path );
		return done;
	}

	public override List<string> Files( string folder ) => _inner.Files( folder );

	public override List<string> Folders( string folder ) => _inner.Folders( folder );

	public override bool DeleteFolder( string folder )
	{
		var done = _inner.DeleteFolder( folder );
		if ( !_carrying || !done || folder is null ) return done;
		var prefix = folder + "/";
		foreach ( var path in Carried.Keys.ToList() )
			if ( path.StartsWith( prefix ) ) Forget( path );
		foreach ( var path in _leftOut.ToList() )
			if ( path.StartsWith( prefix ) ) _leftOut.Remove( path );
		return done;
	}

	void Keep( string path, string text )
	{
		if ( !SuperuserHandoffFiles.IsCarried( path ) ) return;
		var had = Carried.ContainsKey( path );
		var old = had ? Carried[path].Length : 0;
		if ( SuperuserHandoffFiles.IsOptional( path ) )
		{
			var chars = _optionalChars - old + text.Length;
			if ( chars > SuperuserHandoffFiles.MaximumOptionalChars || (!had && Carried.Count >= SuperuserHandoffFiles.MaximumFiles) )
			{
				Forget( path );
				if ( _leftOut.Count < SuperuserHandoffFiles.MaximumFiles ) _leftOut.Add( path );
				return;
			}

			_optionalChars = chars;
			_leftOut.Remove( path );
		}
		else if ( !had && Carried.Count >= SuperuserHandoffFiles.MaximumFiles )
		{
			IsComplete = false;
			return;
		}

		Carried[path] = text;
	}

	void Forget( string path )
	{
		_leftOut.Remove( path );
		if ( !Carried.ContainsKey( path ) ) return;
		if ( SuperuserHandoffFiles.IsOptional( path ) ) _optionalChars -= Carried[path].Length;
		Carried.Remove( path );
	}
}
