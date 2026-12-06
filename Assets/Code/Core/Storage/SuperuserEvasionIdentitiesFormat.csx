/// <summary>
/// The ban-evasion identities file's data (kind "evasion-identities", schema 1): {"salt":"<32 hex>","accounts":[
/// {"steamId","lastSeen","pinned","names":[],"tokens":[],"ips":[],"subnets":[],"familyOwners":[],"links":[]}]}.
/// Tokens and IP and subnet hashes are 32 lowercase hex digits (<see cref="SuperuserNetworkHash"/>); no address is
/// stored. Read across frames with <see cref="SuperuserEvasionIdentitiesReader"/>.
/// </summary>
public static class SuperuserEvasionIdentitiesFormat
{
	public const string Kind = "evasion-identities";
	public const int Schema = 1;
	const string Fields = "steamId,lastSeen,pinned,names,tokens,ips,subnets,familyOwners,links";

	public static JsonObject Write( SuperuserEvasionIdentities identities )
	{
		var accounts = new JsonArray();
		foreach ( var identity in identities.All() )
		{
			var json = new JsonObject();
			json["steamId"] = JsonValue.Create( identity.SteamId );
			json["lastSeen"] = JsonValue.Create( identity.LastSeen );
			json["pinned"] = JsonValue.Create( identity.Pinned ? 1 : 0 );
			json["names"] = SuperuserJson.TextArray( identity.Names() );
			json["tokens"] = SuperuserJson.TextArray( identity.Tokens() );
			json["ips"] = SuperuserJson.TextArray( identity.Ips() );
			json["subnets"] = SuperuserJson.TextArray( identity.Subnets() );
			json["familyOwners"] = SuperuserJson.TextArray( identity.FamilyOwners() );
			json["links"] = SuperuserJson.TextArray( identity.Links() );
			accounts.Add( json );
		}

		var data = new JsonObject();
		data["salt"] = JsonValue.Create( identities.Salt );
		data["accounts"] = accounts;
		return data;
	}

	/// <summary>Reads one account of the file; throws naming the bad field. Values past a list's cap are refused.</summary>
	public static SuperuserEvasionIdentity ReadIdentity( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, Fields, where );
		var steamId = SuperuserJson.Text( json, "steamId", SuperuserKey.MaximumLength, where );
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"{where}: '{steamId}' isn't a valid Steam ID." );
		var identity = new SuperuserEvasionIdentity( steamId );
		var lastSeen = SuperuserJson.Long( json, "lastSeen", where );
		if ( lastSeen < 0 || lastSeen > SuperuserUtc.MaximumSeconds ) throw new Exception( $"{where}: lastSeen is out of range." );
		identity.Seen( lastSeen );
		var pinned = SuperuserJson.Long( json, "pinned", where );
		if ( pinned != 0 && pinned != 1 ) throw new Exception( $"{where}: pinned must be 0 or 1." );
		identity.Pin( pinned == 1 );

		var length = SuperuserEvasionIdentity.MaximumNameLength;
		foreach ( var name in SuperuserJson.Texts( json, "names", SuperuserEvasionIdentity.MaximumNames, length, where ) ) identity.AddName( name );
		foreach ( var value in Hashes( json, "tokens", where ) ) identity.AddToken( value );
		foreach ( var value in Hashes( json, "ips", where ) ) identity.AddIp( value );
		foreach ( var value in Hashes( json, "subnets", where ) ) identity.AddSubnet( value );
		foreach ( var id in Ids( json, "familyOwners", SuperuserEvasionIdentity.MaximumFamilyOwners, where ) ) identity.AddFamilyOwner( id );
		foreach ( var id in Ids( json, "links", SuperuserEvasionIdentity.MaximumLinks, where ) ) identity.AddLink( id );
		return identity;
	}

	static List<string> Hashes( JsonObject json, string name, string where )
	{
		var values = SuperuserJson.Texts( json, name, SuperuserEvasionIdentity.MaximumSeen, SuperuserNetworkHash.HexLength, where );
		foreach ( var value in values )
			if ( !SuperuserNetworkHash.IsHex( value ) ) throw new Exception( $"{where}: '{name}' holds something other than 32 hex digits." );
		return values;
	}

	static List<string> Ids( JsonObject json, string name, int maximum, string where )
	{
		var values = SuperuserJson.Texts( json, name, maximum, SuperuserKey.MaximumLength, where );
		foreach ( var value in values )
			if ( !SuperuserSteamId.IsValid( value ) ) throw new Exception( $"{where}: '{name}' holds '{value}', not a Steam ID." );
		return values;
	}
}
