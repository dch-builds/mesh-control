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
| `--port 8443` | Port HTTPS d'écoute (443 par défaut) |
| `--2fa` | Exige un code à deux facteurs (`123456`) |
| `--full-admin` | Présente le compte comme administrateur complet (`siteadmin` = 0xFFFFFFFF) |
| `--network` | Écoute aussi sur le réseau (par défaut : boucle locale seulement) |

Compte : `camille.martin`, mot de passe `demo`.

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

Tout est dans [DemoData.cs](DemoData.cs) : une entreprise fictive, 6 groupes et
24 machines (Windows, Windows Server, Linux, macOS ; en ligne, hors ligne, en
session, inactives depuis plus de 30 jours), deux collègues inventés.

Règles à respecter pour toute donnée ajoutée :

- domaines en `example.com` (réservés par la RFC 2606) ;
- adresses IP publiques dans les plages de documentation de la RFC 5737
  (`192.0.2.0/24`, `198.51.100.0/24`, `203.0.113.0/24`) ;
- aucun nom de personne, de machine, de serveur ou de client réel.

Les images du bureau à distance (`assets/*.jpg`) sont produites à partir des
pages HTML de `assets-src/` :

```powershell
.\tools\DemoServer\build-assets.ps1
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
