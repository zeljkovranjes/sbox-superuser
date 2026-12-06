/// <summary>
/// Sandbox's explosion events for CAnticheat's movement checks (<see cref="CAnticheatMotionCheck.Blast"/>): a component
/// on CAnticheat's host-only object, put there by the first movement check and gone when CAnticheat stops. Hears every
/// blast Sandbox sets off, also those whose damage god mode drops before any damage event (their knockback still throws
/// the player).
/// </summary>
public sealed class CAnticheatBlastHook : Component, Global.IExplosionEvents
{
	const double FaultSeconds = 10;

	double _faultedAt = -100;

	public CAnticheatMotionCheck Check { get; set; }

	public void OnExploded( ExplosionEvent e, GameObject explosion )
	{
		var check = Check;
		if ( check is null || e is null || e.Cancelled ) return;
		try
		{
			check.Blast( e.Position, e.Radius );
		}
		catch ( Exception ex )
		{
			if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
			_faultedAt = RealTime.Now;
			Log.Warning( "CAnticheat: an explosion couldn't be looked at: " + ex.Message );
		}
	}
}
