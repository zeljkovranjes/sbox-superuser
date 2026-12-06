/// <summary>
/// What Superuser needs from the game it runs in, beyond the engine. A game's adapter derives from this and sits on
/// Superuser's object next to <see cref="SuperuserHost"/> (so it exists on every machine); members name only engine
/// types. Without one, Superuser runs with no game admins, no voice gag, no grab hooks, no game settings and no
/// vanish (there are no bodies to hide).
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

	/// <summary>
	/// On the host: the game's own settings Superuser may change, as JSON {"settings":[{"key","title","description",
	/// "group","section","kind","min","max","step","choices":[],"value","default"}]} (kind bool, number, integer, choice
	/// or text; section "" or "settings" for the shared page). "value" is left out when the game can't read it; then
	/// "last" may hold the value the adapter last saw applied (shown as last seen, the Undo goes back to it, never used to
	/// refuse a change as unchanged), else a change has no Undo. "default" is left out when it has none (then reset is
	/// refused). "" when the game has none. Called when the menu or a command needs it: keep it cheap; the same text is
	/// parsed once.
	/// </summary>
	public virtual string GameSettings() => "";

	/// <summary>
	/// On the host: changes one of the game's settings after Superuser checked the caller may (admin.settings.edit or
	/// admin.settings.&lt;key&gt;), audited it and journaled the intent; <c>caller</c> is null for the server console.
	/// Null when it changed, else why not in plain words.
	/// </summary>
	public virtual string ChangeGameSetting( Connection caller, string key, string value ) => "This game has no settings Superuser can change.";

	/// <summary>
	/// On every machine: the player's body (the root object of their pawn) while it is in the scene and active, or
	/// null (dead, not spawned yet, or hidden here already). Vanish hides and refuses damage to this object.
	/// </summary>
	public virtual GameObject Body( Connection player ) => null;

	/// <summary>
	/// On a machine that may not see a vanished player: hides their body here, as the engine's own network culling
	/// would (the object goes inactive: no rendering, collision, sounds, voice or nameplate).
	/// </summary>
	public virtual void Conceal( GameObject body )
	{
		body.Enabled = false;
	}

	/// <summary>Shows a body <see cref="Conceal"/> hid again (the vanish ended, or this player may see them now).</summary>
	public virtual void Reveal( GameObject body )
	{
		body.Enabled = true;
	}

	/// <summary>
	/// On every machine, each frame while anyone is vanished (and once more with an empty set after): hide the
	/// vanished players from the game's own player lists (<c>canSee</c> false), or mark them there for staff.
	/// </summary>
	public virtual void ShowVanished( HashSet<string> vanished, bool canSee )
	{
	}

	/// <summary>
	/// On a vanished player's own machine, at the start of each tick before their controller reads the input: take
	/// away the actions that would show them or touch the world (shooting, using, dropping, spraying).
	/// </summary>
	public virtual void Quiet()
	{
	}
}
