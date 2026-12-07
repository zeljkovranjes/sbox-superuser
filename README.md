Superuser
=========

<img src="Assets/ui/branding/superuser-mark-readme.svg" alt="Superuser" width="88" align="right">

Superuser is an administration addon for s&box's [Sandbox], by chomnr. It adds
ranks with permissions and immunity, moderation and ban-evasion checks, audit
logs, an in-game admin menu and command bar, and a module system with gameplay,
prop protection, and anticheat tools. See the [documentation] for setup guides,
settings, and commands.

[Sandbox]: https://sbox.game/facepunch/sandbox

Subscribe to the Workshop addon to install it. On a player-hosted server, the
host is an owner automatically. On a dedicated server, Superuser prints a
one-time code to the server console; the first player to run `/claim <code>`
becomes its owner.

- **Ranks & immunity** — Built-in `owner`, `admin`, `moderator`, and `player`
  ranks plus custom ranks, each with an immunity level and exact permission
  keys. Lower ranks cannot act on higher ones, temporary ranks expire
  automatically (`/rank Alex moderator 7d`), and `/explain` shows why a player
  holds or lacks a permission.

- **Moderation & punishment ladders** — Kicks, online or offline bans by name
  or Steam ID, dedicated-server IP bans, voice gags, warnings, and staff notes,
  each with a punishment ID. Warning points escalate automatically, `/punish`
  steps through configured ladders within each rank's limits, `/amend` edits
  records while keeping history, and `/rollback` undoes a staff member's actions
  over a time window.

- **Ban evasion & join alerts** — Scores joining players against banned
  accounts using family sharing, client tokens, IP addresses, subnets, linked
  accounts, and similar names (`/evasion`) to alert staff or kick returning
  alts. Staff receive join alerts for returning offenders and can act on
  recently disconnected players (`/recent`, `/alerts`).

- **Admin menu & command bar** — Tap or hold **Insert** to open the admin menu
  (Home, Players, Bans, Commands, Settings, Ranks, Server, Logs, Modules, and
  module sections), pop out pinned windows, search with `Ctrl+K`, and reverse
  actions from Undo toasts. Press **/** for an autocomplete command bar filtered
  to the commands you may run.

- **Audit logs & screenshots** — State-changing actions are logged before
  execution and again with their outcome, filterable by command, staff member,
  target, and result, with retention settings and export (`/audit`). Capture and
  browse player screenshots with `/screenshot` and `/screenshots`.

- **Vanish & staff prefixes** — Hide staff during observation with `/vanish`
  and `/unvanish` so other players cannot see, hear, target, or hit them. Assign
  `[OWNER]`, `[ADMIN]`, `[MOD]`, or custom animated prefixes (`/prefix`) on
  scoreboards, nameplates, and body tags.

- **Gameplay & prop protection** — Per-rank health, armour, speeds, damage
  scales, starting and blocked weapons or tools, spawn limits, and rank
  protection, with `standard` and `build` presets. Prop protection restricts
  interaction to owners, buddies (`/buddy`), and higher ranks, with owner
  inspection (`/propowner`) and cleanup (`/cleanprops`).

- **Maps & server controls** — Browse and favourite maps with countdown map
  changes, plus freeze, jail, teleport, slay, god, strip, respawn, spectate,
  unstuck, announcements, restarts, scheduled actions, and server locking or
  whitelisting.

- **Modules & settings** — Extend Superuser by dropping a `SuperuserModule`
  script into any addon, with per-rank settings (`/set --rank`) and setting
  presets (`/preset`). Changes are saved before confirmation.

<br>

## Quick start

Press **Insert** to open the admin menu (tap to toggle, hold to peek) or **/**
to open the command bar. Without an Insert key, run `/menu` or
`/menu key <key>` from the command bar, or change either key in settings.

```console
/claim 3f9c2a7e1b04
/rank Alex moderator 7d
/ban Ralph 1d Prop spam on spawn
/history Ralph
/set gameplay.walk_speed 350 --rank admin
/vanish
```

<p>
  <img src="docs/images/command-bar.jpg" alt="The command bar with the ban form and an Undo toast" width="49%">
  <img src="docs/images/ranks.jpg" alt="The Ranks section with a rank's permissions" width="49%">
</p>
<p>
  <img src="docs/images/logs.jpg" alt="The audit log" width="49%">
  <img src="docs/images/prefixes.jpg" alt="The prefix editor" width="49%">
