/// <summary>
/// Every online player's trail (<see cref="CAnticheatTrail"/>), by Steam ID: sampled a few times a second, shot claims
/// added as they happen, cut into a bundle when a check flags the player, and forgotten when they leave. At most
/// <see cref="MostPlayers"/> trails.
/// </summary>
public sealed class CAnticheatEvidence
{
	public const int MostPlayers = 256;

	/// <summary>Seconds of the past a bundle holds.</summary>
	public const double Seconds = 30;

	Dictionary<string, CAnticheatTrail> _trails = new Dictionary<string, CAnticheatTrail>();

	/// <summary>The player's trail, made the first time; null when there are already as many as allowed.</summary>
	public CAnticheatTrail Trail( string steamId )
	{
		if ( steamId is null ) return null;
		if ( _trails.ContainsKey( steamId ) ) return _trails[steamId];
		if ( _trails.Count >= MostPlayers ) return null;
		var trail = new CAnticheatTrail();
		_trails[steamId] = trail;
		return trail;
	}

	public void Forget( string steamId )
	{
		if ( steamId is not null ) _trails.Remove( steamId );
	}

	/// <summary>
	/// The bundle for a flag at <paramref name="now"/>: the player's last <see cref="Seconds"/> plus what the check saw
	/// (<paramref name="detail"/>, plain words) and when (<paramref name="at"/>, UTC Unix seconds), as JSON text.
	/// </summary>
	public string Bundle( string steamId, double now, long at, string check, string detail )
	{
		var trail = steamId is null || !_trails.ContainsKey( steamId ) ? new CAnticheatTrail() : _trails[steamId];
		var bundle = trail.Bundle( now, Seconds );
		bundle["at"] = JsonValue.Create( at );
		bundle["check"] = JsonValue.Create( check ?? "" );
		bundle["detail"] = JsonValue.Create( detail ?? "" );
		return bundle.ToJsonString();
	}
}
