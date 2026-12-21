La fenêtre **Fichiers** parcourt les dossiers d'une machine et transfère des
fichiers dans les deux sens, vers une machine ou plusieurs à la fois.

![Fichiers du serveur SRV-FICHIERS, dossier D:\Partages\Commun](images/fr/files.png)

## Ouvrir la fenêtre

La machine doit être en ligne. Au choix :

- faites un clic droit sur la machine, puis **Fichiers** ;
- sélectionnez-la dans la liste et faites Ctrl+E ;
- cliquez sur le bouton de fichiers qui apparaît au survol de la ligne ;
- depuis le [bureau à distance](Bureau-à-distance), ouvrez **⋯** >
  **Fichiers**, ou faites Ctrl+Maj+E.

La fenêtre s'ouvre dans un onglet ou dans sa propre fenêtre, comme les autres
sessions.

## Naviguer

L'en-tête montre le nom de la machine et une pastille d'état : **Connexion…**,
**Connecté**, puis le nombre d'éléments du dossier, par exemple **2 éléments**.

- Le fil d'Ariane rend chaque dossier du chemin cliquable. Sous Windows, il
  part de **Cet ordinateur**, qui liste les lecteurs. Sous Linux et macOS, il
  part de `/`.
- Pour ouvrir un dossier, double-cliquez dessus, ou sélectionnez-le et appuyez
  sur Entrée. Un double-clic sur un fichier le télécharge.
- Pour remonter d'un niveau, cliquez sur la flèche vers le haut ou appuyez sur
  Retour arrière.
- Pour relire le dossier, cliquez sur le bouton d'actualisation ou appuyez sur
  F5.
- Pour sélectionner plusieurs éléments, faites Ctrl+clic ou Maj+clic.

Les colonnes sont **Nom**, **Taille**, **Modifié le** et **Type**. Un dossier
vide affiche **Ce dossier est vide**. Un dossier illisible affiche **Ce dossier
n'a pas pu être lu** : droits insuffisants, ou chemin disparu.

## Envoyer des fichiers vers la machine

1. Ouvrez le dossier de destination. Sous Windows, ouvrez d'abord un lecteur :
   rien ne peut être déposé dans **Cet ordinateur**.
2. Cliquez sur **Envoyer** et choisissez un ou plusieurs fichiers. Vous pouvez
   aussi glisser des fichiers ou des dossiers depuis l'Explorateur, n'importe
   où sur la fenêtre : le message **Déposer pour envoyer** s'affiche.
3. Suivez la progression dans le panneau des transferts, en bas de la fenêtre.

Le dossier affiché est relu à la fin des envois. Un fichier du même nom déjà
présent sur la machine est remplacé. La taille n'est pas limitée : le fichier
est lu au fil de l'envoi.

## Télécharger depuis la machine

1. Sélectionnez un ou plusieurs fichiers ou dossiers.
2. Cliquez sur **Télécharger**. Vous pouvez aussi faire un clic droit, puis
   **Télécharger…**, ou double-cliquer sur un fichier.
3. Pour un seul fichier, choisissez son nom et son emplacement. Pour plusieurs
   éléments ou un dossier, choisissez le dossier d'arrivée. En double volet,
   tout arrive directement dans le dossier affiché à gauche, sans question.

Un fichier déjà présent sur votre poste n'est pas écrasé : la copie est
numérotée, par exemple `Annuaire interne (2).pdf`. Un lecteur entier ne se
télécharge pas : ouvrez-le et sélectionnez les dossiers voulus.

## Dossiers complets

Les dossiers s'envoient et se téléchargent avec toute leur arborescence.

- À l'envoi, les sous-dossiers sont recréés un à un sur la machine. Les
  fichiers cachés sont envoyés. Les fichiers système et les liens symboliques
  sont ignorés.
- Au téléchargement, l'arborescence est recréée sur votre poste. Au-delà de
  10 000 fichiers, le téléchargement est refusé : choisissez des dossiers plus
  précis.
- Seuls les fichiers sont transférés : un dossier vide n'est pas recréé.

## File des transferts

Les transferts s'enchaînent dans une file : vous pouvez en ajouter sans
attendre la fin des premiers. Le panneau des transferts s'ouvre en bas de la
fenêtre.

- L'en-tête donne l'avancement, par exemple **Envoi en cours · 2 sur 5**, puis
  le volume transféré, le débit et le temps restant.
- **Tout annuler** arrête le transfert en cours et ceux qui attendent.
- **Masquer le détail** et **Afficher le détail** replient ou déplient la
  liste.
