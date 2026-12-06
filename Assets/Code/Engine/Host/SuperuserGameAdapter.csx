/// <summary>
/// What Superuser needs from the game it runs in, beyond the engine. A game's adapter derives from this and sits on
/// Superuser's object next to <see cref="SuperuserHost"/> (so it exists on every machine); members name only engine
/// types. Without one, Superuser runs with no game admins, no voice gag and no grab hooks.
/// </summary>
public class SuperuserGameAdapter : Component
{
	/// <summary>On the host: whether the game counts this player as an admin (an owner while online).</summary>
	public virtual bool IsGameAdmin( Connection connection ) => false;

	/// <summary>Whether this game can stop a player's voice reaching everyone.</summary>
	public virtual bool CanGag() => false;

	/// <summary>On every machine, about once a second: stop playing these players' voices (comma separated Steam IDs).</summary>
	public virtual void Silence( string gagged )
	{
	}

	/// <summary>On the host: physgun grabs and pickups of this object reach the modules.</summary>
	public virtual void Watch( GameObject target )
	{
	}
}
