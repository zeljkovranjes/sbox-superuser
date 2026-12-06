/// <summary>
/// Put on an object's root on the host (never networked or saved): Sandbox asks the grabbed object itself whether a
/// physgun grab or a hand pickup may happen, so this hands that question to the modules.
/// </summary>
public sealed class SuperuserGrabHook : Component, IPhysgunEvent, ICarryEvent
{
	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( e.Cancelled ) return;
		var host = SuperuserHost.Find( Scene );
		if ( host is null || host.State is null ) return;
		if ( host.State.Modules.Grabbing( host.State, e.Grabber, GameObject, false ) ) e.Cancelled = true;
	}

	public void OnCarryGrab( PlayerCarryEvent e )
	{
		if ( e.Cancelled ) return;
		var host = SuperuserHost.Find( Scene );
		if ( host is null || host.State is null ) return;
		var player = e.Player is null ? null : e.Player.Network.Owner;
		if ( host.State.Modules.Grabbing( host.State, player, GameObject, true ) ) e.Cancelled = true;
	}
}
