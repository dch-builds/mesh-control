Le terminal ouvre une ligne de commande sur la machine distante, par l'agent
MeshCentral ou par SSH, sans quitter Mesh Control.

![Terminal Root Shell sur SRV-WEB01 après les commandes systemctl status nginx et df -h](images/fr/terminal.png)

## Deux façons d'ouvrir un terminal

| | **Terminal** | **Terminal SSH** |
|---|---|---|
| Passe par | l'agent installé sur la machine | le serveur MeshCentral, qui ouvre lui-même la connexion SSH |
| Côté serveur | aucun réglage | SSH activé (`"ssh": true`), voir [Configuration du serveur](Configuration-du-serveur) |
| Machine | en ligne, avec un agent | en ligne ; l'agent n'est pas nécessaire |
| Identifiants | aucun : les droits viennent de l'agent | compte SSH de la machine |
| Menu **Commandes ▾** | oui | non |
| Reconnexion | **Reconnecter** ou Entrée | fermer puis rouvrir |

Pour ouvrir un terminal :
- **Terminal** : clic droit sur la machine, puis **Terminal**. Ou Ctrl+T dans
  la liste, le bouton qui paraît au survol de la ligne, ou Ctrl+Maj+T depuis
  le bureau à distance.
- **Terminal SSH** : clic droit sur la machine, puis **Terminal SSH**.

La session s'ouvre dans un onglet ou dans sa propre fenêtre, selon vos
réglages (voir [Recherche rapide et onglets](Recherche-rapide-et-onglets)).

## Terminal par l'agent

![Terminal Admin Shell sur COMPTA-02, menu Commandes ouvert sur le sous-menu Informations](images/fr/terminal-commands.png)

1. **Shell** : le shell à ouvrir (voir le tableau ci-dessous). Changer de shell
   rouvre la session et efface l'écran.
2. Le compte du shell : **⚡ SYSTEM** ou **⚡ root** (droits de l'agent, en
   orange), **⚡ utilisateur connecté** ou **⚡ connexion manuelle**. Tapez
   `whoami` pour le vérifier sur la machine.
3. **Bureau ▾** : le bureau à distance de la même machine, ancré dans le
   terminal (voir « Bureau ancré » plus bas).
4. **Commandes ▾** : les commandes rapides et vos commandes (voir plus bas).
5. **Rechercher** : la recherche dans l'historique.
6. **Reconnecter** : rouvre la session.

La barre propose aussi **Coller**, **Copier** et le bouton ⛶ du plein écran.
À côté du nom de la machine, une pastille donne l'état de la session :
**Connexion…**, **Connecté** ou **Session fermée**.

**Les shells proposés**

| Shell | Système | Contexte |
|---|---|---|
| **Admin Shell** | Windows | invite de commandes avec les droits de l'agent (NT AUTHORITY\SYSTEM) |
| **Admin PowerShell** | Windows | PowerShell avec les droits de l'agent |
| **User Shell** | Windows | invite de commandes dans le contexte de l'utilisateur connecté |
| **User PowerShell** | Windows | PowerShell dans le contexte de l'utilisateur connecté |
| **Root Shell** | Linux, macOS | shell avec les droits de l'agent (root) |
| **User Shell** | Linux, macOS | shell dans le contexte de l'utilisateur connecté |
| **Login Shell** | Linux, macOS | invite de connexion dans la console, comme sur une console physique |

Avec **Login Shell**, rien n'est ouvert d'avance : la machine affiche son
invite de connexion (`login:`). Tapez l'identifiant, Entrée, puis le mot de
passe, Entrée. Vous travaillez alors avec les droits de ce compte.

**Messages de l'agent**

Mesh Control écrit ses propres messages en gris, précédés d'un chevron (») :
- « En attente de l'accord de l'utilisateur de la machine… » : le groupe
  d'appareils demande le consentement de l'utilisateur.
- « Accès refusé par l'utilisateur de la machine. » ou « L'utilisateur de la
  machine n'a pas répondu à temps. »
- « Aucune sortie de la machine pour l'instant… » : le terminal est resté muet
  quelques secondes. Appuyez sur Entrée pour réafficher l'invite, ou changez
  de shell.

## Terminal SSH

![Bandeau Identifiants SSH du terminal SSH de SRV-WEB01, utilisateur admin et mot de passe saisis](images/fr/ssh-login.png)

À l'ouverture, l'état affiche **Authentification requise** et le bandeau
**Identifiants SSH** s'affiche :

