Le menu d'une machine regroupe ses outils d'administration : processus,
informations système, lien de partage, ouverture d'une URL, page web
MeshCentral, alimentation et alerte de retour en ligne.

![Menu contextuel de COMPTA-01 : Terminal SSH, Processus…, Partager un lien…, Informations système…](images/fr/device-menu.png)

Pour l'ouvrir, faites un clic droit sur la machine dans la liste. Certaines
entrées demandent une machine en ligne avec un agent ; les autres passent par
le serveur et restent disponibles hors ligne.

| Entrée du menu | Machine hors ligne |
|---|---|
| **Réveiller (Wake-on-LAN)** | oui : c'est son rôle |
| **Me prévenir à son retour** | n'apparaît que hors ligne |
| **Redémarrer…**, **Mettre en veille…**, **Éteindre…** | non |
| **Processus…**, **Ouvrir une URL…**, **Ouvrir un tunnel…** | non |
| **Partager un lien…** | oui |
| **Informations système…** | oui, en partie |
| **Ouvrir la page web…** | oui |

**Ouvrir un tunnel…** a sa propre page : [Tunnels de ports](Tunnels-de-ports).

## Processus

La fenêtre des processus liste les programmes qui tournent sur la machine et
permet de les arrêter.

![Fenêtre Processus de COMPTA-02, pastille Utilisateurs active, notepad.exe sélectionné](images/fr/processes.png)

Pour l'ouvrir : clic droit sur la machine, puis **Processus…**. Depuis le
bureau à distance : Ctrl+Maj+P.

1. Le champ de recherche : par nom de processus, PID ou utilisateur, sans
   tenir compte des accents ni des majuscules. Ctrl+F y place le curseur,
   Échap l'efface.
2. Les pastilles : **Tous**, **Utilisateurs** (les programmes qu'on arrête
   d'ordinaire, active sur la capture) ou **Système** (système et services, à
   arrêter avec prudence). Leurs compteurs suivent la recherche, et le titre
   indique combien de processus sont affichés, par exemple « 9 affichés sur
   25 processus ».
3. **Auto** : relit la liste toutes les 5 secondes.
4. **Actualiser** : relit la liste maintenant (F5).
5. **Arrêter** : arrête les processus sélectionnés (Suppr).

Les processus du système et des services s'affichent en gris, avec un
engrenage. Un clic sur l'en-tête **Nom**, **PID** ou **Utilisateur** trie la
colonne ; un second clic inverse l'ordre.

### Arrêter un processus

1. Sélectionnez un ou plusieurs processus (Ctrl+clic, Maj+clic).
2. Cliquez sur **Arrêter**, appuyez sur Suppr, ou faites un clic droit puis
   **Arrêter**. Au survol, chaque ligne propose aussi son bouton **Arrêter**.
3. Confirmez. La fenêtre liste les processus visés et prévient si la
   sélection contient des processus du système.

Chaque arrêt est vérifié. Mesh Control demande d'abord un arrêt normal. Si le
processus tourne encore une seconde et demie plus tard, il est **arrêté de
force** (`taskkill /F` sous Windows, `kill -9` sous Linux et macOS). Rien n'est
à faire de votre côté. Un bandeau dit ensuite ce qui a réellement été arrêté,
et ce que la machine a refusé (processus protégé, ou droits insuffisants sur
ce groupe d'appareils).

### Astuces

- Clic droit sur un processus : **Copier le nom**, **Copier le PID**, ou
  **Rechercher ce nom** pour afficher toutes ses instances.
- Pour lister et arrêter les processus, votre compte doit avoir le droit
  « Console » sur le groupe d'appareils (voir
  [Configuration du serveur](Configuration-du-serveur)).

## Informations système

La fiche d'informations système résume le matériel et le système de la
machine.

Pour l'ouvrir : clic droit sur la machine, puis **Informations système…**.

