# Mesh Control — consignes de travail

## Deux interfaces, une seule application

Mesh Control existe en deux interfaces qui doivent rester identiques, en
fonctions comme en apparence :

- **WPF** (version Windows) : `UI/`, `Desktop/`, `Files/`, `SSH/`, projet `MeshControl.csproj`.
- **Avalonia** (version macOS, qui tourne aussi sous Windows) : `MeshControl.Mac/`.

Le cœur commun (connexion, sessions, protocole, modèles) est dans `Core/` et
dans les fichiers liés par `MeshControl.Core/MeshControl.Core.csproj`.

**Règle : toute fonction ajoutée ou modifiée dans l'une des deux interfaces
l'est aussi dans l'autre, dans le même lot de travail.** Cela vaut pour les
fenêtres, menus, raccourcis, réglages, messages et comportements.

- Mettre la logique dans le cœur partagé chaque fois que c'est possible, pour
  ne l'écrire qu'une fois.
- Si une fonction ne peut pas exister sur l'une des plateformes (API propre à
  Windows ou à macOS), prévoir son équivalent le plus proche et le signaler.
- Si le portage vers l'autre interface ne peut pas être fait tout de suite, le
  dire explicitement à l'utilisateur à la fin du travail, avec ce qui reste à faire.

## Deux langues : français et anglais

Tout texte visible par l'utilisateur (libellés, boutons, infobulles, messages
d'erreur, notifications) passe par la table commune
`MeshControl.Strings/Strings.resx` (français) et `Strings.en.resx` (anglais),
**dans les deux langues**, jamais en dur dans le code ou le XAML. Les deux
interfaces utilisent les mêmes clés pour les mêmes textes.

- Conventions, usage et glossaire : `tools/i18n/README.md`.
- Ajouter des textes : `tools/i18n/Add-Strings.ps1` ; vérifier :
  `tools/i18n/Test-Strings.ps1`.
- Restent en français : messages de journal (`Log.*`), commentaires, noms
  techniques.

## Messages de commit

Les messages de commit s'écrivent **en anglais** (depuis novembre 2026).
L'historique antérieur, en français, n'est pas réécrit.
