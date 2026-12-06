/// <summary>
/// Cameras: where each player's game draws its view from (reported with the heartbeat's answers,
/// <see cref="CAnticheatBeat"/>) against their eyes on the host. A view far from the eyes is Sandbox's own in a seat
/// or vehicle, while driving a prop, dead, through a camera entity, or in Sandbox's free camera (which takes the
/// controls, so the player stands still); a view far away while the player still turns or fires is a free camera or
/// third-person cheat used to see around walls.
/// </summary>
public sealed class CAnticheatCameraCheck : CAnticheatCheck
{
	const double AskSeconds = 1;
	const double CameraEntityReach = 64;
	const int MostPlayers = 256;

	Dictionary<Guid, double> _usedAt = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _askAt = new Dictionary<Guid, double>();
	Dictionary<Guid, int> _streak = new Dictionary<Guid, int>();
	Dictionary<Guid, double> _streakAt = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _turned = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _yaw = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _far = new Dictionary<Guid, double>();
	List<Player> _players = new List<Player>();
	int _next;

	public override string Id() => "camera";
	public override string Title() => "Cameras";
	public override string Description() => "A player's view drawn far from their eyes while they keep playing (turning, shooting), without a seat, vehicle, driven prop or camera entity: a free camera or third-person cheat to see around walls.";
	public override string Blind() => "A modified game that reports a false view, and free cameras used while standing still (Sandbox's own free camera looks the same).";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "distance", "integer", "Distance from the eyes (units)", "A view this far from the player's eyes counts as away (third person sits about 100 behind).", 150, 5000, "600", "400", "250", false );
		Setting( "reports", "integer", "Reports in a row", "Views away in a row (about one a second) before a flag.", 1, 30, "5", "3", "2", false );
		Setting( "turn", "integer", "Turned while away (degrees)", "How far the player must turn while the view is away (or fire once) to count as still playing.", 5, 360, "45", "20", "10", true );
	}

	public override void OnTick( int budget )
	{
		var scene = Game.ActiveScene;
		var beat = CAnticheatBeat.Ensure( scene );
		var module = Runtime as CAnticheatModule;
		if ( beat is null || module is null ) return;
		// Its own challenges ("v-…") are no heartbeat run's, so the heartbeat check ignores their answers; without that
		// check on, nobody judges answers and only the views are wanted
		if ( !module.Config.CheckOn( "heartbeat" ) ) beat.Take( beat.Waiting );
		_players.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( _players.Count >= MostPlayers ) break;
			if ( player.Network.Owner is not null && Watching( player.Network.Owner ) ) _players.Add( player );
		}

		if ( _players.Count == 0 ) return;
		var now = (double)RealTime.Now;
		var looked = Math.Min( budget, _players.Count );
		for ( int i = 0; i < looked; i++ ) Look( beat, _players[(_next + i) % _players.Count], now );
		_next = (_next + looked) % _players.Count;
	}

	void Look( CAnticheatBeat beat, Player player, double now )
	{
		var owner = player.Network.Owner;
		var id = owner.Id;
		Turn( id, player );
		if ( !_askAt.ContainsKey( id ) || now >= _askAt[id] )
		{
			_askAt[id] = now + AskSeconds;
			beat.SendAsk( owner, "v-" + Guid.NewGuid().ToString( "N" ).Substring( 0, 12 ) );
		}

		var at = beat.ViewAt( owner );
		if ( at < 0 || (_usedAt.ContainsKey( id ) && at <= _usedAt[id]) ) return;
		_usedAt[id] = at;
		var view = beat.View( owner );
		var eyes = player.Controller is null ? player.WorldPosition : player.Controller.EyePosition;
		var far = (double)view.Distance( eyes );
		if ( far < Number( "distance" ) || Excused( player, view ) )
		{
			_streak[id] = 0;
			return;
		}

		var streak = (_streak.ContainsKey( id ) ? _streak[id] : 0) + 1;
		_streak[id] = streak;
		_far[id] = Math.Max( far, streak == 1 || !_far.ContainsKey( id ) ? 0 : _far[id] );
		if ( streak == 1 )
		{
			_streakAt[id] = now;
			_turned[id] = 0;
		}

		if ( streak < (int)Number( "reports" ) ) return;
		var fired = Fired( owner, _streakAt[id] );
		if ( _turned[id] < Number( "turn" ) && fired == 0 ) return;
		var facts = new CAnticheatFacts()
			.Add( "view from the eyes (units)", Math.Round( far ) )
			.Add( "farthest this run (units)", Math.Round( _far[id] ) )
			.Add( "reports away in a row", streak )
			.Add( "turned while away (degrees)", Math.Round( _turned[id] ) )
			.Add( "shots while away", fired )
			.Text( "view", $"{Math.Round( view.x )}, {Math.Round( view.y )}, {Math.Round( view.z )}" )
			.Text( "eyes", $"{Math.Round( eyes.x )}, {Math.Round( eyes.y )}, {Math.Round( eyes.z )}" );
		FlagWith( owner, $"view {Math.Round( far )} units from their eyes for {streak} reports while still playing (turned {Math.Round( _turned[id] )}°, {fired} shots)", facts.Json() );
		_streak[id] = 0;
	}

	// Sandbox's own reasons for a view away from the eyes, as the host sees them
	bool Excused( Player player, Vector3 view )
	{
		if ( player.Health <= 0 || player.Controller is null ) return true;
		var seated = player.GameObject.Root != player.GameObject || (player.Driving is not null && player.Driving.IsValid());
		if ( seated || player.Controller.Mode is Sandbox.Movement.SitMoveMode ) return true;
		foreach ( var camera in Game.ActiveScene.GetAllComponents<CameraEntity>() )
		{
			if ( !camera.Active ) continue;
			if ( camera.ViewTransform.Position.Distance( view ) < CameraEntityReach || camera.WorldPosition.Distance( view ) < CameraEntityReach ) return true;
		}

		return false;
	}

	// How far the player turned since the last tick, added up while their view is away
	void Turn( Guid id, Player player )
	{
		if ( player.Controller is null ) return;
		var yaw = (double)player.Controller.EyeAngles.yaw;
		if ( _yaw.ContainsKey( id ) && _streak.ContainsKey( id ) && _streak[id] > 0 && _turned.ContainsKey( id ) )
		{
			var step = Math.Abs( yaw - _yaw[id] ) % 360.0;
			_turned[id] += step > 180 ? 360 - step : step;
		}

		_yaw[id] = yaw;
	}

	int Fired( Connection owner, double since )
	{
		var history = History( owner ) as CAnticheatHistory;
		if ( history is null ) return 0;
		var count = 0;
		for ( int back = 0; back < history.Fires && history.FireTime( back ) >= since; back++ ) count++;
		return count;
	}

	public override void OnLeave( Connection player )
	{
		var id = player.Id;
		_usedAt.Remove( id );
		_askAt.Remove( id );
		_streak.Remove( id );
		_streakAt.Remove( id );
		_turned.Remove( id );
		_yaw.Remove( id );
		_far.Remove( id );
	}

	public override void OnStop()
	{
		CAnticheatBeat.Remove( Game.ActiveScene );
	}
}
