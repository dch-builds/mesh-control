Le volet des réglages rassemble les préférences de Mesh Control : valeurs par défaut du bureau à distance, apparence, raccourci global, démarrage, serveur, compte, mises à jour et diagnostic.

![Volet des réglages ouvert sur la section Bureau à distance](images/fr/settings.png)

## Ouvrir, enregistrer, annuler

- Pour ouvrir le volet, cliquez sur le bouton ⚙ en haut à droite de la fenêtre
  principale (« Réglages du serveur et du compte »). Le volet glisse depuis la
  droite ; l'adresse du serveur s'affiche sous son titre.
- **Enregistrer** applique et conserve vos modifications.
- **Annuler**, la croix, la touche Échap ou un clic sur la liste assombrie
  ferment le volet sans rien enregistrer.

Quelques réglages n'attendent pas **Enregistrer** :

- **Langue** et **Thème sombre** sont enregistrés dès que vous les changez ;
- les boutons de la section **Compte**, **Rechercher maintenant** et **Ouvrir
  le dossier des journaux** agissent aussitôt ;
- **Densité de la liste** s'applique tout de suite à l'écran, pour juger sur
  pièce, mais n'est conservée qu'avec **Enregistrer**.

Les sections se suivent dans cet ordre : **Bureau à distance**, **Apparence**,
**Recherche rapide**, **Comportement**, **Serveur**, **Compte**, **Mises à
jour**, **Diagnostic**.

## Bureau à distance

« Valeurs appliquées à chaque nouvelle session. » Une session déjà ouverte
garde ses réglages, et chacun se change aussi en cours de session : voir
[Bureau à distance](Bureau-a-distance).

| Réglage | Choix | Par défaut |
|---|---|---|
| **Qualité d'image** | **Dépannage — liaison très lente**, **Basse — réseau lent**, **Équilibrée**, **Haute — image nette**, **Fluide — vidéo** | **Équilibrée** |
| **Fluidité** | de **5 images/s** à **40 images/s** | **10 images/s** |
| **Échelle de l'image** | **100 % — taille réelle**, **75 %**, **50 %**, **33 %** | **100 % — taille réelle** |
| **Ajuster l'écran à la fenêtre** | case à cocher | cochée |
| **Ouverture des sessions** | **Fenêtre habituelle**, **Plein écran fenêtré (agrandie)**, **Plein écran** | **Fenêtre habituelle** |
| **Regrouper les sessions en onglets** | case à cocher | cochée |

- **Qualité d'image** : **Dépannage** compresse au maximum, réduit l'image et
  limite le flux à 5 images/s, pour garder la main sur une connexion faible.
  **Fluide** envoie 40 images/s en bonne qualité, pour suivre une vidéo.
- **Fluidité** : au-delà de 30 images/s, l'agent et le réseau deviennent
  souvent le facteur limitant.
- **Échelle de l'image** : l'agent encode moins de pixels. C'est le réglage le
  plus efficace sur une liaison lente. Il se change aussi par session, dans le
  menu « ⋯ » de la barre d'outils.
- **Ajuster l'écran à la fenêtre** : l'image de l'écran distant s'adapte à la
  taille de la fenêtre.
- **Ouverture des sessions** : présentation d'une nouvelle session de bureau à
  distance. En plein écran, amenez la souris en haut de l'écran pour faire
  descendre la barre d'outils ; Ctrl+Maj+F en sort.
- **Regrouper les sessions en onglets** : les sessions s'ouvrent en onglets
  dans une même fenêtre. La case est cochée par défaut ; elle est décochée sur
  la capture. Décochez-la pour ouvrir chaque session dans sa propre fenêtre.
  Le choix vaut pour les nouvelles sessions. Voir [Recherche rapide et onglets](Recherche-rapide-et-onglets).

## Apparence

![Section Apparence du volet des réglages : langue, thème sombre et densité de la liste](images/fr/settings-appearance.png)

« Langue, thème et densité de la liste, pour toute l'application. »

1. **Langue** : **Automatique (langue du système)**, **Français** ou
   **English**. La langue change au prochain démarrage.

- **Thème sombre** : pour toutes les fenêtres de l'application. Le thème change
  au prochain démarrage.
- **Densité de la liste** : **Compact**, **Normal** (par défaut) ou
  **Confortable**. Le mode compact affiche davantage de machines à l'écran.

Après un changement de langue ou de thème, le bouton **Redémarrer maintenant**
apparaît sous le réglage. Si des sessions sont ouvertes, Mesh Control prévient
d'abord : « Les sessions et fenêtres ouvertes seront fermées. Redémarrer
maintenant ? »

## Recherche rapide

![Sections Recherche rapide et Comportement du volet des réglages](images/fr/settings-behavior.png)

« Ouvre une palette de recherche par-dessus vos autres applications. »

1. **Activer le raccourci global** (cochée par défaut) : le raccourci ouvre la
   palette même quand Mesh Control est en arrière-plan.
2. **Raccourci clavier** : Ctrl+Alt+W par défaut. Pour le changer, cliquez dans
   le champ (« Pressez la combinaison… »), puis pressez la combinaison voulue,
   avec au moins Ctrl, Alt, Maj ou Win. Le raccourci est rappelé en haut de la
   fenêtre principale.

Si une autre application occupe déjà le raccourci, l'en-tête de la fenêtre
principale l'indique : « raccourci Ctrl+Alt+W indisponible (déjà utilisé) ».
Choisissez-en un autre. La palette est décrite dans
[Recherche rapide et onglets](Recherche-rapide-et-onglets).

## Comportement

Repères 3 à 5 de la capture précédente.

