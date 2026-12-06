/// <summary>
/// Ammo: a gun's magazine is the host's (the shooter's machine takes each round out and tells the host), but the shots
/// come from the shooter's machine. This check counts each shot of the guns statistics judge (Sandbox's own; addon guns
/// may spend ammo their own way) against the rounds the host's magazine gave up, so a game that fires without spending,
/// or fires an empty gun, is caught. Blocking refuses that gun's hits until its magazine is reloaded.
/// </summary>
public sealed class CAnticheatAmmoCheck : CAnticheatCheck
{
	const int MostGuns = 64;
	const double IdleSeconds = 30;

	List<BaseCombatWeapon> _guns = new List<BaseCombatWeapon>();
	List<Connection> _owners = new List<Connection>();
	List<CAnticheatAmmoLedger> _ledgers = new List<CAnticheatAmmoLedger>();
	List<double> _firedAt = new List<double>();
	List<bool> _blocked = new List<bool>();
	CAnticheatAmmoHook _hook;

	public override string Id() => "ammo";
	public override string Title() => "Ammo";
	public override string Description() => "Shots without the rounds for them: firing more than the magazine held, or with an empty magazine. Judges the guns statistics judge (Sandbox's own); blocking refuses that gun's hits until it is reloaded.";
	public override string Blind() => "Addon guns (they may spend ammo their own way), guns without a magazine, alternate fire such as grenades, and a few shots within the slack.";

	public override void Define()
	{
		Setting( "slack", "integer", "Shot slack", "Shots a gun may fire beyond the rounds its magazine gave up before a flag.", 0, 30, "4", "2", "1", false );
	}

	public override void OnTick( int budget )
	{
		if ( _hook is null || !_hook.IsValid() )
		{
			var home = Home();
			if ( home is null ) return;
			_hook = home.Components.Create<CAnticheatAmmoHook>();
			_hook.Flags = _hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		}

		_hook.Check = this;
		// Guns that stopped firing a while ago are let go of
		var now = RealTime.Now;
		for ( int i = _guns.Count - 1; i >= 0; i-- )
			if ( now - _firedAt[i] > IdleSeconds || _guns[i] is null || !_guns[i].IsValid() ) Drop( i );
	}

	public override void OnAttack( Connection player, BaseCombatWeapon weapon )
	{
		// A magazine the host hasn't filled yet reads -1: nothing to count against
		if ( weapon is null || !weapon.UsesAmmo || !weapon.UsesPrimaryClip || weapon.Clip1 < 0 || !WeaponJudged( weapon.GameObject ) || !Watching( player ) ) return;
		var i = Follow( weapon, player );
		if ( i < 0 ) return;
		var ledger = _ledgers[i];
		if ( ledger.Seen( weapon.Clip1 ) ) _blocked[i] = false;
		ledger.Shot();
		_firedAt[i] = RealTime.Now;
		if ( !ledger.Owes( (int)Number( "slack" ) ) ) return;
		var name = WeaponKey( weapon.GameObject );
		var facts = new CAnticheatFacts()
			.Text( "weapon", name )
			.Add( "shots", ledger.Shots )
			.Add( "rounds given up", ledger.Spent )
			.Add( "magazine now", ledger.Clip )
			.Add( "magazine size", weapon.ClipMaxSize );
		if ( FlagWith( player, $"fired {ledger.Shots} shots from the {name} while its magazine gave up {ledger.Spent} rounds", facts.Json() ) ) _blocked[i] = true;
	}

	/// <summary>Once a frame (<see cref="CAnticheatAmmoHook"/>): every followed magazine looked at.</summary>
	public void Poll()
	{
		for ( int i = 0; i < _guns.Count; i++ )
		{
			var gun = _guns[i];
			if ( gun is not null && gun.IsValid() && _ledgers[i].Seen( gun.Clip1 ) ) _blocked[i] = false;
		}
	}

	// A refused gun's hits don't land until it is reloaded
	public override void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( _guns.Count == 0 ) return;
		var info = e.DamageInfo;
		if ( info is null || info.Weapon is null || !info.Weapon.IsValid() ) return;
		var weapon = info.Weapon.GetComponent<BaseCombatWeapon>( true );
		for ( int i = 0; i < _guns.Count; i++ )
		{
			if ( _guns[i] != weapon ) continue;
			if ( _blocked[i] ) e.Cancelled = true;
			return;
		}
	}

	// The gun's place in the lists (a gun that changed hands starts again), or -1 when too many are followed
	int Follow( BaseCombatWeapon weapon, Connection player )
	{
		for ( int i = 0; i < _guns.Count; i++ )
		{
			if ( _guns[i] != weapon ) continue;
			if ( _owners[i].Id == player.Id ) return i;
			Drop( i );
			break;
		}

		if ( _guns.Count >= MostGuns ) return -1;
		_guns.Add( weapon );
		_owners.Add( player );
		_ledgers.Add( new CAnticheatAmmoLedger() );
		_firedAt.Add( RealTime.Now );
		_blocked.Add( false );
		return _guns.Count - 1;
	}

	void Drop( int i )
	{
		_guns.RemoveAt( i );
		_owners.RemoveAt( i );
		_ledgers.RemoveAt( i );
		_firedAt.RemoveAt( i );
		_blocked.RemoveAt( i );
	}

	public override void OnLeave( Connection player )
	{
		for ( int i = _guns.Count - 1; i >= 0; i-- )
			if ( _owners[i].Id == player.Id ) Drop( i );
	}

	public override void OnStop()
	{
		if ( _hook is not null && _hook.IsValid() ) _hook.Destroy();
		_hook = null;
	}
}
