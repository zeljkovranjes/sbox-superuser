/// <summary>
/// One player's body tag, in Picasso's callout look: a small ring on their chest, a thin leader line up and out to a
/// label with a monospace type line (the prefix's name, or PLAYER) over their prefixed name. Shown only within the
/// distance and only when a trace from the camera reaches the chest (never through walls); it fades out towards the
/// edge of the distance and when it is hidden. Built and styled in code once; each frame moves one holder and, only
/// when they change, the opacity and the text.
/// </summary>
public sealed class SuperuserPrefixesBodyTag : Sandbox.UI.Panel
{
	// How far up the body the chest is, from the feet (0) to the eyes (1)
	const float ChestHeight = 0.72f;
	const float FadeSpeed = 6f;

	Sandbox.UI.Panel _at;
	Sandbox.UI.Label _role;
	Sandbox.UI.Label _name;
	int _serial = -2;
	int _stamp = -1;
	string _plainName = "";
	float _alpha;
	float _shownAlpha = -1f;
	bool _clear;
	bool _traced;
	bool _displayed = true;
	Guid _who;

	public SuperuserPrefixesBodyTag()
	{
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.Left = Sandbox.UI.Length.Pixels( 0f );
		Style.Top = Sandbox.UI.Length.Pixels( 0f );
		Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		_at = AddChild<Sandbox.UI.Panel>();
		_at.Style.Position = Sandbox.UI.PositionMode.Absolute;
		Build( _at );
		SetShown( false );
	}

	void Build( Sandbox.UI.Panel at )
	{
		var reticle = Part( at, -5f, -5f, 10f, 10f );
		reticle.Style.BorderWidth = Sandbox.UI.Length.Pixels( 1.5f );
		reticle.Style.BorderColor = new Color( 0.925f, 0.925f, 0.933f, 1f );
		reticle.Style.BorderTopLeftRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BorderTopRightRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BorderBottomLeftRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BorderBottomRightRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BackgroundColor = new Color( 0.071f, 0.075f, 0.086f, 0.85f );
		// The leg: from just outside the ring, 45 degrees up and out; then a short flat tail to the label
		var leg = Part( at, 5f, -5.5f, 34f, 1f );
		leg.Style.BackgroundColor = new Color( 1f, 1f, 1f, 0.7f );
		leg.Style.Set( "transform-origin", "0% 50%" );
		leg.Style.Set( "transform", "rotate( -45deg )" );
		var tail = Part( at, 29f, -30f, 16f, 1f );
		tail.Style.BackgroundColor = new Color( 1f, 1f, 1f, 0.7f );
		var tag = at.AddChild<Sandbox.UI.Panel>();
		tag.Style.Position = Sandbox.UI.PositionMode.Absolute;
		tag.Style.Left = Sandbox.UI.Length.Pixels( 49f );
		tag.Style.Top = Sandbox.UI.Length.Pixels( -50f );
		tag.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		tag.Style.PaddingLeft = Sandbox.UI.Length.Pixels( 8f );
		tag.Style.PaddingRight = Sandbox.UI.Length.Pixels( 8f );
		_role = tag.AddChild<Sandbox.UI.Label>();
		Font( _role, "Roboto Mono", 12f, 400, new Color( 0.553f, 0.565f, 0.596f, 1f ), 16f );
		_role.Style.Set( "letter-spacing", "0.08em" );
		_name = tag.AddChild<Sandbox.UI.Label>();
		Font( _name, "Gothic A1", 17f, 600, new Color( 0.925f, 0.925f, 0.933f, 1f ), 22f );
	}

	static Sandbox.UI.Panel Part( Sandbox.UI.Panel parent, float left, float top, float width, float height )
	{
		var box = parent.AddChild<Sandbox.UI.Panel>();
		box.Style.Position = Sandbox.UI.PositionMode.Absolute;
		box.Style.Left = Sandbox.UI.Length.Pixels( left );
		box.Style.Top = Sandbox.UI.Length.Pixels( top );
		box.Style.Width = Sandbox.UI.Length.Pixels( width );
		box.Style.Height = Sandbox.UI.Length.Pixels( height );
		return box;
	}

