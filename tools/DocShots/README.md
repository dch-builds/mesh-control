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

Les scénarios se jouent en deux passes par langue :

- **passe principale** : premier lancement (adresse du serveur, connexion),
  puis la liste des machines, les sessions, les outils et les réglages ;
- **passe à deux facteurs** : le serveur est relancé avec `--2fa` et une
  nouvelle instance démarre avec des réglages qui connaissent le serveur et
  le compte, sans mot de passe. Elle produit l'écran d'erreur de connexion,
  celui du code à deux facteurs, puis les réglages du compte, ce poste étant
  mémorisé.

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

Avec `--keep`, l'application et le serveur survivent au robot : lancez-le sans
attendre la fin de ses processus enfants, puis arrêtez vous-même les processus
`Mesh Control` du dépôt et `MeshControl.DemoServer`.

**Avant de lancer :**
- **La session Windows doit rester déverrouillée.** Sur l'écran de
  verrouillage, la souris et le clavier n'atteignent plus l'application, et
  une capture d'écran montrerait l'écran de verrouillage : le robot le
  signale au démarrage et refuse alors ces étapes. Seuls les scénarios menés
  entièrement par UI Automation aboutissent.
- Fermer toute autre instance de Mesh Control. Elle pourrait détenir le
  raccourci global `Ctrl+Alt+W` et ouvrir sa propre palette, avec de vraies
  données : tant qu'elle tourne, les deux scénarios de recherche rapide sont
  sautés (signalés en fin de course, sans échec).
- Pour afficher `mesh.example.com` au lieu de `localhost`, ajouter
  `127.0.0.1 mesh.example.com` au fichier hosts (droits administrateur).
- **Pendant la capture, ne touchez ni au clavier ni à la souris.** Le robot
  pilote les fenêtres et capture l'écran.

Le robot crée `C:\Users\Public\Documents\Mesh Control Demo` et y dépose
quelques fichiers inventés, refaits pour chaque langue : c'est le dossier du
volet « Ce poste » des fichiers, dont le fil d'Ariane affiche le chemin
complet. Il ne crée rien d'autre hors du dépôt (`.scratch/docshots/`).

## Protections

- **Captures limitées à l'application.** Une fenêtre est capturée seule. Quand
  un menu est ouvert, la capture se limite au cadre de la fenêtre, et elle est
  refusée si une autre application recouvre la zone, ou si Mesh Control n'est
  pas au premier plan (contrôle point par point, qui voit aussi l'écran de
  verrouillage).
- **Frappes clavier contrôlées.** Une frappe n'est envoyée que si Mesh Control
  est au premier plan. Les mots de passe sont posés sans clavier.
- **Souris contrôlée.** Un clic, un clic droit ou un glisser-déposer n'est
  envoyé que si le point visé appartient à une fenêtre de Mesh Control. Un
  glisser dont le point d'arrivée n'est pas à Mesh Control est annulé.
- **Rien sur ce poste.** Aucune boîte de dialogue système (ouvrir, enregistrer,
  choisir un dossier), ni Explorateur, ni navigateur. Les boutons qui agissent
  sur ce poste (démarrage automatique, recherche de mises à jour, dossier des
  journaux, oubli du poste, déconnexion) sont seulement encadrés, jamais
  cliqués.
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

Un scénario est une entrée de `Scenarios.All()` (passe principale) ou de
`Scenarios.TwoFactor()` : un nom (celui de l'image), une description et une
action.

- **Textes de l'application** : on les cite en français, `s.T["Rafraîchir"]`,
  ou par leur clé, `s.T.Key("Common_Refresh")` quand le texte français est
  ambigu ; le robot les traduit par la table de l'application.
- **Machines fictives** : on les désigne par leur nom français,
  `s.Cast.Machine("COMPTA-01")`, et les dossiers par leurs deux noms,
  `s.Cast.Path("Comptabilité", "Accounting")`.
- **Saisie** : par UI Automation (`Ui.SetText`, `Ui.SetToggle`, `Ui.Select`,
  `Ui.Invoke`, `ChooseInCombo`). La souris réelle ne sert que là où WPF
  l'exige : survol (`Ui.Hover`), bouton à bascule dont seul le clic agit
  (`Ui.Click`, pastilles de filtre), clic droit, glisser-déposer
  (`Ui.DragTo`).
- **Repères** : `new Highlight(élément, numéro)`. Un `Border` ou un
  `StackPanel` n'est pas exposé à UI Automation : on encadre alors la zone de
  son contenu, `Ui.Grow(Ui.Union(a, b), …)`. Sur une barre serrée, la
  pastille se place sous l'élément (`Badge: BadgeAt.Below`).
- **Défilement** : par le `ScrollPattern` de la zone défilante
  (`Ui.ScrollToTop`, `Ui.ScrollToEnd`), jamais par `SetFocus`, qui laisse un
  cadre de focus pointillé.
- **Retour à l'état initial** : entre deux scénarios, le robot ferme les
  fenêtres ouvertes (fenêtres possédées comprises), le volet des réglages, la
  sélection multiple, et vide la recherche. Un scénario qui change un réglage
  retenu (double volet, onglets) le rend lui-même.
- **Scénario sauté** : `throw new ScenarioSkipped(raison)` quand une condition
  de sécurité n'est pas remplie ; il est signalé sans compter comme un échec.
