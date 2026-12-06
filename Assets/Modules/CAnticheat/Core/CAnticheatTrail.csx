/// <summary>
/// One player's last moments, for evidence: rings of samples (time in seconds, position, aim pitch and yaw) and of
/// shot claims (time, who was hit, distance, damage). Fixed size, made once per player; old entries are overwritten.
/// </summary>
public sealed class CAnticheatTrail
{
	public const int MostSamples = 160;
	public const int MostShots = 64;

	double[] _times = new double[MostSamples];
	float[] _x = new float[MostSamples];
	float[] _y = new float[MostSamples];
	float[] _z = new float[MostSamples];
	float[] _pitch = new float[MostSamples];
	float[] _yaw = new float[MostSamples];
	int _next;
	int _count;
	double[] _shotTimes = new double[MostShots];
	string[] _shotTargets = new string[MostShots];
	float[] _shotDistances = new float[MostShots];
	float[] _shotDamage = new float[MostShots];
	int _shotNext;
	int _shotCount;

	/// <summary>When the last sample was taken (seconds); negative before the first.</summary>
	public double SampledAt { get; private set; } = -1;

	public void Sample( double time, float x, float y, float z, float pitch, float yaw )
	{
		_times[_next] = time;
		_x[_next] = x;
		_y[_next] = y;
		_z[_next] = z;
		_pitch[_next] = pitch;
		_yaw[_next] = yaw;
		_next = (_next + 1) % MostSamples;
		if ( _count < MostSamples ) _count++;
		SampledAt = time;
	}

	public void Shot( double time, string target, float distance, float damage )
	{
		_shotTimes[_shotNext] = time;
		_shotTargets[_shotNext] = target ?? "";
		_shotDistances[_shotNext] = distance;
		_shotDamage[_shotNext] = damage;
		_shotNext = (_shotNext + 1) % MostShots;
		if ( _shotCount < MostShots ) _shotCount++;
	}

	/// <summary>
	/// The last <paramref name="seconds"/> before <paramref name="now"/>, oldest first, times relative to now:
	/// {"seconds","samples":[[t,x,y,z,pitch,yaw],…],"shots":[[t,target,distance,damage],…]}.
	/// </summary>
	public JsonObject Bundle( double now, double seconds )
	{
		var samples = new JsonArray();
		for ( int i = 0; i < _count; i++ )
		{
			var at = (_next - _count + i + MostSamples) % MostSamples;
			var ago = _times[at] - now;
			if ( ago < -seconds ) continue;
			var row = new JsonArray();
			row.Add( JsonValue.Create( Round( ago, 100.0 ) ) );
			row.Add( JsonValue.Create( Round( _x[at], 10.0 ) ) );
			row.Add( JsonValue.Create( Round( _y[at], 10.0 ) ) );
			row.Add( JsonValue.Create( Round( _z[at], 10.0 ) ) );
			row.Add( JsonValue.Create( Round( _pitch[at], 10.0 ) ) );
			row.Add( JsonValue.Create( Round( _yaw[at], 10.0 ) ) );
			samples.Add( row );
		}

		var shots = new JsonArray();
		for ( int i = 0; i < _shotCount; i++ )
		{
			var at = (_shotNext - _shotCount + i + MostShots) % MostShots;
			var ago = _shotTimes[at] - now;
			if ( ago < -seconds ) continue;
			var row = new JsonArray();
			row.Add( JsonValue.Create( Round( ago, 100.0 ) ) );
			row.Add( JsonValue.Create( _shotTargets[at] ) );
			row.Add( JsonValue.Create( Round( _shotDistances[at], 10.0 ) ) );
			row.Add( JsonValue.Create( Round( _shotDamage[at], 10.0 ) ) );
			shots.Add( row );
		}

		var bundle = new JsonObject();
		bundle["seconds"] = JsonValue.Create( seconds );
		bundle["samples"] = samples;
		bundle["shots"] = shots;
		return bundle;
	}

	static double Round( double value, double scale ) => Math.Round( value * scale ) / scale;
}
