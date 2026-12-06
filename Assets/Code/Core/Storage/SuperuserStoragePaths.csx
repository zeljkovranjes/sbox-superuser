/// <summary>Where Superuser keeps its files in FileSystem.Data.</summary>
public static class SuperuserStoragePaths
{
	public const string Root = "superuser";

	/// <summary>Hand-editable owner list (one copy).</summary>
	public const string Owners = "superuser/owners.json";

	/// <summary>Part <c>part</c> of the day's audit log (UTC day): superuser/audit/2026-12-05.json, then 2026-12-05.1.json, ...</summary>
	public static string AuditDay( long utcSeconds, int part ) => DayFile( "audit", utcSeconds, part );

	/// <summary>Part <c>part</c> of the day's chat log: superuser/chat/2026-12-05.json, then 2026-12-05.1.json, ...</summary>
	public static string ChatDay( long utcSeconds, int part ) => DayFile( "chat", utcSeconds, part );

	static string DayFile( string folder, long utcSeconds, int part )
	{
		if ( part < 0 || part >= SuperuserAuditFormat.MaximumPartsPerDay ) throw new Exception( $"A day has parts 0-{SuperuserAuditFormat.MaximumPartsPerDay - 1}." );
		var suffix = part == 0 ? "" : "." + part;
		return $"{Root}/{folder}/{SuperuserUtc.Day( utcSeconds )}{suffix}.json";
	}
}
