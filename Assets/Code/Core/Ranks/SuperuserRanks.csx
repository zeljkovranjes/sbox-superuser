/// <summary>
/// Every group and stored player, at one revision. Call <see cref="Validate"/> after building or loading it. A
/// <see cref="SuperuserRankResolver"/> works on its own copy, so edit these ranks freely and make a new resolver to
/// apply the edit.
/// </summary>
public sealed class SuperuserRanks
{
	public const int MaximumGroups = 64;
	public const int MaximumUsers = 4000;

	/// <summary>The group every player is in, stored or not.</summary>
	public const string PlayerGroup = "player";

	public long Revision { get; private set; }

	Dictionary<string, SuperuserGroup> _groups = new Dictionary<string, SuperuserGroup>();
	Dictionary<string, SuperuserRankUser> _users = new Dictionary<string, SuperuserRankUser>();
	Dictionary<string, List<string>> _ancestors;

	public SuperuserRanks( long revision )
	{
		if ( revision < 0 ) throw new Exception( "The ranks revision can't be negative." );
		Revision = revision;
	}

	public void AddGroup( SuperuserGroup group )
	{
		if ( group is null || _groups.ContainsKey( group.Id ) ) throw new Exception( $"Group '{group?.Id}' is missing or already exists." );
		if ( _groups.Count >= MaximumGroups ) throw new Exception( $"At most {MaximumGroups} groups." );
		_groups[group.Id] = group;
		_ancestors = null;
	}

	public void AddUser( SuperuserRankUser user )
	{
		if ( user is null || _users.ContainsKey( user.SteamId ) ) throw new Exception( $"Player '{user?.SteamId}' is missing or already stored." );
		if ( _users.Count >= MaximumUsers ) throw new Exception( $"At most {MaximumUsers} stored players." );
		_users[user.SteamId] = user;
		_ancestors = null;
	}

	/// <summary>A group by id, or null.</summary>
	public SuperuserGroup Group( string id ) => id is not null && _groups.ContainsKey( id ) ? _groups[id] : null;

	/// <summary>A stored player by Steam ID, or null (they are only in `player`).</summary>
	public SuperuserRankUser User( string steamId ) => steamId is not null && _users.ContainsKey( steamId ) ? _users[steamId] : null;

	/// <summary>Every group, in the order added (a copy).</summary>
	public List<SuperuserGroup> Groups() => _groups.Values.ToList();

	/// <summary>Every stored player, in the order added (a copy).</summary>
	public List<SuperuserRankUser> Users() => _users.Values.ToList();

	/// <summary>
	/// Checks the whole graph: `player` exists, every parent and membership names a group, and no group inherits
	/// itself. Returns null when valid, else the first problem in plain words.
	/// </summary>
	public string Validate()
	{
		_ancestors = null;
		if ( !_groups.ContainsKey( PlayerGroup ) ) return $"The '{PlayerGroup}' group is missing.";
		foreach ( var group in _groups.Values )
			foreach ( var parent in group.Parents() )
				if ( !_groups.ContainsKey( parent ) ) return $"Group '{group.Id}' inherits '{parent}', which doesn't exist.";
		foreach ( var user in _users.Values )
			foreach ( var groupId in user.Groups() )
				if ( !_groups.ContainsKey( groupId ) ) return $"Player {user.SteamId} is in '{groupId}', which doesn't exist.";

		var ancestors = new Dictionary<string, List<string>>();
		foreach ( var group in _groups.Values )
		{
			var walked = Walk( group.Id );
			if ( walked is null ) return $"Group '{group.Id}' inherits itself through its parents.";
			ancestors[group.Id] = walked;
		}

		_ancestors = ancestors;
		return null;
	}

	/// <summary>A group and everything it inherits (a copy). Throws before <see cref="Validate"/> has succeeded or for an unknown group.</summary>
	public List<string> Ancestors( string groupId )
	{
		if ( _ancestors is null ) throw new Exception( "Validate the ranks first." );
		if ( groupId is null || !_ancestors.ContainsKey( groupId ) ) throw new Exception( $"There is no group '{groupId}'." );
		return _ancestors[groupId].ToList();
	}

	// The group and everything it inherits, breadth first with an explicit queue; null when the group reaches itself
	List<string> Walk( string start )
	{
		var seen = new HashSet<string> { start };
		var queue = new List<string> { start };
		for ( var next = 0; next < queue.Count && next < MaximumGroups; next++ )
		{
			foreach ( var parent in _groups[queue[next]].Parents() )
			{
				if ( parent == start ) return null;
				if ( seen.Add( parent ) ) queue.Add( parent );
			}
		}

		return queue;
	}
}
