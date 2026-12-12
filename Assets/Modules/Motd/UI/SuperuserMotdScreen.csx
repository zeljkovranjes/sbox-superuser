/// <summary>
/// The message of the day on a player's screen: a client-only object with its own <c>ScreenPanel</c>, made the first
/// time the message shows. Open, the screen is dimmed and takes the mouse; the window sits in the middle (smaller
/// screens shrink it to fit); its close button (and Escape, once the wait is over) puts everything away again.
/// </summary>
public sealed class SuperuserMotdScreen : PanelComponent
{
	const string ObjectName = "Superuser MOTD Screen";
	const float Margin = 40f;

	SuperuserMotdView _view;
	SuperuserMotdDocument _document;
	bool _open;
	float _scale = -1f;

	public static void OpenIn( Scene scene, SuperuserMotdDocument document )
	{
		var screen = Ensure( scene );
		if ( screen is not null ) screen.Open( document );
	}

	public static void CloseIn( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var screen in scene.GetAllComponents<SuperuserMotdScreen>() )
			if ( screen.IsValid() ) screen.Close();
	}

	static SuperuserMotdScreen Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return null;
		foreach ( var existing in scene.GetAllComponents<SuperuserMotdScreen>() )
			if ( existing.IsValid() ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		var panel = holder.Components.Create<ScreenPanel>();
		panel.ZIndex = 230;
		return holder.Components.Create<SuperuserMotdScreen>();
	}

	public void Open( SuperuserMotdDocument document )
	{
		_document = document;
		if ( Panel is null ) return;
		Close();
		_open = true;
		Panel.Style.Set( "background-color", document.Background );
		Panel.Style.PointerEvents = Sandbox.UI.PointerEvents.All;
		Panel.Style.JustifyContent = Sandbox.UI.Justify.Center;
		Panel.Style.AlignItems = Sandbox.UI.Align.Center;
		Panel.Style.Width = Sandbox.UI.Length.Percent( 100f );
		Panel.Style.Height = Sandbox.UI.Length.Percent( 100f );
		_view = Panel.AddChild( new SuperuserMotdView() );
		_scale = -1f;
		System.Action closed = Close;
		_view.Closed = closed;
		var local = Connection.Local;
		_view.Show( document, local is null ? "" : local.DisplayName, Connection.All.Count.ToString() );
		Fit();
	}

	public void Close()
	{
		_open = false;
		if ( _view is not null && _view.IsValid() ) _view.Delete( true );
		_view = null;
		if ( Panel is null ) return;
		Panel.Style.Set( "background-color", "transparent" );
		Panel.Style.PointerEvents = Sandbox.UI.PointerEvents.None;
	}

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		if ( Panel is not null ) Panel.Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		if ( _document is not null && !_open ) Open( _document );
	}

	protected override void OnUpdate()
	{
		if ( !_open || _view is null ) return;
		Fit();
		// Escape is the window's while it is open: it closes it once the wait is over, never the game's menu
		if ( !Input.EscapePressed ) return;
		Input.EscapePressed = false;
		_view.TryClose();
	}

	// Smaller screens shrink the window to fit, keeping its shape
	void Fit()
	{
		var size = Panel.Box.Rect.Size * Panel.ScaleFromScreen;
		if ( size.x <= 0f || size.y <= 0f ) return;
		var scale = Math.Min( 1f, Math.Min( (size.x - Margin) / _document.Width, (size.y - Margin) / _document.Height ) );
		scale = MathF.Round( scale * 100f ) / 100f;
		if ( scale == _scale ) return;
		_scale = scale;
		_view.Style.Set( "transform", scale < 1f ? $"scale( {scale:0.00} )" : "none" );
	}
}
