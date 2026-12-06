/// <summary>The ranks a new server starts with: player, moderator (immunity 10) and admin (immunity 50).</summary>
public static class SuperuserDefaultRanks
{
	public static SuperuserRanks Create()
	{
		var ranks = new SuperuserRanks( 0 );
		ranks.AddGroup( new SuperuserGroup( SuperuserRanks.PlayerGroup, 0 )
			.Allow( "admin.help" ).Allow( "admin.results.own" ) );
		ranks.AddGroup( new SuperuserGroup( "moderator", 10 ).Inherit( SuperuserRanks.PlayerGroup )
			.Allow( "admin.players.kick" ).Allow( "admin.players.warn" ).Allow( "admin.players.mute" )
			.Allow( "admin.players.unmute" ).Allow( "admin.players.note" ).Allow( "admin.chat.read" ) );
		ranks.AddGroup( new SuperuserGroup( "admin", 50 ).Inherit( "moderator" )
			.Allow( "admin.players.ban" ).Allow( "admin.players.unban" ).Allow( "admin.players.history" )
			.Allow( "admin.settings.get" ).Allow( "admin.settings.set" ).Allow( "admin.settings.reset" )
			.Allow( "admin.prefixes.manage" ) );
		return ranks;
	}
}