- Chaque fichier a sa ligne. Une flèche sur son icône indique le sens du
  transfert. Survolez la ligne pour voir la source et la destination.
- Le bouton à droite de la ligne annule ce transfert tant qu'il attend ou
  tourne. Après un échec ou une annulation, il devient **Réessayer**. Sur un
  fichier téléchargé, il devient **Afficher dans l'Explorateur**.
- **Effacer la liste** retire les transferts terminés, une fois la file vide.

Un échec n'arrête pas la file : le fichier suivant part, et la ligne en échec
garde la cause. À la fin, l'en-tête fait le bilan, par exemple « 4 fichiers
transférés, 1 en échec ».

Les chemins sont fixés à la mise en file : vous pouvez changer de dossier
pendant les transferts.

> Fermer la fenêtre interrompt les transferts en cours.

## Double volet

Le double volet montre votre poste à gauche et la machine à droite.

![Double volet : ce poste à gauche, SRV-FICHIERS à droite, deux fichiers envoyés](images/fr/files-dual-pane.png)

1. **Double volet** : active ou désactive les deux volets. Le choix est retenu
   pour les fenêtres suivantes.
2. Le volet **Ce poste** : les dossiers de votre poste, sans les fichiers
   cachés. Il s'ouvre sur votre dossier Téléchargements, puis sur le dernier
   dossier affiché. Son fil d'Ariane part de **Ce PC**. Un double-clic ouvre un
   dossier, ou un fichier avec son application. Clic droit : **Envoyer vers la
   machine**, **Ouvrir**, **Afficher dans l'Explorateur**.
3. La flèche vers la droite envoie la sélection de votre poste dans le dossier
   affiché de la machine.
4. La flèche vers la gauche télécharge la sélection de la machine dans le
   dossier affiché de votre poste.
5. Le volet de la machine, ici SRV-FICHIERS.
6. Le panneau des transferts, ici avec les deux fichiers envoyés.

Vous pouvez aussi glisser des éléments d'un volet à l'autre. Au-dessus du
volet de votre poste, les fichiers de la machine affichent le message
**Déposer pour télécharger**.

## Nouveau dossier, renommer, copier, supprimer

![Menu contextuel du dossier Comptabilité de SRV-FICHIERS](images/fr/files-menu.png)

Le clic droit sur un dossier propose **Ouvrir**, **Télécharger…**,
**Couper**, **Copier**, **Coller**, **Renommer…**, **Supprimer…** et
**Copier le chemin**.

- Pour créer un dossier, cliquez sur **Nouveau dossier**, tapez son nom, puis
  cliquez sur **Créer**. Il est créé dans le dossier affiché.
- Pour renommer un élément, faites un clic droit dessus, puis **Renommer…**.
  Tapez le nouveau nom et cliquez sur **Renommer**.
- Pour supprimer, sélectionnez un ou plusieurs éléments, puis faites un clic
  droit > **Supprimer…**, ou appuyez sur Suppr. Confirmez. Mesh Control
  prévient que l'action est irréversible, et qu'un dossier est supprimé avec
  tout son contenu.
- Pour copier le chemin complet d'un élément, faites un clic droit, puis
  **Copier le chemin**.

La liste est relue après chaque opération.

### Couper, copier et coller sur la machine

Les fichiers et les dossiers se copient ou se déplacent d'un dossier à l'autre
de la machine, sans passer par votre poste.

1. Sélectionnez un ou plusieurs éléments, puis faites un clic droit >
   **Copier** (Ctrl+C) ou **Couper** (Ctrl+X). La barre d'état confirme, par
   exemple **2 éléments copiés**.
2. Ouvrez le dossier de destination.
3. Faites un clic droit > **Coller** (Ctrl+V). Avec plusieurs éléments, le menu
   affiche **Coller 2 éléments**.

- **Copier** garde les originaux : vous pouvez coller la même copie dans
  plusieurs dossiers.
- **Couper** déplace les éléments. Après le collage, il ne reste plus rien à
  coller.
- Les dossiers sont copiés ou déplacés avec tout leur contenu, y compris d'un
  lecteur à l'autre.
- Coller une copie dans son dossier d'origine crée un double :
  `Budget - Copie.xlsx`, puis `Budget - Copie (2).xlsx`.
- Si des éléments du même nom existent déjà, Mesh Control demande avant de
  les remplacer : les fichiers du même nom sont écrasés, et les dossiers du
  même nom complétés.
