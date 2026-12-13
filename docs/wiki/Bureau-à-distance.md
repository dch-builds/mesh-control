Le bureau à distance affiche l'écran d'une machine et lui transmet votre souris
et votre clavier.

![Session de bureau à distance sur COMPTA-01, avec la barre d'outils et la barre d'état](images/fr/remote-desktop.png)

## Ouvrir une session

Pour ouvrir le bureau d'une machine en ligne, au choix :

- double-cliquez sur sa ligne dans la liste, ou sélectionnez-la et appuyez sur
  Entrée ;
- cliquez sur le bouton de bureau qui apparaît au survol de la ligne ;
- faites un clic droit sur la machine, puis **Bureau à distance** ;
- tapez son nom dans la [recherche rapide](Recherche-rapide-et-onglets), puis
  Entrée.

La session s'ouvre dans un onglet, ou dans sa propre fenêtre si vous avez
décoché **Regrouper les sessions en onglets**. Tant qu'une seule session est
ouverte, la barre d'outils se loge dans la barre de titre.

Les valeurs de départ se règlent dans les [réglages](Réglages) : **Qualité
d'image**, **Fluidité**, **Échelle de l'image**, **Ajuster l'écran à la
fenêtre** et **Ouverture des sessions** (**Fenêtre habituelle**, **Plein écran
fenêtré (agrandie)** ou **Plein écran**).

## La barre d'outils