| Section | Contenu |
|---|---|
| **Identité** | nom, état, système, adresse IP, hôte, description |
| **Système d'exploitation** | nom, version, build, architecture, domaine, date d'installation, dernier démarrage |
| **Processeur** | modèle et nombre de cœurs |
| **Mémoire** | total, puis les barrettes ou la mémoire disponible |
| **Stockage** | chaque disque : espace libre, taille, pourcentage utilisé |
| **Matériel** | constructeur, modèle, numéro de série, BIOS |

- La section **Identité** vient du serveur et s'affiche tout de suite, même
  si la machine est hors ligne. Les autres sections viennent de l'agent.
- Chaque valeur se sélectionne pour être copiée, par exemple un numéro de
  série.
- **Copier** place toute la fiche dans le presse-papiers, en texte.
- **Actualiser** interroge de nouveau la machine.

## Partager un lien

Un lien de partage donne un accès temporaire à la machine, **sans compte
MeshCentral**. Toute personne qui dispose du lien y accède : ne le
transmettez qu'à son destinataire.

![Fenêtre Partager l'accès pour COMPTA-02, formulaire du nouveau partage rempli](images/fr/share-link.png)

Pour l'ouvrir : clic droit sur la machine, puis **Partager un lien…**. Le lien
se crée sur le serveur : la machine peut être hors ligne à ce moment.

Sous **NOUVEAU PARTAGE** :
1. **Nom de l'invité** : obligatoire. Il apparaît dans les journaux du
   serveur. Sur la capture : « Prestataire Factures Pro ».
2. **Validité** : **1 heure**, **8 heures** (par défaut), **24 heures**,
   **7 jours** ou **30 jours**.
3. **Accès accordés** : **Bureau à distance** (coché par défaut),
   **Terminal**, **Fichiers**. Au moins un.
4. **Consentement de l'utilisateur de la machine** :
   **Demander l'autorisation (recommandé)**, **Notifier seulement** ou
   **Aucune notification**.
5. **Lecture seule (le destinataire ne peut pas agir)** : se règle à la
   création, et ne peut plus être modifié ensuite.
6. **Créer le lien**.

La section **LIEN GÉNÉRÉ** apparaît alors :
- **Lien direct**, avec **Copier** et **Ouvrir** ;
- **Code d'intégration (iframe)**, avec **Copier**, pour afficher la session
  dans un outil interne.

Les options de la rubrique **Intégration**, **Réduire l'interface (hide=15)**
et **Iframe plein écran (100 %)**, modifient le lien et le code affichés,
sans recréer le partage.

### Révoquer un lien

La section **PARTAGES ACTIFS** liste les liens de la machine, avec leurs
accès et leur date d'expiration.
1. Cliquez sur **Révoquer** en face du lien.
2. Confirmez : le lien cesse immédiatement de fonctionner.

**Copier** recopie un lien existant.

### Astuces

- Ne cochez qu'un seul accès, par exemple **Bureau à distance** : la page de
  partage de MeshCentral n'affiche alors pas sa barre latérale de navigation.
  Un encadré de la fenêtre le rappelle. Une barre supérieure (bouton
  Connecter, état) reste toutefois présente : le lien ne peut pas la masquer.
- L'iframe ne s'affiche que si le serveur l'autorise (`allowFraming` et
  `allowedFramingOrigins`). Le lien direct fonctionne dans tous les cas. Voir
  [Configuration du serveur](Configuration-du-serveur).

## Ouvrir une URL sur la machine

Cette action lance le navigateur de la machine distante sur une adresse.

1. Clic droit sur la machine, puis **Ouvrir une URL…**.
2. Complétez l'adresse, qui commence déjà par `https://`. Par exemple
   `https://intranet.example.com`.
3. Cliquez sur **Ouvrir**.

Un message en bas de la fenêtre confirme l'envoi de l'adresse. La machine
doit être en ligne, avec un agent.

## Page web MeshCentral

**Ouvrir la page web…** (Ctrl+Maj+W) ouvre la fiche de la machine dans
l'interface web de MeshCentral, avec votre navigateur. Vous y trouvez les
fonctions du serveur que Mesh Control ne reprend pas : journaux, notes,
réglages du groupe.

