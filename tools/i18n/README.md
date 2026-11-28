# Traduction de l'interface

Mesh Control existe en français et en anglais. Tous les textes visibles par
l'utilisateur, dans les deux interfaces (WPF et Avalonia), viennent d'une table
commune :

- `MeshControl.Strings/Strings.resx` : français, langue neutre ;
- `MeshControl.Strings/Strings.en.resx` : anglais, mêmes clés.

La classe `MeshControl.Strings` est générée à la compilation. La langue se
choisit dans les réglages (automatique, français, anglais) et s'applique au
démarrage (`UiLanguage.Apply`).

## Utilisation

**C#**

```csharp
RefreshButton.Content = Strings.Common_Refresh;
CountText.Text = string.Format(Strings.List_DeviceCount, total, online);
```

**XAML WPF** : déclarer l'espace de noms à la racine du fichier.

```xml
xmlns:loc="clr-namespace:MeshControl;assembly=MeshControl.Strings"
<Button Content="{x:Static loc:Strings.Common_Refresh}" />
```

**XAML Avalonia**

```xml
xmlns:loc="using:MeshControl"
<Button Content="{x:Static loc:Strings.Common_Refresh}" />
```

## Ajouter ou modifier des textes

1. Écrire les nouvelles entrées dans un fichier TSV, une par ligne :
   `clé<TAB>texte français<TAB>texte anglais`. Utiliser `\n` pour un saut de
   ligne.
2. `.\tools\i18n\Add-Strings.ps1 fichier.tsv` les insère dans les deux tables.
3. `.\tools\i18n\Test-Strings.ps1` vérifie trois choses : les tables
   concordent, les paramètres `{0}` sont identiques dans les deux langues, et
   aucun texte français ne reste écrit en dur.

Pour modifier un texte existant, modifier les deux fichiers `.resx`
directement.

## Conventions

**Clés**
- Format `Domaine_Nom` en PascalCase, par exemple `Desktop_FullScreen` ou
  `Files_UploadFailed`.
- Utiliser `Common_*` pour les textes partagés partout : OK, Annuler, Fermer,
  Enregistrer, Copier, Coller, Bureau à distance…
- Une même clé sert aux deux interfaces : la version macOS reprend les clés de
  la version Windows pour les mêmes textes.

**Paramètres**
- Écrire `{0}`, `{1}`… à la place de l'interpolation : `$"… {x} …"` devient
  `string.Format(Strings.Cle, x)`.
- Les mêmes paramètres doivent figurer dans les deux langues.

**Dates**
- Utiliser `{0:d}` (date courte) et `{0:t}` (heure) : ces formats suivent les
  réglages régionaux du système.
- Ne pas écrire de format fixe comme `dd/MM/yyyy` dans un texte.

**Pluriels**
- Prévoir une clé `_One` et une clé `_Other` quand le code distingue déjà le
  singulier du pluriel.
- Ne pas ajouter « (s) » en anglais si une vraie forme est facile à obtenir.

**Ce qui reste en français, sans traduction**
- Les messages de journal (`Log.Info/Warning/Error/Debug`) : ils sont destinés
  au développeur.
- Les commentaires du code, les noms (`x:Name`, `AutomationId`), les valeurs
  techniques (`Tag`, réglages, protocole MeshCentral) et les commandes
  envoyées aux machines.

**À ne jamais faire**
- Comparer un texte affiché pour décider d'un comportement, comme
  `if (label == "vous")`. Utiliser un indicateur ou une constante.

## Glossaire

Ton anglais : US English, casse de phrase pour les boutons et libellés
(« Send files », pas « Send Files »), phrases courtes. Guillemets anglais “ ”
à la place de « » ; pas d'espace avant `:` `?` `!`.

| Français | Anglais |
|---|---|
| appareil | device |
| machine | machine |
| poste (de travail) | computer |
| groupe d'appareils | device group |
| dossier (volet latéral) | folder |
| en ligne / hors ligne | online / offline |
| en session | in session |
| inactif depuis plus de 30 jours | inactive for over 30 days |
| dernière présence, vu | last seen |
| il y a 5 min, il y a 3 j | 5 min ago, 3 days ago |
| vous (session de l'utilisateur) | you |
| favoris, récents | favorites, recent |
| bureau à distance | remote desktop |
| plein écran | full screen |
| ajuster à la fenêtre | fit to window |
| qualité basse, équilibrée, haute | low, balanced, high quality |
| mode dépannage | troubleshooting mode |
| image nette | sharp image |
| fluide | fluid |
| img/s | fps |
| lecture seule, affichage seul | view only |
| presse-papiers | clipboard |
| raccourcis | shortcuts |
| écran (moniteur) | display |
| réveiller | wake up |
| redémarrer | restart |
| éteindre | shut down |
| mettre en veille | sleep |
| me prévenir à son retour | notify me when it is back |
| terminal, invite de commandes | terminal, command prompt |
| shell utilisateur | user shell |
| commandes personnalisées | custom commands |
| fichiers, transfert | files, transfer |
| envoyer (vers la machine) | upload |
| télécharger (depuis la machine) | download |
| envoyer des fichiers (à plusieurs machines) | send files |
| double volet | dual pane |
| nouveau dossier | new folder |
| processus | processes |
| arrêter (un processus) | end (a process) |
| informations système | system information |
| partager, lien de partage | share, share link |
| invité | guest |
| recherche rapide | quick search |
| raccourci global | global shortcut |
| zone de notification | notification area |
| barre des menus (macOS) | menu bar |
| démarrage automatique | start automatically |
| réglages | settings |
| serveur, adresse du serveur | server, server address |
| identifiant, mot de passe | username, password |
| code à deux facteurs, second facteur | two-factor code, two-factor authentication |
| appareil de confiance | trusted device |
| jeton de connexion | login token |
| certificat auto-signé | self-signed certificate |
| mise à jour | update |
| journal (fichiers de log) | log |

**Touches**

| Français | Anglais |
|---|---|
| Maj | Shift |
| Suppr | Del |
| Échap | Esc |
| Entrée | Enter |
| Espace | Space |
| Retour | Backspace |
| Inser | Ins |
| Début, Fin | Home, End |
| Page↑, Page↓ | PgUp, PgDn |
