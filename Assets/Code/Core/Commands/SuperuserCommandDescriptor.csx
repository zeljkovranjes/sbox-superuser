/// <summary>
/// What a command is: its name, the exact permission it needs, help text, whether it changes state, and its arguments
/// in order. Build it with `.Argument( … )` and `.Alias( … )`; a bad declaration throws.
/// </summary>
public sealed class SuperuserCommandDescriptor
{
	public const int MaximumArguments = 32;
	public const int MaximumAliases = 16;

	/// <summary>The key typed after / or ! (e.g. `ban`), independent of the prefix.</summary>
	public string Name { get; private set; }

	/// <summary>The exact permission key needed to run it.</summary>
	public string Permission { get; private set; }

	public string Description { get; private set; }
	public SuperuserExecutionPolicy ExecutionPolicy { get; private set; }
	public List<SuperuserArgumentDescriptor> Arguments { get; private set; }
	public List<string> Aliases { get; private set; }

	public SuperuserCommandDescriptor( string name, string permission, string description, SuperuserExecutionPolicy executionPolicy )
	{
		if ( !SuperuserKey.IsValid( name ) ) throw new Exception( $"Command name '{name}' must be a lowercase key." );
		if ( !SuperuserKey.IsValid( permission ) ) throw new Exception( $"Command '{name}': permission '{permission}' must be a lowercase key." );
		if ( string.IsNullOrWhiteSpace( description ) || description.Length > SuperuserArgumentDescriptor.MaximumDescriptionLength )
			throw new Exception( $"Command '{name}' needs a description of 1-{SuperuserArgumentDescriptor.MaximumDescriptionLength} characters." );

		Name = name;
		Permission = permission;
		Description = description;
		ExecutionPolicy = executionPolicy;
		Arguments = new List<SuperuserArgumentDescriptor>();
		Aliases = new List<string>();
	}

	/// <summary>Adds the next argument. Required ones can't follow optional ones; nothing can follow a remainder.</summary>
	public SuperuserCommandDescriptor Argument( SuperuserArgumentDescriptor argument )
	{
		if ( argument is null ) throw new Exception( $"Command '{Name}': argument is missing." );
		if ( Arguments.Count >= MaximumArguments ) throw new Exception( $"Command '{Name}' has more than {MaximumArguments} arguments." );
		foreach ( var existing in Arguments )
			if ( existing.Name == argument.Name ) throw new Exception( $"Command '{Name}' declares argument '{argument.Name}' twice." );

		if ( Arguments.Count > 0 )
		{
			var last = Arguments[Arguments.Count - 1];
			if ( last.IsRemainder ) throw new Exception( $"Command '{Name}': '{last.Name}' takes the rest of the line, so it must be last." );
			if ( last.IsOptional && !argument.IsOptional )
				throw new Exception( $"Command '{Name}': required '{argument.Name}' can't follow optional '{last.Name}'." );
		}

		Arguments.Add( argument );
		return this;
	}

	/// <summary>Adds another name the command answers to.</summary>
	public SuperuserCommandDescriptor Alias( string alias )
	{
		if ( !SuperuserKey.IsValid( alias ) ) throw new Exception( $"Command '{Name}': alias '{alias}' must be a lowercase key." );
		if ( alias == Name || Aliases.Contains( alias ) ) throw new Exception( $"Command '{Name}' declares alias '{alias}' twice." );
		if ( Aliases.Count >= MaximumAliases ) throw new Exception( $"Command '{Name}' has more than {MaximumAliases} aliases." );
		Aliases.Add( alias );
		return this;
	}

	/// <summary>Usage line without the prefix: `ban <target> <length> [reason...]`.</summary>
	public string Syntax()
	{
		var text = new StringBuilder();
		text.Append( Name );
		foreach ( var argument in Arguments )
		{
			var label = argument.IsRemainder ? argument.Name + "..." : argument.Name;
			text.Append( argument.IsOptional ? " [" + label + "]" : " <" + label + ">" );
		}

		return text.ToString();
	}

	/// <summary>One help line per argument: `length: How long. (a duration like 30m, 2h, 7d, or perm)`.</summary>
	public List<string> ArgumentHelp()
	{
		var lines = new List<string>();
		foreach ( var argument in Arguments )
			lines.Add( argument.Name + ": " + argument.Description + " (" + SuperuserArgumentParser.Expected( argument ) + ")" );
		return lines;
	}
}
