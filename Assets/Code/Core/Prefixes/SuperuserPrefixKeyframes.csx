/// <summary>
/// One part of a prefix (a tag or a name, with its effect, palette and player inputs) sampled into keyframes, so the
/// UI can play it without running the script every frame.
/// <para>
/// Preparing samples the effect every <see cref="SampleMilliseconds"/> over a window of <see cref="Window"/> samples
/// (in steps, <see cref="Prepare"/>), keeps each distinct frame once and finds the shortest loop that reproduces the
/// window: at most 5% of samples off, never more than <see cref="MaximumMissRun"/> in a row (so effects whose true
/// period isn't a whole number of samples, like a cosine sweep, still loop). Effects that don't read <c>t</c> need one
/// sample. Without a loop of at most half the window the part stays live: the script runs again only when the sample
/// changes (at most 50 times a second), once for everyone sharing this object.
/// </para>
/// Callers compare <see cref="Key"/> between frames and copy the glyphs only when it changed.
/// </summary>
public sealed class SuperuserPrefixKeyframes
{
	public const double SampleMilliseconds = 20;
	public const int Window = 400;
	public const int MaximumMissRun = 2;

	/// <summary>Loop-search comparisons that cost about as much as running one letter.</summary>
	public const int ComparisonsPerLetter = 50;

	/// <summary>
	/// The window starts at the UTC day's first sample, so every client that prepares an effect that day loops it in
	/// step (exactly for effects whose period is a whole number of samples, which covers the stepped presets).
	/// </summary>
	public const double AlignSamples = 4320000;

	SuperuserPrefixEffectProgram _program;
	SuperuserPrefixLetters _letters;
	string _part;
	SuperuserPrefixPalette _palette;
	int _seed;
	string _name;
	string _prefix;
	double _first;
	int _samples;
	int _candidate = 1;
	SuperuserPrefixGlyphs _scratch = new SuperuserPrefixGlyphs();
	SuperuserPrefixGlyphs _live = new SuperuserPrefixGlyphs();

	// Per sample: its frame and that frame's signature; per frame: where its glyphs start and how many
	int[] _sequence = new int[Window];
	long[] _signature = new long[Window];
	Dictionary<long, int> _frameOf = new Dictionary<long, int>();
	List<int> _frameStart = new List<int>();
	List<int> _frameCount = new List<int>();
	List<string> _text = new List<string>();
	List<double> _color = new List<double>();
	List<double> _offset = new List<double>();
	List<int> _style = new List<int>();
	long _liveKey = long.MinValue;
	SuperuserPrefixRuns _runs = new SuperuserPrefixRuns();
	Dictionary<long, string> _markup = new Dictionary<long, string>();
	Dictionary<long, string> _plain = new Dictionary<long, string>();

	/// <summary>True once sampling finished: the part loops (or is still), or is live.</summary>
	public bool Ready { get; private set; }

	/// <summary>Ready but no loop was found: drawn by running the script once per sample.</summary>
	public bool Live { get; private set; }

	/// <summary>Samples in the loop: 1 for a still part.</summary>
	public int Period { get; private set; }

	public int FrameCount => _frameStart.Count;

	/// <summary>When the sampled window starts, in shared-clock milliseconds.</summary>
	public double Start => _first * SampleMilliseconds;

	/// <summary>
	/// A part to sample. <c>program</c> may be null (drawn plain). <c>now</c> is the shared clock in milliseconds; the
	/// window starts at that day's first sample.
	/// </summary>
	public SuperuserPrefixKeyframes( SuperuserPrefixEffectProgram program, SuperuserPrefixLetters letters, string part, SuperuserPrefixPalette palette,
		int seed, string name, string prefix, double now )
	{
		if ( letters is null || palette is null ) throw new Exception( "Keyframes need letters and a palette." );
		_program = program;
		_letters = letters;
		_part = part;
		_palette = palette;
		_seed = seed;
		_name = name;
		_prefix = prefix;
		var sample = Math.Floor( (double.IsFinite( now ) ? Math.Max( now, 0.0 ) : 0) / SampleMilliseconds );
		_first = sample - SuperuserPrefixEffectMath.Mod( sample, AlignSamples );
	}