1. **Utilisateur** : le compte SSH de la machine, par exemple `admin`.
2. **Mot de passe**.
3. **Mémoriser sur le serveur** : enregistre les identifiants sur le serveur
   MeshCentral, pas sur votre poste. Aux sessions suivantes, la connexion se
   fait sans rien saisir.
4. **Se connecter**, ou Entrée.

Si le serveur conserve une clé SSH pour cette machine, seul le champ
**Phrase de passe** est demandé.

En cas d'échec, le bandeau revient avec la raison :
- « Authentification refusée — vérifiez l'identifiant et le mot de passe. »
- « Délai dépassé. Le service SSH est-il actif sur la machine ? »
- « Le serveur n'a pas pu joindre la machine en SSH. »

La barre du terminal SSH propose **Bureau ▾**, **Coller**, **Copier**,
**Rechercher**, **Effacer** (écran et historique) et ⛶. Le menu **Commandes ▾**
et le bouton **Reconnecter** n'existent que dans le terminal par l'agent.

## Commandes rapides

Le menu **Commandes ▾** (Ctrl+Maj+K, ou clic droit puis **Commandes…**)
propose des commandes courantes de dépannage. Elles sont écrites pour le shell
ouvert : cmd, PowerShell, ou Linux et macOS.

| Sous-menu | Exemples |
|---|---|
| **Dossiers** | **Dossier de l'utilisateur**, **Bureau**, **Téléchargements**, **Documents**, **Utilisateurs (C:\Users)** ; sous Linux, **Dossier personnel**, **Journaux (/var/log)** |
| **Informations** | **Utilisateurs connectés**, **Espace disque**, **Processus les plus gourmands (mémoire)**, **Logiciels installés**, **Erreurs système récentes** |
| **Réseau** | **Configuration réseau**, **Tester Internet (ping)**, **Tester la résolution DNS**, **Ports en écoute** |
| **Maintenance** | **Vérifier les fichiers système (SFC)**, **Redémarrer le spouleur d'impression**, **Vider la file d'impression**, **Redémarrer dans 5 minutes**, **Annuler un arrêt programmé**, **Activer le bureau à distance (RDP)** |

- Une commande suivie de « … » est **seulement tapée** : relisez-la, puis
  validez par Entrée. C'est le cas de tout ce qui modifie la machine.
- L'info-bulle de chaque commande montre le texte exact envoyé.
- Sous Windows, les dossiers de l'utilisateur visent l'utilisateur connecté à
  la console, même depuis un **Admin Shell** qui tourne sous SYSTEM. OneDrive
  est pris en compte.
- Sous Linux, la ligne en cours de saisie est vidée avant l'envoi.

### Vos commandes

Vos propres commandes apparaissent en tête du même menu, sous
**Mes commandes**. Seules celles du shell ouvert sont proposées.

Pour en ajouter une :
1. Ouvrez **Commandes ▾**, puis **Ajouter une commande…**. Si du texte est
   sélectionné dans le terminal, l'entrée devient **Ajouter la sélection à mes
   commandes…** et reprend ce texte.
2. Dans la fenêtre **Mes commandes**, renseignez le **Libellé**, le **Shell**
   (**Tous les shells**, **Windows — invite de commandes (cmd)**,
   **Windows — PowerShell** ou **Linux / macOS**) et la **Commande**.
3. Cochez **Exécuter directement** pour qu'elle parte avec Entrée. Laissez la
   case décochée pour tout ce qui modifie la machine.
4. Cliquez sur **Enregistrer**.

Pour les modifier, les supprimer ou changer leur ordre : **Commandes ▾**, puis
**Gérer mes commandes…**.

- Une commande peut tenir sur plusieurs lignes : chacune part avec Entrée,
  sauf la dernière si la commande est seulement tapée.
- Sans libellé, la première ligne de la commande en tient lieu.
- Les commandes sont enregistrées dans vos réglages, sur ce poste.

## Sélection, copier et coller

- **Sélectionner** : glissez à la souris. Un double-clic sélectionne un mot,
  chemins et adresses compris ; un triple-clic, une ligne.
- **Copier** : Ctrl+C copie la sélection. Sans sélection, Ctrl+C interrompt la
  commande en cours, comme d'habitude. Le bouton **Copier** et Ctrl+Maj+C
  copient la sélection, ou tout le terminal, historique compris, s'il n'y en a
  pas.
- **Coller** : le bouton **Coller**, Ctrl+Maj+V ou un clic du milieu.

Le collage est protégé. Si le shell le permet (bash, zsh, PSReadLine), le
texte arrive d'un bloc et rien ne s'exécute avant Entrée. Sinon, un collage de
plusieurs lignes demande d'abord une confirmation : chaque ligne serait
exécutée dès sa réception.

