Cette page explique les messages d'erreur les plus courants de Mesh Control, leur cause et la marche à suivre, puis où trouver les journaux.

![Écran de connexion affichant « Nom d'utilisateur ou mot de passe invalide. » sous le bouton Se connecter](images/fr/login-error.png)

## Où s'affichent les messages

1. **Sous le bouton** de l'écran de connexion (ou sous **Continuer** au premier
   lancement) : les erreurs de connexion au serveur, en rouge.

- **Dans l'en-tête** de la fenêtre principale, à côté du nom du serveur : la
  reconnexion en cours (« reconnexion dans 10 s… », point orange) et les
  conflits de raccourci clavier.
- **Dans une boîte de dialogue** : les actions impossibles sur une machine.
- **Dans le terminal** lui-même : les messages de l'agent.

## Connexion au serveur

| Message | Cause | Que faire |
|---|---|---|
| « Cette adresse n'est pas valide. » | L'adresse saisie n'a pas la forme d'un nom de serveur. | Saisissez seulement le nom, et le port au besoin : `mesh.example.com` ou `mesh.example.com:4430`. |
| « Serveur introuvable. Vérifiez l'adresse et la connexion réseau. » | Le nom du serveur ne correspond à aucune adresse : faute de frappe, DNS, VPN non connecté. | Vérifiez l'orthographe. Ouvrez la même adresse dans un navigateur. |
| « Impossible de joindre le serveur. Vérifiez la connexion réseau. » | Le nom est connu, mais rien ne répond : mauvais port, pare-feu, serveur arrêté. | Vérifiez le port et votre réseau. |
| « Délai de connexion dépassé. » | Le serveur a mis trop de temps à répondre. | Réessayez. Si cela persiste, vérifiez le réseau ou le proxy. |
| « Le certificat du serveur a été refusé. S'il est auto-signé, activez l'option correspondante. » | Le certificat n'est pas reconnu par le système. | S'il est auto-signé, cochez **Le serveur utilise un certificat auto-signé** (premier lancement) ou **Autoriser un certificat auto-signé** (**Réglages** › **Serveur**). |
| « Le certificat du serveur a changé depuis la dernière connexion : connexion refusée par sécurité. […] » | Le certificat présenté n'est plus celui retenu à la première connexion. | Voir ci-dessous. |
| « Renseignez l'utilisateur et le mot de passe. » | Un des deux champs est vide. | Remplissez-les. |
| « Nom d'utilisateur ou mot de passe invalide. » | Le serveur a refusé les identifiants. | Vérifiez-les dans l'interface web. Mesh Control ne réessaie pas seul, pour ne pas faire bannir votre adresse IP. |
| « Trop de tentatives — cette IP est temporairement bannie par le serveur. » | Trop d'échecs de connexion depuis votre adresse IP. | Attendez la fin du blocage, ou demandez à l'administrateur de le lever. |
| « Ce serveur requiert une clé d'accès URL. Ajoutez-la dans les paramètres du serveur. » | Le domaine MeshCentral exige une clé dans l'adresse (`?key=…`). | Mesh Control ne permet pas encore de saisir cette clé. Voyez avec l'administrateur du serveur. |
| « Ce compte n'est pas autorisé à utiliser des clients API. » | Une restriction posée sur ce compte par l'administrateur du serveur. | Seul l'administrateur peut lever cette restriction. |
| « Vérifiez l'adresse e-mail du compte avant de vous connecter. » | Le serveur attend la confirmation de votre adresse e-mail. | Suivez le lien du courriel envoyé par le serveur, puis reconnectez-vous. |
| « La connexion au serveur a été perdue. » ou « La connexion avec le serveur a été interrompue. » | Coupure réseau, veille du poste, proxy qui ferme la session. | Rien : Mesh Control se reconnecte seul. L'en-tête affiche « reconnexion dans … s… ». |

### Le certificat du serveur a changé

Mesh Control retient le certificat d'un serveur auto-signé à la première
connexion, et refuse ensuite tout autre certificat. Un changement peut avoir
deux causes : le certificat a été renouvelé, ou quelqu'un s'interpose sur le
réseau.

1. Demandez à l'administrateur si le certificat a été renouvelé. S'il ne l'a
   pas été, ne contournez pas l'alerte.
