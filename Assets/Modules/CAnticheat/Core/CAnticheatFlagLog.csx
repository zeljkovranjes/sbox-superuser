/// <summary>
/// The flags CAnticheat raised, oldest first: at most <see cref="MostFlags"/> (the oldest go), and only the newest
/// <see cref="MostWithEvidence"/> keep their evidence bundle (a file each, deleted by the owner when <see cref="Add"/>
/// says so). Pages newest first for the menu, counts per check over a period, and the saved form
/// ({"kind":"canticheat-flags","schema":1,"flags":[…]}).
/// </summary>
public sealed class CAnticheatFlagLog
{
	public const int MostFlags = 1000;
	public const int MostWithEvidence = 150;
	public const int Schema = 1;
	public const string Kind = "canticheat-flags";
	// The saved log at its cap with the longest texts, with room to spare
	const int MostText = MostFlags * 1024;

	List<CAnticheatFlag> _flags = new List<CAnticheatFlag>();

	public int Count => _flags.Count;

	/// <summary>Goes up on every change (the saver writes when it moved).</summary>
	public int Version { get; private set; }

	/// <summary>Adds a flag; returns the id of the flag whose evidence goes now (delete its file), or null.</summary>
	public string Add( CAnticheatFlag flag )
	{
		if ( flag is null ) return null;
		_flags.Add( flag );
		Version++;
		string expired = null;
		if ( _flags.Count > MostFlags )
		{
			if ( _flags[0].HasEvidence ) expired = _flags[0].Id;
			_flags.RemoveAt( 0 );
		}

		var old = _flags.Count - MostWithEvidence - 1;
		if ( old < 0 || !_flags[old].HasEvidence ) return expired;
		_flags[old].HasEvidence = false;
		return _flags[old].Id;
	}

	/// <summary>The ids of the flags that keep evidence (to clear evidence files left behind).</summary>
	public HashSet<string> WithEvidence()
	{
		var ids = new HashSet<string>();
		for ( int i = 0; i < _flags.Count; i++ )
			if ( _flags[i].HasEvidence ) ids.Add( _flags[i].Id );
		return ids;
	}

	public CAnticheatFlag Find( string id )
	{
		for ( int i = _flags.Count - 1; i >= 0; i-- )
			if ( _flags[i].Id == id ) return _flags[i];
		return null;
	}

	/// <summary>Records why the kick or ban a flag decided didn't happen; false when the flag is gone.</summary>
	public bool Fail( string id, string why )
	{
		var flag = Find( id );
		if ( flag is null ) return false;
		var text = why ?? "";
		flag.Failed = text.Length > CAnticheatFlag.MostReason ? text.Substring( 0, CAnticheatFlag.MostReason ) : text;
		Version++;
		return true;
	}

	/// <summary>Flags of a check ("" any) against a player ("" anyone) since <paramref name="since"/>.</summary>
	public int CountSince( string check, string steamId, long since )
	{
		var count = 0;
		for ( int i = _flags.Count - 1; i >= 0 && _flags[i].At >= since; i-- )
			if ( Matches( _flags[i], check, steamId, "" ) ) count++;
		return count;
	}

	/// <summary>The newest flag of a check ("" any), or null.</summary>
	public CAnticheatFlag Last( string check )
	{
		for ( int i = _flags.Count - 1; i >= 0; i-- )
			if ( check == "" || _flags[i].Check == check ) return _flags[i];
		return null;
	}

	/// <summary>
	/// Page <paramref name="page"/> (from 0) of <paramref name="size"/> flags, newest first, of a check ("" any) against
	/// a player ("" anyone) whose name, Steam ID or reason holds <paramref name="search"/> (lower case, "" all); the
	/// matching total goes in <paramref name="total"/>[0].
	/// </summary>
	public List<CAnticheatFlag> Page( string check, string steamId, string search, int page, int size, int[] total )
	{
		var items = new List<CAnticheatFlag>();
		var skip = Math.Max( 0, page ) * size;
		var matched = 0;
		for ( int i = _flags.Count - 1; i >= 0; i-- )
		{
			if ( !Matches( _flags[i], check, steamId, search ) ) continue;
			if ( matched >= skip && items.Count < size ) items.Add( _flags[i] );
			matched++;
		}

		if ( total is not null && total.Length > 0 ) total[0] = matched;
		return items;
	}

	static bool Matches( CAnticheatFlag flag, string check, string steamId, string search )
	{
		if ( check != "" && flag.Check != check ) return false;
		if ( steamId != "" && flag.SteamId != steamId ) return false;
		if ( search == "" ) return true;
		return flag.Name.ToLowerInvariant().Contains( search ) || flag.SteamId.Contains( search ) || flag.Reason.ToLowerInvariant().Contains( search );
	}

	public string Write()
	{
		var flags = new JsonArray();
		for ( int i = 0; i < _flags.Count; i++ ) flags.Add( _flags[i].Row() );
		var root = new JsonObject();
		root["kind"] = JsonValue.Create( Kind );
		root["schema"] = JsonValue.Create( Schema );
		root["flags"] = flags;
		return root.ToJsonString();
	}

	/// <summary>Reads a saved log; throws (keeping nothing of it) when it isn't one this version can read.</summary>
	public static CAnticheatFlagLog Read( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MostText ) throw new Exception( "The flag log is empty or too large." );
		var root = JsonNode.Parse( text ) as JsonObject;
		if ( root is null || root["kind"] is null || root["kind"].GetValue<string>() != Kind ) throw new Exception( "This isn't a CAnticheat flag log." );
		var schema = root["schema"].GetValue<int>();
		if ( schema != Schema ) throw new Exception( $"The flag log has schema {schema}; this version reads {Schema}." );
		var flags = root["flags"] as JsonArray;
		if ( flags is null || flags.Count > MostFlags ) throw new Exception( "The flag log's list is missing or too long." );
		var log = new CAnticheatFlagLog();
		for ( int i = 0; i < flags.Count; i++ )
		{
			var item = flags[i] as JsonObject;
			if ( item is null ) throw new Exception( $"Flag {i + 1} isn't an object." );
			log.Add( CAnticheatFlag.Read( item, "Flag " + (i + 1) ) );
		}

		log.Version = 0;
		return log;
	}
}
