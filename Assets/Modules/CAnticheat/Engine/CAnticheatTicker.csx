/// <summary>
/// Drives CAnticheat on the host: a component on a host-only object that CAnticheat makes when it starts and destroys
/// when it stops; its update is CAnticheat's tick.
/// </summary>
public sealed class CAnticheatTicker : Component
{
	public CAnticheatModule Module { get; set; }

	protected override void OnUpdate()
	{
		var module = Module;
		if ( module is not null ) module.Tick();
	}
}