2. S'il l'a été : ouvrez **Réglages** › **Serveur**, décochez **Autoriser un
   certificat auto-signé**, puis cliquez sur **Enregistrer**. Le certificat
   retenu est oublié.
3. Rouvrez les réglages, recochez la case, puis cliquez sur **Enregistrer**.
4. Reconnectez-vous : le nouveau certificat est retenu à son tour.

## Second facteur

| Situation | Cause | Que faire |
|---|---|---|
| « Ce compte requiert un code à deux facteurs. » | Le compte impose un second facteur. | Saisissez le code : voir [Installation et premier lancement](Installation-et-premier-lancement). |
| Le code est redemandé alors que le poste était mémorisé. | Le cookie d'appareil de confiance a expiré ou n'est plus accepté par le serveur. Mesh Control l'oublie. | Saisissez le code une fois, avec **Ne plus demander de code sur ce poste** cochée. |
| Le code est demandé à chaque connexion. | **Rester connecté sur ce poste** était décochée : rien n'est conservé. | Cochez-la, ainsi que **Ne plus demander de code sur ce poste**. |
| « Le serveur n'autorise pas à mémoriser ce poste. » | Le serveur a désactivé la mémorisation des postes. | Utilisez un jeton de connexion, s'il est permis. |
| « Le serveur refuse les jetons de connexion pour ce compte. » | Les jetons sont désactivés sur le serveur. | Voir [Configuration du serveur](Configuration-du-serveur). |
| Le démarrage automatique s'arrête sur la demande de code. | Personne n'est là pour saisir le code. | Créez un jeton : **Réglages** › **Compte** › **Autoriser ce poste sans limite**. |

Si le jeton est révoqué depuis le serveur, Mesh Control l'oublie à la
connexion suivante et revient au mot de passe mémorisé ; le code peut alors
être redemandé.

## Pendant l'utilisation

| Message | Cause | Que faire |
|---|---|---|
| « « COMPTA-04 » est hors ligne. » | La machine n'est pas connectée au serveur. | Réveillez-la (**Réveiller (Wake-on-LAN)**) ou choisissez **Me prévenir à son retour** : voir [Liste des appareils](Liste-des-appareils). |
| « « … » n'a pas d'agent installé : le bureau à distance n'est pas disponible. » | L'appareil est déclaré dans MeshCentral sans agent. | Installez l'agent MeshCentral sur la machine. |
| « Impossible d'ouvrir une session SSH. […] » | SSH n'est pas activé sur le serveur. | Voir [Configuration du serveur](Configuration-du-serveur). |
| « Délai dépassé. Le service SSH est-il actif sur la machine ? » | Le service SSH de la machine ne répond pas. | Vérifiez le service SSH sur la machine. |
| « La machine n'a pas renvoyé la liste des processus. […] » ou « La machine n'a pas répondu. […] » | Droit « Console » manquant, ou agent trop ancien. | Vérifiez vos droits sur le groupe d'appareils et la version de l'agent. |
| « La machine n'a pas renvoyé son presse-papiers. […] » | Presse-papiers distant vide, fonction désactivée sur le serveur (`clipboardget`), ou agent trop ancien. | Copiez d'abord du texte sur la machine, puis réessayez. |
| « En attente de l'accord de l'utilisateur de la machine… » | Le groupe d'appareils demande l'accord de l'utilisateur. | Attendez sa réponse. |
| « Accès refusé par l'utilisateur de la machine. » ou « L'utilisateur de la machine n'a pas répondu à temps. » | L'utilisateur a refusé, ou n'a pas répondu. | Prévenez-le, puis appuyez sur Entrée dans le terminal pour réessayer. |
| « Connexion lente : l'image arrive en retard. » | La liaison sature. | Cliquez sur **Passer en mode dépannage** dans le bandeau : voir [Bureau à distance](Bureau-à-distance). |
| « Vous n'avez pas le droit de modifier les appareils de ce groupe. » | Renommage refusé par le serveur. | Demandez ce droit à l'administrateur. |

## Raccourci, démarrage et mises à jour

