La recherche rapide ouvre une machine en quelques touches, depuis n'importe
quelle application. Les onglets regroupent ensuite vos sessions dans une seule
fenêtre.

## Recherche rapide

![Palette de recherche rapide : champ de saisie (1), dernières connexions en tête de liste (2), aide en pied (3)](images/fr/quick-search.png)

### Ouvrir la palette

- Faites Ctrl+Alt+W, où que vous soyez. Mesh Control peut être en
  arrière-plan ou réduit dans la zone de notification. Le raccourci est rappelé
  en haut de la fenêtre principale, à côté du nom du serveur.
- Vous pouvez aussi faire un clic droit sur l'icône de Mesh Control dans la
  zone de notification, puis choisir **Recherche rapide…**.
- Le même raccourci referme la palette. Elle se ferme aussi dès que vous
  cliquez ailleurs.
- Si Mesh Control n'est pas connecté au serveur, le raccourci affiche la
  fenêtre principale à la place.

### Ouvrir une machine

1. Tapez une partie du nom de la machine, ou de son dossier, dans le champ
   **Nom d'une machine…** (1). La recherche ne tient compte ni des accents ni
   des majuscules.
2. Choisissez la machine dans la liste (2) avec ↑ et ↓. Sans saisie, la liste
   commence par vos dernières connexions, marquées **🕘 Récente**, puis
   viennent les autres machines, celles en ligne d'abord. Pendant la saisie,
   les noms qui commencent par votre texte passent devant.
3. Faites Entrée, ou double-cliquez : le bureau à distance de la machine
   s'ouvre.

La ligne d'aide (3) rappelle les touches utiles. Chaque machine affiche son
dossier et son état, **En ligne** ou **Hors ligne**. La palette montre au plus
50 machines : au-delà, précisez la recherche.

Pour ouvrir directement la page web MeshCentral de la machine en surbrillance,
faites Ctrl+Maj+W.

### Choisir une autre action

![Actions de COMPTA-04, hors ligne : machine choisie (1), actions indisponibles grisées (2)](images/fr/quick-search-actions.png)

1. Mettez la machine en surbrillance, puis faites Tab. La flèche → fait de
   même quand le curseur est en fin de texte.
2. Le bandeau du haut (1) rappelle la machine choisie, par exemple
   « COMPTA-04 · choisir une action ». La liste (2) présente
   les mêmes actions que le clic droit dans la
   [liste des appareils](Liste-des-appareils) : **Bureau à distance**,
   **Terminal**, **Fichiers**, **Envoyer des fichiers**, **Terminal SSH**,
   **Ouvrir la page web**, **Informations système**, **Processus**,
   **Ouvrir une URL**, **Réveiller**, **Redémarrer**, **Mettre en veille**,
   **Éteindre**, **Ajouter aux favoris** (ou **Retirer des favoris**),
   **Partager un lien**, **Renommer** et **Copier le nom**.
3. Tapez dans le champ **Rechercher une action…** pour filtrer les actions,
   puis faites Entrée pour lancer celle en surbrillance.
4. Pour revenir aux machines, faites Échap, ou ← quand le curseur est en début
   de texte.

- Le filtre reconnaît aussi des mots-clés : « rdp » ou « écran » trouvent
  **Bureau à distance**, « wol » trouve **Réveiller**, « kill » trouve
  **Processus**.
- Une action impossible reste affichée, en grisé, avec sa raison :
  **Machine hors ligne** ou **Aucun agent installé**. Elle ne se lance pas.
- Redémarrer, mettre en veille et éteindre demandent une confirmation, comme
  depuis la liste.
- L'action se lance sans afficher la fenêtre principale : vous restez dans
  votre travail.

### Changer le raccourci

1. Ouvrez les [Réglages](Réglages) (bouton ⚙ en haut à droite de la fenêtre
   principale).
2. Dans la section **Recherche rapide**, cliquez dans le champ
   **Raccourci clavier**.
3. Pressez la combinaison voulue. Elle doit comporter au moins un modificateur :
   Ctrl, Alt, Maj ou Win.
4. Cliquez sur **Enregistrer**. Le nouveau raccourci vaut tout de suite.

- Pour désactiver le raccourci, décochez **Activer le raccourci global**.
- Si une autre application utilise déjà la combinaison, l'en-tête de la
  fenêtre principale l'indique, par exemple « raccourci Ctrl+Alt+W
  indisponible (déjà utilisé) ». Choisissez-en une autre.

## Sessions en onglets

![Fenêtre des sessions : bandeau d'onglets (1) avec le bureau de COMPTA-01, le terminal de SRV-WEB01 et les fichiers de SRV-FICHIERS, bouton de fermeture de l'onglet actif (2)](images/fr/sessions-tabs.png)

Par défaut, chaque bureau à distance, terminal, terminal SSH ou navigateur de
fichiers s'ouvre dans un onglet d'une même fenêtre. Le titre de la fenêtre
reprend le nom de la machine affichée.

- Tant qu'une seule session est ouverte, il n'y a pas d'onglet : la barre
  d'outils de la session occupe la barre de titre.
- Dès la deuxième session, le bandeau d'onglets (1) prend place dans la barre
  de titre. Chaque onglet montre une icône (🖥 bureau, ▶ terminal, 📁 fichiers)
  et le nom de la machine.
- Pour fermer un onglet, cliquez sur sa croix (2), faites un clic du milieu
  dessus, ou faites Ctrl+F4. Le clic droit sur un onglet propose aussi
  **Fermer l'onglet** et **Fermer les autres onglets**.
- Quand les onglets débordent, des flèches apparaissent aux deux bouts du
  bandeau. La molette sur les onglets les fait défiler aussi. L'onglet actif
  reste toujours visible.