- Un dossier ne peut pas être collé dans lui-même ni dans l'un de ses
  sous-dossiers. Des éléments coupés ne peuvent pas être recollés dans leur
  propre dossier.
- Si certains éléments n'ont pas pu être collés, Mesh Control les liste. Après
  un **Couper**, seuls ceux-là restent à coller.

Ce que vous coupez ou copiez reste propre à la fenêtre **Fichiers** : on ne
colle pas d'une machine à l'autre. Pour cela, téléchargez les fichiers, puis
envoyez-les sur l'autre machine. Lecteurs et racine **Cet ordinateur** ne se
copient pas.

## Envoyer à plusieurs appareils

La fenêtre **Envoyer des fichiers** envoie les mêmes fichiers à plusieurs
machines en parallèle.

![Fenêtre Envoyer des fichiers : deux fichiers, trois appareils cochés, destinations Windows et Linux](images/fr/send-files.png)

### Ouvrir la fenêtre d'envoi

Au choix :

- dans la fenêtre principale, cliquez sur **Envoyer des fichiers** : les
  machines en ligne sélectionnées dans la liste sont déjà cochées ;
- faites un clic droit sur une machine, puis **Envoyer des fichiers…** ;
- faites un clic droit sur un dossier de la barre latérale, puis **Envoyer des
  fichiers aux machines en ligne**, suivi du nombre de machines ;
- glissez des fichiers depuis l'Explorateur sur une machine de la liste : la
  fenêtre s'ouvre avec ces fichiers et cette machine ;
- dans la fenêtre **Fichiers**, cliquez sur **Plusieurs appareils…** : la
  machine est cochée et le dossier affiché devient la destination ;
- dans la [recherche rapide](Recherche-rapide-et-onglets), choisissez l'action
  **Envoyer des fichiers**.

### Composer l'envoi

Suivez les trois étapes numérotées dans la fenêtre :

1. **Fichiers** : glissez des fichiers ou des dossiers dans la zone, ou
   cliquez sur **Ajouter des fichiers…** ou **Ajouter un dossier…**. La croix
   d'une ligne la retire ; **Tout retirer** vide la liste.
2. **Appareils** : cochez les machines. Seules les machines en ligne avec un
   agent sont proposées ; les autres sont comptées, par exemple « 8 hors ligne
   non listés ». Le champ de recherche filtre par nom, dossier ou système. Un
   clic sur la ligne coche ou décoche la machine. **Tout sélectionner** coche
   les machines affichées, **Aucun** décoche tout.
3. **Destination** : un chemin complet par famille de système, **Windows**
   (`C:\Users\Public\Downloads` par défaut) et **Linux / macOS** (`/tmp` par
   défaut). Seuls les champs utiles aux machines cochées s'affichent : sur la
   capture, les deux, car SRV-WEB01 est sous Linux. **Créer le
   dossier s'il n'existe pas** est coché par défaut. Un fichier du même nom
   déjà présent est remplacé.

Cliquez ensuite sur **Envoyer**, ou **Envoyer vers 3 appareils** si trois
machines sont cochées.

### Suivre l'envoi

La fenêtre montre la progression d'ensemble et celle de chaque machine. Chaque
machine a sa propre connexion ; quatre sont servies en même temps.

- **Tout annuler** arrête les envois.
- **Réessayer**, sur la carte d'une machine, ou **Réessayer les échecs**
  relance les envois manqués. Les fichiers déjà reçus ne sont pas renvoyés.
- **Modifier et renvoyer** revient à la composition, fichiers et machines
  conservés.
- **Fermer** ferme la fenêtre. Pendant un envoi, Mesh Control demande d'abord
  confirmation.

Ouverte depuis la fenêtre principale, la fenêtre retient les dernières
destinations pour la fois suivante.

## Astuces

- Pour déposer un fichier sur le bureau d'un utilisateur, le plus rapide est
  souvent de le glisser sur l'écran du [bureau à
  distance](Bureau-à-distance) : Mesh Control propose alors les dossiers
  courants de la machine.
- Sur Mac, le volet local part de **Ce Mac**, et le menu propose **Afficher
  dans le Finder**.

## Voir aussi

- [Liste des appareils](Liste-des-appareils)
- [Bureau à distance](Bureau-à-distance)
- [Terminal et SSH](Terminal-et-SSH)
- [Recherche rapide et onglets](Recherche-rapide-et-onglets)
- [Raccourcis clavier](Raccourcis-clavier)
- [Dépannage et FAQ](Dépannage-et-FAQ)