</p>

<br>

## CAnticheat

CAnticheat is Superuser's bundled anticheat module, by chomnr. It monitors
gameplay, physics, weapons, and network activity on the server, logs evidence
for each flag, and lets you configure how each check responds.

- **Presets & per-check tuning** — Switch between `off`, `lenient`, `standard`,
  and `strict` presets, or tune individual checks with actions (`log`, `block`,
  `kick`, `ban`), strike weights, cooldowns, and rank or player exemptions.

- **Dry run & silent mode** — Record flags and alert staff without acting on
  players or adding strikes (`canticheat.dryrun`), or enforce without showing
  detection reasons to players (`canticheat.silent`).

- **Strikes & escalation** — Accumulate weighted strikes that decay over time,
  trigger kicks or bans at configured thresholds, and review or clear them with
  `/ac` and `/acforgive`.

- **Evidence & automatic screenshots** — Every flag records measured values and
  recent samples in the CAnticheat menu, and optionally captures a
  cooldown-throttled player screenshot for staff with
  `admin.players.screenshot`.

- **Movement, weapon, prop, spawn & flood checks** — Server-side checks
  covering speed, fly, air jump, prop surf, teleport, fake lag, impossible
  angles, shot/ammo/spread validation, prop kill, prop grab/throw/drive and
  ownership, world and camera bounds, spawn and dupe guards, visual tampering,
  heartbeat and honeypots, command/spawn/join floods, and name abuse.

- **Optional aim checks** — Statistical `aimbot`, `psilent`, `silentaim`,
  `triggerbot`, and `wallhack` checks plus invisible bait targets, off by
  default for competitive servers that want them.

<p>
  <img src="docs/images/canticheat.jpg" alt="The CAnticheat section with its checks" width="49%">
</p>

<br>

## Example of a module

A module is a `SuperuserModule` script in any addon. Superuser discovers it
automatically, saves its settings, checks its permissions, and gives its
commands autocomplete, audit logging, and menu forms.

```csharp
public sealed class DocsGreeterModule : SuperuserModule
{
	public override string Id() => "greeter";
	public override string Title() => "Greeter";
	public override string Description() => "Answers /greet with the server's greeting.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( "greeter.greet", "Greet", "Run /greet.", "player" );
		Superuser.Setting( "greeter.message", "text", "Hello", 0, 0, "", "Greeting", "", "Greeting",
			"What /greet says before the name.", false );
		Superuser.Command( new SuperuserCommandDescriptor( "greet", "greeter.greet", "Say the server's greeting.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "Who to greet; you if left out." ).Optional() ) );
	}

	public override void OnCommand( string command, Connection caller )
	{
		var name = Superuser.HasArg( "name" ) ? Superuser.ArgText( "name" ) : caller?.DisplayName ?? "console";
		Superuser.Reply( $"{Superuser.SettingValue( "greeter.message" )}, {name}!" );
	}
}
```

```console
/set greeter.message "Welcome aboard"
/greet Alex
Welcome aboard, Alex!
```

See the [documentation] for the module API, command descriptors, and lifecycle
hooks.

<br>

## Bundled modules

Superuser includes six modules, all enabled by default and toggleable with
`/module`.

- **`canticheat`** — Server-side anticheat checks, presets, strike escalation,
  evidence logs, and automatic flag screenshots.
- **`gameplay`** — Per-rank health, armour, speeds, damage scales, weapon and
  tool rules, spawn limits, game speed, and rank protection.
- **`maps`** — Map browser, server favourites, recent maps, and map-change
  countdowns.
- **`playercommands`** — Freeze, jail, teleport, slay, god, strip, respawn,
  spectate, unstuck, announcements, scheduled actions, and server locking.
- **`prefixes`** — Custom and animated rank or player prefixes on scoreboards,
  nameplates, and body tags.
- **`propprotection`** — Prop ownership, buddy sharing (`/buddy`), owner
  inspection (`/propowner`), and prop cleanup (`/cleanprops`).

<br>

## Documentation

Guides for server setup, permissions, CAnticheat tuning, commands, and writing
modules are available at [sbox.chomnr.com/superuser][documentation].

[documentation]: https://sbox.chomnr.com/superuser

<br>

#### License

<sup>
Licensed under the <a href="LICENSE">MIT license</a>.
</sup>
