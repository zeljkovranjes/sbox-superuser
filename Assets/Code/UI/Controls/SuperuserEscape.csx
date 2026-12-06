/// <summary>
/// One owner for Escape: the menu backs out one level when the game sees Escape. A control that keeps an Escape for
/// itself (a field closing its suggestions, a key field giving up, find closing) calls <see cref="Take"/>, and the
/// menu then leaves that press alone. Kept on <see cref="SuperuserUiSystem"/> (no mutable statics in scripts).
/// </summary>
public static class SuperuserEscape
{
	// The engine raises the panel's escape and the game's EscapePressed in the same frame; this covers a long one
	const float SameFrameSeconds = 0.1f;

	/// <summary>This Escape was used here: the menu doesn't back out for it.</summary>
	public static void Take()
	{
		var system = SuperuserUiSystem.Current();
		if ( system is not null ) system.EscapeTakenAt = RealTime.Now;
	}

	/// <summary>Whether a control kept the Escape pressed now.</summary>
	public static bool Taken()
	{
		var system = SuperuserUiSystem.Current();
		return system is not null && RealTime.Now - system.EscapeTakenAt < SameFrameSeconds;
	}
}