	/// <summary>
	/// One step of preparing; call it (a frame at a time) until <see cref="Ready"/>. Does at most <c>letterBudget</c>
	/// letters' worth of work (a sample runs the script once per letter of the text; at least one sample or one loop
	/// candidate per call) and returns the work done in letters. A letter costs about 600 + 150 × <c>Cost</c>
	/// instructions; <see cref="ComparisonsPerLetter"/> loop-search comparisons cost about as much.
	/// </summary>
	public int Prepare( int letterBudget )
	{
		if ( Ready ) return 0;
		var animated = _program is not null && _program.IsAnimated;
		var wanted = animated ? Window : 1;
		var perSample = Math.Max( 1, _letters.Count );
		var spent = 0;
		while ( _samples < wanted && (spent == 0 || spent + perSample <= letterBudget) )
		{
			Record( _samples );
			_samples++;
			spent += perSample;
		}

		if ( spent > 0 && animated ) return spent;
		if ( !animated )
		{
			Period = 1;
			Ready = true;
			return spent;
		}

		return FindPeriod( letterBudget );
	}

	void Record( int sample )
	{
		Draw( (_first + sample) * SampleMilliseconds, _scratch );
		var signature = Signature( _scratch );
		_signature[sample] = signature;
		if ( _frameOf.ContainsKey( signature ) )
		{
			_sequence[sample] = _frameOf[signature];
			return;
		}

		var frame = _frameStart.Count;
		_frameOf[signature] = frame;
		_sequence[sample] = frame;
		_frameStart.Add( _text.Count );
		_frameCount.Add( _scratch.Count );
		for ( var glyph = 0; glyph < _scratch.Count; glyph++ )
		{
			_text.Add( _scratch.Text( glyph ) );
			_color.Add( _scratch.Color( glyph ) );
			_offset.Add( _scratch.Offset( glyph ) );
			_style.Add( (_scratch.Bold( glyph ) ? 2 : 0) + (_scratch.Italic( glyph ) ? 1 : 0) );
		}
	}

	void Draw( double time, SuperuserPrefixGlyphs output )
	{
		if ( _program is null || !_program.Render( _letters, _part, time, _seed, _palette, _name, _prefix, output ) ) output.Plain( _letters );
	}

	// Tries loop lengths from the shortest up until one matches the whole window closely enough; none at half the
	// window means live. Continues where the last call stopped; returns the work done in letters.
	int FindPeriod( int letterBudget )
	{
		var budget = Math.Max( 1, letterBudget ) * ComparisonsPerLetter;
		var compares = 0;
		while ( _candidate <= Window / 2 && (compares == 0 || compares < budget) )
		{
			var tried = Matches( _candidate );
			compares += Math.Abs( tried );
			if ( tried > 0 )
			{
				Period = _candidate;
				Ready = true;
				return compares / ComparisonsPerLetter;
			}

			_candidate++;
		}

		if ( _candidate > Window / 2 )
		{
			Live = true;
			Ready = true;
		}

		return compares / ComparisonsPerLetter;
	}

	// Compares every sample with the same moment of the first loop: the comparisons made, negative when it failed
	int Matches( int period )
	{
		var allowed = Window / 20;
		var misses = 0;
		var run = 0;
		for ( var sample = period; sample < Window; sample++ )
		{
			if ( _signature[sample] == _signature[sample % period] )
			{
				run = 0;
				continue;
			}

			misses++;
			run++;
			if ( run > MaximumMissRun || misses > allowed ) return -(sample - period + 1);
		}

		return Window - period;
	}

