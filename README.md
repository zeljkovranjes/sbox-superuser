Superuser
=========

[<img alt="github" src="https://img.shields.io/badge/github-zeljkovranjes/sbox--superuser-8da0cb?style=for-the-badge&labelColor=555555&logo=github" height="20">](https://github.com/zeljkovranjes/sbox-superuser)

This addon provides server administration for s&box's Sandbox: ranks with
immunity, moderation, gameplay settings, logs and an admin menu, extended by
add-ons such as CAnticheat.

It is a Workshop addon written as Breen scripts (`.csx`) under `Assets/`.

<br>

## Running it

Open `superuser.sbproj` in the s&box editor and press play. The admin menu
opens with **F6**.

<br>

## Screenshots

Staff with `admin.players.screenshot` (moderators by default) see what a
player's game shows: `/screenshot <player> [reason]`. The player's game
captures its own rendered frame, scales it to fit 1280×1280 and sends it to the
server as a JPEG; the viewer opens on the screen of whoever asked as soon as it
arrives (or with the reason it didn't). `/screenshots <player>` opens the
viewer on a player's kept screenshots, online or not, 20 to a page. The viewer
shows who was captured and when, who asked and why. **Save** writes a `.jpg`
to your own data folder (`superuser/saved-screenshots/`). Whoever took a
screenshot, and owners, can delete it. Staff see screenshots of players they
may act on and their own; owners see all.

The server keeps the last 200 screenshots (up to 64 MB on disk) in
`superuser/screenshots/`, removing the oldest first; every request and result
is in the audit log. Each staff member may ask for 4 in a row, then one every
15 s; each player is asked at most twice in a row, then once every 30 s, and
only once at a time. The server accepts only a whole baseline JPEG of the size
the player's game announced.

What a screenshot can't prove:

- It is the game's own rendered frame, without the game's UI. Overlays drawn
  outside the game (another program's window, a cheat drawing over the screen)
  never appear in it.
- A modified game can send any image it likes, so a screenshot that shows
  nothing wrong clears nobody.
- A game that doesn't answer within 20 s is recorded as **no answer**. That is
  worth noting in itself: an unmodified game answers.

Modules can ask for one too, e.g. as evidence for a flag:
`Superuser.RequestScreenshot( connection, reason )` returns the screenshot's id
(null when it can't be asked now), and `Superuser.ScreenshotStatus( id )` says
whether it arrived.

<br>

## Vanish

Staff with `admin.vanish` (moderators by default) can watch a player without
being seen: `/vanish`, and `/unvanish` to come back. While you are vanished,
players without `admin.vanish` don't see your body, hear your voice or
footsteps, or find you on the scoreboard or a nameplate, and they can't hurt
you. Staff who hold `admin.vanish` still see you, with the vanished icon over
your head and on your scoreboard row. A reminder shows at the top of your
screen.

Being vanished also limits what you can do: you deal no damage, and you can't
spawn, use tools, physgun or carry things, use, sit, drop, spray or kill
yourself. The server refuses damage, spawns, tools, physgun and carry grabs
itself; the rest your own game stops. `/vanish` is refused while you sit in a
seat or vehicle, and sitting down ends a vanish. Superuser commands still
work. A vanish ends when you leave, sit down or lose `admin.vanish`. It is
never saved. Both commands are in the audit log. Players without
`admin.vanish` can't name a vanished player in commands: to them they are
offline. Vanish needs a game Superuser can hide players in (Sandbox can).

What vanish can't do:

- A modified game can still reveal a vanished staff member: vanish hides you
  from ordinary players. Each player's own game does the hiding, and your
  position still reaches every player's game.
- Anything that isn't your body can still give you away: chat messages, props
  you spawned before vanishing, and anything another addon announces.

<br>

## Player-hosted games

When a player hosts from their own game, that player is an owner while they
host, and Superuser keeps its data in their data folder (`superuser/`).

When the host leaves and s&box hands the game to another player, Superuser
moves with it. The leaving host hands the new host its owners, ranks, bans,
gags, warnings, punishment rules, module switches and module settings and
files, unsaved changes included, and the new host enforces them at once.
Whoever hosted the game before stays an owner of it; the new host keeps the
rank they had and isn't made an owner for hosting. Menus carry on with the new
host.

The new host keeps that data in memory for the rest of the game: changes made
after the switch aren't saved to any disk, and the new host's own Superuser
data is left as it was. The leaving host's data stays as it was when they left.

What doesn't move: the audit and chat logs, backups, screenshots and the
ban-evasion identities (hashes of players' addresses and machines). The new
host starts those afresh, in memory. If nothing usable arrives (for example
the old host's Superuser hadn't finished loading), the new host runs Superuser
with no owners, ranks or bans until the game ends, and tells staff why.

Sandbox itself treats whoever hosts as an admin in its own menus; that is the
game's rule, not Superuser's.

<br>

#### License

Licensed under the [MIT license](LICENSE).
