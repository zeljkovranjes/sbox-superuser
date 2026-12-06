/// <summary>
/// Put on an object's root by each machine itself (never networked or saved). Sandbox asks the object before a
/// physgun grab, a hand pickup or a tool selection, on the player's machine and on the host: the host decides with
/// its state, other machines with the pairs it published. On the host it also notes when the object is held and let go.
/// </summary>
public sealed class SuperuserPropProtectionHook : Component, IPhysgunEvent, ICarryEvent, IToolgunEvent
{
	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( e.Cancelled ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		if ( net is not null && !net.MayTouch( e.Grabber, GameObject, SuperuserPropProtectionNet.GuardPhysgun ) ) e.Cancelled = true;
	}

	public void OnPhysgunPickup()
	{
		Handled( true );
	}

	public void OnPhysgunDrop()
	{
		Handled( false );
	}

	public void OnCarryGrab( PlayerCarryEvent e )
	{
		if ( e.Cancelled ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		var player = e.Player is null ? null : e.Player.Network.Owner;
		if ( net is not null && !net.MayTouch( player, GameObject, SuperuserPropProtectionNet.GuardCarry ) ) e.Cancelled = true;
	}

	public void OnCarryPickup( Player player )
	{
		Handled( true );
	}

	public void OnCarryDrop( Player player, bool thrown )
	{
		Handled( false );
	}

	public void OnToolgunSelect( IToolgunEvent.SelectEvent e )
	{
		if ( e.Cancelled ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		if ( net is null || net.MayTouch( e.User, GameObject, SuperuserPropProtectionNet.GuardToolgun ) ) return;
		e.Cancelled = true;
		net.SelectRefused( GameObject );
	}

	void Handled( bool held )
	{
		var net = SuperuserPropProtectionNet.Find( Scene );
		if ( net is not null ) net.Handled( GameObject, held );
	}

	/// <summary>Hooks an object's root on this machine (once).</summary>
	public static void Attach( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return;
		var root = target.Root;
		if ( root.Components.Get<SuperuserPropProtectionHook>() is not null ) return;
		var hook = root.Components.Create<SuperuserPropProtectionHook>();
		hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
	}
}
