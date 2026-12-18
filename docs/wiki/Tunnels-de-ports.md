Un tunnel relie un port de ce poste à un port de la machine, ou d'un appareil
de son réseau, au travers du serveur MeshCentral. Vous vous servez alors de vos
propres logiciels comme si vous étiez sur place : la Connexion Bureau à
distance de Windows, votre navigateur pour l'interface d'une box, d'une
imprimante ou d'un NAS, votre client SSH ou VNC.

Le port s'ouvre sur une adresse locale seulement (127.0.0.1, ou une adresse
127.x propre à la machine pour le bureau à distance sous Windows) : seul ce
poste peut s'en servir, pas les autres machines de votre réseau.

## Ouvrir un tunnel

Clic droit sur la machine dans la liste, puis **Ouvrir un tunnel…**. La
machine doit être en ligne, avec un agent.

![Boîte Ouvrir un tunnel vers ACCUEIL-01 : page web d'une imprimante 192.0.2.40 du réseau de la machine, éléments numérotés](images/fr/tunnel-dialog.png)

1. **Service** : le type de connexion. Il fixe le port distant habituel et le
   programme lancé (voir le tableau plus bas). Pour une machine Windows, le
   bureau à distance est proposé d'office ; sinon, SSH.
2. **Destination** : **Cette machine**, ou **Un appareil de son réseau**.
3. L'adresse de cet appareil, telle que la machine la voit : ici une
   imprimante en 192.0.2.40. Le champ n'apparaît que pour un appareil du
   réseau.
4. **Port sur ce poste** : vide, il est choisi automatiquement, et reste le
   même d'une fois sur l'autre pour une même machine et un même service. S'il
   est déjà pris, un autre est choisi. Un port imposé doit être libre.
5. **Lancer le programme associé** : ouvre tout de suite le programme qui va
   avec le service.
6. **Mémoriser pour cette machine** : le tunnel se rouvre ensuite d'un clic
   (voir [Tunnels mémorisés](#tunnels-mémorisés)).

Le **port distant** se modifie librement, par exemple pour une interface web
sur le port 8080.

| Service | Port distant | Programme lancé |
|---|---|---|
| Bureau à distance Windows (RDP) | 3389 | Connexion Bureau à distance (Windows), Windows App de Microsoft (macOS) |
| Page web (HTTP) | 80 | le navigateur |
| Page web sécurisée (HTTPS) | 443 | le navigateur |
| SSH | 22 | ssh dans une console (Windows) ou dans Terminal (macOS) |
| VNC | 5900 | Partage d'écran (macOS) ; sous Windows, l'adresse est copiée pour votre visualiseur |
| Autre port | à indiquer | aucun : l'adresse est à coller dans votre logiciel |

Un message confirme l'ouverture avec l'adresse à utiliser, par exemple
`127.0.0.1:52345`. Si aucun programme ne peut l'ouvrir, l'adresse est copiée :
collez-la dans votre logiciel.

> Une page web sécurisée passée par un tunnel affiche souvent un avertissement
> de certificat : le certificat de l'appareil ne porte pas le nom 127.0.0.1.

## Les tunnels ouverts

Dès qu'un tunnel est ouvert, une pastille apparaît dans l'en-tête de la
fenêtre (« 2 tunnels »). Un clic dessus déroule la liste des tunnels.

![Panneau des tunnels ouverts sous la pastille de l'en-tête : une page web HTTPS avec son trafic et un bureau à distance mémorisé](images/fr/tunnel-panel.png)

Chaque ligne indique le service, la machine, l'adresse sur ce poste et la
destination, puis l'état : en attente de connexion, ou le nombre de
connexions en cours, avec le volume envoyé et reçu. Ses boutons :

- **☆ / ★** : mémorise le tunnel pour cette machine, ou l'oublie (il reste
  ouvert) ;
- **Lancer** : rouvre le programme associé ;
- **Rendre l'écran** (RDP) : rend tout de suite la session à l'écran de la
  machine ;
- **Copier** : copie l'adresse sur ce poste ;
- **✕** : ferme ce tunnel.

**Tout fermer** les ferme tous. Les tunnels se ferment aussi en quittant Mesh
Control et au changement de serveur.

## Tunnels mémorisés

Un tunnel mémorisé (case **Mémoriser pour cette machine**, ou étoile du
panneau) se rouvre d'un clic, sans repasser par la boîte de réglages. S'il est
déjà ouvert, c'est le même tunnel qui sert.

Dans le menu d'une machine qui a des tunnels mémorisés, **Ouvrir un tunnel…**
devient le sous-menu **Tunnels** : les tunnels mémorisés, **Nouveau tunnel…**,
puis **Oublier**.

![Menu de ACCUEIL-01, sous-menu Tunnels : Bureau à distance Windows (RDP), Nouveau tunnel…, puis Oublier](images/fr/tunnel-menu.png)

Une machine dont le bureau à distance est mémorisé a en plus un bouton
**RDP** parmi ses actions au survol, et l'action **Bureau à distance Windows
(RDP)** dans la [recherche rapide](Recherche-rapide-et-onglets).

![Ligne de ACCUEIL-01 au survol : le bouton RDP, numéroté 1, après Bureau, Terminal et Fichiers](images/fr/tunnel-rdp-button.png)

Pour oublier un tunnel mémorisé, sans l'ouvrir : **Tunnels** › **Oublier** ›
le tunnel, dans le menu de la machine (même hors ligne). L'étoile pleine ★ du
panneau fait de même pour un tunnel ouvert.

Les tunnels mémorisés sont propres à chaque serveur enregistré.

## Bureau à distance Windows (RDP)

**Retour de la session à l'écran.** Sur un Windows de poste de travail, une
connexion RDP retire la session à l'écran de la machine : la personne sur
place voit l'écran de verrouillage. Avec la case **Rendre la session à l'écran
de la machine en quittant RDP** (cochée par défaut), Mesh Control la rend à
l'écran, déverrouillée, quelques secondes après la fermeture de RDP, comme
`tscon <session> /dest:console`. Rien n'est à faire sur la machine. Le bouton
**Rendre l'écran** du panneau le fait à la demande.

**Mot de passe mémorisé.** Cochez **Mémoriser mes informations** dans la
fenêtre d'identification de Windows : les connexions suivantes ne le
demandent plus. Sous Windows, le tunnel RDP de chaque machine écoute sur une
adresse locale qui lui est propre (par exemple 127.89.209.240), toujours la
même : chaque machine garde donc ses propres identifiants.

**Bureau à distance désactivé.** Si la machine ne répond pas au client RDP,
Mesh Control propose d'activer le bureau à distance : connexions autorisées et
service démarré, sans toucher au pare-feu, puisque le tunnel arrive par
l'agent, sur la machine même. La connexion repart ensuite d'elle-même. Windows
Famille n'accepte pas les connexions Bureau à distance : Mesh Control le
signale. La même commande figure dans le menu **Commandes** du terminal, sous
Maintenance (voir [Terminal et SSH](Terminal-et-SSH)).

> Le client Bureau à distance de Windows affiche un avertissement à chaque
> connexion par le tunnel (éditeur inconnu) : cliquez sur **Connexion**.

## Bon à savoir

- Ouvrir un tunnel demande le droit de contrôle à distance (ou de relais) sur
  la machine. Les invités d'un lien de partage ne le peuvent pas.
- Un appareil du réseau est joint par la machine : il doit être accessible
  depuis elle, à l'adresse indiquée.
- Le trafic passe par le serveur MeshCentral : un transfert lourd y passe
  aussi.
