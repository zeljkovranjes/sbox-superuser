/// <summary>
/// A minimal module (never shipped: it lives outside Assets/) that proves discovery, commands with arguments, private
/// replies, refusals, Undo and event cancelling: /hello [name], and cancelling spawns while /nospawn true is on
/// (asking for the state it is already in is refused as nochange; each change answers with the line that undoes it).
/// </summary>
public sealed class SuperuserExampleModule : SuperuserModule
{
	bool _blockSpawns;

	public override string Id() => "example";
	public override string Title() => "Example";
	public override string Description() => "Says hello and can block spawning.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( "example.hello" );
		Superuser.Permission( "example.nospawn" );
		Superuser.Command( new SuperuserCommandDescriptor( "hello", "example.hello", "Say hello.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "Who to greet." ).Optional() ) );
		Superuser.Command( new SuperuserCommandDescriptor( "nospawn", "example.nospawn", "Block or allow spawning.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Boolean( "on", "true blocks spawning." ) ) );
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command == "hello" )
		{
			Superuser.Reply( "Hello, " + (Superuser.HasArg( "name" ) ? Superuser.ArgText( "name" ) : caller?.DisplayName ?? "console") + "!" );
			return;
		}

		var on = Superuser.ArgBoolean( "on" );
		if ( on == _blockSpawns )
		{
			Superuser.Refuse( "nochange", on ? "Spawning is already blocked." : "Spawning is already allowed." );
			return;
		}

		_blockSpawns = on;
		Superuser.Reply( _blockSpawns ? "Spawning is blocked." : "Spawning is allowed." );
		Superuser.Undo( "nospawn " + (on ? "false" : "true") );
	}

	public override void OnSpawn( Connection player )
	{
		if ( _blockSpawns ) Superuser.Cancel();
	}
}
