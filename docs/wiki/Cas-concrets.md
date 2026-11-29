# Cas concrets

Six situations courantes, pas à pas. Chaque fiche renvoie à sa page de
référence pour le détail.

- [Dépanner un poste sur une connexion lente](#dépanner-un-poste-sur-une-connexion-lente)
- [Envoyer un fichier à plusieurs postes](#envoyer-un-fichier-à-plusieurs-postes)
- [Réveiller les machines d'un dossier le matin](#réveiller-les-machines-dun-dossier-le-matin)
- [Être prévenu du retour d'un portable](#être-prévenu-du-retour-dun-portable)
- [Intervenir sur un serveur Linux en SSH](#intervenir-sur-un-serveur-linux-en-ssh)
- [Donner un accès temporaire à un prestataire](#donner-un-accès-temporaire-à-un-prestataire)

## Dépanner un poste sur une connexion lente

PORTABLE-01 est en télétravail, sur une connexion faible : l'image du bureau
à distance arrive en retard et la souris ne suit plus.

![Bureau à distance de PORTABLE-01 en mode Dépannage, bouton Image nette dans la barre d'outils](images/fr/remote-desktop-troubleshoot.png)

1. Ouvrez le bureau à distance de PORTABLE-01 : double-clic sur la ligne, ou
   Entrée.
2. Dans la liste de qualité de la barre d'outils, choisissez **Dépannage**.
   Si Mesh Control détecte une liaison saturée, un bandeau « Connexion lente :
   l'image arrive en retard. » propose aussi **Passer en mode dépannage**.
3. Pour lire un texte, un message d'erreur par exemple, cliquez sur
   **Image nette**, ou faites Ctrl+Maj+R. L'écran arrive une fois en bonne
   qualité : le texte reste lisible tant qu'il ne change pas.
4. Le problème réglé, revenez à votre qualité habituelle dans la même liste,
   par exemple **Équilibrée**.

En mode dépannage, la compression est maximale, la cadence limitée à
5 images/s, l'image ramenée à environ 1 280 pixels de large, et un seul écran
est transmis sur un poste à plusieurs moniteurs.

Pour le détail : [Bureau à distance](Bureau-a-distance). La qualité par défaut
des nouvelles sessions se règle dans les [Réglages](Reglages).

## Envoyer un fichier à plusieurs postes

Le nouveau pilote d'imprimante, `pilote-imprimante-v5.2.zip`, doit arriver sur
COMPTA-01, COMPTA-02 et COMPTA-03.

![Fenêtre Envoyer des fichiers : un fichier, trois appareils cochés, destination Windows](images/fr/send-files-multiple.png)

1. Dans la liste, cliquez sur COMPTA-01, puis faites Ctrl+clic sur COMPTA-02
   et COMPTA-03.
2. Dans la barre qui paraît sous la liste, cliquez sur **Envoyer des
   fichiers**.
3. Étape 1 de la fenêtre, **Fichiers** : cliquez sur
   **Ajouter des fichiers…**, ou glissez le fichier dans la zone.
4. Étape 2, **Appareils** : les trois machines sont déjà cochées. Cochez-en
   d'autres au besoin ; les machines hors ligne ne sont pas listées.
5. Étape 3, **Destination** : vérifiez le dossier d'arrivée. Mesh Control
   propose le dernier dossier utilisé, au départ `C:\Users\Public\Downloads`
   pour Windows et `/tmp` pour Linux et macOS. Laissez cochée
   **Créer le dossier s'il n'existe pas**. Un fichier du même nom est
   remplacé.
6. Cliquez sur **Envoyer vers 3 appareils**. La progression s'affiche machine
   par machine, quatre machines à la fois.
7. Si une machine échoue, **Réessayer les échecs** relance l'envoi. Il reprend
   après les fichiers déjà reçus.

Autres façons de commencer : glisser le fichier depuis l'Explorateur sur une
machine de la liste, ou faire un clic droit sur un dossier de la barre
latérale, puis **Envoyer des fichiers aux machines en ligne (N)**.

Pour le détail : [Fichiers et transferts](Fichiers-et-transferts).

## Réveiller les machines d'un dossier le matin

Les postes de la Comptabilité sont éteints la nuit. À l'arrivée de l'équipe,
vous les réveillez d'un geste.

![Barre latérale affichée, menu du dossier Comptabilité ouvert sur Réveiller les machines hors ligne (3)](images/fr/folder-wake-menu.png)

1. Affichez la barre latérale des dossiers : bouton
   **Afficher la barre latérale**, en haut de la liste.
2. Faites un clic droit sur le dossier « Comptabilité ».
3. Choisissez **Réveiller les machines hors ligne (3)**. Le nombre est celui
   des machines hors ligne du dossier.
4. Un message confirme l'envoi : « Signal de réveil envoyé à 3 machines. ».
   Les points d'état passent au vert au fil des retours.
5. Pour être prévenu quand elles sont là : clic droit sur le dossier, puis
   **Me prévenir du retour des machines hors ligne (3)**.

- **Épingler en haut du volet**, dans le même menu, garde le dossier en tête
  de la barre latérale.
- Sans la barre latérale : activez la pastille **Hors ligne**, faites Ctrl+A,
  puis **Réveiller** dans la barre de sélection.
- Le réveil repose sur Wake-on-LAN : il n'aboutit que si la machine et son
  réseau le permettent.

Pour le détail : [Outils de la machine](Outils-de-la-machine), section
« Alimentation », et [Liste des appareils](Liste-des-appareils).

## Être prévenu du retour d'un portable

PORTABLE-02 est hors ligne depuis hier. Vous devez y intervenir dès que son
utilisateur le rallume.

![Liste des machines : cloche sur PORTABLE-03, bandeau « PORTABLE-02 est de retour en ligne »](images/fr/notify-when-back.png)

1. Retrouvez PORTABLE-02 dans la liste : Ctrl+F, puis tapez `portable`.
2. Survolez sa ligne et cliquez sur la cloche. Ou faites un clic droit, puis
   **Me prévenir à son retour**.
3. Un message confirme l'alerte, et une cloche remplace le point d'état de la
   machine.
4. Continuez votre travail. Vous pouvez fermer la fenêtre : Mesh Control
   reste dans la zone de notification. Ne le quittez pas : l'alerte serait
   perdue.
5. Quand le portable se reconnecte, une notification l'annonce. Sous Windows,
   cliquez dessus : le bureau à distance de PORTABLE-02 s'ouvre.

L'alerte ne sonne qu'une fois. Sur la capture, PORTABLE-03 est toujours
attendu (cloche), PORTABLE-02 vient de revenir (bandeau).

Pour le détail : [Outils de la machine](Outils-de-la-machine), section
« Me prévenir à son retour ».

## Intervenir sur un serveur Linux en SSH

L'intranet, hébergé sur SRV-WEB01, ne répond plus. Vous vérifiez le serveur
web en SSH.

Prérequis : SSH activé sur le serveur MeshCentral (voir
[Configuration du serveur](Configuration-du-serveur)).

![Terminal SSH de SRV-WEB01, bandeau Identifiants SSH rempli](images/fr/ssh-login.png)

1. Faites un clic droit sur SRV-WEB01, puis **Terminal SSH**.
2. Dans le bandeau **Identifiants SSH**, saisissez l'**Utilisateur**, ici
   `admin`, et le **Mot de passe**.
3. Si vous revenez souvent sur ce serveur, cochez
   **Mémoriser sur le serveur** : les prochaines connexions se feront sans
   saisie.
4. Cliquez sur **Se connecter**, ou appuyez sur Entrée.
5. Vérifiez le service : `systemctl status nginx`. Puis l'espace disque :
   `df -h`.
6. Au besoin, relancez le service : `sudo systemctl restart nginx`.
7. Pour retrouver une erreur dans une longue sortie, faites Ctrl+Maj+R et
   tapez le mot cherché.
8. Terminé ? Tapez `exit` : la session se ferme.

Pas de SSH sur le serveur MeshCentral ? Ouvrez plutôt **Terminal**, par
l'agent, avec le shell **Root Shell** : il a les droits root sans
identifiants, et son menu **Commandes ▾** propose **Services en échec** et
**Erreurs depuis le démarrage**.

Pour le détail : [Terminal et SSH](Terminal-et-SSH).

## Donner un accès temporaire à un prestataire

L'éditeur du logiciel Factures Pro doit intervenir cet après-midi sur
COMPTA-02. Il n'a pas de compte MeshCentral.

![Fenêtre Partager l'accès pour COMPTA-02, invité Prestataire Factures Pro, validité 8 heures](images/fr/share-link.png)

1. Faites un clic droit sur COMPTA-02, puis **Partager un lien…**.
2. **Nom de l'invité** : « Prestataire Factures Pro ». Il figurera dans les
   journaux du serveur.
3. **Validité** : **8 heures**, le temps de l'intervention.
4. **Accès accordés** : laissez seulement **Bureau à distance**. Ajoutez
   **Fichiers** s'il doit déposer une mise à jour.
5. **Consentement de l'utilisateur de la machine** : gardez
   **Demander l'autorisation (recommandé)**. La personne installée devant
   COMPTA-02 accepte la connexion à son écran.
6. Cliquez sur **Créer le lien**, puis sur **Copier**, à côté de
   **Lien direct**. Transmettez le lien au prestataire, et à lui seul.
7. L'intervention terminée, cliquez sur **Révoquer** en face du lien, sous
   **PARTAGES ACTIFS**. Sinon, le lien expire de lui-même au bout de sa
   validité.

Pour une simple démonstration, cochez
**Lecture seule (le destinataire ne peut pas agir)** : le prestataire voit
l'écran sans pouvoir agir.

Pour le détail : [Outils de la machine](Outils-de-la-machine), section
« Partager un lien ».
