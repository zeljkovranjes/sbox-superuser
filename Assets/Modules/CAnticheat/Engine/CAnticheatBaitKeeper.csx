/// <summary>
/// On the host only (never networked, so players' machines don't see it): removes the bait player when the bait
/// check stops moving it (the check was turned off, or CAnticheat stopped), since a check that is off isn't ticked.
/// </summary>
public sealed class CAnticheatBaitKeeper : Component
{
	const double IdleSeconds = 2;

	/// <summary>When the bait check last moved it (RealTime).</summary>
	public double MovedAt { get; set; }

	protected override void OnUpdate()
	{
		if ( IsProxy || RealTime.Now - MovedAt <= IdleSeconds ) return;
		GameObject.Destroy();
	}
}
