/// <summary>What <see cref="SuperuserEvasionAtCapTests"/> keeps between frames.</summary>
public sealed class SuperuserEvasionAtCapState
{
	public SuperuserEvasionCheck Check;
	public int Frames;
}

/// <summary>
/// A joining player with every name and identifier checked against a full ban list, each account with every name and
/// identifier: each frame stays under 4M instructions, and the oldest ban's link is still found.
/// </summary>
public static class SuperuserEvasionAtCapTests
{
	public const int StepBudget = 4000000;
	const long Now = 1796000000;

	public static SuperuserEvasionAtCapState Prepare()
	{
		var banned = new SuperuserEvasionBanList();
		for ( var i = 0; i < SuperuserEvasionBanList.MaximumAccounts; i++ )
		{
			var account = new SuperuserEvasionBannedAccount( Player( i ), "Cheating", Now - 100000 + i );
			for ( var n = 0; n < SuperuserEvasionBannedAccount.MaximumSeen; n++ )
			{
				account.AddName( $"Name {i} {n} xyz" );
				account.AddToken( $"token-{i}-{n}" );
				account.AddIp( $"ip-{i}-{n}" );
				account.AddSubnet( $"subnet-{i}-{n}" );
				account.AddFamilyOwner( Player( 100000 + n ) );
			}

			for ( var n = 0; n < SuperuserEvasionBannedAccount.MaximumLinks; n++ ) account.AddLink( Player( 200000 + n ) );
			if ( i == 0 ) account.AddToken( "shared-token" );
			Require( banned.Add( account ) );
		}

		var player = new SuperuserEvasionProfile( Player( 999999 ), "Joining player one" );
		for ( var n = 1; n < SuperuserEvasionProfile.MaximumNames; n++ ) player.AddName( $"Earlier name number {n}" );
		for ( var n = 0; n < SuperuserEvasionProfile.MaximumFriends; n++ ) player.AddFriend( Player( 300000 + n ) );
		player.Identify( Player( 400000 ), "shared-token", "ip-joining", "subnet-joining" );
		return new SuperuserEvasionAtCapState { Check = new SuperuserEvasionCheck( player, banned, new SuperuserEvasionSettings(), false, Now ) };
	}

	public static bool Step( SuperuserEvasionAtCapState state )
	{
		state.Frames++;
		return state.Check.Step();
	}

	public static List<string> Run( SuperuserEvasionAtCapState state )
	{
		var failures = new List<string>();
		var result = state.Check.Result;
		if ( result is null || result.BannedSteamId != Player( 0 ) ) failures.Add( "EvasionAtCap: the oldest ban's shared token wasn't found." );
		if ( state.Frames > 60 ) failures.Add( $"EvasionAtCap: {state.Frames} frames for one join." );
		return failures;
	}

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Require( string problem )
	{
		if ( problem is not null ) throw new Exception( problem );
	}
}
