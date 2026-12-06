/// <summary>Reads the ranks file's data across frames: groups first, then stored players, then validates the whole graph.</summary>
public sealed class SuperuserRanksReader : SuperuserStepReader
{
	// A permission key costs about half a unit to check
	const int KeysPerUnit = 2;

	JsonArray _groups;
	JsonArray _users;

	/// <summary>The ranks; complete and validated once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserRanks Ranks { get; private set; }

	public SuperuserRanksReader( JsonObject data )
	{
		try
		{
			SuperuserJson.Fields( data, "revision,groups,users", "ranks" );
			Ranks = new SuperuserRanks( SuperuserJson.Long( data, "revision", "ranks" ) );
			_groups = SuperuserJson.Array( data, "groups", SuperuserRanks.MaximumGroups, "ranks" );
			_users = SuperuserJson.Array( data, "users", SuperuserRanks.MaximumUsers, "ranks" );
			Begin( _groups.Count + _users.Count );
		}
		catch ( Exception e )
		{
			Ranks = new SuperuserRanks( 0 );
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		if ( index < _groups.Count )
		{
			var where = $"ranks group {index + 1}";
			var group = SuperuserRanksFormat.ReadGroup( SuperuserJson.Item( _groups, index, where ), where );
			Ranks.AddGroup( group );
			return 1 + group.Permissions.Count / KeysPerUnit;
		}

		var userIndex = index - _groups.Count;
		var at = $"ranks player {userIndex + 1}";
		var user = SuperuserRanksFormat.ReadUser( SuperuserJson.Item( _users, userIndex, at ), at );
		Ranks.AddUser( user );
		return 1 + user.Permissions.Count / KeysPerUnit;
	}

	protected override void Finish()
	{
		var problem = Ranks.Validate();
		if ( problem is not null ) throw new Exception( "ranks: " + problem );
	}
}