- La page s'ouvre même si la machine est hors ligne.
- Ctrl+Maj+W vise la machine sélectionnée dans la liste, celle en
  surbrillance dans la palette de recherche rapide, ou celle d'une session de
  bureau à distance.
- Si aucun navigateur ne s'ouvre, l'adresse est copiée dans le presse-papiers.

## Alimentation

| Entrée du menu | Effet | Confirmation |
|---|---|---|
| **Réveiller (Wake-on-LAN)** | envoie un signal de réveil | non |
| **Redémarrer…** | redémarre la machine | oui |
| **Mettre en veille…** | suspend la machine | oui |
| **Éteindre…** | arrête la machine | oui |

- Redémarrer, mettre en veille et éteindre demandent une machine en ligne,
  avec un agent.
- Au survol d'une machine hors ligne, la ligne propose aussi un bouton de
  réveil.
- Un message confirme l'envoi de l'ordre. Le serveur confirme sa prise en
  compte, pas son exécution sur la machine : surveillez le point d'état.
- Une machine éteinte ne se rallume que par Wake-on-LAN, ou sur place.

### Sur plusieurs machines

1. Sélectionnez les machines : Ctrl+clic, Maj+clic, ou Ctrl+A.
2. Une barre apparaît sous la liste : « 3 machines sélectionnées · 2 en
   ligne ». Elle propose **Réveiller**, **Redémarrer…** et **Éteindre…**. Le
   clic droit sur la sélection propose aussi **Mettre en veille…**.
3. Confirmez. La confirmation liste les machines visées.

**Réveiller** ne vise que les machines hors ligne de la sélection. Les autres
ordres écartent les machines hors ligne ou sans agent, et le signalent.

Pour tout un dossier : affichez la barre latérale, faites un clic droit sur
le dossier, puis **Réveiller les machines hors ligne (N)**. Cette entrée
n'existe pas sur **Toutes les machines**, pour éviter de toucher tout le parc
par erreur.

## Me prévenir à son retour

Mesh Control peut vous prévenir dès qu'une machine hors ligne se reconnecte.

![Liste des machines : PORTABLE-03 attendue, avec sa cloche ; bandeau annonçant le retour en ligne de PORTABLE-02](images/fr/notify-when-back.png)

Pour poser l'alerte, sur une machine hors ligne :
- clic droit, puis **Me prévenir à son retour** ;
- ou, au survol de la ligne, cliquez sur la cloche.

1. Une cloche remplace le point d'état de la machine attendue, ici
   PORTABLE-03.
2. Quand une machine attendue se reconnecte, ici PORTABLE-02, une
   notification du système l'annonce. Si la fenêtre est ouverte, un bandeau
   le dit aussi : « « PORTABLE-02 » est de retour en ligne. » La cloche de
   PORTABLE-02 a disparu : l'alerte a sonné.

- Sous Windows, un clic sur la notification ouvre le bureau à distance de la
  machine.
- L'alerte ne sonne qu'une fois, puis se retire d'elle-même.
- Pour la retirer avant : **Ne plus me prévenir de son retour**, ou la cloche
  barrée au survol.
- Plusieurs machines : sélectionnez-les, puis clic droit,
  **Me prévenir de leur retour (N)**. Pour un dossier : clic droit sur le
  dossier dans la barre latérale, puis
  **Me prévenir du retour des machines hors ligne (N)**.
- Les alertes ne sont pas enregistrées : quitter Mesh Control les efface.
  Fermer la fenêtre, en revanche, laisse l'application dans la zone de
  notification, si vos réglages le prévoient.

## Voir aussi

- [Liste des appareils](Liste-des-appareils) : sélection multiple, barre
  latérale des dossiers
- [Bureau à distance](Bureau-à-distance) : redémarrage depuis la session
- [Terminal et SSH](Terminal-et-SSH)
- [Recherche rapide et onglets](Recherche-rapide-et-onglets) : les mêmes
  actions depuis la palette
- [Cas concrets](Cas-concrets)