	static void Font( Sandbox.UI.Label label, string font, float size, int weight, Color color, float line )
	{
		label.Style.FontFamily = font;
		label.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		label.Style.FontWeight = weight;
		label.Style.FontColor = color;
		label.Style.LineHeight = Sandbox.UI.Length.Pixels( line );
		label.Style.WhiteSpace = Sandbox.UI.WhiteSpace.NoWrap;
		label.Style.Set( "text-shadow", "0px 1px 3px rgba( 0, 0, 0, 0.9 )" );
	}

	/// <summary>
	/// Places the tag on <paramref name="player"/>'s chest for this frame, as seen through <paramref name="camera"/>;
	/// <paramref name="trace"/>: whether to trace for walls this frame (spread over frames by the caller).
	/// </summary>
	public void Follow( SuperuserPrefixesView view, Player player, CameraComponent camera, GameObject local, float distance, bool trace, float scale )
	{
		if ( player.GameObject.Id != _who )
		{
			// Another player in this slot: nothing of the last one carries over (their wall check above all)
			_who = player.GameObject.Id;
			_traced = false;
			_alpha = 0f;
			_serial = -2;
		}

		var feet = player.WorldPosition;
		var chest = feet + (player.EyeTransform.Position - feet) * ChestHeight;
		var from = camera.WorldPosition;
		var to = chest - from;
		var far = to.Length;
		var ahead = Vector3.Dot( camera.WorldRotation.Forward, to ) > 0f;
		if ( far <= distance && ahead && (trace || !_traced) )
		{
			_traced = true;
			_clear = !Blocked( player, local, from, chest );
		}

		var target = far > distance || !ahead || !_clear ? 0f : Math.Clamp( (distance - far) / (distance * 0.25f), 0f, 1f );
		// Behind a wall: gone at once, never seen through it
		if ( !_clear ) _alpha = 0f;
		var step = FadeSpeed * Time.Delta;
		_alpha = _alpha < target ? MathF.Min( target, _alpha + step ) : MathF.Max( target, _alpha - step );
		if ( _alpha < 0.01f )
		{
			SetShown( false );
			return;
		}

		SetShown( true );
		var point = camera.PointToScreenPixels( chest ) * scale;
		_at.Style.Left = Sandbox.UI.Length.Pixels( point.x );
		_at.Style.Top = Sandbox.UI.Length.Pixels( point.y );
		if ( MathF.Abs( _alpha - _shownAlpha ) > 0.02f || (_alpha >= 1f && _shownAlpha < 1f) )
		{
			_shownAlpha = _alpha;
			Style.Opacity = _alpha;
		}

		Words( view, player );
	}

	static bool Blocked( Player player, GameObject local, Vector3 from, Vector3 chest )
	{
		var trace = player.Scene.Trace.Ray( from, chest ).IgnoreGameObjectHierarchy( player.GameObject ).WithoutTags( "trigger" );
		if ( local is not null ) trace = trace.IgnoreGameObjectHierarchy( local );
		return trace.Run().Hit;
	}

	// The type line and the name: the prefixed line when they wear one, else their name in plain words
	void Words( SuperuserPrefixesView view, Player player )
	{
		var owner = player.Network.Owner;
		var entry = owner is null ? null : view.Entry( owner.Id );
		if ( entry is not null && entry.Stamp > 0 )
		{
			if ( entry.Serial == _serial && entry.Stamp == _stamp ) return;
			if ( entry.Serial != _serial ) _role.Text = entry.Role;
			_serial = entry.Serial;
			_stamp = entry.Stamp;
			_name.IsRich = true;
			_name.Text = entry.Markup;
			return;
		}

		var name = owner is null ? "" : owner.DisplayName ?? "";
		if ( _serial == -1 && name == _plainName ) return;
		_serial = -1;
		_plainName = name;
		_role.Text = "PLAYER";
		_name.IsRich = false;
		_name.Text = name;
	}

	public void Conceal()
	{
		_alpha = 0f;
		_traced = false;
		SetShown( false );
	}

	void SetShown( bool on )
	{
		if ( on == _displayed ) return;
		_displayed = on;
		Style.Display = on ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
	}
}
