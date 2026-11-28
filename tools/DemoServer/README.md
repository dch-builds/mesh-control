# Serveur de démonstration

Faux serveur MeshCentral qui ne contient **que des données inventées**. Il sert
à produire les captures d'écran de la documentation sans jamais montrer un vrai
serveur, un vrai compte ou une vraie machine : l'anonymat est acquis dès le
départ, il n'y a rien à flouter.

Ce n'est pas un serveur MeshCentral. Il imite seulement la partie du protocole
que Mesh Control utilise (voir `docs/protocol-*.md`) et joue lui-même le rôle
des agents : bureau à distance, fichiers, terminaux, SSH, processus,
informations système, partages, réveil et redémarrage.

## Lancement

```powershell
dotnet run --project tools/DemoServer -c Release
```

| Option | Effet |
|---|---|
| `--lang fr` / `--lang en` | Langue des données inventées : français (par défaut) ou anglais, pour les captures de la version anglaise |
| `--port 8443` | Port HTTPS d'écoute (443 par défaut) |
| `--2fa` | Exige un code à deux facteurs (`123456`) |
| `--full-admin` | Présente le compte comme administrateur complet (`siteadmin` = 0xFFFFFFFF) |
| `--network` | Écoute aussi sur le réseau (par défaut : boucle locale seulement) |

```powershell
dotnet run --project tools/DemoServer -c Release -- --lang en --port 8443
```

| Langue | Compte | Collègues en session | Mot de passe |
|---|---|---|---|
| `fr` | `camille.martin` (Camille Martin) | `julien.bernard`, `sophie.laurent` | `demo` |
| `en` | `alex.morgan` (Alex Morgan) | `jordan.lee`, `sam.taylor` | `demo` |

Le certificat est auto-signé et conservé à côté de l'exécutable
(`demo-certificate.pfx`) : cocher « Autoriser un certificat auto-signé » dans
Mesh Control.

## Lancer Mesh Control sans toucher à sa propre configuration

La variable d'environnement `MESHCONTROL_DATA_DIR` donne à l'instance lancée
son propre dossier de réglages, d'identifiants et de journaux :

```powershell
$env:MESHCONTROL_DATA_DIR = "$PWD\.scratch\demo-data"
& ".\bin\Release\net10.0-windows\win-x64\Mesh Control.exe" --show
```

Pour que l'adresse affichée soit `mesh.example.com` plutôt que `localhost`,
ajouter au fichier `C:\Windows\System32\drivers\etc\hosts` (droits
administrateur) :

```
127.0.0.1 mesh.example.com
```

## Données

Une entreprise fictive, 6 groupes et 24 machines (Windows, Windows Server,
Linux, macOS ; en ligne, hors ligne, en session, inactives depuis plus de
30 jours, deux écrans), deux collègues inventés. Elle existe en deux langues,
avec les mêmes machines dans les mêmes états :

- [DemoData.cs](DemoData.cs) déclare tout ce qui dépend de la langue : comptes,
  groupes, machines, descriptions de système, noms de fichiers, comptes Windows
  des processus, informations système, sorties de cmd et de PowerShell,
  presse-papiers, invité des partages ;
- [DemoData.French.cs](DemoData.French.cs) et
  [DemoData.English.cs](DemoData.English.cs) le remplissent (Windows français,
  Windows anglais en-US). Une machine ajoutée dans l'un l'est aussi dans
  l'autre, à la même place.

Le code de simulation (terminal, fichiers, processus, bureau à distance) est
commun. Les sorties Linux et macOS sont en anglais dans les deux langues, comme
sur un vrai serveur.

| Français | Anglais |
|---|---|
| Accueil : `ACCUEIL-01`, `SALLE-REUNION` | Front desk : `FRONTDESK-01`, `MEETING-ROOM` |
| Comptabilité : `COMPTA-01` à `05` | Accounting : `ACCT-01` à `05` |
| Direction : `DIR-PORTABLE`, `DIR-MACBOOK`, `DIR-ASSISTANTE` | Management : `MGMT-LAPTOP`, `MGMT-MACBOOK`, `MGMT-ASSISTANT` |
| Atelier : `ATELIER-PC01` à `03`, `ATELIER-SCAN` | Workshop : `WORKSHOP-PC01` à `03`, `WORKSHOP-SCAN` |
| Serveurs : `SRV-AD01`, `SRV-FICHIERS`, `SRV-WEB01`, `SRV-BACKUP`, `SRV-SUPERVISION` | Servers : `SRV-DC01`, `SRV-FILES`, `SRV-WEB01`, `SRV-BACKUP`, `SRV-MONITORING` |
| Télétravail : `PORTABLE-01` à `04`, `MACBOOK-COMMERCIAL` | Remote workers : `LAPTOP-01` à `04`, `MACBOOK-SALES` |

Règles à respecter pour toute donnée ajoutée, dans les deux langues :

- domaines en `example.com` (réservés par la RFC 2606) ;
- adresses IP publiques dans les plages de documentation de la RFC 5737
  (`192.0.2.0/24`, `198.51.100.0/24`, `203.0.113.0/24`) ;
- aucun nom de personne, de machine, de serveur ou de client réel.

Les images du bureau à distance (`assets/*.jpg`) sont produites à partir des
pages HTML de `assets-src/`. Chaque page a sa variante anglaise, suffixée
`-en` (`desktop-windows-en.html` → `desktop-windows-en.jpg`), que le serveur
sert avec `--lang en` ; la console Linux, sans texte à traduire, est commune.

```powershell
.\tools\DemoServer\build-assets.ps1                 # toutes les images
.\tools\DemoServer\build-assets.ps1 -Language en    # seulement les anglaises (ou fr)
```

## Pilotage

Pour les scénarios de capture, quelques routes changent l'état en direct :

```
GET    /demo/nodes                                  liste des machines et identifiants
POST   /demo/nodes/{nom}/online                     la machine se connecte
POST   /demo/nodes/{nom}/offline                    la machine se déconnecte
POST   /demo/nodes/{nom}/sessions/{type}/{compte}   un collègue ouvre une session (kvm, terminal, files)
DELETE /demo/nodes/{nom}/sessions/{type}/{compte}   … et la referme
```
