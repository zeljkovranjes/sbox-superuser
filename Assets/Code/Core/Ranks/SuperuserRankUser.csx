/// <summary>A player's stored rank data: the groups they belong to (everyone is also in `player`) and direct entries.</summary>
public sealed class SuperuserRankUser
{
	public const int MaximumGroups = 16;

	public string SteamId { get; private set; }
	public SuperuserPermissionEntries Permissions { get; private set; }

	List<string> _groups = new List<string>();

	/// <summary>How many times the groups or entries changed (for <see cref="SuperuserRanks.Revision"/>).</summary>
	public int Changes => _joins + Permissions.Changes;

	int _joins;

	public SuperuserRankUser( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
		Permissions = new SuperuserPermissionEntries();
	}

	public SuperuserRankUser Join( string groupId )
	{
		if ( !SuperuserKey.IsValid( groupId ) || groupId == SuperuserGroup.OwnerId ) throw new Exception( $"Can't join group '{groupId}'." );
		if ( _groups.Contains( groupId ) ) return this;
		if ( _groups.Count >= MaximumGroups ) throw new Exception( $"A player can be in at most {MaximumGroups} groups." );
		_groups.Add( groupId );
		_joins++;
		return this;
	}

	public void Leave( string groupId )
	{
		if ( _groups.Remove( groupId ) ) _joins++;
	}

	/// <summary>The assigned groups, without the implicit `player` (a copy).</summary>
	public List<string> Groups() => _groups.ToList();
}
