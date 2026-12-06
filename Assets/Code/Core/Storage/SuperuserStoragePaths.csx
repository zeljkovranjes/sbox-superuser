/// <summary>Where Superuser keeps its files in FileSystem.Data.</summary>
public static class SuperuserStoragePaths
{
	public const string Root = "superuser";

	/// <summary>Hand-editable owner list (one copy).</summary>
	public const string Owners = "superuser/owners.json";

	/// <summary>The day's audit file: superuser/audit/2026-12-05.json (UTC day).</summary>
	public static string AuditDay( long utcSeconds ) => $"{Root}/audit/{SuperuserUtc.Day( utcSeconds )}.json";

	/// <summary>The day's chat log: superuser/chat/2026-12-05.json (UTC day).</summary>
	public static string ChatDay( long utcSeconds ) => $"{Root}/chat/{SuperuserUtc.Day( utcSeconds )}.json";
}