Le clic droit dans le terminal regroupe ces actions : **Copier**, **Coller**,
**Tout copier**, **Commandes…**, **Rechercher…**, **Effacer l'écran**, la
taille du texte et **Reconnecter**. **Commandes…** et **Reconnecter** n'y
figurent que dans le terminal par l'agent.

## Historique et recherche

L'historique garde 5 000 lignes.
- Remontez avec la molette, Maj+Page précédente et Maj+Page suivante.
- Ctrl+Maj+Début et Ctrl+Maj+Fin vont d'un bout à l'autre.
- Une glissière paraît sur le bord droit dès que vous remontez. Toute frappe
  ramène en bas.

Pour chercher dans l'historique :
1. Cliquez sur **Rechercher**, ou faites Ctrl+Maj+R.
2. Tapez le texte cherché. Les occurrences sont surlignées au fil de la
   frappe, sans tenir compte des majuscules, avec leur compteur.
3. Entrée passe à l'occurrence suivante, Maj+Entrée à la précédente.
4. Échap referme la recherche.

## Taille du texte

- Ctrl+molette, ou Ctrl+Maj+Plus et Ctrl+Maj+Moins.
- Ctrl+Maj+0 revient à la taille par défaut.
- Ou clic droit : **Texte plus grand**, **Texte plus petit**,
  **Taille par défaut**.

La taille choisie vaut pour les terminaux suivants, par l'agent comme en SSH.

## Plein écran

Le bouton ⛶ ou Ctrl+Maj+F passe la session en plein écran : la barre d'outils
disparaît. Un rappel indique comment revenir : Ctrl+Maj+F. Échap reste
disponible pour le shell.

## Bureau ancré

Le bureau à distance peut s'ouvrir en vignette, ancrée en bas à droite du
terminal : vous gardez l'écran de la machine sous les yeux pendant que vous
tapez.

1. Cliquez sur **Bureau ▾**, puis **Ancrer en bas à droite du terminal**. Ou
   faites Ctrl+Maj+D.
2. Le clavier va là où vous avez cliqué en dernier : au terminal, ou au bureau
   après un clic sur l'écran distant. Le cadre de la vignette passe en bleu
   quand le bureau a le clavier.
3. Pour agrandir la vignette, tirez son coin supérieur gauche. La taille est
   retenue.

- Ctrl+Maj+D réduit ensuite la vignette à son en-tête, puis la rétablit. Un
  double-clic sur l'en-tête la réduit aussi. Réduite, elle ne reçoit plus
  d'images.
- **Bureau ▾**, puis **Ouvrir dans un onglet** (ou **Ouvrir dans une
  fenêtre**, selon vos réglages) passe le bureau en grand sans couper la
  connexion. Ctrl+Maj+F dans la vignette fait de même.
- **Bureau ▾**, puis **Fermer le bureau à distance** ferme la vignette.
  Fermer le terminal ferme aussi le bureau ancré.

## Reconnexion

**Terminal par l'agent.** Quand la session se ferme, l'état passe à
**Session fermée** et le bouton **Reconnecter** se colore. Vous pouvez encore
relire, copier et chercher dans la sortie. Pour rouvrir la session :
- appuyez sur Entrée ;
- ou cliquez sur **Reconnecter** ;
- ou clic droit, puis **Reconnecter**.

La reconnexion relance le shell et efface l'écran.

**Terminal SSH.** La raison de la fermeture s'affiche en rouge. Fermez
l'onglet, puis rouvrez **Terminal SSH** depuis la liste. Si les identifiants
sont mémorisés sur le serveur, la connexion est immédiate.

## Astuces

- Sur Mac, les raccourcis Ctrl+Maj fonctionnent aussi. ⌘C, ⌘V, ⌘F (recherche)
  et ⇧⌘K (commandes) s'y ajoutent ; Ctrl+C y interrompt toujours la commande.
- Une commande à garder sous la main ? Sélectionnez-la dans le terminal, puis
  **Commandes ▾**, **Ajouter la sélection à mes commandes…**.
- SSH ne passe pas par l'agent : une machine sans agent reste joignable en
  **Terminal SSH**, si le serveur l'atteint sur le réseau.

## Voir aussi

- [Bureau à distance](Bureau-à-distance)
- [Outils de la machine](Outils-de-la-machine)
- [Raccourcis clavier](Raccourcis-clavier)
- [Configuration du serveur](Configuration-du-serveur)
- [Cas concrets](Cas-concrets) : intervenir sur un serveur Linux en SSH
