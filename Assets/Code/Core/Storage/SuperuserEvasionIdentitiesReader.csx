/// <summary>Reads the ban-evasion identities file's data across frames (see <see cref="SuperuserStepReader"/>).</summary>
public sealed class SuperuserEvasionIdentitiesReader : SuperuserStepReader
{
	// An account checks up to about 50 values and normalizes up to 8 names: eight units
	const int UnitsPerAccount = 8;

	JsonArray _accounts;

	/// <summary>The identities; complete once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserEvasionIdentities Identities { get; private set; }

	public SuperuserEvasionIdentitiesReader( JsonObject data )
	{
		try
		{
			SuperuserJson.Fields( data, "salt,accounts", "evasion identities" );
			var salt = SuperuserJson.Text( data, "salt", SuperuserNetworkHash.HexLength, "evasion identities" );
			if ( !SuperuserNetworkHash.IsHex( salt ) ) throw new Exception( "evasion identities: the salt must be 32 lowercase hex digits." );
			Identities = new SuperuserEvasionIdentities( salt );
			_accounts = SuperuserJson.Array( data, "accounts", SuperuserEvasionIdentities.MaximumAccounts, "evasion identities" );
			Begin( _accounts.Count );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		var where = $"evasion identity {index + 1}";
		var problem = Identities.Restore( SuperuserEvasionIdentitiesFormat.ReadIdentity( SuperuserJson.Item( _accounts, index, where ), where ) );
		if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
		return UnitsPerAccount;
	}
}
