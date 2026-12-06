/// <summary>Effect-script mistakes come back in plain English, at the right spot, all at once; every shipped script compiles.</summary>
public static class SuperuserPrefixEffectCompilerTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "did you mean a colour", First( "rde" ) == "0: \"rde\" isn't defined; did you mean red?" );
		Check( failures, "did you mean a function", First( "color = hsv(flor(t), 1, 1)" ) == "12: there is no function called flor; did you mean floor?" );
		Check( failures, "unclosed bracket", First( "x = (1 + 2" ) == "4: this ( is never closed; add a )" );
		Check( failures, "argument count", First( "x = floor(1, 2)" ) == "4: floor takes 1 value, but got 2; for example  floor(t / 100)" );
		Check( failures, "argument kind", First( "color = mix(red, 1, 0.5)" ) == "17: mix needs a color here, but this is a number" );
		Check( failures, "colours don't add", First( "color = red + blue" ) == "12: colors can't be added; use mix(first, second, amount) to blend them" );
		Check( failures, "a line on its own is a colour", First( "i * 2" ) == "2: a line on its own sets the color, but this is a number; write  name = ...  to keep it in a variable" );
		Check( failures, "inputs are read-only", First( "t = 1" ) == "0: t is an input and can't be changed; store the value under a new name instead" );
		Check( failures, "else without if", First( "else { red }" ) == "0: this else has no if before it" );
		Check( failures, "unclosed block", First( "if i == 0 {\n red" ) == "10: this { is never closed; add a } after its lines" );
		Check( failures, "two values on a line", First( "color = red blue" ) == "12: put each line on its own line, or separate them with ;" );
		Check( failures, "nesting is bounded", First( "x = " + new string( '(', 60 ) + "1" + new string( ')', 60 ) ).EndsWith( "this is nested too deeply; split it into variables" ) );

		Check( failures, "comments are skipped", First( "/* a\n b */ red // c" ) == "compiled" && First( "/* open" ) == "0: this comment is never closed; end it with */" );

		var all = SuperuserPrefixEffectCompiler.Compile( "rde\ncolor = \nx = flor(t)\ncolor = blue" );
		Check( failures, "every mistake is reported with its line", all.Diagnostics.Count == 3 && all.Diagnostics[0].Describe( all.Source ) == "line 1: \"rde\" isn't defined; did you mean red?"
			&& all.Diagnostics[1].Describe( all.Source ) == "line 2: a value is missing after color =" && all.Diagnostics[2].Line( all.Source ) == 3 && !all.Succeeded );

		var shipped = SuperuserPrefixEffectPresets.All();
		shipped.AddRange( SuperuserPrefixEffectPresets.Templates() );
		var broken = shipped.Where( preset => !SuperuserPrefixEffectCompiler.Compile( preset.Source ).Succeeded ).Select( preset => preset.Id ).ToList();
		Check( failures, "13 presets and 7 templates compile: " + string.Join( ",", broken ), shipped.Count == 20 && broken.Count == 0 );
		return failures;
	}

	static string First( string source )
	{
		var compilation = SuperuserPrefixEffectCompiler.Compile( source );
		return compilation.Succeeded ? "compiled" : $"{compilation.Diagnostics[0].Start}: {compilation.Diagnostics[0].Message}";
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "EffectCompiler: " + what );
	}
}