![Barre d'outils du bureau à distance, éléments numérotés](images/fr/remote-desktop-toolbar.png)

1. Le nom de la machine et son point d'état : vert quand la session est
   connectée, gris pendant une coupure. L'état de la reconnexion s'affiche à
   côté.
2. La qualité d'image : **Dépannage**, **Basse**, **Équilibrée**, **Haute** ou
   **Fluide**.
3. La fluidité : de **5 img/s** à **40 img/s**.
4. Le choix de l'écran : n'apparaît que sur une machine à plusieurs écrans. Il
   porte le numéro de l'écran affiché.
5. **Ajuster** : l'image suit la taille de la fenêtre (Ctrl+Maj+A).
6. **Rafraîchir** : redemande une image complète (Ctrl+Maj+R). En mode
   dépannage, ce bouton devient **Image nette**.
7. **Raccourcis** : combinaisons de touches envoyées à la machine.
8. **Coller** : colle le presse-papiers de votre poste sur la machine
   (Ctrl+Maj+V).
9. **Taper** : colle en simulant la frappe (Ctrl+Maj+Alt+V).
10. La synchronisation du presse-papiers : un interrupteur, en bleu quand il
    est actif.
11. **Copier depuis** : récupère le presse-papiers de la machine (Ctrl+Maj+C).
12. La capture d'écran (Ctrl+Maj+S).
13. La loupe : agrandit une zone de l'écran (Ctrl+Maj+Z).
14. La vue seule : observer sans envoyer ni souris ni clavier (Ctrl+Maj+O).
15. Le clavier : débloque le clavier distant (Ctrl+Maj+D).
16. Le plein écran (Ctrl+Maj+F).
17. L'alimentation : redémarrer, mettre en veille ou éteindre la machine.
18. **⋯** : autres outils de la machine et échelle de l'image.

À droite de la barre, une zone de messages confirme chaque action, par exemple
« Capture enregistrée. ». Survolez un bouton pour lire son info-bulle et son
raccourci.

Sur une fenêtre étroite, la barre se resserre : **Rafraîchir**, **Coller**,
**Taper** et **Copier depuis** se réduisent à leur icône, la zone de messages
disparaît, puis **Copier depuis**, la capture, la loupe et le déblocage du
clavier passent dans le menu **⋯**. Leurs raccourcis restent actifs.

Le menu **⋯** ouvre aussi, sans quitter la session : **Terminal**
(Ctrl+Maj+T), **Fichiers** (Ctrl+Maj+E), **Processus…** (Ctrl+Maj+P), **Page
web MeshCentral** (Ctrl+Maj+W) et **Informations système…**.

## Qualité, fluidité et échelle

![Liste Qualité d'image ouverte sur COMPTA-01 : Dépannage, Basse, Équilibrée, Haute, Fluide](images/fr/remote-desktop-quality.png)

La qualité choisit la compression de l'image. Cliquez sur sa liste, juste
après le nom de la machine dans la barre d'outils, puis choisissez :

| Qualité | Usage |
|---|---|
| **Dépannage** | Liaison très lente : compression maximale, image ramenée à environ 1 280 pixels de large, 5 img/s au plus, un seul écran |
| **Basse** | Réseau lent : image plus compressée |
| **Équilibrée** | Réglage par défaut |
| **Haute** | Image plus nette, plus de données |
| **Fluide** | Suivre une vidéo : 40 img/s en bonne qualité. Demande une bonne connexion |

La fluidité règle le nombre d'images par seconde : 5, 10, 15, 20, 25, 30 ou 40.
En modes **Dépannage** et **Fluide**, la liste est grisée : le mode fixe
lui-même la cadence. Votre choix revient quand vous quittez le mode.

### Mode dépannage et image nette

En mode dépannage, le texte devient vite illisible. Pour le lire, cliquez sur
**Image nette** ou faites Ctrl+Maj+R : l'écran arrive une fois en bonne
qualité, puis la compression maximale reprend. Comme la machine n'envoie
ensuite que les zones qui changent, le texte reste net tant qu'il ne bouge pas.

### Échelle de l'image

Dans **⋯** > **Échelle de l'image**, choisissez **100 % — taille réelle**,
**75 %**, **50 % — deux fois moins de données** ou **33 % — liaison lente**. La
machine encode alors moins de pixels : c'est le levier le plus efficace sur une
liaison lente. La barre d'état affiche la taille de l'image reçue et l'échelle,
par exemple `960 × 540 · 50 %`.

## Ajuster à la fenêtre et loupe

**Ajuster** est coché par défaut : l'image remplit la fenêtre en gardant ses
proportions. Décochez-le pour voir l'écran à sa taille réelle, avec des barres
de défilement. Ctrl+Maj+A bascule d'un mode à l'autre.

Pour agrandir une zone de l'écran :

1. Cliquez sur la loupe, ou faites Ctrl+Maj+Z.
2. Tracez un rectangle sur l'écran distant. Échap ou un clic droit annulent le
   tracé.
3. La zone remplit la fenêtre. La souris reste utilisable sur la machine.

Une pastille rappelle l'agrandissement en haut à droite, par exemple
« Zoom ×2,5 ». Cliquez dessus, sur la loupe, ou faites Ctrl+Maj+Z pour revenir
à la vue entière. Maj+clic sur la loupe trace une nouvelle zone dans la vue
déjà agrandie. La loupe coche **Ajuster** si besoin.

## Plein écran et barre flottante

Pour passer en plein écran, cliquez sur le bouton plein écran ou faites
Ctrl+Maj+F. La barre d'outils, la barre d'état et le bandeau des onglets
disparaissent. Un rappel s'affiche quelques secondes. Échap n'est pas utilisé :
la touche reste disponible pour la machine.

Portez la souris tout en haut de l'écran : une barre flottante descend.

![Barre flottante du plein écran, éléments numérotés](images/fr/remote-desktop-fullscreen.png)

1. Le nom de la machine et son point d'état.
2. **Coller**.
3. **Taper**.
4. La synchronisation du presse-papiers.
5. **Raccourcis**.
6. **Ctrl+Alt+Suppr** : envoie la combinaison à la machine.
7. La vue seule.
8. La capture d'écran.
9. **Quitter** : sort du plein écran.

La barre remonte quand la souris s'en éloigne. Pour revenir en fenêtre, vous
pouvez aussi faire Ctrl+Maj+F.

Sur macOS, la souris en haut de l'écran fait aussi descendre la barre des
menus du système. La barre flottante s'affiche donc un peu plus bas, sous
celle-ci : descendez la souris pour l'atteindre.

## Vue seule

Pour observer une machine sans risque de clic malencontreux, cliquez sur
l'œil ou faites Ctrl+Maj+O. L'image reste à jour, mais ni la souris ni le
clavier ne partent vers la machine. Un badge **Vue seule** le rappelle en haut
à gauche : cliquez dessus pour reprendre le contrôle.

En vue seule, **Coller**, **Taper**, **Raccourcis** et **Ctrl+Alt+Suppr** sont
grisés. La capture, la loupe, le plein écran et l'envoi de fichiers par
glisser-déposer restent disponibles. Les raccourcis de votre poste, comme
Alt+F4, agissent sur votre poste.

## Presse-papiers

Le presse-papiers s'échange en texte, de quatre façons.

### Coller

Cliquez sur **Coller** ou faites Ctrl+Maj+V. Mesh Control écrit votre texte
dans le presse-papiers de la machine, puis lui envoie Ctrl+V. C'est instantané,
même pour un long texte. Si le serveur refuse cette écriture, ou si la machine
ne la confirme pas, le texte est tapé à la place.

### Taper

Cliquez sur **Taper** ou faites Ctrl+Maj+Alt+V. Le texte est saisi caractère
par caractère. C'est lent, mais cela fonctionne partout, même là où Ctrl+V est
ignoré : écran de connexion, console, certains terminaux. Les accents passent,
quelle que soit la disposition du clavier distant. Au-delà de 2 000 caractères,
Mesh Control demande confirmation. Pendant la saisie, le bouton devient
**Arrêter**.

### Synchronisation

Cliquez sur le bouton de synchronisation pour l'activer : ce que vous copiez
d'un côté devient disponible de l'autre, dans les deux sens. Votre texte part
vers la machine dès que vous revenez dans la session. Le presse-papiers de la
machine est relu toutes les deux secondes, tant que la session est au premier
plan. La synchronisation est désactivée par défaut ; votre choix est retenu
pour les sessions suivantes.

### Copier depuis

Cliquez sur **Copier depuis** ou faites Ctrl+Maj+C : le presse-papiers de la
machine est copié une fois dans celui de votre poste.

> Le presse-papiers dépend du serveur : `clipboardget` et `clipboardset` ne
> doivent pas y être désactivés. Voir [Configuration du
> serveur](Configuration-du-serveur).

## Raccourcis, Ctrl+Alt+Suppr et touche Windows

La plupart des touches partent telles quelles vers la machine. Les combinaisons
que votre poste garde pour lui passent par le menu **Raccourcis**.

![Menu Raccourcis ouvert sur COMPTA-01](images/fr/remote-desktop-shortcuts.png)

Le menu s'adapte au système de la machine : une liste pour Windows (**Ctrl +
Alt + Suppr**, **Alt + Tab**, **Win**, **Win + D**, **Win + R**, **Win + L**…),
une autre pour Linux (**Ctrl + Alt + T**, consoles TTY…). La section
**ÉDITION** propose copier, coller, couper, tout sélectionner, annuler,
enregistrer et **Échap**.

### Ctrl+Alt+Suppr

Faites Ctrl+Maj+Suppr, ou cliquez sur **Ctrl+Alt+Suppr** dans la barre
flottante du plein écran. Ce raccourci passe par la commande dédiée du
protocole, la seule qui atteigne l'écran de sécurité de Windows. C'est par
exemple ce qu'il faut pour déverrouiller le serveur SRV-AD01.

### Touche Windows

Elle n'est pas transmise : votre propre poste l'intercepte. Choisissez **Win**
ou **Win + …** dans le menu **Raccourcis**.

### Clavier bloqué

Si la machine se comporte comme si Ctrl, Alt ou Maj restaient enfoncés,
cliquez sur le bouton clavier ou faites Ctrl+Maj+D.

Les boutons latéraux de la souris agissent comme Précédent et Suivant.

> Sur Mac, les raccourcis Ctrl+Maj+… utilisent la touche Contrôle. La touche
> Commande est transmise comme Ctrl : Cmd+C copie sur la machine distante.

## Plusieurs écrans

Sur une machine à plusieurs écrans, comme COMPTA-01, un bouton d'écran
apparaît dans la barre d'outils.

![Menu des écrans ouvert sur COMPTA-01](images/fr/remote-desktop-displays.png)

1. Cliquez sur le bouton d'écran.
2. Choisissez un écran (**Écran 1 — 1920×1080**, **Écran 2 — 1920×1080**…),
   ou **Tous les écrans** pour les voir réunis en une seule image. Une coche
   marque l'écran affiché.

Ctrl+Maj+← et Ctrl+Maj+→ passent d'un écran à l'autre, **Tous les écrans**
compris. Ces raccourcis ne sont captés que sur une machine à plusieurs écrans.

En mode dépannage, **Tous les écrans** est remplacé par le premier écran, pour
alléger l'image. La vue revient quand vous quittez le mode.

## Capture d'écran

Pour enregistrer l'écran distant en PNG, cliquez sur le bouton de capture ou
faites Ctrl+Maj+S.

- Sous Windows, la boîte **Enregistrer la capture** propose un nom formé de la
  machine, de la date et de l'heure, par exemple
  `COMPTA-01_2026-11-28_104215.png`. L'image est aussi copiée dans le
  presse-papiers, prête à coller dans un ticket.
- Sur Mac, la capture est enregistrée directement dans le dossier Images.

La capture reprend l'image déjà reçue. À échelle réduite, elle est donc plus
petite que l'écran réel.

## Envoyer des fichiers par glisser-déposer

Pour déposer des fichiers sur la machine sans ouvrir la fenêtre
[Fichiers](Fichiers-et-transferts) :

1. Glissez des fichiers ou des dossiers depuis l'Explorateur sur l'écran
   distant. Le message **Déposer pour envoyer à la machine** s'affiche.
2. Lâchez-les. La boîte **Où envoyer ces fichiers ?** s'ouvre.
3. Dans **Emplacements**, choisissez un dossier de la machine : bureau,
   téléchargements et documents de chaque utilisateur (OneDrive compris),
   **Bureau public**, **Téléchargements publics**, disques. Sous Linux : les
   dossiers de chaque utilisateur, `/tmp` et `/`. Un double-clic envoie tout
   de suite.
4. Pour un autre dossier, cliquez sur **Parcourir…** : un clic choisit un
   dossier, un double-clic l'ouvre. Vous pouvez aussi taper un chemin complet
   dans **Dossier de destination**, par exemple `C:\Users\compta\Desktop`.
5. Cliquez sur **Envoyer**.

Le dossier est créé s'il n'existe pas. Un fichier du même nom est remplacé.
Les dossiers gardent leur arborescence.

La progression s'affiche dans la barre d'état, avec un bouton **Annuler**. Des
fichiers déposés pendant un envoi rejoignent la file. Le dernier dossier choisi
pour une machine est reproposé en tête, sous **Dernier dossier utilisé**,
jusqu'à la fermeture de Mesh Control.

## Bureau ancré dans un terminal

Depuis un [terminal](Terminal-et-SSH), vous pouvez garder l'écran de la machine
sous les yeux pendant que vous tapez des commandes.

1. Dans le terminal, cliquez sur **Bureau**, puis **Ancrer en bas à droite du
   terminal**. Vous pouvez aussi faire Ctrl+Maj+D.
2. Une vignette du bureau s'ouvre en bas à droite du terminal.

Dans la vignette :

- Le clavier va là où vous avez cliqué en dernier : au terminal par défaut, au
  bureau après un clic sur l'image. Un cadre bleu indique que le bureau a le
  clavier.
- Pour la redimensionner, tirez son coin supérieur gauche. Sa taille est
  retenue.
- Pour la réduire à son en-tête, double-cliquez sur l'en-tête : l'image n'est
  alors plus reçue. Un clic la rétablit. Depuis le terminal, Ctrl+Maj+D la
  réduit et la rétablit.
- Pour passer le bureau en grand sans couper la connexion, choisissez **Ouvrir
  dans un onglet** (ou **Ouvrir dans une fenêtre**), ou faites Ctrl+Maj+F dans
  la vignette.
- **Fermer le bureau à distance** ferme la vignette et sa connexion. Fermer le
  terminal la ferme aussi.

La barre d'outils et la barre d'état sont masquées dans la vignette. Les
raccourcis Ctrl+Maj+… restent actifs quand le bureau a le clavier.

## Alimentation

Cliquez sur le bouton d'alimentation, puis **Redémarrer…** (Ctrl+Maj+B),
**Mettre en veille…** ou **Éteindre…**. Une confirmation s'affiche : Entrée
valide.

Après un redémarrage demandé d'ici, la session reprend d'elle-même au retour de
la machine, même après de longues mises à jour. Le message « Machine
redémarrée. » le signale.

Une machine éteinte ne se rallume que par un réveil Wake-on-LAN ou sur place.
Voir [Liste des appareils](Liste-des-appareils).

## Barre d'état

La barre d'état, sous l'image, se met à jour chaque seconde :

- la latence, temps d'aller-retour avec la machine, par exemple **Latence
  32 ms** ;
- le débit du flux d'images, par exemple **Débit 177 Ko/s** ;
- la résolution de l'image reçue, par exemple `1920 × 1080`. À échelle réduite,
  l'échelle suit : `960 × 540 · 50 %` ;
- à droite, le volume reçu depuis le début de la session, par exemple
  **964 Ko reçus** ;
- pendant un envoi par glisser-déposer : le fichier en cours, sa progression et
  le bouton **Annuler**.

### Bandeau de liaison lente

Quand la latence dépasse une seconde deux fois de suite, un bandeau s'affiche
en bas de l'image : « Connexion lente : l'image arrive en retard. ». Cliquez sur
**Passer en mode dépannage**, ou sur **Ignorer**. Le bandeau n'apparaît qu'une
fois par session.

## Reconnexion

Si la connexion se coupe (réseau, redémarrage de la machine), la session se
rétablit seule. Le point d'état passe au gris et « Reconnexion… (tentative
2/12) » s'affiche à côté du nom. Les tentatives s'espacent de 2 à
15 secondes : la reprise couvre environ deux minutes.