3. **Garder l'application dans la zone de notification** (cochée par défaut) :
   la croix réduit l'application au lieu de la quitter. Pour quitter, faites un
   clic droit sur l'icône de la zone de notification, puis **Quitter**.
4. **Démarrer avec Windows** : Mesh Control se lance à l'ouverture de votre
   session Windows, réduit dans la zone de notification, une vingtaine de
   secondes après l'ouverture. Aucun droit administrateur n'est requis. La
   case est décochée par défaut. Elle reflète l'état réel du poste : sur la
   capture, elle est cochée parce que le démarrage automatique était déjà actif
   sur le poste utilisé.
5. **Démarrer réduit dans la zone de notification** : la fenêtre reste masquée
   au lancement et la connexion se fait en arrière-plan. Sans adresse de
   serveur, la fenêtre s'ouvre quand même.

Si Windows refuse le démarrage automatique, le message « Impossible de modifier
le démarrage automatique (accès au registre refusé). Les autres réglages sont
enregistrés. » s'affiche sous la case.

## Serveur

![Sections Serveur et Compte du volet des réglages](images/fr/settings-account.png)

1. **Adresse** : nom du serveur MeshCentral, suivi de `:port` s'il n'écoute pas
   sur le port HTTPS habituel, par exemple `mesh.example.com`.
2. **Autoriser un certificat auto-signé** : le certificat présenté à la
   première connexion est retenu ; un certificat différent sera ensuite
   refusé. Décocher la case puis enregistrer oublie le certificat retenu.

« Modifier l'adresse impose de se reconnecter. » Après **Enregistrer**, un
changement d'adresse ou de l'option du certificat ferme la connexion et ramène
à l'écran de connexion : « Le serveur a changé : reconnectez-vous. » Passer à un
autre serveur efface le mot de passe mémorisé et l'autorisation du poste.

## Compte

Repères 3 à 7 de la capture précédente. La première ligne rappelle le compte : « Connecté en tant que
« camille.martin » », ou « Aucun compte mémorisé. »

3. **Mémoriser les identifiants** : « Le mot de passe est chiffré pour votre
   session Windows. » Si vous décochez la case puis enregistrez, Mesh Control
   efface le mot de passe, le cookie d'appareil de confiance et le jeton de
   connexion.
4. **Code à deux facteurs** : état de l'autorisation de ce poste.
   - « Le code à deux facteurs est demandé à chaque connexion. »
   - « Ce poste est mémorisé jusqu'au … » : cookie d'appareil de confiance,
     valable pour la durée fixée par le serveur (sur la capture : jusqu'au
     29/12/2026).
   - « Ce poste est autorisé sans limite de durée (jeton « … »). » : jeton de
     connexion.
5. **Autoriser ce poste sans limite** : crée un jeton de connexion propre au
   poste. Il remplace le code à deux facteurs et n'expire pas. Le bouton
   n'apparaît que si la session est ouverte et que le serveur accepte les
   jetons.
6. **Oublier ce poste** : retire le cookie et le jeton. Le code sera redemandé
   à la prochaine connexion.
7. **Se déconnecter** : « Ferme la session et efface le mot de passe
   mémorisé. » Une confirmation « Se déconnecter ? » indique les sessions qui
   seront fermées. L'autorisation du poste est retirée aussi.

« Un jeton de connexion propre à ce poste remplace le code à deux facteurs et
n'expire pas. Il se révoque ici, ou depuis « Mon compte » sur le serveur. » Le
détail du second facteur est dans
[Installation et premier lancement](Installation-et-premier-lancement).

## Mises à jour

![Sections Mises à jour et Diagnostic du volet des réglages](images/fr/settings-updates.png)

1. **Rechercher les mises à jour au démarrage** (cochée par défaut, décochée
   sur la capture) : après la connexion, Mesh Control vérifie s'il existe une
   version plus récente et la propose. « L'installation ferme puis relance
   l'application. »
2. **Rechercher maintenant** : vérifie tout de suite, et propose même une
   version que vous aviez repoussée avec **Plus tard**.

## Diagnostic

Repères 3 à 5 de la capture précédente.

3. **Journal détaillé** : « Enregistre aussi les échanges de protocole. Plus
   volumineux. » Le niveau change dès l'enregistrement, sans redémarrer.
4. **Ouvrir le dossier des journaux** : ouvre le dossier dans l'Explorateur.
5. Le numéro de version de Mesh Control, en bas du volet.

L'emplacement des journaux et leur usage sont décrits dans
[Dépannage et FAQ](Depannage-et-FAQ).

## Sous macOS

Le volet est le même. Quelques libellés changent :

| Windows | macOS |
|---|---|
| **Garder l'application dans la zone de notification** | **Garder l'application dans la barre des menus** |
| **Démarrer avec Windows** | **Ouvrir à la connexion de session** |
| **Démarrer réduit dans la zone de notification** | **Démarrer réduit dans la barre des menus** |
| « Le mot de passe est chiffré pour votre session Windows. » | « Le mot de passe est conservé dans le Trousseau de votre session. » |

Pour le raccourci global, les modificateurs sont ⌃, ⌥, ⇧ et ⌘.

## Astuces

- Activez le **Journal détaillé** seulement le temps de reproduire un problème :
  les fichiers grossissent vite.
- Pour qu'un démarrage automatique se connecte sans code, combinez **Démarrer
  avec Windows**, **Mémoriser les identifiants** et **Autoriser ce poste sans
  limite**.

## Voir aussi

- [Installation et premier lancement](Installation-et-premier-lancement)
- [Bureau à distance](Bureau-a-distance)
- [Recherche rapide et onglets](Recherche-rapide-et-onglets)
- [Configuration du serveur](Configuration-du-serveur)
- [Dépannage et FAQ](Depannage-et-FAQ)
