/// <summary>
/// Dev-only (outside Assets/, never shipped): a full-screen Superuser root for testing windows the menu will host
/// (the screenshot viewer). A test puts it on a GameObject with a ScreenPanel and opens windows on <see cref="Root"/>.
/// </summary>
public sealed class SuperuserTestUiRoot : PanelComponent
{
	SuperuserTooltip _tooltip;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		_tooltip = SuperuserUiRoot.Prepare( Panel );
		Panel.Style.Position = Sandbox.UI.PositionMode.Absolute;
		Panel.Style.Left = Length.Pixels( 0 );
		Panel.Style.Top = Length.Pixels( 0 );
		Panel.Style.Width = Length.Percent( 100 );
		Panel.Style.Height = Length.Percent( 100 );
	}

	protected override void OnUpdate()
	{
		if ( _tooltip is not null ) _tooltip.Follow();
	}

	/// <summary>The root panel of the scene's test root, or null.</summary>
	public static Sandbox.UI.Panel Root( Scene scene )
	{
		var root = scene.GetAllComponents<SuperuserTestUiRoot>().FirstOrDefault();
		return root is null ? null : root.Panel;
	}
}
