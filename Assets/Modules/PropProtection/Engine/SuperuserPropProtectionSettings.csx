/// <summary>
/// The module's settings: declared in its Start, cached here whenever one changes (the host reads them every frame).
/// The block-lists are read per player, since a rank can have its own, and parsed once per distinct value.
/// </summary>
public sealed class SuperuserPropProtectionSettings
{
	public const string Physgun = "propprotection.physgun";
	public const string Toolgun = "propprotection.toolgun";
	public const string Carry = "propprotection.carry";
	public const string Damage = "propprotection.damage";
	public const string CleanupMinutes = "propprotection.cleanup_minutes";
	public const string PropKill = "propprotection.prop_kill";
	public const string PropKillSeconds = "propprotection.prop_kill_seconds";
	public const string Ghosting = "propprotection.ghosting";
	public const string BlockedModels = "propprotection.blocked_models";
	public const string BlockedEntities = "propprotection.blocked_entities";
	public const string BlockedTools = "propprotection.blocked_tools";

	public const string PropKillOff = "off";
	public const string PropKillNoDamage = "no_damage";
	public const string PropKillPassThrough = "pass_through";

	const int MaximumParsed = 64;

	Dictionary<string, List<string>> _parsed = new Dictionary<string, List<string>>();

	public bool GuardPhysgun { get; private set; } = true;
	public bool GuardToolgun { get; private set; } = true;
	public bool GuardCarry { get; private set; } = true;
	public bool GuardDamage { get; private set; } = true;
	public long CleanupSeconds { get; private set; } = 600;
	public string PropKillMode { get; private set; } = PropKillNoDamage;
	public float PropKillWindow { get; private set; } = 5f;
	public bool GhostSpawns { get; private set; } = true;

	/// <summary>Reads every setting again (at start, and when staff change one).</summary>
	public void Read()
	{
		GuardPhysgun = Superuser.SettingBool( Physgun );
		GuardToolgun = Superuser.SettingBool( Toolgun );
		GuardCarry = Superuser.SettingBool( Carry );
		GuardDamage = Superuser.SettingBool( Damage );
		CleanupSeconds = (long)Superuser.SettingNumber( CleanupMinutes ) * 60;
		PropKillMode = Superuser.SettingValue( PropKill );
		PropKillWindow = (float)Superuser.SettingNumber( PropKillSeconds );
		GhostSpawns = Superuser.SettingBool( Ghosting );
	}

	/// <summary>A block-list as it applies to this player's rank.</summary>
	public List<string> Blocked( string key, Connection player )
	{
		var text = Superuser.SettingFor( key, player ) ?? "";
		if ( _parsed.ContainsKey( text ) ) return _parsed[text];
		if ( _parsed.Count >= MaximumParsed ) _parsed.Clear();
		var entries = SuperuserPropProtectionBlocklist.Parse( text );
		_parsed[text] = entries;
		return entries;
	}

	/// <summary>Declares the settings (in the module's Start).</summary>
	public static void Declare()
	{
		Superuser.Setting( Physgun, "bool", "true", 0, 0, "", "Protection", "", "Physgun", "Only the owner, their buddies and higher ranks may move a prop with the physgun.", false );
		Superuser.Setting( Toolgun, "bool", "true", 0, 0, "", "Protection", "", "Toolgun", "Only the owner, their buddies and higher ranks may use tools (the remover too) on a prop.", false );
		Superuser.Setting( Carry, "bool", "true", 0, 0, "", "Protection", "", "Pick up", "Only the owner, their buddies and higher ranks may pick a prop up by hand.", false );
		Superuser.Setting( Damage, "bool", "true", 0, 0, "", "Protection", "", "Damage",
			"Nobody else can damage, break, ignite or explode a prop. The owner's first hit unlocks it for a few seconds.", false );
		Superuser.Setting( CleanupMinutes, "integer", "10", 0, 1440, "", "Players who leave", "", "Remove props after (minutes)",
			"Props of a player who left are removed this long after; they come back under the player's name if they return first. 0 keeps them.", false );
		Superuser.Setting( PropKill, "choice", PropKillNoDamage, 0, 0, PropKillOff + "," + PropKillNoDamage + "," + PropKillPassThrough, "Prop kills", "", "Prop kills",
			"no_damage: props a player holds or threw recently can't hurt players. pass_through: they also pass through players. off: Sandbox decides.", false );
		Superuser.Setting( PropKillSeconds, "number", "5", 0, 60, "", "Prop kills", "", "Seconds after letting go",
			"How long a dropped or thrown prop still counts as held.", true );
		Superuser.Setting( Ghosting, "bool", "true", 0, 0, "", "Spawning", "", "Ghost props spawned inside players",
			"A prop spawned inside a player passes through players until nobody is inside it.", false );
		Superuser.Setting( BlockedModels, "list", "", 0, 0, "", "Block-lists", "", "Blocked models",
			"Models nobody of this rank may spawn: a path (models/props/oildrum.vmdl), a file name in any folder (oildrum.vmdl), a folder (models/props/*) or a cloud ident (facepunch.oildrum).", false );
		Superuser.Setting( BlockedEntities, "list", "", 0, 0, "", "Block-lists", "", "Blocked entities",
			"Entities nobody of this rank may spawn, matched like models (entities/thruster.sent, thruster.sent).", false );
		Superuser.Setting( BlockedTools, "list", "", 0, 0, "", "Block-lists", "", "Blocked tools",
			"Tools nobody of this rank may use (remover, balloon, weld, duplicator, ...).", false );
	}
}
