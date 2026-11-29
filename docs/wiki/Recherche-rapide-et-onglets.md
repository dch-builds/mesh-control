# Recherche rapide et onglets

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

1. Ouvrez les [Réglages](Reglages) (bouton ⚙ en haut à droite de la fenêtre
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
  dessus, ou faites Ctrl+F4.
- Quand les onglets débordent, des flèches apparaissent aux deux bouts du
  bandeau. La molette sur les onglets les fait défiler aussi. L'onglet actif
  reste toujours visible.
- Un bureau à distance passé à l'arrière-plan cesse de recevoir des images. Il
  reprend sur une image complète quand vous revenez sur son onglet.
- Fermer le dernier onglet ferme la fenêtre. Fermer la fenêtre ferme toutes ses
  sessions.

### Raccourcis des onglets

| Raccourci | Effet |
|---|---|
| Ctrl+Tab | Onglet suivant |
| Ctrl+Maj+Tab | Onglet précédent |
| Ctrl+1 à Ctrl+8 | Onglet de cette position |
| Ctrl+9 | Dernier onglet |
| Ctrl+F4 | Fermer l'onglet affiché |

Ces raccourcis ne sont captés qu'à partir de deux sessions ouvertes. Avec une
seule session, ils partent vers la machine distante, où ils gardent leur sens
(Ctrl+Tab dans un navigateur, Ctrl+F4 pour fermer un document).

### Une fenêtre par session

Pour ouvrir chaque session dans sa propre fenêtre :

1. Ouvrez les [Réglages](Reglages).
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
  notification**, dans les [Réglages](Reglages).

## Voir aussi

- [Liste des appareils](Liste-des-appareils)
- [Bureau à distance](Bureau-a-distance)
- [Raccourcis clavier](Raccourcis-clavier)
- [Réglages](Reglages)
