public sealed class SuperuserPrefixFrameBudgetState
{
	public List<SuperuserPrefixLine> Lines = new List<SuperuserPrefixLine>();
	public List<SuperuserPrefixKeyframes> Pending = new List<SuperuserPrefixKeyframes>();
	public List<SuperuserPrefixKeyframes> Names = new List<SuperuserPrefixKeyframes>();
	public List<SuperuserPrefixKeyframes> Worst = new List<SuperuserPrefixKeyframes>();
	public SuperuserPrefixBudget Budget = new SuperuserPrefixBudget( 0 );
	public double Time = 1796000000000;
	public int Played;
	public int Preparing;
	public string Last = "";
}

/// <summary>
/// 64 players wearing an animated tag (rain, shared) and an animated name (rainbow, one per player), plus two players
/// whose 64-letter tags carry the costliest valid effects (512 instructions of arithmetic; lists turned into text), are
/// drawn every frame within one frame's budget: first while keyframes are prepared a little each frame (parts draw
/// plain meanwhile), then while they play back. Frames are 16 ms apart, as at 60 fps.
/// </summary>
public static class SuperuserPrefixFrameBudgetTests
{
	// What a frame may cost here (s&box allows 10M per entry)
	public const int StepBudget = 1500000;

	public static SuperuserPrefixFrameBudgetState Prepare()
	{
		var state = new SuperuserPrefixFrameBudgetState();
		var prefix = Prefix( "owner", "[OWNER]", SuperuserPrefixEffectPresets.Find( "rain" ).Source, SuperuserPrefixEffectPresets.Templates()[2].Source );
		var tag = Frames( state, prefix.TagStyle, prefix.Tag, "tag", prefix, 0 );
		for ( var player = 0; player < 64; player++ )
		{
			var name = "PlayerName" + (10 + player);
			var frames = Frames( state, prefix.NameStyle, name, "name", prefix, player );
			state.Names.Add( frames );
			Line( state, prefix, tag, frames, name );
		}

		var sum = "a = t" + string.Concat( Enumerable.Repeat( "+i", 250 ) ) + "\ncolor = a > 0 ? red : blue";
		var lists = "x = [" + string.Join( ",", Enumerable.Repeat( "1", 64 ) ) + "]\n" + string.Concat( Enumerable.Repeat( "a=\"\"+x\n", 100 ) ) + "color = hsv(t, 1, 1)";
		foreach ( var source in new List<string> { sum, lists } )
		{
			var worst = Prefix( "worst", new string( 'W', 32 ), source, source );
			var name = new string( 'w', 64 );
			var frames = Frames( state, worst.TagStyle, worst.Tag, "tag", worst, 0 );
			state.Worst.Add( frames );
			Line( state, worst, frames, Frames( state, worst.NameStyle, name, "name", worst, 1 ), name );
		}

		return state;
	}

	public static bool Step( SuperuserPrefixFrameBudgetState state )
	{
		state.Budget.Reset( SuperuserPrefixBudget.Frame );
		for ( var part = 0; part < state.Pending.Count && state.Budget.Remaining > 0; part++ ) state.Pending[part].Prepare( state.Budget );
		state.Pending.RemoveAll( frames => frames.Ready );
		if ( state.Pending.Count > 0 ) state.Preparing++;
		else state.Played++;
		state.Time += 16;
		foreach ( var line in state.Lines )
			if ( line.Update( state.Time, state.Budget ) ) state.Last = line.Markup();
		return state.Played >= 300;
	}

	public static List<string> Run( SuperuserPrefixFrameBudgetState state )
	{
		var failures = new List<string>();
		if ( state.Names.Any( frames => frames.Live || frames.Period != 90 ) ) failures.Add( "FrameBudget: every rainbow name loops every 1.8 s" );
		if ( state.Worst.Any( frames => frames.Live || frames.Period != 1 ) ) failures.Add( "FrameBudget: the costliest effects draw plain" );
		if ( !state.Last.Contains( ">W</span>" ) ) failures.Add( "FrameBudget: the last line drawn is the last player's" );
		return failures;
	}

	static SuperuserPrefix Prefix( string id, string tag, string tagSource, string nameSource ) => new SuperuserPrefix( id, id, tag, null,
		new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Script, tagSource ), new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Script, nameSource ), null );

	static SuperuserPrefixKeyframes Frames( SuperuserPrefixFrameBudgetState state, SuperuserPrefixStyle style, string text, string part, SuperuserPrefix prefix, int seed )
	{
		var program = SuperuserPrefixEffectCompiler.Compile( style.Source ).Program;
		var frames = new SuperuserPrefixKeyframes( program, new SuperuserPrefixLetters( text ), part, prefix.Palette, seed, text, prefix.Tag, state.Time );
		state.Pending.Add( frames );
		return frames;
	}

	static void Line( SuperuserPrefixFrameBudgetState state, SuperuserPrefix prefix, SuperuserPrefixKeyframes tag, SuperuserPrefixKeyframes name, string text )
	{
		var line = new SuperuserPrefixLine();
		line.Set( prefix, tag, name, text );
		state.Lines.Add( line );
	}
}
