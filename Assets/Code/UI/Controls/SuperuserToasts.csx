/// <summary>
/// Toasts at the bottom centre of the root: 400 wide on a raised surface (no rule down a side), a 6px dot in the
/// outcome's colour before the message, and an optional action (Undo) inside. At most three stacked; each stays 4s,
/// 8s with an action (and while hovered), rises 6px as it enters (150ms) and fades out (200ms).
/// </summary>
public sealed class SuperuserToasts : Sandbox.UI.Panel
{
	const int MostShown = 3;
	const float Seconds = 4f;
	const float ActionSeconds = 8f;
	const float ExitSeconds = 0.2f;

	List<Sandbox.UI.Panel> _toasts = new List<Sandbox.UI.Panel>();
	List<float> _until = new List<float>();

	/// <summary>
	/// Shows a toast over the menu that <paramref name="anyPanel"/> is in. Does nothing when that panel has left the
	/// tree (an answer that arrives after its page closed).
	/// </summary>
	/// <param name="kind">"info" (neutral), "ok" (green), "warn" (amber) or "error" (red): the dot's colour, for outcomes only.</param>
	/// <param name="actionLabel">The action's words ("Undo"), or "" for none; ignored without an action.</param>
	public static void Show( Sandbox.UI.Panel anyPanel, string text, string kind, string actionLabel, System.Action action )
	{
		ShowReplacing( anyPanel, "", text, kind, actionLabel, action );
	}

	/// <summary>
	/// As <see cref="Show"/>, but a toast of the same <paramref name="slot"/> still shown leaves first: a feature's new
	/// answer replaces its last (one Undo offered at a time) instead of stacking. "" replaces nothing.
	/// </summary>
	public static void ShowReplacing( Sandbox.UI.Panel anyPanel, string slot, string text, string kind, string actionLabel, System.Action action )
	{
		if ( anyPanel is null || !anyPanel.IsValid() ) return;
		var root = SuperuserLayer.Host( anyPanel );
		if ( root is null || !root.IsValid() ) return;
		SuperuserToasts host = null;
		foreach ( var child in root.Children )
		{
			if ( child is SuperuserToasts found ) host = found;
		}
		if ( host is null ) host = root.AddChild( new SuperuserToasts() );
		var tag = (slot ?? "") == "" ? "" : "slot-" + slot;
		if ( tag != "" ) host.LeaveTagged( tag );
		var toast = host.Add( text ?? "", kind ?? "info", action is null ? "" : actionLabel ?? "", action );
		if ( tag != "" ) toast.AddClass( tag );
	}

	// Every toast still shown with class tag leaves
	void LeaveTagged( string tag )
	{
		for ( int i = 0; i < _toasts.Count; i++ )
			if ( _toasts[i].HasClass( tag ) ) Leave( _toasts[i] );
	}

	public SuperuserToasts()
	{
		AddClass( "superuser-toasts" );
	}

	Sandbox.UI.Panel Add( string text, string kind, string actionLabel, System.Action action )
	{
		var toast = AddChild<Sandbox.UI.Panel>( "superuser-toast" );
		toast.AddClass( kind );
		toast.AddChild<Sandbox.UI.Panel>( "toast-mark" );
		toast.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "toast-text" );
		if ( actionLabel != "" && action is not null )
		{
			System.Action run = () =>
			{
				action();
				Leave( toast );
			};
			toast.AddChild( new SuperuserButton( actionLabel, "ghost", run ) );
		}
		_toasts.Add( toast );
		_until.Add( RealTime.Now + (actionLabel != "" ? ActionSeconds : Seconds) );

		// The oldest go when a fourth comes
		var extra = Live() - MostShown;
		for ( int i = 0; i < _toasts.Count && extra > 0; i++ )
		{
			if ( _toasts[i].HasClass( "leaving" ) ) continue;
			Leave( _toasts[i] );
			extra--;
		}
		return toast;
	}

	int Live()
	{
		var live = 0;
		foreach ( var toast in _toasts ) if ( !toast.HasClass( "leaving" ) ) live++;
		return live;
	}

	void Leave( Sandbox.UI.Panel toast )
	{
		var i = _toasts.IndexOf( toast );
		if ( i < 0 || toast.HasClass( "leaving" ) ) return;
		toast.AddClass( "leaving" );
		_until[i] = RealTime.Now + ExitSeconds;
	}

	public override void Tick()
	{
		base.Tick();
		for ( int i = _toasts.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now < _until[i] ) continue;
			// Hovered toasts wait
			if ( !_toasts[i].HasClass( "leaving" ) && _toasts[i].HasHovered ) continue;

			if ( _toasts[i].HasClass( "leaving" ) )
			{
				_toasts[i].Delete( false );
				_toasts.RemoveAt( i );
				_until.RemoveAt( i );
			}
			else Leave( _toasts[i] );
		}
	}
}
