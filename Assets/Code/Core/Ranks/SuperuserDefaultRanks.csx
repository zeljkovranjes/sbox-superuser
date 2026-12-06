/// <summary>The ranks a new server starts with: player, moderator (immunity 10) and admin (immunity 50).</summary>
public static class SuperuserDefaultRanks
{
	public static SuperuserRanks Create()
	{
		var ranks = new SuperuserRanks( 0 );
		ranks.AddGroup( new SuperuserGroup( SuperuserRanks.PlayerGroup, 0 )
			.Allow( SuperuserPermissions.Help ).Allow( SuperuserPermissions.ResultsOwn ).Allow( SuperuserPermissions.Report ) );
		ranks.AddGroup( new SuperuserGroup( "moderator", 10 ).Inherit( SuperuserRanks.PlayerGroup )
			.Allow( SuperuserPermissions.Kick ).Allow( SuperuserPermissions.Warn ).Allow( SuperuserPermissions.Note )
			.Allow( SuperuserPermissions.Mute ).Allow( SuperuserPermissions.Unmute ).Allow( SuperuserPermissions.Gag )
			.Allow( SuperuserPermissions.Ungag ).Allow( SuperuserPermissions.ChatRead ).Allow( SuperuserPermissions.ReportsRead )
			.Allow( SuperuserPermissions.ReportsHandle ) );
		ranks.AddGroup( new SuperuserGroup( "admin", 50 ).Inherit( "moderator" )
			.Allow( SuperuserPermissions.Ban ).Allow( SuperuserPermissions.Unban ).Allow( SuperuserPermissions.History )
			.Allow( SuperuserPermissions.EvasionReview ).Allow( SuperuserPermissions.SettingsGet ).Allow( SuperuserPermissions.SettingsSet )
			.Allow( SuperuserPermissions.SettingsReset ).Allow( SuperuserPermissions.PrefixesManage ) );
		return ranks;
	}
}
