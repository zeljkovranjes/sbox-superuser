/// <summary>
/// No recoil, by statistics (review only). Each shot of a Sandbox gun kicks the view up by a small random pitch (the
/// weapon's own recoil setting), at once, on the shooter's machine; the view the host receives shows that kick as a
/// step at every shot, on top of the mouse. Over the player's sprays the step at the shots is measured (the pitch
/// change across each shot, less the view's own motion just before and after it, the shot times shifted by the view's
/// delay that shows the kick best) and compared with the weapon's kick. A cheat that removes the kick, or undoes it
/// in the same frame, leaves no step. Calibrated on the VM: see the pull request.
/// </summary>
public sealed class CAnticheatNoRecoilCheck : CAnticheatCheck
{
	// Shots of one weapon closer than this belong to one spray
	const double Gap = 0.2;
	const int LeastSpray = 4;
	const int MostSpray = 24;
	// The view's delay behind the shots is searched around the expected lag, a network update either side
	const int Shifts = 4;
	const double Settle = 0.4;
	const int MostFiresATick = 64;
	// Below a degree a shot the kick drowns in the aim's own wobble at 30 view updates a second (measured on a host:
	// honest and recoil-free sprays of the stock 0.1-0.5° guns overlap), so those guns are never judged
	const double LeastKick = 1;

	CAnticheatAimCursor _cursor = new CAnticheatAimCursor();
	CAnticheatAimPath _path = new CAnticheatAimPath();
	CAnticheatAimSight _sight = new CAnticheatAimSight();
	Dictionary<string, CAnticheatAimTally> _seen = new Dictionary<string, CAnticheatAimTally>();
	Dictionary<string, CAnticheatAimTally> _expected = new Dictionary<string, CAnticheatAimTally>();
	Dictionary<string, CAnticheatAimTally> _shots = new Dictionary<string, CAnticheatAimTally>();
	// The spray being gathered per player: its shot times, weapon and size
	Dictionary<string, double[]> _spray = new Dictionary<string, double[]>();
	Dictionary<string, string> _sprayWeapon = new Dictionary<string, string>();
	Dictionary<string, int> _sprayCount = new Dictionary<string, int>();

