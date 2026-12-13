La fenêtre principale affiche toutes les machines de votre serveur MeshCentral,
avec leur état en temps réel. C'est d'ici que vous ouvrez une session ou lancez
une action sur une machine.

![Liste des appareils en colonnes : sections Favoris et Récentes en tête, puis les dossiers Accueil et Atelier](images/fr/device-list.png)

## Les deux dispositions

Le bouton situé à droite du tri, dans la barre d'outils, passe d'une disposition
à l'autre. Son info-bulle indique **Afficher la barre latérale** ou
**Masquer la barre latérale (liste en colonnes)**. Votre choix est retenu.

**Liste en colonnes** (barre latérale masquée, disposition d'origine)
- Une ligne par machine, avec les colonnes **Nom**, **Système**,
  **Adresse IP**, **Utilisateur** et **Vu**.
- Les machines sont groupées par dossier MeshCentral, sous les sections
  **★ Favoris** et **🕘 Récentes**.

**Barre latérale des dossiers**
- À gauche, les vues (**Toutes les machines**, **Favoris**, **Récentes**,
  **En session**), puis les **Dossiers**.
- À droite, le titre de la vue avec son compteur, et les machines en cartes :
  nom, système et adresse IP.

![Disposition avec la barre latérale : vues, dossiers et compteurs, machines en cartes](images/fr/device-list-folders.png)

Pour replier un dossier, cliquez sur son en-tête. Le bouton en chevron, tout à
droite de la barre d'outils, replie ou déplie tous les dossiers affichés
(**Replier tous les dossiers**, **Déplier tous les dossiers**). Il n'apparaît
que si plusieurs dossiers sont affichés. Les dossiers repliés sont retenus d'un
lancement à l'autre.

Le bouton **Rafraîchir**, en haut à droite, relit la liste auprès du serveur.

## États des machines

Un seul point résume l'état de chaque machine :

| Point | État |
|---|---|
| Vert plein | En ligne |
| Bleu plein | En ligne, un utilisateur MeshCentral est connecté (**En session**) |
| Cercle vide | Hors ligne |
| Cercle pointillé | Inactive : hors ligne depuis plus de 30 jours |
| Cloche | Hors ligne, vous serez prévenu de son retour (voir plus bas) |

- Survolez le point pour lire l'état et la dernière présence de la machine.
- La colonne **Vu** donne la dernière présence : « en ligne », « 2 h »,
  « 1 mois »… Elle passe à l'orange au-delà de 30 jours et pâlit au-delà de
  six mois. Dans les cartes, elle s'affiche à côté du point des machines hors
  ligne.
- Le nom d'une machine hors ligne est grisé.
- La colonne **Utilisateur** montre l'utilisateur MeshCentral connecté à la
  machine, avec ses initiales dans une pastille : bleue pour vos propres
  sessions (« vous »), orange pour un collègue. Sur la capture,
  `julien.bernard` est en session sur `COMPTA-01`. L'info-bulle de la pastille
  détaille chaque utilisateur et son type de session.

## Rechercher

![Recherche « srv » : le champ de recherche (1) et les serveurs trouvés](images/fr/device-list-search.png)

1. Cliquez dans le champ **Rechercher par nom, adresse IP, système ou
   utilisateur** (1), ou faites Ctrl+F depuis n'importe où dans la fenêtre.
   Vous pouvez aussi taper directement quand la liste a le focus : la frappe
   part dans le champ.
2. Tapez une partie du nom, du dossier, du système, de l'adresse IP ou de
   l'utilisateur connecté. La recherche ne tient compte ni des accents ni des
   majuscules. Le texte trouvé est surligné.
3. Faites ↓ ou Entrée pour descendre dans la liste. Si une seule machine
   correspond, Entrée ouvre directement son bureau à distance.
4. Faites Échap pour effacer la recherche.

Avec la barre latérale, la recherche porte sur tout le parc, quel que soit le
dossier choisi, et le titre devient « Recherche « srv » ». Elle parcourt aussi
les dossiers masqués.

## Filtrer avec les puces

Sous le champ de recherche, chaque puce filtre la liste et affiche son compteur.
Elles forment trois groupes :

- état : **En ligne**, **Hors ligne**, **En session** ;
- sélection : **Favoris**, **Récents** ;
- système : **Windows**, **Linux**, **macOS**.

![Puces de filtre avec leurs compteurs, la puce Linux (1) activée](images/fr/device-list-filter.png)

- Une seule puce est active par groupe. Les groupes se cumulent : **Windows**
  et **En ligne** donnent les machines Windows en ligne.
- Cliquez sur une puce active pour la retirer. **Tous** retire tous les
  filtres.
- Chaque compteur indique combien de machines resteraient en activant la puce,
  compte tenu de la recherche, du dossier choisi et des autres puces.
- Une puce qui ne concerne aucune machine disparaît. Une puce que les autres
  filtres ramènent à zéro reste affichée, en retrait.
- Avec la barre latérale, **Favoris** et **Récents** deviennent des vues du
  volet : leurs puces ne s'affichent plus.

Le compteur de la barre d'outils résume le tout : « 24 appareils · 16 en
ligne », ou « 5 affichés sur 24 · 16 en ligne » pendant un filtrage. Quand
aucune machine ne correspond, la liste en donne la raison et propose
**Effacer la recherche et les filtres**.

## Trier

Le bouton de tri affiche le tri en cours (**Nom** par défaut). Cliquez dessus
pour choisir :

- **Nom** ;
- **En ligne d'abord** ;
- **Dernière présence** : les machines en ligne, puis les autres, de la plus
  récemment vue à la plus ancienne ;
- **Système** : par famille, puis par version.

Le tri s'applique à l'intérieur de chaque dossier et il est retenu. Dans la
liste en colonnes, un clic sur l'en-tête **Nom**, **Système** ou **Vu** trie
aussi par cette colonne. Une flèche marque la colonne de tri.

## Favoris et machines récentes

Pour épingler une machine, cliquez sur l'étoile ☆ au bout de sa ligne. L'étoile
pleine ★ marque un favori ; un second clic le retire. Le menu contextuel
(**Ajouter aux favoris**), la barre de sélection et la
[recherche rapide](Recherche-rapide-et-onglets) font de même.

Mesh Control retient aussi les dix dernières machines que vous avez ouvertes en
bureau à distance, en terminal, en terminal SSH ou en fichiers.

- Dans la liste en colonnes, les sections **★ Favoris** et **🕘 Récentes**
  sont en tête. Une machine y figure en plus de sa ligne dans son dossier.
  **🕘 Récentes** suit l'ordre d'utilisation et laisse de côté les favoris,
  déjà au-dessus. Ces deux sections disparaissent pendant une recherche ou un
  filtrage.
- Avec la barre latérale, **Favoris** et **Récentes** sont des vues du volet.
- Les puces **Favoris** et **Récents** présentent les mêmes machines, sans les
  grouper par dossier.

Favoris et machines récentes sont enregistrés dans vos réglages, sur ce poste.

## Dossiers de la barre latérale

Le volet de gauche réunit les vues et les dossiers :

- **Toutes les machines** : tout le parc, groupé par dossier ;
- **Favoris** et **Récentes** : présents dès qu'ils contiennent une machine ;
- **En session** : les machines en ligne où un utilisateur MeshCentral est
  connecté ;
- **Dossiers** : les groupes d'appareils de MeshCentral. Les dossiers épinglés
  viennent en tête, puis les autres par ordre alphabétique.

**Compteurs.** Chaque entrée porte un compteur « en ligne / total », par
exemple 4 / 5 pour **Comptabilité**. Quand des puces sont actives, il compte en
bleu les machines qui répondent aux filtres. Une entrée dont le compteur tombe
à zéro passe en retrait.

**Filtrer les dossiers.** Le champ **Filtrer les dossiers**, en haut du volet,
réduit la liste des dossiers. Entrée ou ↓ ouvre le premier dossier trouvé ;
Échap efface le filtre.

**Largeur.** Pour élargir le volet, tirez sur son bord droit. La largeur est
retenue.

**Menu du dossier.** Faites un clic droit sur un dossier (1) :

![Menu du dossier Télétravail (1) : actions sur ses machines, épingler, masquer](images/fr/device-list-folder-menu.png)

- **Ouvrir les bureaux à distance des machines en ligne (2)** : un onglet par
  machine, comme l'[ouverture groupée](#ouvrir-plusieurs-sessions-dun-coup) ;
- **Réveiller les machines hors ligne (3)** : envoie un signal Wake-on-LAN à
  toutes ses machines hors ligne ;
- **Envoyer des fichiers aux machines en ligne (2)** : ouvre l'envoi de
  fichiers, ces machines déjà cochées ;
- **Me prévenir du retour des machines hors ligne (3)**, ou
  **Ne plus me prévenir de leur retour (3)** si l'alerte est déjà posée ;
- **Épingler en haut du volet**, ou **Désépingler** ;
- **Masquer ce dossier**.

Le nombre entre parenthèses indique combien de machines sont concernées : sur
la capture, le dossier **Télétravail** compte deux machines en ligne et trois
hors ligne.

Les actions sur les machines sont aussi proposées sur les vues **Favoris**,
**Récentes** et **En session**. Elles ne le sont pas sur
**Toutes les machines**, pour éviter de toucher tout le parc par mégarde.

**Dossiers masqués.** Un dossier masqué disparaît du volet et de la liste,
dans les deux dispositions. Il reste accessible sous l'entrée
« 1 dossier masqué », en bas du volet, et la recherche le parcourt toujours.
Pour le réafficher, faites un clic droit sur cette entrée, puis
**Réafficher « Atelier »** ou **Tout réafficher**.

## Sélection multiple et actions groupées

![Trois machines du dossier Comptabilité sélectionnées et la barre de sélection (1)](images/fr/device-list-selection.png)

1. Sélectionnez plusieurs machines : Ctrl+clic, Maj+clic, ou Ctrl+A pour tout
   sélectionner.
2. Dès deux machines, la barre de sélection (1) apparaît sous la liste. Elle
   indique le nombre de machines choisies et combien sont en ligne.
3. Cliquez sur une action : **Ouvrir**, **Réveiller**, **Redémarrer…**,
   **Éteindre…**, **Ajouter aux favoris** ou **Envoyer des fichiers**.

- Un bouton n'est actif que si une machine au moins s'y prête.
  **Réveiller** vise les machines hors ligne ; **Redémarrer…**,
  **Éteindre…** et **Envoyer des fichiers**, les machines en ligne dotées d'un
  agent.
- **Redémarrer…** et **Éteindre…** demandent une confirmation qui liste les
  machines. Les machines hors ligne ou sans agent sont écartées, et la
  confirmation le signale.
- **Ajouter aux favoris** devient **Retirer des favoris** quand toutes les
  machines choisies sont déjà favorites.
- Le clic droit sur la sélection ne propose que les actions groupées, dont
  **Mettre en veille…**, **Me prévenir de leur retour (1)** et
  **Copier les noms (3)**.
- Pour désélectionner, faites Échap ou cliquez sur la croix au bout de la
  barre.

### Ouvrir plusieurs sessions d'un coup

![Cinq postes de la Comptabilité sélectionnés : bouton Ouvrir de la barre de sélection (1) et son menu, Ouvrir le bureau à distance de 4 machines (2)](images/fr/device-list-open-many.png)

1. Sélectionnez les machines, par exemple tout un dossier d'un Maj+clic.
2. Cliquez sur **Ouvrir** (1), au début de la barre de sélection.
3. Choisissez **Ouvrir le bureau à distance de 4 machines** (2),
   **Ouvrir un terminal sur 4 machines** ou
   **Ouvrir les fichiers de 4 machines**.

Chaque machine s'ouvre dans son onglet. La première passe au premier plan, les
autres s'ajoutent derrière elle. Pour les voir toutes à la fois, passez en
[vue grille](Recherche-rapide-et-onglets#vue-grille-des-bureaux).

- Entrée, Ctrl+T et Ctrl+E font de même sur une sélection, comme le clic droit
  sur la sélection.
- Les machines hors ligne ou sans agent sont écartées, et une notification le
  signale. Sur la capture, COMPTA-04, hors ligne, est laissée de côté : quatre
  bureaux s'ouvrent pour cinq machines choisies.
- Une session déjà ouverte n'est pas ouverte une seconde fois : son onglet est
  simplement réutilisé.
- Les connexions partent l'une après l'autre, à un tiers de seconde
  d'intervalle, pour ne pas encombrer le serveur.
- Au-delà de huit sessions, Mesh Control demande confirmation et cite les
  machines.
- Si les sessions s'ouvrent chacune dans sa fenêtre (réglage
  **Regrouper les sessions en onglets** décoché), les fenêtres se placent en
  cascade.

## Me prévenir à son retour

Quand une machine est hors ligne, Mesh Control peut vous prévenir dès qu'elle
se reconnecte.

![Menu contextuel de COMPTA-04, hors ligne : Me prévenir à son retour (1)](images/fr/device-menu-offline.png)

1. Faites un clic droit sur la machine hors ligne, puis choisissez
   **Me prévenir à son retour** (1). Vous pouvez aussi cliquer sur la cloche
   des actions rapides, ou passer par le menu d'un dossier ou d'une sélection.
2. Le point d'état de la machine laisse place à une cloche.
3. Au retour de la machine, une notification Windows s'affiche :
   **« COMPTA-04 » est en ligne**. Cliquez dessus pour ouvrir le bureau à
   distance.

- L'alerte ne sert qu'une fois : elle se retire d'elle-même au retour de la
  machine. Pour l'annuler avant, choisissez
  **Ne plus me prévenir de son retour**.
- Si plusieurs machines reviennent en même temps, une seule notification les
  cite toutes.
- Les alertes durent tant que Mesh Control tourne : elles sont perdues si vous
  quittez l'application. Avec **Garder l'application dans la zone de
  notification** (activé par défaut, voir [Réglages](Réglages)), fermer la
  fenêtre ne quitte pas l'application.

## Menu contextuel

Faites un clic droit sur une machine pour afficher toutes ses actions. Les
raccourcis clavier sont rappelés à droite.

![Menu contextuel de COMPTA-01, machine en ligne et favorite](images/fr/device-menu.png)

| Entrée | Effet |
|---|---|
| **Bureau à distance** (Entrée) | Ouvre le [bureau à distance](Bureau-à-distance). Un double-clic sur la ligne fait de même. |
| **Terminal** (Ctrl+T) | Invite de commandes ou PowerShell via l'agent. Voir [Terminal et SSH](Terminal-et-SSH). |
| **Fichiers** (Ctrl+E) | Parcourir et transférer des fichiers. Voir [Fichiers et transferts](Fichiers-et-transferts). |
| **Envoyer des fichiers…** | Vers cette machine et d'autres, en parallèle. |
| **Terminal SSH** | Nécessite SSH activé sur le serveur MeshCentral. |
| **Réveiller (Wake-on-LAN)** | Envoie un signal de réveil. |
| **Me prévenir à son retour** | Machines hors ligne seulement (voir plus haut). |
| **Redémarrer…**, **Mettre en veille…**, **Éteindre…** | Après confirmation. |
| **Processus…** | Voir et arrêter les processus. Voir [Outils de la machine](Outils-de-la-machine). |
| **Ouvrir une URL…** | Lance le navigateur de la machine sur une adresse. |
| **Ajouter aux favoris** / **Retirer des favoris** | Épingle ou retire la machine. |
| **Partager un lien…** | Crée un lien public temporaire. |
| **Renommer…** (F2) | Voir plus bas. |
| **Copier le nom** | Copie le nom de la machine. |
| **Informations système…** | Processeur, mémoire, disques, BIOS. |
| **Ouvrir la page web…** (Ctrl+Maj+W) | Ouvre la fiche de la machine dans MeshCentral, avec votre navigateur. |

Les entrées qui passent par l'agent (bureau, terminal, fichiers, envoi,
alimentation, processus, URL) sont grisées quand la machine est hors ligne ou
sans agent. **Terminal SSH**, qui passe par le serveur, n'est grisé que pour
une machine hors ligne. Le réveil, l'alerte de retour, les favoris, le partage,
le renommage, la copie du nom, les informations système et la page web restent
proposés pour une machine hors ligne.