Après 12 tentatives sans succès, la session reste fermée et le bouton
**Reconnecter** apparaît dans la barre d'outils. Cliquez dessus pour relancer
la connexion.

Quand vous ne regardez plus la session (onglet à l'arrière-plan, fenêtre
réduite), l'image n'est plus reçue. Elle reprend en entier à votre retour.

## Raccourcis de la session

| Raccourci | Action |
|---|---|
| Ctrl+Maj+V | Coller |
| Ctrl+Maj+Alt+V | Coller en tapant |
| Ctrl+Maj+C | Copier depuis la machine |
| Ctrl+Maj+S | Capture d'écran |
| Ctrl+Maj+R | Rafraîchir, ou image nette en mode dépannage |
| Ctrl+Maj+A | Ajuster ou taille réelle |
| Ctrl+Maj+Z | Loupe |
| Ctrl+Maj+O | Vue seule |
| Ctrl+Maj+F | Plein écran |
| Ctrl+Maj+D | Débloquer le clavier distant |
| Ctrl+Maj+Suppr | Envoyer Ctrl+Alt+Suppr |
| Ctrl+Maj+← / → | Écran précédent ou suivant |
| Ctrl+Maj+B | Redémarrer la machine |
| Ctrl+Maj+T | Terminal |
| Ctrl+Maj+E | Fichiers |
| Ctrl+Maj+P | Processus |
| Ctrl+Maj+W | Page web MeshCentral |

Les autres combinaisons Ctrl+Maj+… partent vers la machine. La liste complète
est sur la page [Raccourcis clavier](Raccourcis-clavier).

## Astuces

- Sur une liaison lente, essayez d'abord **⋯** > **Échelle de l'image** >
  **50 % — deux fois moins de données** : l'image garde sa qualité, seule sa
  taille diminue. Passez en **Dépannage** si cela ne suffit pas.
- Pour suivre une vidéo, choisissez **Fluide**.
- Un serveur verrouillé affiche l'écran « Ctrl+Alt+Suppr » : faites
  Ctrl+Maj+Suppr.

## Voir aussi

- [Liste des appareils](Liste-des-appareils)
- [Terminal et SSH](Terminal-et-SSH)
- [Fichiers et transferts](Fichiers-et-transferts)
- [Outils de la machine](Outils-de-la-machine)
- [Recherche rapide et onglets](Recherche-rapide-et-onglets)
- [Réglages](Réglages)
- [Dépannage et FAQ](Dépannage-et-FAQ)
