/// <summary>
/// Every online player's history (<see cref="CAnticheatHistory"/>), by Steam ID: recorded each host frame, fires added
/// as they happen, cut into a bundle when a check flags the player, and forgotten when they leave. At most
/// <see cref="MostPlayers"/> histories.
/// </summary>
public sealed class CAnticheatEvidence
{
	public const int MostPlayers = 256;

	/// <summary>Seconds of the past a bundle's trail holds.</summary>
	public const double Seconds = 30;

	/// <summary>Seconds of every-frame ticks a bundle holds.</summary>
	public const double TickSeconds = 2;

	Dictionary<string, CAnticheatHistory> _histories = new Dictionary<string, CAnticheatHistory>();

	/// <summary>The player's history, made the first time; null when there are already as many as allowed.</summary>
	public CAnticheatHistory History( string steamId )
	{
		if ( steamId is null ) return null;
		if ( _histories.ContainsKey( steamId ) ) return _histories[steamId];
		if ( _histories.Count >= MostPlayers ) return null;
		var history = new CAnticheatHistory();
		_histories[steamId] = history;
		return history;
	}

	/// <summary>The player's history, or null when none was recorded.</summary>
	public CAnticheatHistory Find( string steamId ) => steamId is not null && _histories.ContainsKey( steamId ) ? _histories[steamId] : null;

	public void Forget( string steamId )
	{
		if ( steamId is not null ) _histories.Remove( steamId );
	}

	/// <summary>
	/// The bundle for a flag at <paramref name="now"/>: the player's last <see cref="Seconds"/> (trail and claimed hits),
	/// the last <see cref="TickSeconds"/> frame by frame, what the check saw (<paramref name="detail"/>, plain words), its
	/// figures (<paramref name="facts"/>, a JSON object's text or ""), and when (<paramref name="at"/>, UTC Unix seconds), as JSON text.
	/// </summary>
	public string Bundle( string steamId, double now, long at, string check, string detail, string facts )
	{
		var history = Find( steamId ) ?? new CAnticheatHistory();
		var bundle = history.Bundle( now, Seconds );
		bundle["window"] = history.Window( now - TickSeconds, now );
		bundle["at"] = JsonValue.Create( at );
		bundle["check"] = JsonValue.Create( check ?? "" );
		bundle["detail"] = JsonValue.Create( detail ?? "" );
		bundle["facts"] = Facts( facts );
		return bundle.ToJsonString();
	}

	static JsonObject Facts( string facts )
	{
		if ( string.IsNullOrEmpty( facts ) ) return new JsonObject();
		try
		{
			return JsonNode.Parse( facts ) as JsonObject ?? new JsonObject();
		}
		catch ( Exception )
		{
			return new JsonObject();
		}
	}
}
