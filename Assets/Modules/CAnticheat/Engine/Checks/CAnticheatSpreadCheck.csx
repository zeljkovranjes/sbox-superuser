/// <summary>
/// No spread: every gun scatters its bullets in a cone, and a player's machine rolls that scatter itself before it
/// claims a hit. A shotgun whose pellets all fly the same line, or a spray of single bullets that never wanders off a
/// smooth line, had its scatter removed. Statistical: it flags for review and never stops a single shot.
/// </summary>
public sealed class CAnticheatSpreadCheck : CAnticheatCheck
{
	const int MostTracks = 512;
	// Guns whose cone (degrees, settled plus bloom) is narrower than this have too little scatter to judge
	const double LeastCone = 0.5;

	Dictionary<string, CAnticheatShotTrack> _tracks = new Dictionary<string, CAnticheatShotTrack>();
	Dictionary<string, BaseCombatWeapon> _weapons = new Dictionary<string, BaseCombatWeapon>();
	Dictionary<string, Connection> _shooters = new Dictionary<string, Connection>();
	Dictionary<string, double> _judgedAt = new Dictionary<string, double>();
	Dictionary<string, int> _tight = new Dictionary<string, int>();
	List<string> _keys = new List<string>();
	int _cursor;

	public override string Id() => "spread";
	public override string Title() => "No spread";
	public override string Description() => "Hits that show the gun's scatter was removed: shotgun pellets all on one line, or sprays that never wander.";
	public override string Blind() => "Single shots, short bursts, misses (only hits are claimed), guns with almost no scatter, and a cheat that keeps a little scatter.";
	public override string Actions() => "log,kick,ban";
	public override string DefaultAction() => "log";
	public override bool StartsOn() => false;

	public override void Define()
	{
		Setting( "volley.width", "number", "Tightest volley (degrees)", "A shotgun volley whose pellets all fall within this angle of each other counts as scatter-free.", 0.001, 2, "0.02", "0.05", "0.1", false );
		Setting( "volleys", "integer", "Scatter-free volleys", "Volleys in a row that must be scatter-free before a flag.", 1, 20, "3", "2", "2", false );
		Setting( "wander", "number", "Least spray wander (degrees)", "A spray whose hits wander less than this from a smooth line counts as scatter-free.", 0.001, 2, "0.03", "0.06", "0.1", false );
		Setting( "hits", "integer", "Spray hits judged", "Single-bullet hits in one spray needed before it is judged.", 6, 64, "24", "16", "12", true );
	}

	public override void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		var info = e.DamageInfo;
		if ( info is null || e.Cancelled || info.IsExplosion || info.Weapon is null || !info.Weapon.IsValid() ) return;
		if ( info.Tags is not null && info.Tags.Has( "melee" ) ) return;
		var weapon = info.Weapon.GetComponent<BaseCombatWeapon>( true );
		var shooter = weapon is null ? null : weapon.Network.Owner;
		if ( shooter is null || shooter.IsHost || !WeaponJudged( info.Weapon ) || !Watching( shooter ) ) return;
		var key = shooter.Id.ToString() + "|" + weapon.GameObject.Id.ToString();
		if ( !_tracks.ContainsKey( key ) )
		{
			if ( _tracks.Count >= MostTracks ) return;
			_tracks[key] = new CAnticheatShotTrack();
			_weapons[key] = weapon;
			_shooters[key] = shooter;
			_judgedAt[key] = -1;
			_tight[key] = 0;
			_keys.Add( key );
		}

		var angles = Rotation.LookAt( (info.Position - info.Origin).Normal ).Angles();
		_tracks[key].Hit( RealTime.Now, angles.yaw, angles.pitch );
	}

	// Judges each claim once its frame is over (all its pellets are in), a few tracks a tick
	public override void OnTick( int budget )
	{
		var now = RealTime.Now;
		for ( int n = 0; n < budget && _keys.Count > 0; n++ )
		{
			_cursor = (_cursor + 1) % _keys.Count;
			var key = _keys[_cursor];
			var track = _tracks[key];
			if ( track.LastAt <= _judgedAt[key] || track.LastAt >= now ) continue;
			_judgedAt[key] = track.LastAt;
			var weapon = _weapons[key];
			if ( weapon is null || !weapon.IsValid() ) continue;
			Judge( key, track, weapon, _shooters[key] );
		}
	}

	void Judge( string key, CAnticheatShotTrack track, BaseCombatWeapon weapon, Connection shooter )
	{
		var config = weapon.Ballistics;
		var cone = config.SpreadBase.x + config.SpreadGrowth.x;
		if ( cone < LeastCone ) return;
		var facts = new CAnticheatFacts();
		facts.Text( "weapon", weapon.GameObject.Name );
		facts.Add( "gun's cone (degrees)", Math.Round( cone * 100.0 ) / 100.0 );
		if ( config.Pellets >= 3 )
		{
			track.Volley();
			if ( track.VolleyPellets < 3 ) return;
			var tight = track.VolleyWidth < Number( "volley.width" );
			_tight[key] = tight ? _tight[key] + 1 : 0;
			if ( _tight[key] < (int)Number( "volleys" ) ) return;
			facts.Add( "pellets in the volley", track.VolleyPellets );
			facts.Add( "widest gap (degrees)", Math.Round( track.VolleyWidth * 10000.0 ) / 10000.0 );
			facts.Add( "scatter-free volleys in a row", _tight[key] );
			FlagWith( shooter, $"{_tight[key]} shotgun volleys in a row with every pellet on one line (within {Math.Round( track.VolleyWidth, 4 )} degrees)", facts.Json() );
			_tight[key] = 0;
			return;
		}

		var gap = Math.Max( weapon.PrimaryDelay * 3.0, 0.35 );
		var wander = track.SprayJitter( gap );
		if ( track.SprayHits < (int)Number( "hits" ) || wander < 0 || wander >= Number( "wander" ) ) return;
		facts.Add( "hits in the spray", track.SprayHits );
		facts.Add( "wander (degrees)", Math.Round( wander * 10000.0 ) / 10000.0 );
		facts.Add( "least honest wander (degrees)", Number( "wander" ) );
		FlagWith( shooter, $"a spray of {track.SprayHits} hits that never left a smooth line (wander {Math.Round( wander, 4 )} degrees)", facts.Json() );
	}

	public override void OnLeave( Connection player )
	{
		var prefix = player.Id.ToString() + "|";
		for ( int i = _keys.Count - 1; i >= 0; i-- )
		{
			var key = _keys[i];
			if ( !key.StartsWith( prefix ) ) continue;
			_tracks.Remove( key );
			_weapons.Remove( key );
			_shooters.Remove( key );
			_judgedAt.Remove( key );
			_tight.Remove( key );
			_keys.RemoveAt( i );
		}

		_cursor = 0;
	}
}
