/// <summary>Why a rank check came out the way it did.</summary>
public enum SuperuserRankOutcome
{
	/// <summary>The actor may do it.</summary>
	Allowed,
	/// <summary>The actor lacks the permission (or it isn't a known permission).</summary>
	Denied,
	/// <summary>The target's rank is higher, or equal while equal ranks may not act on each other.</summary>
	Immune,
	/// <summary>The target is an owner and the actor isn't.</summary>
	OwnerProtected,
	/// <summary>The actor targeted themself with an action against a player.</summary>
	SelfTarget,
}
