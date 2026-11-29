Cette page dit ce que Mesh Control attend de votre serveur MeshCentral, et ce qui se passe quand une option manque. Elle s'adresse surtout à l'administrateur du serveur.

![Menu contextuel de COMPTA-01 : Terminal SSH, Processus, Partager un lien, Renommer et Informations système dépendent du serveur](images/fr/device-menu.png)

Mesh Control ne contient aucun code MeshCentral : il dialogue avec le serveur
par ses interfaces publiées, comme l'interface web. Plusieurs entrées du menu
d'une machine dépendent donc de la configuration du serveur et des droits de
votre compte : **Terminal SSH**, **Processus…**, **Partager un lien…**,
**Renommer…** et **Informations système…**.

## Connexion au serveur

- **HTTPS obligatoire.** Mesh Control se connecte toujours en HTTPS, puis par
  WebSocket sécurisé (`wss://`). Indiquez le nom du serveur, suivi de `:port`
  s'il n'écoute pas sur le port 443, par exemple `mesh.example.com:4430`.
- **Certificat.** Un certificat reconnu par le système est accepté tel quel.
  Pour un certificat auto-signé, cochez **Le serveur utilise un certificat
  auto-signé** au premier lancement (ou **Autoriser un certificat
  auto-signé** dans les réglages) : Mesh Control retient alors ce certificat et
  refuse ensuite tout autre.
- **Compte.** Mesh Control se connecte avec un compte MeshCentral ordinaire,
  nom d'utilisateur et mot de passe. Il voit les mêmes groupes d'appareils que
  ce compte dans l'interface web.
- **Clé d'accès URL.** Mesh Control ne sait pas encore transmettre une clé
  d'accès dans l'adresse (`?key=…`). Un domaine qui en exige une refuse la
  connexion avec le message « Ce serveur requiert une clé d'accès URL. ».

## Fonctions qui dépendent du serveur

| Fonction | Côté serveur | Sinon |
|---|---|---|
| Terminal SSH | `"ssh": true` dans la section du domaine ; service SSH actif sur la machine | « Impossible d'ouvrir une session SSH. Vérifiez que SSH est activé sur le serveur ("ssh": true dans la config du domaine). » |
| Presse-papiers | `clipboardget` et `clipboardset` non désactivés | Le collage passe par la frappe caractère par caractère ; la récupération du presse-papiers distant échoue : « La machine n'a pas renvoyé son presse-papiers. » |
| Processus, informations système | droit « Console » sur le groupe d'appareils | « La machine n'a pas renvoyé la liste des processus. » ou « La machine n'a pas répondu. » |
| Code d'intégration (iframe) d'un lien de partage | `"allowFraming": true` et `"allowedFramingOrigins"` dans `config.json` | Le navigateur bloque l'iframe ; le lien direct fonctionne |
| Poste mémorisé pour le second facteur | `twoFactorCookieDurationDays` non nul (30 jours par défaut) | La case **Ne plus demander de code sur ce poste** n'apparaît pas ; le code est demandé à chaque connexion |
| Jeton de connexion | `passwordRequirements.loginTokens` non désactivé | Le bouton **Autoriser ce poste sans limite** n'apparaît pas, ou « Le serveur refuse les jetons de connexion pour ce compte. » |
| Renommer un appareil | droit de modifier les appareils du groupe | « Vous n'avez pas le droit de modifier les appareils de ce groupe. » |

## Détails

### Terminal SSH

Le menu **Terminal SSH** passe par le serveur MeshCentral, qui joint lui-même
la machine en SSH. Il faut donc :

- SSH activé pour le domaine (`"ssh": true`) ;
- un service SSH actif sur la machine, par exemple sur `SRV-WEB01` ou
  `SRV-BACKUP`.

Si le service ne répond pas, le terminal affiche « Délai dépassé. Le service
SSH est-il actif sur la machine ? » ou « Le serveur n'a pas pu joindre la
machine en SSH. » Voir [Terminal et SSH](Terminal-et-SSH).

### Presse-papiers

Le collage dans le bureau à distance écrit d'abord le presse-papiers de la
machine (`clipboardset`), puis envoie Ctrl+V. Si le serveur refuse cette
écriture, Mesh Control tape le texte caractère par caractère : le collage
fonctionne, mais plus lentement. La lecture du presse-papiers distant
(`clipboardget`) n'a pas de solution de repli. Voir
[Bureau à distance](Bureau-a-distance).

### Droit « Console »

La liste des processus et les informations système interrogent l'agent par
des commandes de console. Sans le droit « Console » sur le groupe d'appareils,
la machine ne répond pas. Voir [Outils de la machine](Outils-de-la-machine).

### Second facteur

Mesh Control accepte les seconds facteurs que propose le serveur : code d'une
application d'authentification, et code envoyé par courriel, SMS ou messagerie
quand le serveur sait l'envoyer. Un seul bouton d'envoi est proposé, pour le
premier canal disponible dans cet ordre.

Pour éviter de saisir un code à chaque connexion :

- **appareil de confiance** : le serveur remet un cookie valable
  `twoFactorCookieDurationDays` jours (30 par défaut). À 0, la mémorisation est
  désactivée ;
- **jeton de connexion** : un identifiant propre au poste, sans second facteur
  et sans expiration. L'utilisateur le crée dans **Réglages** › **Compte**. Il
  apparaît dans « Mon compte » sur le serveur, sous le nom « Mesh Control — »
  suivi du nom de l'ordinateur, et se révoque à cet endroit.

Un jeton ouvre une session comme un mot de passe. Si votre politique de
sécurité l'interdit, désactivez `passwordRequirements.loginTokens`.

### Accord de l'utilisateur de la machine

Si le groupe d'appareils demande l'accord de l'utilisateur de la machine, le
terminal affiche « En attente de l'accord de l'utilisateur de la machine… »,
puis « Accès refusé par l'utilisateur de la machine. » ou « L'utilisateur de
la machine n'a pas répondu à temps. » selon sa réponse.

### Bannissement d'adresse IP

Après trop d'échecs de connexion, le serveur peut bannir temporairement
l'adresse IP du poste : « Trop de tentatives — cette IP est temporairement
bannie par le serveur. » Mesh Control ne retente pas une connexion que le
serveur a refusée, par exemple pour un mot de passe invalide : la reconnexion
automatique ne s'acharne donc pas jusqu'au bannissement.

## Astuces

- Pour vérifier un réglage du serveur, comparez avec l'interface web :
  Mesh Control voit les mêmes machines et les mêmes droits que le compte.
- Après une modification de `config.json`, MeshCentral doit être redémarré
  pour la prendre en compte.

## Voir aussi

- [Installation et premier lancement](Installation-et-premier-lancement)
- [Terminal et SSH](Terminal-et-SSH)
- [Outils de la machine](Outils-de-la-machine)
- [Dépannage et FAQ](Depannage-et-FAQ)
