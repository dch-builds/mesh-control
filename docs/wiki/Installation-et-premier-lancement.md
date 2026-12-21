Cette page vous guide du téléchargement de Mesh Control jusqu'à votre première connexion au serveur MeshCentral.

![Premier lancement : champ de l'adresse du serveur, case du certificat auto-signé et bouton Continuer](images/fr/first-run-server.png)

## Télécharger Mesh Control

Les versions sont publiées sur la page
[Releases](https://github.com/dch-builds/mesh-control-releases/releases/latest).
Choisissez le fichier qui correspond à votre système :

| Système | Fichier | Usage |
|---|---|---|
| Windows 64 bits | `MeshControl-win-Setup.exe` | Installateur (recommandé) |
| Windows 64 bits | `MeshControl-win-Portable.zip` | Version portable, sans installation |
| macOS, puce Apple | `MeshControl-osx-arm64-Setup.pkg` | Installateur |
| macOS, processeur Intel | `MeshControl-osx-x64-Setup.pkg` | Installateur |

L'application est autonome : inutile d'installer .NET au préalable.

### Windows : installateur

Pour installer Mesh Control, lancez `MeshControl-win-Setup.exe`.

- L'installation ne demande aucun droit administrateur. Elle se fait dans votre
  profil, sous `%LOCALAPPDATA%\MeshControl`.
- Un raccourci est créé sur le Bureau et dans le menu Démarrer.
- La version installée se met à jour seule (voir **Mises à jour**, plus bas).

### Windows : version portable

Pour utiliser la version portable, décompressez `MeshControl-win-Portable.zip`
dans le dossier de votre choix, puis lancez Mesh Control depuis ce dossier.

Les réglages et identifiants restent enregistrés dans votre profil Windows,
comme pour la version installée. Les mises à jour automatiques sont conçues
pour la version installée : préférez l'installateur pour en profiter.

### Avertissement SmartScreen

Mesh Control n'est pas signé numériquement. Au premier lancement, Windows peut
afficher l'écran SmartScreen « Windows a protégé votre ordinateur ». Pour
continuer, cliquez sur **Informations complémentaires**, puis sur
**Exécuter quand même**.

### macOS

Ouvrez le fichier `.pkg` qui correspond à votre Mac. Tant que l'application
n'est pas signée par un certificat Apple Developer ID, macOS bloque
l'installateur téléchargé. Pour l'ouvrir quand même :

- faites un clic droit sur le fichier, puis choisissez **Ouvrir** ;
- ou ouvrez **Réglages Système** › **Confidentialité et sécurité**, puis
  cliquez sur **Ouvrir quand même**.

## Premier lancement : l'adresse du serveur

Au premier lancement, Mesh Control demande l'adresse de votre serveur. Aucune
adresse n'est préremplie.

1. **Adresse du serveur** : saisissez le nom du serveur, par exemple
   `mesh.example.com`. Ajoutez `:port` si le serveur n'écoute pas sur le port
   HTTPS habituel, par exemple `mesh.example.com:4430`. Un préfixe `https://`
   ou une barre finale, collés depuis le navigateur, sont retirés.
2. **Le serveur utilise un certificat auto-signé** : décochée par défaut.
   Cochez cette case seulement si le certificat du serveur n'est pas reconnu
   par le système (voir ci-dessous). Sur la capture, elle est cochée pour le
   serveur de démonstration.
3. **Continuer** : Mesh Control vérifie que le serveur répond
   (« Vérification de mesh.example.com… »), puis affiche l'écran de connexion.
   En cas d'échec, le message s'affiche sous le bouton : voir
   [Dépannage et FAQ](Dépannage-et-FAQ).

### Certificat auto-signé

Avec l'option cochée, Mesh Control retient le certificat présenté à la première
connexion, puis refuse tout certificat différent. Un intermédiaire sur le
réseau ne peut donc pas se faire passer pour votre serveur.

- Un certificat reconnu par le système reste accepté normalement, sans rien
  retenir.
- Si le certificat du serveur est renouvelé, la connexion est refusée avec un
  message explicite. La marche à suivre est dans
  [Dépannage et FAQ](Dépannage-et-FAQ).

## Se connecter

![Écran de connexion au serveur mesh.example.com, compte camille.martin](images/fr/login.png)

- **Utilisateur** et **Mot de passe** : ceux de votre compte MeshCentral, par
  exemple `camille.martin`.
- **Rester connecté sur ce poste** (cochée par défaut) : le mot de passe est
  mémorisé, chiffré pour votre session Windows (dans le Trousseau sous macOS).
  Au lancement suivant, Mesh Control se connecte seul. Décochée, rien n'est
  conservé : ni mot de passe, ni autorisation du poste.
- **Se connecter** : ouvre la session et affiche la
  [liste des appareils](Liste-des-appareils).
- **Changer** : revient au choix du serveur (écran **Changer de serveur**).
  Passer à un autre serveur efface le mot de passe mémorisé et l'autorisation
  du poste.

## Code à deux facteurs

Si votre compte impose un second facteur, le serveur le réclame après le mot de
passe. Le message « Ce compte requiert un code à deux facteurs. » s'affiche
sous le bouton **Se connecter** et l'écran de connexion s'enrichit :

![Écran de connexion avec le champ du code à deux facteurs](images/fr/login-two-factor.png)

1. **Code à deux facteurs** : saisissez le code de votre application
   d'authentification, ou celui que vous avez reçu.
2. **Ne plus demander de code sur ce poste** : cochée par défaut. Le texte en
   dessous donne la durée accordée par le serveur, par exemple « Le serveur
   autorise ce poste pour 30 jours. Les réglages permettent ensuite de
   l'autoriser sans limite. » La case n'apparaît que si le serveur permet de
   mémoriser un poste. Elle n'est active que si **Rester connecté sur ce
   poste** est cochée.
3. **Recevoir un code par courriel** : présent seulement si le serveur sait
   envoyer un code. Selon le serveur, il devient **Recevoir un code par SMS**
   ou **Recevoir un code par messagerie**. Après l'envoi, le message « Un code
   vient de vous être envoyé. Saisissez-le pour continuer. » s'affiche.
4. **Se connecter** : valide le code et ouvre la session.

### Appareil de confiance

Quand vous validez le code avec la case 2 cochée, le serveur remet à Mesh
Control un cookie « appareil de confiance ». Le code n'est plus demandé sur ce
poste pendant la durée fixée par le serveur (30 jours par défaut).

- À l'expiration, le serveur redemande un code, une seule fois.
- L'état s'affiche dans **Réglages** › **Compte**, par exemple « Ce poste est
  mémorisé jusqu'au 29/12/2026. »
- Si le serveur refuse de mémoriser le poste, le message « Le serveur
  n'autorise pas à mémoriser ce poste. » s'affiche.

### Jeton de connexion

Le cookie finit par expirer. Or un démarrage automatique ou une reconnexion
pendant la nuit ne peuvent pas saisir de code. Pour ces cas, créez un jeton de
connexion propre au poste : il remplace le code à deux facteurs et n'expire
pas.

![Sections Serveur et Compte du volet des réglages](images/fr/settings-account.png)

Pour créer le jeton, connectez-vous, ouvrez les réglages (bouton ⚙ en haut à
droite), puis descendez jusqu'à la section **Compte**. Les repères 1 à 3 sont
décrits dans [Réglages](Réglages#serveur).

4. L'état du poste, sous **Code à deux facteurs** : « Le code à deux facteurs
   est demandé à chaque connexion. », « Ce poste est mémorisé jusqu'au… »
   (c'est le cas sur la capture) ou « Ce poste est autorisé sans limite de
   durée ».
5. **Autoriser ce poste sans limite** : crée le jeton. Le message « Ce poste est
   autorisé : plus aucun code à saisir. » confirme la création. Le jeton porte
   le nom « Mesh Control — » suivi du nom de votre ordinateur : c'est sous ce
   nom qu'il apparaît dans « Mon compte » sur le serveur.
6. **Oublier ce poste** : retire le cookie et le jeton. Le jeton est révoqué
   sur le serveur si la connexion est ouverte. Sinon, le message indique qu'il
   reste à le révoquer depuis « Mon compte » sur le serveur.
7. **Se déconnecter** : ferme la session, efface le mot de passe mémorisé et
   retire l'autorisation du poste. Le jeton est révoqué au passage.

Le bouton **Autoriser ce poste sans limite** n'apparaît que si la session est
ouverte, que le serveur accepte les jetons de connexion et que la session n'a
pas déjà été ouverte avec un jeton.

> Le jeton ouvre une session à lui seul, comme un mot de passe. Il est chiffré
> pour votre session Windows (Trousseau sous macOS). Révoquez-le si vous
> n'utilisez plus ce poste.

## Démarrage automatique et zone de notification

![Sections Recherche rapide et Comportement du volet des réglages](images/fr/settings-behavior.png)

Dans **Réglages** › **Comportement** (les repères 1 et 2 concernent la
[recherche rapide](Réglages#recherche-rapide)) :

3. **Garder l'application dans la zone de notification** (cochée par défaut) :
   la croix de la fenêtre réduit Mesh Control au lieu de le quitter. La
   première fois, une notification le rappelle : « Mesh Control reste actif ».
   L'application reste joignable par le raccourci de recherche rapide
   (Ctrl+Alt+W par défaut).
4. **Démarrer avec Windows** : Mesh Control se lance à l'ouverture de votre
   session, réduit dans la zone de notification. Son icône apparaît une
   vingtaine de secondes plus tard : ce délai laisse Windows finir de démarrer.
   Aucun droit administrateur n'est requis. La case est décochée par défaut.
   Elle reflète l'état réel du poste : sur la capture, elle est cochée parce
   que le démarrage automatique était déjà actif sur le poste utilisé.
5. **Démarrer réduit dans la zone de notification** : à chaque lancement, la
   fenêtre reste masquée et la connexion se fait en arrière-plan.

L'icône de la zone de notification :

- un double-clic ouvre la fenêtre principale ;
- un clic droit ouvre un menu : **Ouvrir Mesh Control**, **Recherche
  rapide…** et **Quitter** ;
- son info-bulle donne le nombre de machines en ligne, par exemple « Mesh
  Control — 16 machine(s) en ligne ».

Pour quitter vraiment l'application, utilisez **Quitter** dans ce menu.

> Pour qu'un démarrage automatique se connecte sans vous, cochez **Rester
> connecté sur ce poste** à la connexion. Si votre compte impose un second
> facteur, créez aussi un jeton de connexion (voir plus haut).

Sous macOS, les mêmes réglages s'appellent **Garder l'application dans la barre
des menus**, **Ouvrir à la connexion de session** et **Démarrer réduit dans la
barre des menus**. L'icône se trouve alors dans la barre des menus.

## Mises à jour

![Sections Mises à jour et Diagnostic du volet des réglages](images/fr/settings-updates.png)

1. **Rechercher les mises à jour au démarrage** (cochée par défaut, décochée
   sur la capture) : après la connexion, Mesh Control vérifie s'il existe une
   version plus récente.
2. **Rechercher maintenant** : lance la vérification tout de suite. Si rien de
   neuf n'est publié, le message « Mesh Control … est à jour. » s'affiche.

Les repères 3 à 5 sont décrits dans [Réglages](Réglages#diagnostic).

Quand une version est disponible, la fenêtre « Mesh Control … est disponible »
s'ouvre. Elle indique la version installée et la taille du téléchargement.

Sous **Nouveautés**, elle montre ce qu'apporte la nouvelle version, dans la
langue de l'application. Si vous avez manqué plusieurs versions, chacune a ses
nouveautés sous son numéro, de la plus récente à la plus ancienne. Les liens
s'ouvrent dans le navigateur, et **▶ Voir l'animation** montre la fonction en
images. **Voir les notes de version sur GitHub** ouvre la page complète de la
version. Si GitHub ne répond pas, seul ce lien reste. L'affichage des
nouveautés existe depuis la version 1.5.3 : une version plus ancienne ne les
montre pas avant d'installer la suivante.

- **Installer maintenant** : télécharge la mise à jour, ferme l'application et
  la relance. Seules les différences avec votre version sont téléchargées.
  Vos sessions ouvertes sont interrompues.
- **Plus tard** : cette version ne vous est plus proposée au démarrage.
  **Rechercher maintenant** la propose de nouveau.

Sur une version non installée, **Rechercher maintenant** répond « Les mises à
jour ne sont proposées que sur une version installée. »

## Astuces

- Pour changer de serveur, cliquez sur **Changer** dans l'écran de connexion,
  ou modifiez **Adresse** dans **Réglages** › **Serveur**.
- La date affichée dans l'état du poste vient de la durée annoncée par le
  serveur. Votre administrateur peut la raccourcir ou désactiver la
  mémorisation : voir [Configuration du serveur](Configuration-du-serveur).
- Sous Windows, les réglages sont dans `%APPDATA%\Mesh Control\`. Le mot de
  passe, le cookie et le jeton y sont chiffrés pour votre session Windows.

## Voir aussi

- [Liste des appareils](Liste-des-appareils)
- [Réglages](Réglages)
- [Configuration du serveur](Configuration-du-serveur)
- [Dépannage et FAQ](Dépannage-et-FAQ)
