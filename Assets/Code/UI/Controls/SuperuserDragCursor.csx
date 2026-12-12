/// <summary>
/// Keeps a drag's cursor (a resize arrow) while the mouse leaves the thin handle it started on: a clear panel over the
/// whole UI shows that cursor until the drag ends. The pressed handle still gets the mouse's moves and its release (the
/// engine keeps sending them to the panel that was pressed), so the cover only decides what the cursor looks like.
/// </summary>
public sealed class SuperuserDragCursor : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _handle;

	public SuperuserDragCursor( Sandbox.UI.Panel handle, string cursor )
	{
		_handle = handle;
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.Left = Sandbox.UI.Length.Pixels( 0f );
		Style.Top = Sandbox.UI.Length.Pixels( 0f );
		Style.Width = Sandbox.UI.Length.Percent( 100f );
		Style.Height = Sandbox.UI.Length.Percent( 100f );
		Style.ZIndex = 100000;
		Style.PointerEvents = Sandbox.UI.PointerEvents.All;
		Style.Cursor = cursor;
	}

	/// <summary>Covers the UI that holds <paramref name="handle"/> with its cursor; give the result to <see cref="End"/>.</summary>
	public static SuperuserDragCursor Begin( Sandbox.UI.Panel handle )
	{
		var cursor = handle.ComputedStyle?.Cursor ?? "";
		if ( cursor == "" || cursor == "default" ) return null;
		var root = handle.FindRootPanel();
		if ( root is null ) return null;
		return root.AddChild( new SuperuserDragCursor( handle, cursor ) );
	}

	// A release the handle never heard (the window closed under the mouse) must not leave the cover over the UI
	public override void Tick()
	{
		base.Tick();
		if ( _handle is null || !_handle.IsValid() || !_handle.HasActive ) Delete( true );
	}

	public static void End( SuperuserDragCursor cover )
	{
		if ( cover is not null && cover.IsValid() ) cover.Delete( true );
	}
}
