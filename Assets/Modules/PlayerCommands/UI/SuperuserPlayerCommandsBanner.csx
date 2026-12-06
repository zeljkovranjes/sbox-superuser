/// <summary>
/// An announcement across the middle of the screen for a few seconds (every machine, never networked). Styled in code,
/// because joins of an editor-hosted game receive no stylesheets: the platform's look (Poppins, white on a dark,
/// blurred band), above the HUD and ignoring the mouse.
/// </summary>
public sealed class SuperuserPlayerCommandsBanner : PanelComponent
{
	Label _text;
	float _until = -100f;
	string _pending = "";

	public static SuperuserPlayerCommandsBanner Create( Scene scene )
	{
		if ( scene is null ) return null;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser announcement";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 900;
		return holder.Components.Create<SuperuserPlayerCommandsBanner>();
	}

	/// <summary>Shows the text for <c>seconds</c>, replacing the one showing.</summary>
	public void Show( string text, float seconds )
	{
		_pending = text ?? "";
		_until = RealTime.Now + seconds;
		if ( _text is null ) return;
		_text.Text = _pending;
		Panel.Style.Opacity = 1f;
	}

	protected override void OnTreeFirstBuilt()
	{
		var root = Panel;
		root.Style.Position = PositionMode.Absolute;
		root.Style.Left = Length.Percent( 0f );
		root.Style.Top = Length.Percent( 22f );
		root.Style.Width = Length.Percent( 100f );
		root.Style.JustifyContent = Justify.Center;
		root.Style.PointerEvents = PointerEvents.None;
		root.Style.Opacity = RealTime.Now < _until ? 1f : 0f;

		var band = root.AddChild<Panel>();
		band.Style.BackgroundColor = new Color( 0.05f, 0.06f, 0.09f, 0.78f );
		band.Style.BackdropFilterBlur = Length.Pixels( 10f );
		band.Style.PaddingLeft = Length.Pixels( 28f );
		band.Style.PaddingRight = Length.Pixels( 28f );
		band.Style.PaddingTop = Length.Pixels( 14f );
		band.Style.PaddingBottom = Length.Pixels( 14f );
		band.Style.BorderTopLeftRadius = Length.Pixels( 6f );
		band.Style.BorderTopRightRadius = Length.Pixels( 6f );
		band.Style.BorderBottomLeftRadius = Length.Pixels( 6f );
		band.Style.BorderBottomRightRadius = Length.Pixels( 6f );
		band.Style.MaxWidth = Length.Percent( 60f );

		_text = band.AddChild<Label>();
		_text.Style.FontFamily = "Poppins";
		_text.Style.FontSize = Length.Pixels( 26f );
		_text.Style.FontWeight = 600;
		_text.Style.FontColor = new Color( 0.95f, 0.96f, 0.98f );
		_text.Style.TextAlign = TextAlign.Center;
		_text.Text = _pending;
	}

	protected override void OnUpdate()
	{
		if ( Panel is null || _until < 0f || RealTime.Now < _until ) return;
		_until = -100f;
		Panel.Style.Opacity = 0f;
	}
}
