/// <summary>
/// An audit day file's data (kind "audit", schema 1; superuser/audit/2026-12-05.json, one per UTC day):
/// {"day":"2026-12-05","entries":[{"id","stage","time","actor","actorName","command","arguments","targets","outcome","message"}]}.
/// Entries are only ever appended; each must fall on the file's day.
/// </summary>
public static class SuperuserAuditFormat
{
	public const string Kind = "audit";
	public const int Schema = 1;
	public const int MaximumEntriesPerDay = 20000;
	const string Fields = "id,stage,time,actor,actorName,command,arguments,targets,outcome,message";

	public static JsonObject Write( string day, List<SuperuserAuditEntry> entries )
	{
		var array = new JsonArray();
		foreach ( var entry in entries )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( entry.Id );
			json["stage"] = JsonValue.Create( entry.Stage == SuperuserAuditStage.Intent ? "intent" : "outcome" );
			json["time"] = JsonValue.Create( entry.Time );
			json["actor"] = JsonValue.Create( entry.Actor );
			json["actorName"] = JsonValue.Create( entry.ActorName );
			json["command"] = JsonValue.Create( entry.Command );
			json["arguments"] = JsonValue.Create( entry.Arguments );
			json["targets"] = SuperuserJson.TextArray( entry.Targets );
			json["outcome"] = JsonValue.Create( entry.Outcome );
			json["message"] = JsonValue.Create( entry.Message );
			array.Add( json );
		}

		var data = new JsonObject();
		data["day"] = JsonValue.Create( day );
		data["entries"] = array;
		return data;
	}

	/// <summary>Reads a day file's entries; throws when the day isn't <c>day</c> or an entry is malformed.</summary>
	public static List<SuperuserAuditEntry> Read( JsonObject data, string day )
	{
		SuperuserJson.Fields( data, "day,entries", "audit" );
		var found = SuperuserJson.Text( data, "day", SuperuserKey.MaximumLength, "audit" );
		if ( found != day ) throw new Exception( $"audit: the file says {found}, its name says {day}." );

		var array = SuperuserJson.Array( data, "entries", MaximumEntriesPerDay, "audit" );
		var entries = new List<SuperuserAuditEntry>();
		var length = SuperuserAuditEntry.MaximumArgumentsLength;
		for ( var i = 0; i < array.Count; i++ )
		{
			var where = $"audit entry {i + 1}";
			var json = SuperuserJson.Item( array, i, where );
			SuperuserJson.Fields( json, Fields, where );
			var stage = SuperuserJson.Text( json, "stage", length, where );
			if ( stage != "intent" && stage != "outcome" ) throw new Exception( $"{where}: unknown stage '{stage}'." );
			var entry = new SuperuserAuditEntry( SuperuserJson.Text( json, "id", length, where ),
				stage == "intent" ? SuperuserAuditStage.Intent : SuperuserAuditStage.Outcome, SuperuserJson.Long( json, "time", where ),
				SuperuserJson.Text( json, "actor", length, where ), SuperuserJson.Text( json, "actorName", length, where ),
				SuperuserJson.Text( json, "command", length, where ), SuperuserJson.Text( json, "arguments", length, where ),
				SuperuserJson.Texts( json, "targets", SuperuserAuditEntry.MaximumTargets, length, where ),
				SuperuserJson.Text( json, "outcome", length, where ), SuperuserJson.Text( json, "message", length, where ) );

			var problem = entry.Problem();
			if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
			if ( SuperuserUtc.Day( entry.Time ) != day ) throw new Exception( $"{where}: its time isn't on {day}." );
			entries.Add( entry );
		}

		return entries;
	}
}