| Message | Cause | Que faire |
|---|---|---|
| « raccourci Ctrl+Alt+W indisponible (déjà utilisé) », dans l'en-tête | Une autre application occupe déjà ce raccourci. | Choisissez-en un autre dans **Réglages** › **Recherche rapide**. |
| « Impossible de modifier le démarrage automatique (accès au registre refusé). Les autres réglages sont enregistrés. » | Windows a refusé de créer la tâche de démarrage (stratégie de sécurité, planificateur de tâches désactivé). | Voyez avec votre service informatique. |
| « Les mises à jour ne sont proposées que sur une version installée. » | Cette copie de Mesh Control n'a pas été installée par l'installateur. | Installez Mesh Control avec `MeshControl-win-Setup.exe`. |
| « Échec : … », dans la fenêtre de mise à jour | Le téléchargement ou l'installation a échoué. | Cliquez sur **Plus tard**, puis réessayez avec **Rechercher maintenant**. |

## Journaux

Mesh Control écrit un journal pour le diagnostic. Pour l'ouvrir, cliquez sur
**Ouvrir le dossier des journaux** dans **Réglages** › **Diagnostic**.

| Système | Dossier |
|---|---|
| Windows | `%LOCALAPPDATA%\Mesh Control\logs\` |
| macOS | `~/Library/Application Support/Mesh Control/logs/` |

- Le fichier en cours s'appelle `mesh-control.log`. À 2 Mo, il devient
  `mesh-control.1.log` ; les trois fichiers précédents sont conservés.
- Chaque ligne porte la date, le niveau (`INFO`, `WARN`, `ERROR`, `DEBUG`) et
  la catégorie entre crochets, par exemple `[Serveur]`.
- Chaque lancement commence par un en-tête : version de Mesh Control, de
  Windows et de .NET.

### Journal détaillé

Pour un problème difficile à cerner, cochez **Journal détaillé** dans
**Réglages** › **Diagnostic**, puis cliquez sur **Enregistrer**. Le journal
enregistre alors aussi les échanges de protocole, sans redémarrage.
Reproduisez le problème, récupérez le journal, puis décochez la case : les
fichiers grossissent vite.

> Avant de transmettre un journal, relisez-le. Il contient l'adresse du
> serveur, votre nom de compte, les noms des machines, ainsi que votre nom
> d'utilisateur Windows et le nom de votre ordinateur.

### Erreur inattendue

Si une erreur imprévue survient, Mesh Control affiche « Une erreur inattendue
s'est produite » avec son message. L'application reste utilisable ; le détail
technique est enregistré dans le dossier des journaux, dont le chemin est
rappelé dans la boîte de dialogue.

## Questions fréquentes

**Comment quitter complètement Mesh Control ?**
Faites un clic droit sur son icône dans la zone de notification, puis
**Quitter**. La croix de la fenêtre ne fait que la réduire, tant que **Garder
l'application dans la zone de notification** est cochée.

**La fenêtre ne s'affiche pas au lancement.**
**Démarrer réduit dans la zone de notification** est cochée, ou Mesh Control a
été lancé par le démarrage automatique. Double-cliquez sur l'icône de la zone
de notification.

**J'ai changé de thème ou de langue, mais rien ne change.**
Les deux s'appliquent au prochain démarrage. Cliquez sur **Redémarrer
maintenant**, sous le réglage.

**L'état des machines semble figé.**
Cliquez sur **Rafraîchir**, en haut à droite. Mesh Control relit aussi la liste
toutes les cinq minutes, à la sortie de veille, au retour du réseau et quand
vous revenez dans la fenêtre.

**Puis-je me connecter à plusieurs serveurs ?**
Mesh Control se connecte à un serveur à la fois. Changer de serveur efface le
mot de passe mémorisé et l'autorisation du poste.

**Où sont mes identifiants ?**
Sous Windows, dans `%APPDATA%\Mesh Control\settings.json`, chiffrés pour votre
session Windows : un autre compte Windows ne peut pas les lire. Sous macOS,
dans le Trousseau de votre session.

**Comment repartir de zéro ?**
Cliquez d'abord sur **Se déconnecter** (**Réglages** › **Compte**) : le mot de
passe est effacé et le jeton révoqué. Pour effacer aussi tous les réglages,
quittez Mesh Control, puis supprimez `settings.json` dans
`%APPDATA%\Mesh Control\` (`settings-mac.json` dans
`~/Library/Application Support/Mesh Control/` sous macOS).

## Voir aussi

- [Installation et premier lancement](Installation-et-premier-lancement)
- [Réglages](Réglages)
- [Configuration du serveur](Configuration-du-serveur)
- [Liste des appareils](Liste-des-appareils)
