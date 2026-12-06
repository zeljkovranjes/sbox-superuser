/// <summary>
/// The base of every CAnticheat check: a class with a public parameterless constructor, found in the loaded scripts
/// (any addon may add one). Say what it looks for (<see cref="Title"/>, <see cref="Description"/>) and what it can't
/// see (<see cref="Blind"/>); declare its settings in <see cref="Define"/> with <see cref="Setting"/> (a value per
/// preset: Lenient, Standard, Strict) and read them with <see cref="Number"/> / <see cref="Text"/>; watch players
/// through the events (on the host, only while CAnticheat and the check are on) and <see cref="OnTick"/>; report with
/// <see cref="Flag"/>, which records the flag with its evidence, alerts staff and takes the action the admin chose,
/// and says whether to block what was flagged. Members name only engine types, so a check in any addon can derive from it.
/// </summary>
public class CAnticheatCheck
{
	// What this base writes is kept in public properties with private setters, made on first use: Breen refuses a
	// base-class method writing a private or protected field or property of a derived instance ("SetMember '_module'
	// is unavailable on CAnticheatFloodsCheck for these arguments", VM 2026-12-06), and runs a base class's field
	// initializers in the derived constructor, where they can't be set either.

	/// <summary>CAnticheat's runtime (from <see cref="Bind"/>), typed object because a script base class may not name script types.</summary>
	public object Runtime { get; private set; }

	/// <summary>The check's number and bool settings now (from <see cref="StoreNumber"/>); read them with <see cref="Number"/>.</summary>
	public Dictionary<string, double> SettingNumbers { get; private set; }

	/// <summary>The check's list settings now (from <see cref="StoreText"/>); read them with <see cref="Text"/>.</summary>
	public Dictionary<string, string> SettingTexts { get; private set; }

	/// <summary>A unique lowercase key ("floods"): its settings are canticheat.&lt;id&gt;.*.</summary>
	public virtual string Id() => "";

	public virtual string Title() => Id();

	/// <summary>One or two sentences: what it catches.</summary>
	public virtual string Description() => "";

	/// <summary>What it can't see, so admins don't read silence as innocence.</summary>
	public virtual string Blind() => "";

	/// <summary>The actions it can take, comma separated (block only where it can stop the flagged act).</summary>
	public virtual string Actions() => "log,block,kick,ban";

	/// <summary>Declares its settings with <see cref="Setting"/>; called once when CAnticheat starts.</summary>
	public virtual void Define()
	{
	}

	/// <summary>
	/// About ten times a second: look at no more than <paramref name="budget"/> players this time (pick up where the
	/// last tick stopped), so the work spreads over frames.
	/// </summary>
	public virtual void OnTick( int budget )
	{
	}

	/// <summary>A player's command request reached Superuser.</summary>
	public virtual void OnRequest( Connection player )
	{
	}

	/// <summary>A module moved the player on purpose (a staff teleport, a slap): what their movement does next is its doing.</summary>
	public virtual void OnMoved( Connection player )
	{
	}

	/// <summary>A player is about to spawn something; <see cref="Flag"/> returning true means: cancel it with Superuser.Cancel().</summary>
	public virtual void OnSpawn( Connection player )
	{
	}

	/// <summary>A player's tool is about to act; cancel as in <see cref="OnSpawn"/>.</summary>
	public virtual void OnTool( Connection player, GameObject tool )
	{
	}

	/// <summary>Something is about to damage <paramref name="victim"/>; <paramref name="attacker"/> may be null.</summary>
	public virtual void OnDamage( GameObject victim, GameObject attacker )
	{
	}

	public virtual void OnJoin( Connection player )
	{
	}

	/// <summary>The player left: forget what was kept about them.</summary>
	public virtual void OnLeave( Connection player )
	{
	}

	/// <summary>
	/// Declares a setting (in <see cref="Define"/>): <paramref name="kind"/> "number", "integer", "bool" or "list"
	/// (comma separated words); the title carries the unit ("Spawns per 10 s"); a value per preset (the same three
	/// for a setting presets leave alone); advanced settings are folded in the menu.
	/// </summary>
	public virtual void Setting( string name, string kind, string title, string description, double min, double max, string lenient, string standard, string strict, bool advanced )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is not null ) module.Declare( this, name, kind, title, description, min, max, lenient, standard, strict, advanced );
	}

	/// <summary>A number or bool setting's value now (bools read 1 or 0); 0 for one it didn't declare.</summary>
	public virtual double Number( string name ) => SettingNumbers is not null && SettingNumbers.ContainsKey( name ) ? SettingNumbers[name] : 0;

	/// <summary>A list setting's value now ("" for one it didn't declare).</summary>
	public virtual string Text( string name ) => SettingTexts is not null && SettingTexts.ContainsKey( name ) ? SettingTexts[name] : "";

	/// <summary>Whether the check looks at this player: CAnticheat and the check are on, and the player isn't exempt.</summary>
	public virtual bool Watching( Connection player )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.Watching( this, player );
	}

	/// <summary>
	/// Reports the player: <paramref name="reason"/> in plain words ("32 spawns in 10 s, limit 25"). Recorded with
	/// the last 30 s of the player's evidence, at most once per player every few seconds (the cooldown setting).
	/// True when the action means stopping what was flagged (block, kick or ban, not in a dry run).
	/// </summary>
	public virtual bool Flag( Connection player, string reason )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.Raise( this, player, reason );
	}

	/// <summary>Whether the player holds a staff rank (above the rank everyone starts with).</summary>
	public virtual bool IsStaff( Connection player )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.IsStaff( player );
	}

	/// <summary>The names of the staff online, but for <paramref name="except"/>.</summary>
	public virtual List<string> StaffNames( Connection except )
	{
		var module = Runtime as CAnticheatModule;
		return module is null ? new List<string>() : module.StaffNames( except );
	}

	/// <summary>CAnticheat: hands the check its runtime (once, before <see cref="Define"/>).</summary>
	public virtual void Bind( object module )
	{
		Runtime = module;
	}

	/// <summary>CAnticheat: a number setting's current value.</summary>
	public virtual void StoreNumber( string name, double value )
	{
		if ( SettingNumbers is null ) SettingNumbers = new Dictionary<string, double>();
		SettingNumbers[name] = value;
	}

	/// <summary>CAnticheat: a list setting's current value.</summary>
	public virtual void StoreText( string name, string value )
	{
		if ( SettingTexts is null ) SettingTexts = new Dictionary<string, string>();
		SettingTexts[name] = value ?? "";
	}
}
