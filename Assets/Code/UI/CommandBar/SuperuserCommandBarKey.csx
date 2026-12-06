/// <summary>
/// The key that opens the command bar: / until the player changes it (Sandbox binds no action to it, and it reaches
/// scripts). Kept per player in <c>superuser/ui.json</c> as "commandbar/key" (the engine's button name in lower case),
/// written at once when changed. Keys typed into a text field (the chat box, the menu's fields) never reach it.
/// </summary>
public static class SuperuserCommandBarKey
{
	public const string Default = "slash";
	const string MemoryKey = "commandbar/key";

	/// <summary>The key's button name ("slash").</summary>
	public static string Key()
	{
		var key = SuperuserMenuKey.Normalize( SuperuserUiMemory.Get( MemoryKey, Default ) );
		return key == "" ? Default : key;
	}

	/// <summary>
	/// Makes <paramref name="button"/> the command bar's key, written at once; "" when it was taken, else why not
	/// (a key the game keeps, or the menu's own key).
	/// </summary>
	public static string Set( string button )
	{
		var name = SuperuserMenuKey.Normalize( button );
		if ( !SuperuserMenuKey.Usable( name ) ) return SuperuserMenuKey.Label( name ) + " can't open the command bar: the game keeps it.";
		if ( name == SuperuserMenuKey.Key() ) return SuperuserMenuKey.Label( name ) + " already opens the menu.";
		SuperuserUiMemory.Set( MemoryKey, name );
		SuperuserUiMemory.Flush( true );
		return "";
	}

	/// <summary>What the key is called on screen ("/", "Home").</summary>
	public static string Label( string key ) => SuperuserMenuKey.Label( key );
}
