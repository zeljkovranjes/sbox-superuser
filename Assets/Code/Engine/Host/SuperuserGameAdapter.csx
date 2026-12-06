/// <summary>
/// What Superuser needs from the game it runs in, beyond the engine. A game's adapter derives from this and sits on
/// Superuser's object next to <see cref="SuperuserHost"/> (so it exists on every machine); members name only engine
/// types. Without one, Superuser runs with no game admins, no voice gag, no grab hooks and no game settings.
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
}