	// What the eye sees of a frame: colours to the byte, offsets to a hundredth of a letter, text, bold, italic
	static long Signature( SuperuserPrefixGlyphs glyphs )
	{
		long hash = glyphs.Count + 1469598103934665603L;
		for ( var glyph = 0; glyph < glyphs.Count; glyph++ )
		{
			var color = glyphs.Color( glyph );
			var bytes = ((SuperuserPrefixColor.Byte( SuperuserPrefixColor.Red( color ) ) * 256L + SuperuserPrefixColor.Byte( SuperuserPrefixColor.Green( color ) )) * 256L
				+ SuperuserPrefixColor.Byte( SuperuserPrefixColor.Blue( color ) )) * 256L + SuperuserPrefixColor.Byte( SuperuserPrefixColor.Alpha( color ) );
			hash = Mix( hash, bytes );
			hash = Mix( hash, (long)Math.Round( glyphs.Offset( glyph ) * 100 ) * 4 + (glyphs.Bold( glyph ) ? 2 : 0) + (glyphs.Italic( glyph ) ? 1 : 0) );
			hash = Mix( hash, glyphs.Text( glyph ).GetHashCode() );
		}

		return hash;
	}

	static long Mix( long hash, long value )
	{
		var mixed = (ulong)(hash ^ value) * 0x9E3779B97F4A7C15UL;
		return (long)(mixed ^ (mixed >> 29));
	}

	/// <summary>
	/// What the part shows at <c>time</c>: the frame number while looping or still, otherwise a number that changes
	/// with every sample. Equal keys draw equal glyphs.
	/// </summary>
	public long Key( double time )
	{
		var sample = Math.Floor( (double.IsFinite( time ) ? time : 0) / SampleMilliseconds );
		if ( !Ready || Live ) return -1 - (long)Math.Max( sample, 0.0 );
		return _sequence[(int)SuperuserPrefixEffectMath.Mod( sample - _first, Period )];
	}

	/// <summary>The part's letters for a key as rich-label markup, built once per frame (and once per sample while live).</summary>
	public string Markup( long key )
	{
		if ( !_markup.ContainsKey( key ) ) _markup[Remember( _markup, key )] = _runs.Markup();
		return _markup[key];
	}

	/// <summary>The part's letters for a key as plain text (offsets as spaces).</summary>
	public string Plain( long key )
	{
		if ( !_plain.ContainsKey( key ) ) _plain[Remember( _plain, key )] = _runs.Plain();
		return _plain[key];
	}

	// Fills the scratch runs for a key about to be cached; live keys never come back, so only the latest is kept
	long Remember( Dictionary<long, string> cache, long key )
	{
		if ( key < 0 || cache.Count > Window ) cache.Clear();
		_runs.Clear();
		Append( key, _runs );
		return key;
	}

	/// <summary>
	/// Adds the part's letters for a key from <see cref="Key"/> to <c>runs</c>. An offset pushes its letter right and
	/// every later letter along with it, like typing spaces before it.
	/// </summary>
	public void Append( long key, SuperuserPrefixRuns runs )
	{
		var shift = 0.0;
		if ( key < 0 )
		{
			if ( key != _liveKey ) Draw( (-1 - key) * SampleMilliseconds, _live );
			_liveKey = key;
			for ( var glyph = 0; glyph < _live.Count; glyph++ )
			{
				var target = Math.Max( shift, _live.Offset( glyph ) );
				runs.Add( _live.Text( glyph ), _live.Color( glyph ), target - shift, _live.Bold( glyph ), _live.Italic( glyph ) );
				shift = target;
			}

			return;
		}

		var start = _frameStart[(int)key];
		var end = start + _frameCount[(int)key];
		for ( var glyph = start; glyph < end; glyph++ )
		{
			var target = Math.Max( shift, _offset[glyph] );
			var style = _style[glyph];
			runs.Add( _text[glyph], _color[glyph], target - shift, style >= 2, style % 2 == 1 );
			shift = target;
		}
	}
}
