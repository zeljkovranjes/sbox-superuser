/// <summary>
/// The moderation file's data (kind "moderation", schema 2): {"records":[{"id","kind","target","actor","reason",
/// "template","points","created","expires","revoked","revokedBy","revokeReason"}],"tallies":[{"target","template",
/// "points","created"}]}, oldest first. Schema 1 had no tallies. An archive file holds {"records":[…]} only. Times are
/// UTC Unix seconds, so an expiry reads back exactly as it was made. Reading throws an Exception naming the bad record.
/// </summary>
public static class SuperuserModerationFormat
{
	public const string Kind = "moderation";
	public const int Schema = 2;
	const string Fields = "id,kind,target,actor,reason,template,points,created,expires,revoked,revokedBy,revokeReason";
	const string TallyFields = "target,template,points,created";

	/// <summary>The ledger's file: its records and the tallies of pruned records that still count.</summary>
	public static JsonObject Write( SuperuserModerationLedger ledger )
	{
		var data = WriteRecords( ledger.All() );
		data["tallies"] = WriteTallies( ledger.Tallies() );
		return data;
	}

	/// <summary>
	/// The ledger's file with its records left to <see cref="SuperuserStagedText"/>: the tallies, then the records as
	/// the last field (the file reads the same in either order).
	/// </summary>
	public static JsonObject Outline( List<SuperuserModerationTally> tallies )
	{
		var data = new JsonObject();
		data["tallies"] = WriteTallies( tallies );
		data["records"] = JsonValue.Create( SuperuserStagedText.Marker );
		return data;
	}

	/// <summary>An archive file with its records left to <see cref="SuperuserStagedText"/>.</summary>
	public static JsonObject ArchiveOutline()
	{
		var data = new JsonObject();
		data["records"] = JsonValue.Create( SuperuserStagedText.Marker );
		return data;
	}

	/// <summary>An archive file: just these records (<see cref="SuperuserModerationLedger.PendingPruned"/>).</summary>
	public static JsonObject WriteRecords( List<SuperuserModerationRecord> list )
	{
		var records = new JsonArray();
		foreach ( var record in list ) records.Add( WriteRecord( record ) );
		var data = new JsonObject();
		data["records"] = records;
		return data;
	}

	/// <summary>One record as the file holds it, for <see cref="SuperuserStagedText"/>.</summary>
	public static string RecordText( SuperuserModerationRecord record ) => WriteRecord( record ).ToJsonString();

	static JsonObject WriteRecord( SuperuserModerationRecord record )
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
		return json;
	}

	static JsonArray WriteTallies( List<SuperuserModerationTally> list )
	{
		var tallies = new JsonArray();
		foreach ( var tally in list )
		{
			var json = new JsonObject();
			json["target"] = JsonValue.Create( tally.Target );
			json["template"] = JsonValue.Create( tally.Template );
			json["points"] = JsonValue.Create( tally.Points );
			json["created"] = JsonValue.Create( tally.Created );
			tallies.Add( json );
		}

		return tallies;
	}

	/// <summary>Reads one record of the file (see <see cref="SuperuserModerationReader"/>); throws naming the bad field.</summary>
	public static SuperuserModerationRecord ReadRecord( JsonObject json, string where )
	{
		var textLength = SuperuserModerationRecord.MaximumReasonLength;
		SuperuserJson.Fields( json, Fields, where );
		var record = new SuperuserModerationRecord( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ),
			KindOf( SuperuserJson.Text( json, "kind", textLength, where ), where ),
			SuperuserJson.Text( json, "target", textLength, where ), SuperuserJson.Text( json, "actor", textLength, where ),
			SuperuserJson.Text( json, "reason", textLength, where ),
			SuperuserJson.Long( json, "created", where ), SuperuserJson.Long( json, "expires", where ) );

		var points = SuperuserJson.Long( json, "points", where );
		if ( points < 0 || points > SuperuserModerationRecord.MaximumPoints ) throw new Exception( $"{where}: points must be 0-{SuperuserModerationRecord.MaximumPoints}." );
		var template = SuperuserJson.Text( json, "template", SuperuserKey.MaximumLength, where );
		var revoked = SuperuserJson.Long( json, "revoked", where );
		var revokedBy = SuperuserJson.Text( json, "revokedBy", textLength, where );
		var revokeReason = SuperuserJson.Text( json, "revokeReason", textLength, where );
		try
		{
			record.Classify( template, (int)points );
			if ( revoked != 0 ) record.Revoke( revokedBy, revokeReason, revoked );
		}
		catch ( Exception e )
		{
			throw new Exception( $"{where}: {e.Message}" );
		}

		return record;
	}

	/// <summary>Reads one tally of the ledger file; throws naming the bad field.</summary>
	public static SuperuserModerationTally ReadTally( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, TallyFields, where );
		var points = SuperuserJson.Long( json, "points", where );
		if ( points < 0 || points > SuperuserModerationRecord.MaximumPoints ) throw new Exception( $"{where}: points must be 0-{SuperuserModerationRecord.MaximumPoints}." );
		return new SuperuserModerationTally( SuperuserJson.Text( json, "target", SuperuserKey.MaximumLength, where ),
			SuperuserJson.Text( json, "template", SuperuserKey.MaximumLength, where ), (int)points, SuperuserJson.Long( json, "created", where ) );
	}

	public static string KindName( SuperuserModerationKind kind )
	{
		switch ( kind )
		{
			case SuperuserModerationKind.Ban: return "ban";
			case SuperuserModerationKind.VoiceGag: return "gag";
			case SuperuserModerationKind.Warn: return "warn";
			case SuperuserModerationKind.Note: return "note";
		}

		return "kick";
	}

	public static SuperuserModerationKind KindOf( string name, string where )
	{
		switch ( name )
		{
			case "ban": return SuperuserModerationKind.Ban;
			case "gag": return SuperuserModerationKind.VoiceGag;
			case "warn": return SuperuserModerationKind.Warn;
			case "note": return SuperuserModerationKind.Note;
			case "kick": return SuperuserModerationKind.Kick;
		}

		throw new Exception( $"{where}: unknown kind '{name}'." );
	}
}