- Un bureau à distance passé à l'arrière-plan cesse de recevoir des images. Il
  reprend sur une image complète quand vous revenez sur son onglet.
- Fermer le dernier onglet ferme la fenêtre. Fermer la fenêtre ferme toutes ses
  sessions.

### Sélectionner et fermer plusieurs onglets

![Maj+clic sur COMPTA-03 : les onglets COMPTA-01 à COMPTA-03 sont sélectionnés (1), COMPTA-05 ne l'est pas](images/fr/sessions-tabs-selected.png)

1. Faites Maj+clic sur un onglet : tous les onglets entre l'onglet affiché et
   celui-ci sont sélectionnés (1). Ctrl+clic ajoute un onglet à la sélection,
   ou l'en retire.
2. Cliquez sur la croix de l'un d'eux : tous les onglets sélectionnés se
   ferment d'un coup. Le clic du milieu et Ctrl+F4 font de même.

- Les onglets sélectionnés prennent le même fond que l'onglet actif. La
  session affichée ne change pas.
- L'info-bulle de la croix indique ce qu'elle ferme, par exemple
  « Fermer les 3 onglets sélectionnés ».
- Le clic droit sur un onglet sélectionné propose
  **Fermer les 3 onglets sélectionnés** et **Fermer les autres onglets**,
  qui garde la sélection et ferme le reste.
- Un simple clic sur un onglet annule la sélection.

### Vue grille des bureaux

![Grille de quatre bureaux à distance, COMPTA-01, 02, 03 et 05, ouverte par le bouton à gauche des onglets (1)](images/fr/sessions-grid.png)

Pour surveiller plusieurs machines à la fois, la vue grille affiche tous les
bureaux à distance ouverts côte à côte.

1. Ouvrez au moins deux bureaux à distance, par exemple d'un coup depuis la
   [sélection](Liste-des-appareils#ouvrir-plusieurs-sessions-dun-coup).
2. Cliquez sur le bouton grille (1), à gauche des onglets, ou faites
   Ctrl+Maj+G. Le titre de la fenêtre devient « Grille de 4 bureaux ».
3. Pour revenir aux onglets, cliquez de nouveau sur le bouton, faites
   Ctrl+Maj+G ou cliquez sur un onglet.

Chaque tuile a un en-tête : point d'état, nom de la machine, état de la
connexion, puis trois boutons, décrits par leur info-bulle :

- le clavier, « Prendre la main sur ce bureau sans quitter la grille » : la
  tuile reçoit le clavier et la souris, et s'encadre en couleur. Un nouveau
  clic rend la main. Une seule tuile à la fois a la main ;
- les flèches, « Agrandir dans son onglet (double-clic) » : le bureau revient
  en grand dans son onglet. Un double-clic sur la tuile fait de même ;
- la croix : ferme le bureau à distance de cette machine.

Quand la connexion est perdue, un bouton de plus, « Rouvrir la session de
bureau à distance », apparaît dans l'en-tête.

- Par défaut, les tuiles sont en vue seule : un clic sur un bureau ne part pas
  vers la machine. Rien ne risque donc d'être cliqué par erreur sur le
  mauvais poste.
- La disposition s'adapte au nombre de bureaux, de 2 côte à côte à une grille
  de 3 × 3 ou plus, pour donner à chacun la plus grande image possible.
- Pour ménager le réseau, chaque machine envoie en grille une image réduite à
  la taille de sa tuile, en qualité allégée et à 5 images par seconde au plus.
  Elle revient à la qualité choisie dès que son bureau repasse en onglet.
- Un bureau ouvert pendant que la grille est affichée y prend sa place.
- Seuls les bureaux à distance vont dans la grille. Les terminaux et les
  navigateurs de fichiers restent dans leurs onglets.
- La grille se referme d'elle-même quand il reste moins de deux bureaux.

### Raccourcis des onglets

| Raccourci | Effet |
|---|---|
| Ctrl+Tab | Onglet suivant |
| Ctrl+Maj+Tab | Onglet précédent |
| Ctrl+1 à Ctrl+8 | Onglet de cette position |
| Ctrl+9 | Dernier onglet |
| Ctrl+F4 | Fermer l'onglet affiché, ou tous les onglets sélectionnés |
| Maj+clic, Ctrl+clic sur un onglet | Sélectionner une plage d'onglets, ajouter ou retirer un onglet |
| Ctrl+Maj+G | Passer en vue grille, ou revenir aux onglets |

Ces raccourcis ne sont captés qu'à partir de deux sessions ouvertes. Avec une
seule session, ils partent vers la machine distante, où ils gardent leur sens
(Ctrl+Tab dans un navigateur, Ctrl+F4 pour fermer un document).

### Une fenêtre par session

Pour ouvrir chaque session dans sa propre fenêtre :

1. Ouvrez les [Réglages](Réglages).
2. Dans la section **Bureau à distance**, décochez
   **Regrouper les sessions en onglets**.
3. Cliquez sur **Enregistrer**.

Le réglage vaut pour les sessions ouvertes ensuite. Les fenêtres d'outils
(processus, informations système, partage, envoi de fichiers) s'ouvrent
toujours à part.

## Astuces

- La palette suffit pour la plupart des gestes : Ctrl+Alt+W, trois lettres,
  Entrée, et le bureau à distance est ouvert.
- Pour garder la palette à portée de clavier quand vous fermez la fenêtre
  principale, laissez cochée **Garder l'application dans la zone de
  notification**, dans les [Réglages](Réglages).

## Voir aussi

- [Liste des appareils](Liste-des-appareils)
- [Bureau à distance](Bureau-à-distance)
- [Raccourcis clavier](Raccourcis-clavier)
- [Réglages](Réglages)
