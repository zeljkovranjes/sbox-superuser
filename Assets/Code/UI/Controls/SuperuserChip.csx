/// <summary>
/// A small chip for a notice or an action's state: a word on a quiet tone with a dot before it. "pending" pulses the
/// dot until the result comes; "ok", "warn" and "error" colour the dot (green, amber, red: outcomes only) and the new
/// words fade in once. "" is neutral.
/// </summary>
public sealed class SuperuserChip : Sandbox.UI.Panel
{
	Sandbox.UI.Label _text;
	string _state = "";

	public SuperuserChip( string text, string state )
	{
		AddClass( "superuser-chip" );
		AddChild<Sandbox.UI.Panel>( "chip-dot" );
		_text = AddChild( new Sandbox.UI.Label( "" ) );
		Set( text, state );
	}

	/// <summary>Shows <paramref name="text"/> in <paramref name="state"/> ("", "pending", "ok", "warn", "error"); nothing changes when both are the same.</summary>
	public void Set( string text, string state )
	{
		text = text ?? "";
		state = state ?? "";
		if ( text == _text.Text && state == _state ) return;
		var wasPending = _state == "pending";
		_text.Text = text;
		if ( _state != "" ) RemoveClass( _state );
		_state = state;
		if ( state != "" ) AddClass( state );
		// A pending chip turning into its result fades its new words in once
		SetClass( "result", wasPending && state != "pending" );
	}
}
