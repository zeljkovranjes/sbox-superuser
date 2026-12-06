using System.Reflection;

// Compiles every Superuser .csx under Assets/ (and Fixtures/ with --fixtures) the way the s&box editor publishes them:
// the installed s&box's Breen, the engine's own script resolver over the engine and Sandbox game types the game
// context exposes, the engine's networking code generation and type checks, one module, one batch (SuperuserEngine,
// SuperuserCompiler). A host whose scripts fail to compile disconnects every client, so this must be clean before
// anything ships. Then what publishes but fails when the line runs: names nothing declares, method bodies that don't
// compile, and the Breen traps of SuperuserLint.
// Prints `error|lint|warning path(line,column): CODE message`; exits 1 on any error or lint finding (warnings are
// house rules that don't reproduce as failures, see SuperuserLint.HouseRules).
// The engine comes from SUPERUSER_SANDBOX_MANAGED (s&box's bin/managed folder), else the usual Steam install; the
// Sandbox game from SUPERUSER_SANDBOX_GAME, else the package the install built under addons/sandbox/.bin.
// Usage: dotnet run [-- [--fixtures] [--no-lint] [extra .csx files or folders]]

var managed = SuperuserEngine.FindManaged();
if ( managed is null )
{
	Console.WriteLine( "s&box not found: set SUPERUSER_SANDBOX_MANAGED to its bin/managed folder." );
	return 2;
}
AppDomain.CurrentDomain.AssemblyResolve += ( s, e ) =>
{
	var wanted = Path.Combine( managed, new AssemblyName( e.Name ).Name + ".dll" );
	return File.Exists( wanted ) ? Assembly.LoadFrom( wanted ) : null;
};
// Everything that names an engine type runs after the resolver above is in place
return Check.Run( managed, args );

static class Check
{
	public static int Run( string managed, string[] args )
	{
		var root = FindRoot( Directory.GetCurrentDirectory() );
		if ( root is null )
		{
			Console.WriteLine( "superuser.sbproj not found above the current directory." );
			return 2;
		}

		var lint = !args.Contains( "--no-lint" );
		var folders = new List<string> { Path.Combine( root, "Assets" ) };
		if ( args.Contains( "--fixtures" ) ) folders.Add( Path.Combine( root, "Fixtures" ) );
		folders.AddRange( args.Where( a => !a.StartsWith( "--" ) ).Select( Path.GetFullPath ) );

		// Keyed like the editor's resource scan: the lowercase path under Assets/ (other folders: under the repository).
		// The key decides the publication order; reports use the real path.
		var assets = Path.Combine( root, "Assets" ) + Path.DirectorySeparatorChar;
		var sources = new Dictionary<string, string>( StringComparer.Ordinal );
		var locations = new Dictionary<string, string>( StringComparer.Ordinal );
		foreach ( var folder in folders )
			foreach ( var file in File.Exists( folder ) ? new[] { folder } : Directory.Exists( folder ) ? Directory.GetFiles( folder, "*.csx", SearchOption.AllDirectories ) : Array.Empty<string>() )
			{
				var key = (file.StartsWith( assets ) ? file[assets.Length..] : Path.GetRelativePath( root, file )).Replace( '\\', '/' ).ToLowerInvariant();
				if ( sources.TryAdd( key, File.ReadAllText( file ) ) ) locations[key] = Path.GetRelativePath( root, file ).Replace( '\\', '/' );
			}

		var game = SuperuserEngine.FindGame( managed );
		if ( game is null ) Console.WriteLine( "warning: the Sandbox game (package.facepunch.sandbox.dll) wasn't found; its types count as unavailable. Set SUPERUSER_SANDBOX_GAME." );
		var engine = SuperuserEngine.Load( managed, game );
		Console.WriteLine( $"{sources.Count} scripts, Breen {typeof( Breen.ScriptModule ).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split( '+' )[0]}, game {(game is null ? "none" : Path.GetFileName( Path.GetDirectoryName( game ) ))}" );

		var errors = SuperuserCompiler.Compile( engine, sources );
		var found = lint ? SuperuserLint.Run( engine, sources ) : new List<CompileProblem>();
		var findings = found.Where( p => !SuperuserLint.HouseRules.Contains( p.Code ) ).ToList();
		var warnings = found.Where( p => SuperuserLint.HouseRules.Contains( p.Code ) ).ToList();

		foreach ( var p in Sort( errors ) ) Console.WriteLine( $"error {Where( p, locations )}: {p.Code} {p.Message}" );
		foreach ( var p in Sort( findings ) ) Console.WriteLine( $"lint {Where( p, locations )}: {p.Code} {p.Message}" );
		foreach ( var p in Sort( warnings ) ) Console.WriteLine( $"warning {Where( p, locations )}: {p.Code} {p.Message}" );
		var failed = errors.Count + findings.Count;
		Console.WriteLine( failed == 0 ? $"Compiles clean, nothing to lint ({warnings.Count} house-rule warning(s))." : $"{errors.Count} error(s), {findings.Count} lint finding(s), {warnings.Count} house-rule warning(s)." );
		return failed == 0 ? 0 : 1;
	}

	static IEnumerable<CompileProblem> Sort( List<CompileProblem> problems ) =>
		problems.Distinct().OrderBy( p => p.File, StringComparer.Ordinal ).ThenBy( p => p.Line ).ThenBy( p => p.Column );

	// path(line,column) relative to the repository
	static string Where( CompileProblem p, Dictionary<string, string> locations ) =>
		$"{(locations.TryGetValue( p.File ?? "", out var path ) ? path : p.File)}({p.Line},{p.Column})";

	static string FindRoot( string from )
	{
		for ( var dir = new DirectoryInfo( from ); dir is not null; dir = dir.Parent )
			if ( File.Exists( Path.Combine( dir.FullName, "superuser.sbproj" ) ) ) return dir.FullName;
		return null;
	}
}
