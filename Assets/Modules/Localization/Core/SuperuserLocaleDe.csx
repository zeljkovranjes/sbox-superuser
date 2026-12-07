/// <summary>German (de) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleDe
{
	public static void Fill( Dictionary<string, string> d )
	{
		Nav( d );
		Actions( d );
		Home( d );
		Players( d );
		PlayersProfile( d );
		Bans( d );
		Commands( d );
		Settings( d );
		Ranks( d );
		Logs( d );
		Modules( d );
		CAnticheat( d );
		CAnticheatChecks( d );
		PrefixesAndMaps( d );
		Common( d );
	}

	static void Nav( Dictionary<string, string> d )
	{
		d["Home"] = "Übersicht";
		d["Players"] = "Spieler";
		d["Bans"] = "Banns";
		d["Commands"] = "Befehle";
		d["Settings"] = "Einstellungen";
		d["Ranks"] = "Ränge";
		d["Logs"] = "Protokolle";
		d["Modules"] = "Module";
		d["Maps"] = "Karten";
		d["Prefixes"] = "Präfixe";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Suche";
		d["Search sections, players, commands and settings"] = "Bereiche, Spieler, Befehle und Einstellungen durchsuchen";
		d["Go to a section, player, command or setting"] = "Zu Bereich, Spieler, Befehl oder Einstellung springen";
		d["In its own window: click to bring it to the front"] = "Im eigenen Fenster: klicken, um es in den Vordergrund zu holen";
		d["Bring it back here"] = "Hierher zurückholen";
		d["This section is already in its own window."] = "Dieser Bereich ist bereits in einem eigenen Fenster offen.";
		d["This section stopped working"] = "Dieser Bereich funktioniert nicht mehr";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Speichern";
		d["Cancel"] = "Abbrechen";
		d["Close"] = "Schließen";
		d["Delete"] = "Löschen";
		d["Remove"] = "Entfernen";
		d["Add"] = "Hinzufügen";
		d["Reset"] = "Zurücksetzen";
		d["Revert"] = "Verwerfen";
		d["Retry"] = "Erneut versuchen";
		d["Undo"] = "Rückgängig";
		d["Redo"] = "Wiederholen";
		d["Open"] = "Öffnen";
		d["Copy"] = "Kopieren";
		d["Clear"] = "Leeren";
		d["Clear filters"] = "Filter zurücksetzen";
		d["Export"] = "Exportieren";
		d["Import"] = "Importieren";
		d["Refresh"] = "Aktualisieren";
		d["Pin"] = "Anheften";
		d["Unpin"] = "Lösen";
		d["Maximise"] = "Maximieren";
		d["Minimise"] = "Minimieren";
		d["Restore"] = "Wiederherstellen";
		d["Show it"] = "Anzeigen";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Server";
		d["Map"] = "Karte";
		d["Uptime"] = "Laufzeit";
		d["Staff online"] = "Team online";
		d["Needs you"] = "Erfordert Aufmerksamkeit";
		d["Nothing needs you right now"] = "Derzeit gibt es nichts zu tun";
		d["Open reports"] = "Offene Meldungen";
		d["Open reports ({0})"] = "Offene Meldungen ({0})";
		d["Handle"] = "Bearbeiten";
		d["Dismiss"] = "Verwerfen";
		d["Recent activity"] = "Letzte Aktivitäten";
		d["All activity"] = "Alle Aktivitäten";
		d["No staff actions yet"] = "Noch keine Team-Aktionen";
		d["Waiting for the server"] = "Warte auf den Server";
		d["Unnamed server"] = "Unbenannter Server";
		d["Open player profile"] = "Spielerprofil öffnen";
		d["Handled report #{0}"] = "Meldung #{0} bearbeitet";
		d["Dismissed report #{0}"] = "Meldung #{0} verworfen";
		d["Workshop map {0}"] = "Workshop-Karte {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "Online";
		d["Recently left"] = "Kürzlich verlassen";
		d["Name"] = "Name";
		d["Rank"] = "Rang";
		d["Ping"] = "Ping";
		d["State"] = "Status";
		d["Playtime"] = "Spielzeit";
		d["Steam ID"] = "Steam-ID";
		d["Player"] = "Spieler";
		d["Players on the server now"] = "Aktuelle Spieler auf dem Server";
		d["Nobody is online"] = "Niemand ist online";
		d["Nobody left lately"] = "Kürzlich hat niemand verlassen";
		d["Open profile"] = "Profil öffnen";
		d["Back to the players"] = "Zurück zur Spielerliste";
		d["Copy name"] = "Namen kopieren";
		d["Copy Steam ID"] = "Steam-ID kopieren";
		d["Kick"] = "Kicken";
		d["Ban"] = "Bannen";
		d["Gag"] = "Stummschalten";
		d["Warn"] = "Verwarnen";
		d["Ban permanently"] = "Dauerhaft bannen";
		d["Reason"] = "Grund";
		d["Recent reasons"] = "Letzte Gründe";
		d["Add note"] = "Notiz hinzufügen";
		d["Notes"] = "Notizen";
		d["Warnings"] = "Verwarnungen";
		d["History"] = "Verlauf";
		d["Moderation"] = "Moderation";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Verbindung";
		d["First seen"] = "Erstmals gesehen";
		d["Last seen"] = "Zuletzt gesehen";
		d["Sessions"] = "Sitzungen";
		d["Earlier names"] = "Frühere Namen";
		d["Linked accounts"] = "Verknüpfte Konten";
		d["Ban-evasion score"] = "Bannumgehungs-Wert";
		d["Anticheat flags"] = "Anticheat-Meldungen";
		d["In force"] = "Aktiv";
		d["Expired"] = "Abgelaufen";
		d["Lifted"] = "Aufgehoben";
		d["Never seen here"] = "Noch nie hier gewesen";
		d["No actions"] = "Keine Aktionen";
		d["No ban or gag in force."] = "Kein aktiver Bann oder Sprachbann.";
		d["No flags."] = "Keine Meldungen.";
		d["No linked accounts."] = "Keine verknüpften Konten.";
		d["No notes."] = "Keine Notizen.";
		d["Nothing on record."] = "Keine Einträge vorhanden.";
		d["You can't act on this player"] = "Du kannst auf diesen Spieler nicht einwirken";
		d["Loading player"] = "Spieler wird geladen";
		d["Unknown player"] = "Unbekannter Spieler";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Banns und Stummschaltungen";
		d["Gags"] = "Stummschaltungen";
		d["All"] = "Alle";
		d["Kind"] = "Art";
		d["By"] = "Von";
		d["When"] = "Wann";
		d["Length"] = "Dauer";
		d["Time left"] = "Restzeit";
		d["Permanent"] = "Dauerhaft";
		d["Never ends"] = "Endet nie";
		d["Lift"] = "Aufheben";
		d["Lift ban"] = "Entbannen";
		d["Ungag"] = "Stummschaltung aufheben";
		d["Lifting…"] = "Wird aufgehoben…";
		d["Reason (optional)"] = "Grund (optional)";
		d["Open player"] = "Spieler öffnen";
		d["Show in logs"] = "Im Protokoll zeigen";
		d["Search name, Steam ID, reason or issuer"] = "Nach Name, Steam-ID, Grund oder Aussteller suchen";
		d["No bans or gags match."] = "Keine passenden Banns oder Stummschaltungen.";
		d["No one is banned or gagged."] = "Niemand ist gebannt oder stummgeschaltet.";
		d["You can't see bans or gags."] = "Du darfst Banns und Stummschaltungen nicht einsehen.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Befehl eingeben";
		d["Type a command; Enter runs it"] = "Befehl eingeben; Enter führt ihn aus";
		d["Tab completes   Enter runs   Esc closes"] = "Tab ergänzt   Enter führt aus   Esc schließt";
		d["Search commands"] = "Befehle suchen";
		d["Pick a command on the left."] = "Wähle links einen Befehl aus.";
		d["No command matches."] = "Kein passender Befehl.";
		d["No commands you can run."] = "Keine ausführbaren Befehle verfügbar.";
		d["No command starts like that."] = "Kein Befehl beginnt so.";
		d["Command bar key"] = "Taste für Befehlsleiste";
		d["Optional"] = "Optional";
		d["For good"] = "Dauerhaft";
		d["Any text"] = "Beliebiger Text";
		d["A number"] = "Eine Zahl";
		d["A whole number"] = "Eine ganze Zahl";
		d["Name or Steam ID"] = "Name oder Steam-ID";
		d["Running…"] = "Wird ausgeführt…";
		d["Done."] = "Erledigt.";
		d["Undone."] = "Rückgängig gemacht.";
		d["It didn't work."] = "Das hat nicht funktioniert.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Menü";
		d["Yours alone: kept on this machine."] = "Nur für dich: lokal auf diesem Gerät gespeichert.";
		d["Menu key"] = "Menütaste";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Zum Öffnen oder Schließen antippen. Funktionstasten gehören dem Spiel.";
		d["Hold the key to peek"] = "Gedrückt halten zum Reinschauen";
		d["Holding the menu key opens the menu until you let go."] = "Gedrückthalten öffnet das Menü bis zum Loslassen.";
		d["Freeze movement while open"] = "Bewegung bei geöffnetem Menü sperren";
		d["Off: you can still walk with the menu open."] = "Aus: Du kannst dich mit offenem Menü weiter bewegen.";
		d["Reduce motion"] = "Bewegungen reduzieren";
		d["Fades instead of movement; no glows or counting."] = "Einblenden statt Bewegungen; kein Leuchten oder Hochzählen.";
		d["Search settings"] = "Einstellungen suchen";
		d["Language"] = "Sprache";
		d["Default language"] = "Standardsprache";
		d["Menu language for admins who have not picked their own."] = "Menüsprache für Admins ohne eigene Sprachwahl.";
		d["Audit"] = "Prüfprotokoll";
		d["Days of audit log kept"] = "Aufbewahrung des Prüfprotokolls (Tage)";
		d["Ban evasion"] = "Bannumgehung";
		d["Days identities are kept"] = "Aufbewahrung von Identitäten (Tage)";
		d["Alert staff from score"] = "Team warnen ab Punktzahl";
		d["Kick from score"] = "Kicken ab Punktzahl";
		d["Join alerts"] = "Beitrittshinweise";
		d["Alert staff about returning offenders"] = "Team bei wiederkehrenden Regelbrechern warnen";
		d["Look back days"] = "Rückblick-Zeitraum (Tage)";
		d["How to appeal a ban"] = "Hinweis zum Entbannungsantrag";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Neuer Rang";
		d["Create rank"] = "Rang erstellen";
		d["Delete rank"] = "Rang löschen";
		d["Give rank"] = "Rang vergeben";
		d["Change rank"] = "Rang ändern";
		d["Remove from rank"] = "Rang entziehen";
		d["Immunity"] = "Immunität";
		d["Inherits"] = "Erbt von";
		d["Inherit a rank"] = "Rang erben";
		d["Members"] = "Mitglieder";
		d["Permissions"] = "Berechtigungen";
		d["Limits"] = "Grenzen";
		d["Direct"] = "Direkt";
		d["Check access"] = "Zugriff prüfen";
		d["Allow"] = "Erlauben";
		d["Allowed"] = "Erlaubt";
		d["Deny"] = "Verweigern";
		d["Denied"] = "Verweigert";
		d["Granted"] = "Gewährt";
		d["Not granted"] = "Nicht gewährt";
		d["No limit"] = "Kein Limit";
		d["Longest ban"] = "Maximale Banndauer";
		d["Longest gag"] = "Maximale Stummschaltdauer";
		d["Search members"] = "Mitglieder suchen";
		d["Search permissions"] = "Berechtigungen suchen";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Prüfprotokoll";
		d["Connections"] = "Verbindungen";
		d["Kills"] = "Kills";
		d["Spawns"] = "Spawns";
		d["Tools"] = "Werkzeuge";
		d["Actor"] = "Akteur";
		d["Target"] = "Ziel";
		d["Command"] = "Befehl";
		d["Outcome"] = "Ergebnis";
		d["Details"] = "Details";
		d["Range"] = "Zeitraum";
		d["Time (UTC)"] = "Zeit (UTC)";
		d["Any command"] = "Jeder Befehl";
		d["Any outcome"] = "Jedes Ergebnis";
		d["Last 24 hours"] = "Letzte 24 Stunden";
		d["Last 7 days"] = "Letzte 7 Tage";
		d["Last 30 days"] = "Letzte 30 Tage";
		d["Everything kept"] = "Gesamter Verlauf";
		d["Success"] = "Erfolgreich";
		d["Failed"] = "Fehlgeschlagen";
		d["Refused"] = "Abgelehnt";
		d["No change"] = "Keine Änderung";
		d["Retention and export"] = "Aufbewahrung und Export";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Modul";
		d["Source"] = "Quelle";
		d["Version"] = "Version";
		d["Author"] = "Autor";
		d["Added"] = "Bietet";
		d["Bundled"] = "Integriert";
		d["Workshop"] = "Workshop";
		d["Running"] = "Aktiv";
		d["On"] = "An";
		d["Off"] = "Aus";
		d["Not installed"] = "Nicht installiert";
		d["Needs"] = "Benötigt";
		d["Needed by"] = "Benötigt von";
		d["Documentation"] = "Dokumentation";
		d["Read its guide"] = "Anleitung lesen";
		d["Back to all modules"] = "Zurück zu allen Modulen";
		d["Search modules"] = "Module suchen";
		d["No modules are installed"] = "Keine Module installiert";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Prüfung";
		d["Flags 24h"] = "Treffer 24h";
		d["Last flag"] = "Letzter Treffer";
		d["Recent flags"] = "Aktuelle Treffer";
		d["No flags yet"] = "Noch keine Treffer";
		d["Evidence"] = "Beweise";
		d["Options"] = "Optionen";
		d["CAnticheat options"] = "CAnticheat-Optionen";
		d["Sensitivity"] = "Empfindlichkeit";
		d["Lenient"] = "Tolerant";
		d["Standard"] = "Standard";
		d["Strict"] = "Streng";
		d["Custom"] = "Benutzerdefiniert";
		d["Action"] = "Maßnahme";
		d["Strikes"] = "Verstöße";
		d["Dry run"] = "Testlauf";
		d["Silent"] = "Lautlos";
		d["Alerts"] = "Hinweise";
		d["Advanced"] = "Erweitert";
		d["Screenshots"] = "Screenshots";
		d["Open screenshot"] = "Screenshot öffnen";
		d["Export and import"] = "Exportieren und importieren";
		d["Last 30 seconds"] = "Letzte 30 Sekunden";
		d["Every check rests (CAnticheat off)."] = "Alle Prüfungen ruhen (CAnticheat aus).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Aimbot";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Silent Aim";
		d["Triggerbot"] = "Triggerbot";
		d["ESP / wallhack"] = "ESP / Wallhack";
		d["Ammo"] = "Munition";
		d["Impossible angles"] = "Unmögliche Blickwinkel";
		d["Bait player"] = "Köder-Spieler";
		d["Floods"] = "Anfragen-Flood";
		d["Heartbeat"] = "Heartbeat";
		d["Honeypots"] = "Fallen";
		d["Join floods"] = "Beitritts-Flood";
		d["Lag blame"] = "Lag-Verursacher";
		d["Names"] = "Namen";
		d["Shot validation"] = "Schussprüfung";
		d["No spread"] = "Kein Streukreis";
		d["Visual tampering"] = "Grafikmanipulation";
		d["Air jump"] = "Luftsprung";
		d["Cameras"] = "Kameras";
		d["Prop driving"] = "Prop-Steuerung";
		d["Fake lag"] = "Fake-Lag";
		d["Fly and noclip"] = "Fliegen und Noclip";
		d["Physgun and carry"] = "Physgun und Tragen";
		d["Ownership"] = "Eigentumsschutz";
		d["Prop kills"] = "Prop-Kills";
		d["Spawn and dupe guard"] = "Spawn- und Dupe-Schutz";
		d["Speed"] = "Geschwindigkeit";
		d["Prop surf"] = "Prop-Surf";
		d["Teleport"] = "Teleport";
		d["Throw speed"] = "Wurfgeschwindigkeit";
		d["Out of world"] = "Außerhalb der Karte";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Neues Präfix";
		d["No prefix"] = "Kein Präfix";
		d["Tag"] = "Tag";
		d["Tag effect"] = "Tag-Effekt";
		d["Name effect"] = "Namenseffekt";
		d["Effects"] = "Effekte";
		d["Presets"] = "Vorlagen";
		d["Preview as"] = "Vorschau als";
		d["Custom code"] = "Eigener Code";
		d["Edit the code"] = "Code bearbeiten";
		d["Body tag"] = "Körper-Tag";
		d["Display"] = "Anzeige";
		d["Playing now"] = "Aktiv";
		d["Change map"] = "Karte wechseln";
		d["Change the map?"] = "Karte wechseln?";
		d["Restart"] = "Neu starten";
		d["Restart the map?"] = "Karte neu starten?";
		d["Browse"] = "Durchsuchen";
		d["Favourites"] = "Favoriten";
		d["Recent"] = "Zuletzt";
		d["Popular"] = "Beliebt";
		d["Trending"] = "Im Trend";
		d["Newest"] = "Neueste";
		d["Search sbox.game's maps"] = "Karten auf sbox.game suchen";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Wird geladen";
		d["Loading…"] = "Wird geladen…";
		d["Saving"] = "Wird gespeichert";
		d["Saved"] = "Gespeichert";
		d["Working…"] = "Wird bearbeitet…";
		d["Asking the server"] = "Server wird abgefragt";
		d["None"] = "Keine";
		d["Nothing"] = "Nichts";
		d["Nothing matches"] = "Keine Treffer";
		d["Nothing here yet"] = "Hier ist noch nichts";
		d["No results"] = "Keine Ergebnisse";
		d["No players found"] = "Keine Spieler gefunden";
		d["Previous page"] = "Vorherige Seite";
		d["Next page"] = "Nächste Seite";
		d["Type to filter"] = "Zum Filtern tippen";
		d["Warning"] = "Warnung";
		d["VANISHED"] = "UNSICHTBAR";
		d["Press a key"] = "Taste drücken";
		d["Language set to {0}."] = "Sprache auf {0} gestellt.";
		d["Language reset to server default ({0})."] = "Sprache auf Serverstandard ({0}) zurückgesetzt.";
		d["Current language: {0} ({1}). Supported: {2}."] = "Aktuelle Sprache: {0} ({1}). Unterstützt: {2}.";
		d["{0} of {1}"] = "{0} von {1}";
	}
}
