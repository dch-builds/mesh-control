# Robot de capture de la documentation

`DocShots` produit les captures d'écran du wiki, en français et en anglais,
sans intervention manuelle. Pour chaque langue, il :

1. démarre le [serveur de démonstration](../DemoServer/README.md), qui ne
   contient que des données inventées ;
2. lance Mesh Control dans un dossier de données à part
   (`MESHCONTROL_DATA_DIR`), sans toucher à la configuration de l'utilisateur ;
3. joue les scénarios de [Scenarios.cs](Scenarios.cs) par UI Automation et
   enregistre les images dans `docs/wiki/images/<langue>/` ;
4. contrôle chaque image par OCR avant de la garder.

## Lancement

```powershell
dotnet build tools\DocShots\DocShots.csproj -c Release
.\tools\DocShots\bin\Release\net10.0-windows10.0.19041.0\MeshControl.DocShots.exe
```

Options :

| Option | Effet |
|---|---|
| `--lang fr`, `--lang en` | Une seule langue (par défaut : les deux) |
| `--only nom1,nom2` | Seulement certains scénarios |
| `--list` | Liste les scénarios |
| `--keep` | Laisse l'application et le serveur ouverts à la fin, pour inspection |

**Avant de lancer :**
- Fermer toute instance de Mesh Control : elle occuperait le raccourci global
  `Ctrl+Alt+W`, qui apparaîtrait sinon différent sur les captures.
- Pour afficher `mesh.example.com` au lieu de `localhost`, ajouter
  `127.0.0.1 mesh.example.com` au fichier hosts (droits administrateur).
- **Pendant la capture, ne touchez ni au clavier ni à la souris.** Le robot
  pilote les fenêtres et capture l'écran.

## Protections

- **Captures limitées à l'application.** Une fenêtre est capturée seule. Quand
  un menu est ouvert, la capture se limite au cadre de la fenêtre, et elle est
  refusée si une autre application recouvre la zone.
- **Frappes clavier contrôlées.** Une frappe n'est envoyée que si Mesh Control
  est au premier plan. Le mot de passe est posé sans clavier.
- **Contrôle OCR.** Chaque image est lue par l'OCR de Windows. Si elle contient
  un texte interdit, elle est mise à l'écart dans `.scratch/docshots/rejected`
  et le robot se termine en erreur. La liste interdite n'est jamais versionnée ;
  elle réunit :
  - le nom de session Windows et le nom du poste ;
  - l'adresse et le compte du vrai serveur, lus dans les réglages de
    l'utilisateur ;
  - les lignes de `.scratch/forbidden.txt`, à compléter avec les noms de
    machines ou de clients réels.

## Écrire un scénario

Un scénario est une entrée de `Scenarios.All()` : un nom (celui de l'image),
une description et une action.

- **Textes de l'application** : on les cite en français, `s.T["Rafraîchir"]`,
  et le robot les traduit par la table de l'application.
- **Machines fictives** : on les désigne par leur nom français,
  `s.Cast.Machine("COMPTA-01")`.
- **Retour à l'état initial** : entre deux scénarios, le robot ferme les
  fenêtres ouvertes et vide la recherche.
