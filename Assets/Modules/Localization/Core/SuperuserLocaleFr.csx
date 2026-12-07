/// <summary>French (fr) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleFr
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
		d["Home"] = "Accueil";
		d["Players"] = "Joueurs";
		d["Bans"] = "Bannissements";
		d["Commands"] = "Commandes";
		d["Settings"] = "Paramètres";
		d["Ranks"] = "Grades";
		d["Logs"] = "Journaux";
		d["Modules"] = "Modules";
		d["Maps"] = "Cartes";
		d["Prefixes"] = "Préfixes";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Rechercher";
		d["Search sections, players, commands and settings"] = "Rechercher sections, joueurs, commandes et paramètres";
		d["Go to a section, player, command or setting"] = "Aller vers une section, un joueur, une commande ou un paramètre";
		d["In its own window: click to bring it to the front"] = "Dans sa propre fenêtre : cliquez pour la mettre au premier plan";
		d["Bring it back here"] = "Ramener ici";
		d["This section is already in its own window."] = "Cette section est déjà ouverte dans sa propre fenêtre.";
		d["This section stopped working"] = "Cette section ne répond plus";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Enregistrer";
		d["Cancel"] = "Annuler";
		d["Close"] = "Fermer";
		d["Delete"] = "Supprimer";
		d["Remove"] = "Retirer";
		d["Add"] = "Ajouter";
		d["Reset"] = "Réinitialiser";
		d["Revert"] = "Rétablir";
		d["Retry"] = "Réessayer";
		d["Undo"] = "Annuler l'action";
		d["Redo"] = "Répéter";
		d["Open"] = "Ouvrir";
		d["Copy"] = "Copier";
		d["Clear"] = "Effacer";
		d["Clear filters"] = "Effacer les filtres";
		d["Export"] = "Exporter";
		d["Import"] = "Importer";
		d["Refresh"] = "Actualiser";
		d["Pin"] = "Épingler";
		d["Unpin"] = "Détacher";
		d["Maximise"] = "Agrandir";
		d["Minimise"] = "Réduire";
		d["Restore"] = "Restaurer";
		d["Show it"] = "Afficher";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Serveur";
		d["Map"] = "Carte";
		d["Uptime"] = "Disponibilité";
		d["Staff online"] = "Staff en ligne";
		d["Needs you"] = "À traiter";
		d["Nothing needs you right now"] = "Rien ne demande votre attention";
		d["Open reports"] = "Signalements ouverts";
		d["Open reports ({0})"] = "Signalements ouverts ({0})";
		d["Handle"] = "Traiter";
		d["Dismiss"] = "Ignorer";
		d["Recent activity"] = "Activité récente";
		d["All activity"] = "Toute l'activité";
		d["No staff actions yet"] = "Aucune action du staff pour le moment";
		d["Waiting for the server"] = "En attente du serveur";
		d["Unnamed server"] = "Serveur sans nom";
		d["Open player profile"] = "Ouvrir le profil du joueur";
		d["Handled report #{0}"] = "Signalement #{0} traité";
		d["Dismissed report #{0}"] = "Signalement #{0} ignoré";
		d["Workshop map {0}"] = "Carte Workshop {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "En ligne";
		d["Recently left"] = "Partis récemment";
		d["Name"] = "Nom";
		d["Rank"] = "Grade";
		d["Ping"] = "Ping";
		d["State"] = "État";
		d["Playtime"] = "Temps de jeu";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "Joueur";
		d["Players on the server now"] = "Joueurs actuellement sur le serveur";
		d["Nobody is online"] = "Personne n'est en ligne";
		d["Nobody left lately"] = "Personne n'est parti récemment";
		d["Open profile"] = "Ouvrir le profil";
		d["Back to the players"] = "Retour aux joueurs";
		d["Copy name"] = "Copier le nom";
		d["Copy Steam ID"] = "Copier le Steam ID";
		d["Kick"] = "Expulser";
		d["Ban"] = "Bannir";
		d["Gag"] = "Rendre muet";
		d["Warn"] = "Avertir";
		d["Ban permanently"] = "Bannir définitivement";
		d["Reason"] = "Raison";
		d["Recent reasons"] = "Raisons récentes";
		d["Add note"] = "Ajouter une note";
		d["Notes"] = "Notes";
		d["Warnings"] = "Avertissements";
		d["History"] = "Historique";
		d["Moderation"] = "Modération";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Connexion";
		d["First seen"] = "Première visite";
		d["Last seen"] = "Dernière visite";
		d["Sessions"] = "Sessions";
		d["Earlier names"] = "Anciens noms";
		d["Linked accounts"] = "Comptes liés";
		d["Ban-evasion score"] = "Score de contournement";
		d["Anticheat flags"] = "Alertes anticheat";
		d["In force"] = "Actif";
		d["Expired"] = "Expiré";
		d["Lifted"] = "Levé";
		d["Never seen here"] = "Jamais vu ici";
		d["No actions"] = "Aucune action";
		d["No ban or gag in force."] = "Aucun bannissement ni muet actif.";
		d["No flags."] = "Aucune alerte.";
		d["No linked accounts."] = "Aucun compte lié.";
		d["No notes."] = "Aucune note.";
		d["Nothing on record."] = "Aucun antécédent.";
		d["You can't act on this player"] = "Vous ne pouvez pas agir sur ce joueur";
		d["Loading player"] = "Chargement du joueur";
		d["Unknown player"] = "Joueur inconnu";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Bannissements et muets";
		d["Gags"] = "Muets";
		d["All"] = "Tous";
		d["Kind"] = "Type";
		d["By"] = "Par";
		d["When"] = "Quand";
		d["Length"] = "Durée";
		d["Time left"] = "Temps restant";
		d["Permanent"] = "Permanent";
		d["Never ends"] = "Sans fin";
		d["Lift"] = "Lever";
		d["Lift ban"] = "Débannir";
		d["Ungag"] = "Rendre la voix";
		d["Lifting…"] = "Levée en cours…";
		d["Reason (optional)"] = "Raison (facultative)";
		d["Open player"] = "Ouvrir le joueur";
		d["Show in logs"] = "Voir dans les journaux";
		d["Search name, Steam ID, reason or issuer"] = "Rechercher par nom, Steam ID, raison ou auteur";
		d["No bans or gags match."] = "Aucun bannissement ou muet correspondant.";
		d["No one is banned or gagged."] = "Personne n'est banni ni rendu muet.";
		d["You can't see bans or gags."] = "Vous ne pouvez pas consulter les bannissements ni les muets.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Saisir une commande";
		d["Type a command; Enter runs it"] = "Saisissez une commande ; Entrée pour exécuter";
		d["Tab completes   Enter runs   Esc closes"] = "Tab complète   Entrée exécute   Échap ferme";
		d["Search commands"] = "Rechercher des commandes";
		d["Pick a command on the left."] = "Choisissez une commande à gauche.";
		d["No command matches."] = "Aucune commande ne correspond.";
		d["No commands you can run."] = "Aucune commande disponible.";
		d["No command starts like that."] = "Aucune commande ne commence ainsi.";
		d["Command bar key"] = "Touche de la barre de commandes";
		d["Optional"] = "Facultatif";
		d["For good"] = "Définitif";
		d["Any text"] = "Texte libre";
		d["A number"] = "Un nombre";
		d["A whole number"] = "Un entier";
		d["Name or Steam ID"] = "Nom ou Steam ID";
		d["Running…"] = "Exécution…";
		d["Done."] = "Terminé.";
		d["Undone."] = "Annulé.";
		d["It didn't work."] = "L'action a échoué.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Menu";
		d["Yours alone: kept on this machine."] = "Personnels : enregistrés sur cette machine.";
		d["Menu key"] = "Touche du menu";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Appuyez pour ouvrir ou fermer le menu. Les touches F1–F12 sont réservées au jeu.";
		d["Hold the key to peek"] = "Maintenir pour consulter";
		d["Holding the menu key opens the menu until you let go."] = "Maintenir la touche ouvre le menu jusqu'au relâchement.";
		d["Freeze movement while open"] = "Bloquer le mouvement quand ouvert";
		d["Off: you can still walk with the menu open."] = "Désactivé : vous pouvez marcher avec le menu ouvert.";
		d["Reduce motion"] = "Réduire les animations";
		d["Fades instead of movement; no glows or counting."] = "Fondus à la place des déplacements ; sans lueurs ni compteurs animés.";
		d["Search settings"] = "Rechercher des paramètres";
		d["Language"] = "Langue";
		d["Default language"] = "Langue par défaut";
		d["Menu language for admins who have not picked their own."] = "Langue du menu pour les admins n'ayant pas choisi la leur.";
		d["Audit"] = "Audit";
		d["Days of audit log kept"] = "Conservation du journal d'audit (jours)";
		d["Ban evasion"] = "Contournement de bannissement";
		d["Days identities are kept"] = "Conservation des identités (jours)";
		d["Alert staff from score"] = "Alerter le staff à partir du score";
		d["Kick from score"] = "Expulser à partir du score";
		d["Join alerts"] = "Alertes de connexion";
		d["Alert staff about returning offenders"] = "Prévenir le staff des récidivistes";
		d["Look back days"] = "Fenêtre d'historique (jours)";
		d["How to appeal a ban"] = "Procédure de contestation de bannissement";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Nouveau grade";
		d["Create rank"] = "Créer un grade";
		d["Delete rank"] = "Supprimer le grade";
		d["Give rank"] = "Attribuer un grade";
		d["Change rank"] = "Changer de grade";
		d["Remove from rank"] = "Retirer du grade";
		d["Immunity"] = "Immunité";
		d["Inherits"] = "Hérite de";
		d["Inherit a rank"] = "Hériter d'un grade";
		d["Members"] = "Membres";
		d["Permissions"] = "Permissions";
		d["Limits"] = "Limites";
		d["Direct"] = "Directes";
		d["Check access"] = "Vérifier l'accès";
		d["Allow"] = "Autoriser";
		d["Allowed"] = "Autorisé";
		d["Deny"] = "Refuser";
		d["Denied"] = "Refusé";
		d["Granted"] = "Accordée";
		d["Not granted"] = "Non accordée";
		d["No limit"] = "Aucune limite";
		d["Longest ban"] = "Bannissement maximal";
		d["Longest gag"] = "Muet maximal";
		d["Search members"] = "Rechercher des membres";
		d["Search permissions"] = "Rechercher des permissions";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Journal d'audit";
		d["Connections"] = "Connexions";
		d["Kills"] = "Éliminations";
		d["Spawns"] = "Apparitions";
		d["Tools"] = "Outils";
		d["Actor"] = "Auteur";
		d["Target"] = "Cible";
		d["Command"] = "Commande";
		d["Outcome"] = "Issue";
		d["Details"] = "Détails";
		d["Range"] = "Période";
		d["Time (UTC)"] = "Heure (UTC)";
		d["Any command"] = "Toute commande";
		d["Any outcome"] = "Toute issue";
		d["Last 24 hours"] = "Dernières 24 heures";
		d["Last 7 days"] = "7 derniers jours";
		d["Last 30 days"] = "30 derniers jours";
		d["Everything kept"] = "Tout l'historique";
		d["Success"] = "Réussi";
		d["Failed"] = "Échoué";
		d["Refused"] = "Refusé";
		d["No change"] = "Aucun changement";
		d["Retention and export"] = "Rétention et exportation";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Module";
		d["Source"] = "Source";
		d["Version"] = "Version";
		d["Author"] = "Auteur";
		d["Added"] = "Ajoute";
		d["Bundled"] = "Intégré";
		d["Workshop"] = "Workshop";
		d["Running"] = "Actif";
		d["On"] = "Activé";
		d["Off"] = "Désactivé";
		d["Not installed"] = "Non installé";
		d["Needs"] = "Requiert";
		d["Needed by"] = "Requis par";
		d["Documentation"] = "Documentation";
		d["Read its guide"] = "Lire le guide";
		d["Back to all modules"] = "Retour à tous les modules";
		d["Search modules"] = "Rechercher des modules";
		d["No modules are installed"] = "Aucun module installé";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Contrôle";
		d["Flags 24h"] = "Alertes 24h";
		d["Last flag"] = "Dernière alerte";
		d["Recent flags"] = "Alertes récentes";
		d["No flags yet"] = "Aucune alerte pour le moment";
		d["Evidence"] = "Preuves";
		d["Options"] = "Options";
		d["CAnticheat options"] = "Options de CAnticheat";
		d["Sensitivity"] = "Sensibilité";
		d["Lenient"] = "Souple";
		d["Standard"] = "Standard";
		d["Strict"] = "Stricte";
		d["Custom"] = "Personnalisée";
		d["Action"] = "Sanction";
		d["Strikes"] = "Infractions";
		d["Dry run"] = "Mode simulation";
		d["Silent"] = "Silencieux";
		d["Alerts"] = "Alertes";
		d["Advanced"] = "Avancé";
		d["Screenshots"] = "Captures d'écran";
		d["Open screenshot"] = "Ouvrir la capture";
		d["Export and import"] = "Exporter et importer";
		d["Last 30 seconds"] = "30 dernières secondes";
		d["Every check rests (CAnticheat off)."] = "Tous les contrôles sont en veille (CAnticheat désactivé).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Aimbot";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Silent aim";
		d["Triggerbot"] = "Triggerbot";
		d["ESP / wallhack"] = "ESP / wallhack";
		d["Ammo"] = "Munitions";
		d["Impossible angles"] = "Angles impossibles";
		d["Bait player"] = "Joueur leurre";
		d["Floods"] = "Surcharge de requêtes";
		d["Heartbeat"] = "Signal client";
		d["Honeypots"] = "Pots de miel";
		d["Join floods"] = "Connexions en rafale";
		d["Lag blame"] = "Source de lag";
		d["Names"] = "Noms";
		d["Shot validation"] = "Validation des tirs";
		d["No spread"] = "Sans dispersion";
		d["Visual tampering"] = "Altération visuelle";
		d["Air jump"] = "Saut en l'air";
		d["Cameras"] = "Caméras";
		d["Prop driving"] = "Conduite de props";
		d["Fake lag"] = "Faux lag";
		d["Fly and noclip"] = "Vol et noclip";
		d["Physgun and carry"] = "Physgun et portage";
		d["Ownership"] = "Propriété des objets";
		d["Prop kills"] = "Prop kill";
		d["Spawn and dupe guard"] = "Protection spawn et dupes";
		d["Speed"] = "Vitesse";
		d["Prop surf"] = "Prop surf";
		d["Teleport"] = "Téléportation";
		d["Throw speed"] = "Vitesse de lancer";
		d["Out of world"] = "Hors limites";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Nouveau préfixe";
		d["No prefix"] = "Aucun préfixe";
		d["Tag"] = "Étiquette";
		d["Tag effect"] = "Effet de l'étiquette";
		d["Name effect"] = "Effet du nom";
		d["Effects"] = "Effets";
		d["Presets"] = "Préréglages";
		d["Preview as"] = "Aperçu pour";
		d["Custom code"] = "Code personnalisé";
		d["Edit the code"] = "Modifier le code";
		d["Body tag"] = "Badge sur le torse";
		d["Display"] = "Affichage";
		d["Playing now"] = "En cours";
		d["Change map"] = "Changer de carte";
		d["Change the map?"] = "Changer la carte ?";
		d["Restart"] = "Redémarrer";
		d["Restart the map?"] = "Redémarrer la carte ?";
		d["Browse"] = "Parcourir";
		d["Favourites"] = "Favoris";
		d["Recent"] = "Récentes";
		d["Popular"] = "Populaires";
		d["Trending"] = "Tendances";
		d["Newest"] = "Nouveautés";
		d["Search sbox.game's maps"] = "Rechercher des cartes sur sbox.game";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Chargement";
		d["Loading…"] = "Chargement…";
		d["Saving"] = "Enregistrement";
		d["Saved"] = "Enregistré";
		d["Working…"] = "En cours…";
		d["Asking the server"] = "Interrogation du serveur";
		d["None"] = "Aucun";
		d["Nothing"] = "Rien";
		d["Nothing matches"] = "Aucun résultat";
		d["Nothing here yet"] = "Rien ici pour le moment";
		d["No results"] = "Aucun résultat";
		d["No players found"] = "Aucun joueur trouvé";
		d["Previous page"] = "Page précédente";
		d["Next page"] = "Page suivante";
		d["Type to filter"] = "Tapez pour filtrer";
		d["Warning"] = "Avertissement";
		d["VANISHED"] = "INVISIBLE";
		d["Press a key"] = "Appuyez sur une touche";
		d["Language set to {0}."] = "Langue définie sur {0}.";
		d["Language reset to server default ({0})."] = "Langue rétablie sur la valeur du serveur ({0}).";
		d["Current language: {0} ({1}). Supported: {2}."] = "Langue actuelle : {0} ({1}). Disponibles : {2}.";
		d["{0} of {1}"] = "{0} sur {1}";
	}
}
