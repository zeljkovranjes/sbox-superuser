/// <summary>The ranks a new server starts with: player, moderator (immunity 10) and admin (immunity 50).</summary>
public static class SuperuserDefaultRanks
{
	public static SuperuserRanks Create()
	{
		var ranks = new SuperuserRanks( 0 );
		ranks.AddGroup( new SuperuserGroup( SuperuserRanks.PlayerGroup, 0 )
			.Allow( SuperuserPermissions.Help ).Allow( SuperuserPermissions.ResultsOwn ).Allow( SuperuserPermissions.Report ) );
		ranks.AddGroup( new SuperuserGroup( "moderator", 10 ).Inherit( SuperuserRanks.PlayerGroup )
			.Allow( SuperuserPermissions.Kick ).Allow( SuperuserPermissions.Warn ).Allow( SuperuserPermissions.Unwarn ).Allow( SuperuserPermissions.Note )
			.Allow( SuperuserPermissions.Gag )
			.Allow( SuperuserPermissions.Ungag ).Allow( SuperuserPermissions.ReportsRead )
			.Allow( SuperuserPermissions.ReportsHandle ).Allow( SuperuserPermissions.Screenshot ).Allow( SuperuserPermissions.PlayersView ) );
		ranks.AddGroup( new SuperuserGroup( "admin", 50 ).Inherit( "moderator" )
			.Allow( SuperuserPermissions.Ban ).Allow( SuperuserPermissions.Unban ).Allow( SuperuserPermissions.History ).Allow( SuperuserPermissions.Ip )
			.Allow( SuperuserPermissions.EvasionReview ).Allow( SuperuserPermissions.SettingsEdit )
			.Allow( SuperuserPermissions.PrefixesManage ).Allow( SuperuserPermissions.RanksManage ).Allow( SuperuserPermissions.ModulesView ) );
		return ranks;
	}
}
