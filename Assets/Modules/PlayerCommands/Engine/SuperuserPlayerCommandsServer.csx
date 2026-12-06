/// <summary>
/// The server side of the player commands on the host: who may join (lock and whitelist) and the schedule of restarts,
/// map changes and announcements, both kept in the module's files (playercommands.gate, playercommands.schedule) and
/// read at start. Each second the schedule's warnings and due actions run; a due action leaves the saved schedule
/// before it runs, so a restart can't come back and run again.
/// </summary>
public sealed class SuperuserPlayerCommandsServer
{
	public const string GateFile = "playercommands.gate";
	public const string ScheduleFile = "playercommands.schedule";
	public const string BypassPermission = "playercommands.lock.bypass";

	/// <summary>Seconds between asking for a map change or restart and the load, so the answer and the audit get out first.</summary>
	public const float LoadDelay = 3f;

	string _loading = "";
	float _loadAt;

	public SuperuserPlayerCommandsGate Gate { get; private set; } = new SuperuserPlayerCommandsGate();
	public SuperuserPlayerCommandsSchedule Schedule { get; private set; } = new SuperuserPlayerCommandsSchedule();

	/// <summary>Reads the saved gate and schedule; a file that can't be read keeps the defaults and is reported.</summary>
	public void Load( long now )
	{
		try
		{
			var gate = Superuser.ModuleRead( GateFile );
			if ( gate is not null ) Gate = SuperuserPlayerCommandsGate.Read( SuperuserJson.Parse( gate ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser player commands: the join lock couldn't be read, the server is open: " + e.Message );
		}

		try
		{
			var saved = Superuser.ModuleRead( ScheduleFile );
			if ( saved is null ) return;
			var dropped = new List<SuperuserPlayerCommandsTask>();
			Schedule = SuperuserPlayerCommandsSchedule.Read( SuperuserJson.Parse( saved ), now, dropped );
			foreach ( var task in dropped )
				Log.Info( $"Superuser player commands: the {task.Describe()} set for {SuperuserUtc.Text( task.At )} was missed while the server was down; it won't run." );
			if ( dropped.Count > 0 ) SaveSchedule();
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser player commands: the schedule couldn't be read, nothing is scheduled: " + e.Message );
		}
	}

	/// <summary>Saves who may join; null when saved, else why not.</summary>
	public string SaveGate() => Superuser.ModuleWrite( GateFile, Gate.Write().ToJsonString() );

	/// <summary>Saves the schedule; null when saved, else why not.</summary>
	public string SaveSchedule() => Superuser.ModuleWrite( ScheduleFile, Schedule.Write().ToJsonString() );

	/// <summary>Why a joining player is turned away (locked or not whitelisted, without the bypass permission), or null.</summary>
	public string JoinRefusal( Connection client )
	{
		if ( client is null || Gate.Mode == SuperuserPlayerCommandsGate.Open ) return null;
		return Gate.Refusal( SuperuserPlayerCommandsBodies.Id( client ), Superuser.Has( client, BypassPermission ) );
	}

	/// <summary>Loads the map after <see cref="LoadDelay"/> seconds.</summary>
	public void LoadSoon( string map )
	{
		_loading = map;
		_loadAt = RealTime.Now + LoadDelay;
	}

	/// <summary>Once a second: a map load that was asked for, warnings before scheduled restarts and map changes, then whatever is due.</summary>
	public void Tick( SuperuserPlayerCommandsNet net )
	{
		if ( _loading != "" && RealTime.Now >= _loadAt )
		{
			var map = _loading;
			_loading = "";
			ChangeMap( map );
			return;
		}

		if ( Schedule.Count == 0 ) return;
		var now = SuperuserUtc.Seconds( DateTime.UtcNow );
		foreach ( var warning in Schedule.TakeWarnings( now ) ) net.Announce( warning );
		var due = Schedule.TakeDue( now );
		if ( due.Count == 0 ) return;
		var unsaved = SaveSchedule();
		if ( unsaved is not null ) Log.Warning( "Superuser player commands: the schedule couldn't be saved after an action came due: " + unsaved );
		foreach ( var task in due )
		{
			Log.Info( $"Superuser player commands: running the {task.Describe()} {task.ActorName} scheduled." );
			if ( task.Kind == SuperuserPlayerCommandsTask.Announce ) net.Announce( task.Argument );
			else if ( task.Kind == SuperuserPlayerCommandsTask.Map ) ChangeMap( task.Argument );
			else ChangeMap( CurrentMap() );
		}
	}

	/// <summary>
	/// The map being played (what a restart loads again), or "" when it can't be told: the scene's map instance that
	/// loads the launch map (as Sandbox's saves read it), else any map instance.
	/// </summary>
	public static string CurrentMap()
	{
		if ( Game.ActiveScene is null ) return "";
		MapInstance any = null;
		foreach ( var instance in Game.ActiveScene.GetAllComponents<MapInstance>() )
		{
			if ( instance.UseMapFromLaunch && !string.IsNullOrEmpty( instance.MapName ) ) return instance.MapName;
			if ( any is null ) any = instance;
		}

		return any is null ? "" : any.MapName ?? "";
	}

	/// <summary>Loads a map through Sandbox's own map change (its admin event and notice), which reloads the game.</summary>
	public static void ChangeMap( string map )
	{
		if ( string.IsNullOrEmpty( map ) )
		{
			Log.Warning( "Superuser player commands: no map to load." );
			return;
		}

		Player.ChangeMap( map );
	}

	/// <summary>
	/// Whether text can name a map: a package ident (org.name, optionally #version), a path, or a Workshop item number
	/// (what the scene's map instance holds for a Workshop map), without spaces.
	/// </summary>
	public static bool IsMapName( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 128 ) return false;
		foreach ( var character in text )
		{
			var ok = char.IsLetterOrDigit( character ) || character == '.' || character == '_' || character == '-' || character == '/' || character == '#';
			if ( !ok ) return false;
		}

		return text.Contains( "." ) || text.Contains( "/" ) || SuperuserSteamId.IsDigits( text );
	}
}
