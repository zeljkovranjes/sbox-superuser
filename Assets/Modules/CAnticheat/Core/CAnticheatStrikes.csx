/// <summary>
/// Strikes per player (Steam ID): each flag adds its check's strikes, and they wear off by one every
/// <c>decayMinutes</c> (0: never) so an old slip doesn't count forever. Times are seconds on one clock that never goes
/// back. At most <see cref="MostPlayers"/> players; the one with the fewest strikes makes room.
/// </summary>
public sealed class CAnticheatStrikes
{
	public const int MostPlayers = 4096;

	Dictionary<string, double> _points = new Dictionary<string, double>();
	Dictionary<string, double> _at = new Dictionary<string, double>();

	/// <summary>The player's strikes at <paramref name="now"/>, after decay.</summary>
	public double Current( string steamId, double now, double decayMinutes )
	{
		if ( steamId is null || !_points.ContainsKey( steamId ) ) return 0;
		var points = _points[steamId];
		if ( decayMinutes <= 0 ) return points;
		var worn = Math.Max( 0.0, now - _at[steamId] ) / (decayMinutes * 60.0);
		return Math.Max( 0.0, points - worn );
	}

	/// <summary>Adds strikes (after decaying the old ones) and returns the new total.</summary>
	public double Add( string steamId, double points, double now, double decayMinutes )
	{
		if ( steamId is null ) return 0;
		var total = Current( steamId, now, decayMinutes ) + Math.Max( 0.0, points );
		if ( !_points.ContainsKey( steamId ) && _points.Count >= MostPlayers ) DropLeast( now, decayMinutes );
		_points[steamId] = total;
		_at[steamId] = now;
		return total;
	}

	/// <summary>Clears a player's strikes.</summary>
	public void Forgive( string steamId )
	{
		if ( steamId is null ) return;
		_points.Remove( steamId );
		_at.Remove( steamId );
	}

	public int Count => _points.Count;

	void DropLeast( double now, double decayMinutes )
	{
		string least = null;
		var lowest = double.MaxValue;
		foreach ( var id in _points.Keys )
		{
			var points = Current( id, now, decayMinutes );
			if ( points >= lowest ) continue;
			lowest = points;
			least = id;
		}

		if ( least is not null ) Forgive( least );
	}
}
