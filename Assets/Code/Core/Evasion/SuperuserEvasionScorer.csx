/// <summary>
/// Scores a joining player against every active ban: for each banned account, the weights of the signals that link
/// them, plus account signals (fresh, private, low level, joined soon after) only when a link exists. The banned
/// account with the highest score is the result, with its evidence rows.
/// </summary>
public static class SuperuserEvasionScorer
{
	public const int MaximumBannedAccounts = 5000;

	/// <summary>Name pairs compared by edit distance per score (the rest only by exact and contained matches).</summary>
	public const int MaximumNameComparisons = 200;

	/// <summary>
	/// Scores <c>player</c> at <c>now</c>. <c>exempt</c> is true when the player holds the evasion bypass permission.
	/// Throws when given more banned accounts than it may check, so nobody is silently left unchecked.
	/// </summary>
	public static SuperuserEvasionResult Score( SuperuserEvasionProfile player, List<SuperuserEvasionBannedAccount> banned,
		SuperuserEvasionSettings settings, bool exempt, long now )
	{
		if ( player is null || banned is null || settings is null ) throw new Exception( "Evasion scoring needs a player, the bans and settings." );
		if ( banned.Count > MaximumBannedAccounts ) throw new Exception( $"More than {MaximumBannedAccounts} banned accounts to check." );
		if ( exempt ) return Unscored( "Exempt from evasion checks by permission." );
		if ( settings.IsAllowed( player.SteamId ) ) return Unscored( "On the evasion allow-list: not scored." );

		var nameBudget = new int[] { MaximumNameComparisons };
		List<SuperuserEvasionEvidence> best = null;
		var bestScore = 0;
		var bestAccount = "";
		foreach ( var account in banned )
		{
			if ( account.SteamId == player.SteamId ) continue;
			if ( settings.IgnoreBansOlderThanDays > 0 && now - account.BannedAt > settings.IgnoreBansOlderThanDays * SuperuserDuration.Day ) continue;
			var evidence = Links( player, account, settings, now, nameBudget );
			if ( evidence.Count == 0 ) continue;
			AddContext( evidence, player, account, settings, now );
			var score = 0;
			foreach ( var row in evidence ) score += row.Points;
			if ( score <= bestScore ) continue;
			best = evidence;
			bestScore = score;
			bestAccount = account.SteamId;
		}

		if ( best is null ) return Unscored( "Nothing links this player to a banned account." );
		var tier = bestScore >= settings.ActionThreshold ? SuperuserEvasionTier.Action
			: bestScore >= settings.ReviewThreshold ? SuperuserEvasionTier.Review : SuperuserEvasionTier.None;
		return new SuperuserEvasionResult( bestScore, tier, settings.Action, bestAccount, best, Summary( bestScore, tier, settings.Action, bestAccount ) );
	}

	static List<SuperuserEvasionEvidence> Links( SuperuserEvasionProfile player, SuperuserEvasionBannedAccount account,
		SuperuserEvasionSettings settings, long now, int[] nameBudget )
	{
		var rows = new List<SuperuserEvasionEvidence>();
		var id = account.SteamId;
		if ( player.FamilyShareOwner == id )
			Add( rows, settings, SuperuserEvasionSignal.FamilyShareOwner, $"Plays a game family-shared by {id}, banned {Ago( now, account.BannedAt )} for '{account.Reason}'." );
		if ( account.HasToken( player.ClientToken ) ) Add( rows, settings, SuperuserEvasionSignal.ClientToken, $"Same client token as banned {id}." );
		if ( account.HasIp( player.IpHash ) ) Add( rows, settings, SuperuserEvasionSignal.IpAddress, $"Same IP address (hashed) as banned {id}." );
		else if ( account.HasSubnet( player.SubnetHash ) ) Add( rows, settings, SuperuserEvasionSignal.Subnet, $"Same network (subnet) as banned {id}." );
		if ( account.IsLinked( player.SteamId ) ) Add( rows, settings, SuperuserEvasionSignal.LinkedAlt, $"Linked to banned {id} by staff or an earlier match." );
		if ( player.IsFriend( id ) ) Add( rows, settings, SuperuserEvasionSignal.FriendOrParty, $"Friends or in a party with banned {id}." );

		var similar = SimilarName( player.Names(), account.Names(), nameBudget );
		if ( similar is not null ) Add( rows, settings, SuperuserEvasionSignal.NameSimilar, similar + $" (banned {id})." );
		return rows;
	}

	// Account signals add weight only to an existing link
	static void AddContext( List<SuperuserEvasionEvidence> rows, SuperuserEvasionProfile player, SuperuserEvasionBannedAccount account,
		SuperuserEvasionSettings settings, long now )
	{
		var hours = (now - account.BannedAt) / SuperuserDuration.Hour;
		if ( now >= account.BannedAt && hours < settings.SoonAfterBanHours )
			Add( rows, settings, SuperuserEvasionSignal.JoinedSoonAfterBan, $"Joined {hours}h after {account.SteamId} was banned." );
		if ( player.AccountAgeDays >= 0 && player.AccountAgeDays < settings.FreshAccountDays )
			Add( rows, settings, SuperuserEvasionSignal.FreshAccount, $"The Steam account is {player.AccountAgeDays} days old." );
		if ( player.IsPrivate ) Add( rows, settings, SuperuserEvasionSignal.PrivateProfile, "The Steam profile is private." );
		if ( player.SteamLevel >= 0 && player.SteamLevel < settings.LowLevelBelow )
			Add( rows, settings, SuperuserEvasionSignal.LowLevel, $"Steam level {player.SteamLevel}." );
	}

	static string SimilarName( List<string> names, List<string> bannedNames, int[] nameBudget )
	{
		foreach ( var name in names )
		{
			var a = SuperuserNameSimilarity.Normalize( name );
			foreach ( var bannedName in bannedNames )
			{
				if ( nameBudget[0] <= 0 ) return null;
				nameBudget[0]--;
				var how = SuperuserNameSimilarity.Describe( a, SuperuserNameSimilarity.Normalize( bannedName ) );
				if ( how is not null ) return $"Name '{name}' and banned name '{bannedName}': {how}";
			}
		}

		return null;
	}

	static void Add( List<SuperuserEvasionEvidence> rows, SuperuserEvasionSettings settings, SuperuserEvasionSignal signal, string text )
	{
		var points = settings.Weight( signal );
		if ( points > 0 ) rows.Add( new SuperuserEvasionEvidence( signal, points, text ) );
	}

	static string Ago( long now, long then )
	{
		var days = (now - then) / SuperuserDuration.Day;
		if ( days <= 0 ) return "today";
		return days == 1 ? "1 day ago" : $"{days} days ago";
	}

	static string Summary( int score, SuperuserEvasionTier tier, SuperuserEvasionAction action, string account )
	{
		if ( tier == SuperuserEvasionTier.None ) return $"Score {score}, below review, closest to banned {account}.";
		if ( tier == SuperuserEvasionTier.Review ) return $"Score {score}: flagged for review as possibly evading the ban on {account}.";
		var what = action == SuperuserEvasionAction.Ban ? "ban" : action == SuperuserEvasionAction.Kick ? "kick" : "flag for review only";
		return $"Score {score}: likely evading the ban on {account}; automatic action: {what}.";
	}

	static SuperuserEvasionResult Unscored( string summary )
		=> new SuperuserEvasionResult( 0, SuperuserEvasionTier.None, SuperuserEvasionAction.FlagOnly, "", new List<SuperuserEvasionEvidence>(), summary );
}