	public override string Id() => "norecoil";
	public override string Title() => "No recoil";
	public override string Description() => "Sprays where the view never kicks up at the shots as the gun makes it: recoil removed or undone by a cheat. For review: it never acts alone.";
	public override string Blind() => "Guns kicking under 1° a shot (every stock Sandbox gun that sprays, the automatics included: their kick is lost in the aim's own wobble at 30 view updates a second), single shots and short bursts, players in a seat or vehicle, and a cheat that only reduces the kick a little.";
	public override string Actions() => "log";
	public override bool StartsOn() => false;
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "shots", "integer", "Shots to judge", "Shots in sprays within the minutes below before the kick is judged.", 20, 400, "80", "60", "40", false );
		Setting( "share", "number", "Kick seen under (share)", "Flag when the view kicked up by less than this share of what the guns kick.", 0.05, 0.9, "0.2", "0.3", "0.4", false );
		Setting( "minutes", "integer", "Minutes counted", "How long a spray keeps counting.", 1, 120, "10", "10", "20", false );
	}

	public override void OnAttack( Connection player, BaseCombatWeapon weapon )
	{
		_sight.Remember( weapon );
	}

	public override void OnTick( int budget )
	{
		var now = RealTime.Now;
		_sight.Refresh( Game.ActiveScene, now );
		_sight.Round( Connection.All.Count, budget );
		var index = 0;
		foreach ( var player in Connection.All )
			if ( _sight.Picks( index++ ) ) Look( player, now );
		_sight.Next();
	}

	void Look( Connection player, double now )
	{
		if ( !Watching( player ) ) return;
		var history = History( player ) as CAnticheatHistory;
		var id = player.SteamId.ToString();
		if ( !_spray.ContainsKey( id ) ) _spray[id] = new double[MostSpray];
		var oldest = _cursor.Ready( history, id, now - CAnticheatAimSight.Lag - Settle );
		var seated = _sight.Seated( _sight.Controller( player ) );
		for ( int back = oldest; oldest >= 0 && back >= _cursor.Newest && oldest - back < MostFiresATick; back-- )
		{
			if ( history.FireHit( back ) ) continue;
			var weapon = history.FireWeapon( back );
			var at = history.FireTime( back );
			if ( Sprayed( id ) > 0 && (weapon != _sprayWeapon[id] || at - Last( id ) > Gap || Sprayed( id ) >= MostSpray) ) Close( player, id, history, now );
			if ( seated ) continue;
			_spray[id][Sprayed( id )] = at;
			_sprayWeapon[id] = weapon;
			_sprayCount[id] = Sprayed( id ) + 1;
		}

		// A spray ends when its gun has been quiet a while
		if ( Sprayed( id ) > 0 && now - CAnticheatAimSight.Lag - Settle - Last( id ) > Gap ) Close( player, id, history, now );
	}

	int Sprayed( string id ) => _sprayCount.ContainsKey( id ) ? _sprayCount[id] : 0;

	double Last( string id ) => _spray[id][Sprayed( id ) - 1];

	// Measures the gathered spray (when long enough, of a judged gun that kicks) and starts a new one
	void Close( Connection player, string id, CAnticheatHistory history, double now )
	{
		var count = Sprayed( id );
		var weapon = _sprayWeapon[id];
		_sprayCount[id] = 0;
		var kick = _sight.Kick( weapon );
		var gun = _sight.Weapon( weapon );
		if ( count < LeastSpray || kick < LeastKick || gun is null || !WeaponJudged( gun ) ) return;
		var times = _spray[id];
		var h = CAnticheatAimSight.Step;
		if ( !_path.Fill( history, times[0] - 3 * h, times[count - 1] + CAnticheatAimSight.Lag + (Shifts + 2) * h, h ) ) return;
		// The strongest upward step over the shifts tried (negative pitch is up)
		var best = 0.0;
		var used = 0;
		for ( int s = 0; s < Shifts; s++ )
		{
			var step = _path.Kick( times, count, CAnticheatAimSight.Lag + (s - 1) * h );
			if ( _path.Kicks < LeastSpray || -step <= best ) continue;
			best = -step;
			used = _path.Kicks;
		}

		if ( used == 0 ) return;
		Tally( _seen, id ).Add( now, best * used );
		Tally( _expected, id ).Add( now, kick * used );
		Tally( _shots, id ).Add( now, used );
		Judge( player, id, weapon, now );
	}

	void Judge( Connection player, string id, string weapon, double now )
	{
		var since = now - Number( "minutes" ) * 60;
		var shots = Tally( _shots, id ).Sum( since );
		var expected = Tally( _expected, id ).Sum( since );
		if ( shots < Number( "shots" ) || expected <= 0 ) return;
		var share = Tally( _seen, id ).Sum( since ) / expected;
		if ( share >= Number( "share" ) ) return;
		var reason = $"over {shots} shots in sprays in {Number( "minutes" )} min the view kicked up {Math.Round( Math.Max( share, 0 ) * 100 )}% of what the guns kick (flag under {Math.Round( Number( "share" ) * 100 )}%)";
		var facts = new CAnticheatFacts();
		facts.Add( "shots", shots );
		facts.Add( "kick seen per shot (degrees)", Math.Round( Tally( _seen, id ).Sum( since ) / shots, 3 ) );
		facts.Add( "kick expected per shot (degrees)", Math.Round( expected / shots, 3 ) );
		facts.Text( "last weapon", weapon );
		Note( player, reason, facts.Json() );
		Tally( _seen, id ).Clear();
		Tally( _expected, id ).Clear();
		Tally( _shots, id ).Clear();
	}

	static CAnticheatAimTally Tally( Dictionary<string, CAnticheatAimTally> kind, string id )
	{
		if ( !kind.ContainsKey( id ) ) kind[id] = new CAnticheatAimTally();
		return kind[id];
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		_cursor.Forget( id );
		_seen.Remove( id );
		_expected.Remove( id );
		_shots.Remove( id );
		_spray.Remove( id );
		_sprayWeapon.Remove( id );
		_sprayCount.Remove( id );
	}

	public override void OnStop()
	{
		_cursor.Clear();
		_seen.Clear();
		_expected.Clear();
		_shots.Clear();
		_spray.Clear();
		_sprayWeapon.Clear();
		_sprayCount.Clear();
	}
}
