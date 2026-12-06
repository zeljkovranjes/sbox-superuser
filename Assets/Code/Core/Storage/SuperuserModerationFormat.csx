/// <summary>
/// The moderation file's data (kind "moderation", schema 1): {"records":[{"id","kind","target","actor","reason",
/// "template","points","created","expires","revoked","revokedBy","revokeReason"}]}, oldest first. Times are UTC Unix
/// seconds, so an expiry reads back exactly as it was made. Reading throws an Exception naming the bad record.
/// </summary>
public static class SuperuserModerationFormat
{
	public const string Kind = "moderation";
	public const int Schema = 1;
	const string Fields = "id,kind,target,actor,reason,template,points,created,expires,revoked,revokedBy,revokeReason";

	public static JsonObject Write( SuperuserModerationLedger ledger )
	{
		var records = new JsonArray();
		foreach ( var record in ledger.All() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( record.Id );
			json["kind"] = JsonValue.Create( KindName( record.Kind ) );
			json["target"] = JsonValue.Create( record.Target );
			json["actor"] = JsonValue.Create( record.Actor );
			json["reason"] = JsonValue.Create( record.Reason );
			json["template"] = JsonValue.Create( record.Template );
			json["points"] = JsonValue.Create( record.Points );
			json["created"] = JsonValue.Create( record.Created );
			json["expires"] = JsonValue.Create( record.Expires );
			json["revoked"] = JsonValue.Create( record.Revoked );
			json["revokedBy"] = JsonValue.Create( record.RevokedBy );
			json["revokeReason"] = JsonValue.Create( record.RevokeReason );
			records.Add( json );
		}

		var data = new JsonObject();
		data["records"] = records;
		return data;
	}

	public static SuperuserModerationLedger Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "records", "moderation" );
		var records = SuperuserJson.Array( data, "records", SuperuserModerationLedger.MaximumRecords, "moderation" );
		var ledger = new SuperuserModerationLedger();
		var textLength = SuperuserModerationRecord.MaximumReasonLength;
		for ( var i = 0; i < records.Count; i++ )
		{
			var where = $"moderation record {i + 1}";
			var json = SuperuserJson.Item( records, i, where );
			SuperuserJson.Fields( json, Fields, where );
			var record = new SuperuserModerationRecord( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ),
				KindOf( SuperuserJson.Text( json, "kind", textLength, where ), where ),
				SuperuserJson.Text( json, "target", textLength, where ), SuperuserJson.Text( json, "actor", textLength, where ),
				SuperuserJson.Text( json, "reason", textLength, where ),
				SuperuserJson.Long( json, "created", where ), SuperuserJson.Long( json, "expires", where ) );

			var points = SuperuserJson.Long( json, "points", where );
			if ( points < 0 || points > SuperuserModerationRecord.MaximumPoints ) throw new Exception( $"{where}: points must be 0-{SuperuserModerationRecord.MaximumPoints}." );
			record.Classify( SuperuserJson.Text( json, "template", SuperuserKey.MaximumLength, where ), (int)points );

			var revoked = SuperuserJson.Long( json, "revoked", where );
			if ( revoked != 0 )
				record.Revoke( SuperuserJson.Text( json, "revokedBy", textLength, where ), SuperuserJson.Text( json, "revokeReason", textLength, where ), revoked );

			var problem = ledger.Restore( record );
			if ( problem is not null ) throw new Exception( problem );
		}

		return ledger;
	}

	public static string KindName( SuperuserModerationKind kind )
	{
		switch ( kind )
		{
			case SuperuserModerationKind.Ban: return "ban";
			case SuperuserModerationKind.TextMute: return "mute";
			case SuperuserModerationKind.VoiceGag: return "gag";
			case SuperuserModerationKind.Warn: return "warn";
			case SuperuserModerationKind.Note: return "note";
		}

		return "kick";
	}

	static SuperuserModerationKind KindOf( string name, string where )
	{
		switch ( name )
		{
			case "ban": return SuperuserModerationKind.Ban;
			case "mute": return SuperuserModerationKind.TextMute;
			case "gag": return SuperuserModerationKind.VoiceGag;
			case "warn": return SuperuserModerationKind.Warn;
			case "note": return SuperuserModerationKind.Note;
			case "kick": return SuperuserModerationKind.Kick;
		}

		throw new Exception( $"{where}: unknown kind '{name}'." );
	}
}
