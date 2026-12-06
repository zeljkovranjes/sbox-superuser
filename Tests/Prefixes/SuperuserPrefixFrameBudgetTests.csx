public sealed class SuperuserPrefixFrameBudgetState
{
	public List<SuperuserPrefixLine> Lines = new List<SuperuserPrefixLine>();
	public List<SuperuserPrefixKeyframes> Pending = new List<SuperuserPrefixKeyframes>();
	public List<SuperuserPrefixKeyframes> Names = new List<SuperuserPrefixKeyframes>();
	public double Time = 1796000000000;
	public int Played;
	public int Preparing;
	public string Last = "";
}

/// <summary>
/// 64 players wearing an animated tag (rain, shared) and an animated name (rainbow, one per player) are drawn every
/// frame within the game's per-frame budget: first while their keyframes are prepared a little each frame (the names
/// draw live meanwhile), then while they play back. The frames are 16 ms apart, as at 60 fps.
/// </summary>
public static class SuperuserPrefixFrameBudgetTests
{
	// The most a frame may cost here (s&box allows 10M per entry); playback alone stays far below it, see the PR
	public const int StepBudget = 6000000;

	// Preparing work per frame, in letters (about 2,000 instructions each for these scripts)
	const int LettersPerFrame = 1000;

	public static SuperuserPrefixFrameBudgetState Prepare()
	{
		var state = new SuperuserPrefixFrameBudgetState();
		var prefix = new SuperuserPrefix( "owner", "Owner", "[OWNER]", null, new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Preset, "rain" ),
			new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Script, SuperuserPrefixEffectPresets.Templates()[2].Source ), null );
		var tagProgram = SuperuserPrefixEffectCompiler.Compile( prefix.TagStyle.Source ).Program;
		var nameProgram = SuperuserPrefixEffectCompiler.Compile( prefix.NameStyle.Source ).Program;
		var tag = new SuperuserPrefixKeyframes( tagProgram, new SuperuserPrefixLetters( prefix.Tag ), "tag", prefix.Palette, 0, "", prefix.Tag, state.Time );
		state.Pending.Add( tag );
		for ( var player = 0; player < 64; player++ )
		{
			var name = "PlayerName" + (10 + player);
			var frames = new SuperuserPrefixKeyframes( nameProgram, new SuperuserPrefixLetters( name ), "name", prefix.Palette, player, name, prefix.Tag, state.Time );
			state.Pending.Add( frames );
			state.Names.Add( frames );
			var line = new SuperuserPrefixLine();
			line.Set( prefix, tag, frames, name );
			state.Lines.Add( line );
		}

		return state;
	}

	public static bool Step( SuperuserPrefixFrameBudgetState state )
	{
		var budget = LettersPerFrame;
		for ( var attempt = 0; attempt <= 65 && budget > 0 && state.Pending.Count > 0; attempt++ )
		{
			budget -= state.Pending[0].Prepare( budget );
			if ( state.Pending[0].Ready ) state.Pending.RemoveAt( 0 );
		}

		if ( state.Pending.Count > 0 ) state.Preparing++;
		else state.Played++;
		state.Time += 16;
		foreach ( var line in state.Lines )
			if ( line.Update( state.Time ) ) state.Last = line.Markup();
		return state.Played >= 300;
	}

	public static List<string> Run( SuperuserPrefixFrameBudgetState state )
	{
		var failures = new List<string>();
		if ( state.Names.Any( frames => frames.Live || frames.Period != 90 ) ) failures.Add( "FrameBudget: every rainbow name loops every 1.8 s" );
		if ( state.Preparing > 400 ) failures.Add( $"FrameBudget: preparing took {state.Preparing} frames" );
		if ( !state.Last.Contains( "PlayerName73" ) && !state.Last.Contains( ">7</span><span" ) ) failures.Add( "FrameBudget: the last line drawn is the last player's" );
		return failures;
	}
}
