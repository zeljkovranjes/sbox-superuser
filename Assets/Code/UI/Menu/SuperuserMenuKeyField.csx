/// <summary>
/// The menu key's field: shows the key ("Insert"); clicked, it waits for one ("Press a key"): Escape gives up, a
/// function key or other key that can't open the menu is refused with the reason, any other becomes the menu key. A
/// text field, so the key pressed goes to it and never to the game.
/// </summary>
public sealed class SuperuserMenuKeyField : Sandbox.UI.TextEntry
{
	const string Waiting = "Press a key";

	bool _waiting;
	string _shown = "";

	public SuperuserMenuKeyField()
	{
		AddClass( "superuser-field" );
		AddClass( "menu-key-field" );
		TooltipClass = "superuser-tooltip";
		Tooltip = "Click, then press a key. Escape cancels.";
		ShowKey();
	}

	public override void Tick()
	{
		base.Tick();
		if ( HasFocus == _waiting ) return;
		_waiting = HasFocus;
		SetClass( "waiting", _waiting );
		ShowKey();
	}

	void ShowKey()
	{
		var text = _waiting ? Waiting : SuperuserMenuKey.Label( SuperuserMenuKey.Key() );
		if ( text == _shown ) return;
		_shown = text;
		Text = text;
	}

	// Every key is the answer, none of them text
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		e.StopPropagation = true;
		if ( !_waiting ) return;
		var button = SuperuserMenuKey.Normalize( e.Button );
		if ( button == "escape" )
		{
			Blur();
			return;
		}
		if ( !SuperuserMenuKey.Set( button ) )
		{
			SuperuserToasts.Show( this, SuperuserMenuKey.Label( button ) + " can't open the menu: Escape, F1-F12, mouse buttons, Shift, Ctrl and Alt stay with the game. Pick another key.", "warn", "", null );
			return;
		}
		Blur();
		SuperuserToasts.Show( this, "The menu now opens with " + SuperuserMenuKey.Label( button ) + ".", "ok", "", null );
	}

	// Escape gives up waiting here, without closing the menu around it
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		e.StopPropagation();
		SuperuserEscape.Take();
		Blur();
	}

	public override void OnKeyTyped( char k )
	{
	}

	public override void OnPaste( string text )
	{
	}
}