## Actions rapides au survol

Au survol d'une ligne, des boutons en forme d'icônes apparaissent à droite,
juste avant l'étoile. Leur info-bulle donne leur rôle :

- machine en ligne : **Bureau à distance**, **Terminal** et **Fichiers** ;
- machine hors ligne : **Réveiller (Wake-on-LAN)** et une cloche,
  **Me prévenir à son retour en ligne**.

![Ligne ACCUEIL-01 survolée et encadrée : trois icônes à droite pour le bureau à distance, le terminal et les fichiers](images/fr/device-list-hover.png)

- Un clic sur un de ces boutons sélectionne aussi la ligne.
- L'étoile, toujours visible, épingle ou retire la machine des favoris.
- Pour envoyer des fichiers à une machine en ligne, glissez-les depuis
  l'Explorateur sur sa ligne : la fenêtre d'envoi s'ouvre, prête à partir.

## Renommer une machine

1. Sélectionnez la machine, puis faites F2. Vous pouvez aussi faire un clic
   droit, puis **Renommer…**.
2. Dans la boîte **Renommer l'appareil**, saisissez le nouveau nom.
3. Cliquez sur **Renommer**.

- Le nom change dans MeshCentral, pour tous les utilisateurs du serveur. Le
  nom réseau de la machine, lui, ne change pas.
- Une machine hors ligne se renomme aussi.
- Le nom compte au plus 256 caractères.

## Astuces

- Entrée ouvre le bureau à distance de la machine sélectionnée, Ctrl+T son
  terminal, Ctrl+E ses fichiers. Sur une sélection, ils ouvrent ceux de toutes
  les machines choisies. La liste complète est dans
  [Raccourcis clavier](Raccourcis-clavier).
- Pour gagner de la place, choisissez **Compact** dans **Densité de la liste**,
  section **Apparence** des [Réglages](Réglages).
- Pour ouvrir une machine sans passer par cette fenêtre, utilisez la
  [recherche rapide](Recherche-rapide-et-onglets).

## Voir aussi

- [Bureau à distance](Bureau-à-distance)
- [Terminal et SSH](Terminal-et-SSH)
- [Fichiers et transferts](Fichiers-et-transferts)
- [Outils de la machine](Outils-de-la-machine)
- [Recherche rapide et onglets](Recherche-rapide-et-onglets)
- [Raccourcis clavier](Raccourcis-clavier)
