# Moteur réseau commun de Retro Media Lab

Je créerais `RetroMediaLab.Network`, un véritable moteur réseau commun à tous les émulateurs de RML, entièrement indépendant des machines et des contrôleurs réseau émulés.

L'objectif est de permettre aussi bien le multijoueur Dreamcast avec Flycast que la mise en réseau de PC, Amiga, consoles et autres machines, sans imposer Npcap.

## **1. Architecture générale**

Les puces réseau restent dans `RetroMediaLab.Chips`. Le moteur réseau commun assure leur interconnexion et leur accès au réseau extérieur.

## **2. Les modes réseau**

Il faudrait proposer plusieurs modes, configurables indépendamment pour chaque machine ou switch.

| Mode           | Fonctionnement                              |
| -------------- | ------------------------------------------- |
| Déconnecté     | Aucun réseau                                |
| Switch interne | Communication entre machines émulées        |
| NAT            | Accès Internet via le PC hôte               |
| Bridge         | Adresse IP réelle attribuée par ton routeur |
| Tunnel réseau  | Interconnexion de switches RML distants     |

Le mode **Bridge** correspond précisément à ta demande d'indépendance réseau.

## **3. Gestion des adresses**

Chaque interface émulée disposerait de sa propre adresse MAC persistante et de sa propre configuration IP.

Exemple en mode Bridge :

| Machine    | IPv4         | DHCP    | Ports |
| ---------- | ------------ | ------- | ----- |
| PC hôte    | 192.168.1.20 | Routeur | Tous  |
| Dreamcast  | 192.168.1.21 | Routeur | Tous  |
| Windows 98 | 192.168.1.22 | Routeur | Tous  |
| Amiga      | 192.168.1.23 | Routeur | Tous  |

Aucune redirection entre le PC hôte et les machines émulées. Chaque machine possède son propre espace de ports TCP et UDP.

Pour les connexions entrantes depuis Internet, les restrictions NAT du routeur physique restent néanmoins applicables.

## **4. Piles et protocoles réseau**

| Technologie | Utilisation                          |
| ----------- | ------------------------------------ |
| PicoTCP     | Réutilisation du portage C# existant |
| libslirp    | Alternative pour le NAT              |
| lwIP        | Autre pile TCP/IP envisageable       |
| Ethernet    | Communication par trames             |
| PPP         | Modems Dreamcast et autres           |
| SLIP        | Communications série anciennes       |
| IPv4 / IPv6 | Réseau IP                            |
| TCP / UDP   | Transport                            |
| DHCP        | Attribution automatique              |
| DNS         | Résolution des noms                  |
| ARP         | Résolution des adresses MAC          |
| ICMP        | Ping et diagnostic                   |
| IPX/SPX     | Anciens réseaux et jeux PC           |
| NetBEUI     | Anciens réseaux Windows              |
| AppleTalk   | Anciens Macintosh                    |

Le switch doit rester indépendant des protocoles transportés. Il ne doit pas se limiter à TCP/IP.

## **5. Connexion au réseau physique sans Npcap**

| Système | Solution envisageable                          |
| ------- | ---------------------------------------------- |
| Windows | TAP-Windows + pont Ethernet                    |
| Windows | Hyper-V Virtual Switch, raccordement à étudier |
| Linux   | TAP + Linux Bridge                             |
| macOS   | Backend spécifique à étudier                   |

Hyper-V dispose bien d'un switch Ethernet natif, mais son raccordement direct à une application C# n'est pas garanti sans composant supplémentaire.

[image](https://www.google.com/s2/favicons?domain=https://learn.microsoft.com\&sz=32)

Microsoft Learn+1



Je ne développerais pas de pilote propriétaire avant d'avoir étudié ces solutions.

## **6. Organisation du projet**

```
RetroMediaLab.Network
├── Contracts
├── Interfaces
│   ├── Ethernet
│   ├── PPP
│   └── Serial
├── Switches
├── Routers
├── Protocols
├── Services
│   ├── DHCP
│   ├── DNS
│   └── Nat
├── Backends
│   ├── PicoTcp
│   └── Slirp
├── Platform
│   ├── Windows
│   ├── Linux
│   └── MacOS
├── Tunnels
└── Configuration
```

## **7. Configuration dans RML**

### **Configuration réseau**

Maquette fonctionnelle des réglages envisagésSwitch réseauSwitch principal

Mode de connexion

Déconnecté

Switch interne

NAT

Bridge Ethernet

Tunnel distant

Interface réseau hôteSélection automatique

Adresse MAC de la machine

Configuration IPv4

DHCP du routeur physique

IPv4 statique

## **8. Multijoueur**

Le moteur devra permettre :

- Dreamcast émulée contre Dreamcast physique.
- SegaEmu contre Flycast.
- Plusieurs instances du même émulateur.
- Plusieurs émulateurs différents sur le même réseau.
- Jeux LAN et serveurs Internet communautaires.
- Hébergement de serveurs sur des ordinateurs émulés.
- Découverte des machines par broadcast et multicast.
- Connexion et déconnexion des interfaces à chaud.

La compatibilité dépendra évidemment des protocoles utilisés par chaque jeu.

**Je commencerais par extraire PicoTCP de Sega, créer les contrats réseau communs et développer le switch Ethernet.** Ensuite, j'intégrerais le NAT existant et le Bridge.

Ainsi, le réseau deviendrait une fonctionnalité native de RML, au même titre que l'audio, la vidéo, les périphériques et le stockage.

## Switch commun

![Switch Ethernet commun à plusieurs émulateurs](moteur-reseau-commun/switch-commun.svg)

![Réseau isolé, NAT et pont vers le réseau physique](moteur-reseau-commun/modes-reseau.svg)

## Identité et raccordement des machines

| Machine émulée | Adresse MAC | Adresse IPv4 |
| --- | --- | --- |
| Dreamcast 1 | 02:00:00:00:00:01 | 192.168.100.10 |
| Dreamcast 2 | 02:00:00:00:00:02 | 192.168.100.11 |
| PlayStation 2 | 02:00:00:00:00:03 | 192.168.100.12 |
| PC Windows 98 | 02:00:00:00:00:04 | 192.168.100.13 |
| Amiga | 02:00:00:00:00:05 | 192.168.100.14 |

Chaque machine peut avoir plusieurs interfaces. Chaque interface a une MAC unique et persistante, saisie ou générée aléatoirement puis enregistrée dans le fichier de configuration. Le moteur gère plusieurs switches et sous-réseaux indépendants, les réservations DHCP, les IPv4 statiques, une passerelle Internet facultative et le raccordement à chaud. En mode pont, l’IPv4 vient du routeur DHCP ou se configure avec le masque et la passerelle.

## Redirections entrantes en mode NAT

| Machine | Port du PC hôte | Port de la machine émulée | Protocole |
| --- | --- | --- | --- |
| Dreamcast 1 | 20001 | 20001 | UDP |
| Dreamcast 2 | 20002 | 20001 | UDP |
| Windows 98 | 8080 | 80 | TCP |
| Amiga | 8081 | 80 | TCP |

Chaque machine peut définir manuellement des ports individuels ou des plages, en TCP, en UDP ou avec les deux protocoles. Des profils peuvent être prédéfinis par jeu ou par machine. Le client distant vise l’IP du PC hôte et le port publié. Les ports hôtes ne doivent pas entrer en conflit. Une redirection sur le routeur peut aussi être nécessaire depuis Internet.

## Backends optionnels

| Mode réseau | Technologie | Pilote externe |
| --- | --- | --- |
| Réseau interne | Switch RML | Non |
| NAT | PicoTCP / libslirp | Non |
| NAT avec redirection de ports | PicoTCP / libslirp | Non |
| Pont Ethernet Windows | TAP-Windows6 d’OpenVPN et pont Windows | Oui |
| Pont Ethernet Linux | TAP natif et Linux Bridge | Non, mécanisme du système |
| Tunnel réseau distant | UDP / TCP | Non |

Le choix retenu pour Windows est TAP-Windows6 d’OpenVPN, avec un pont Windows. PicoTCP et libslirp restent les backends NAT, et le switch Ethernet commun reste en C#. Le mode réseau se choisit indépendamment de l’émulateur. Les backends restent interchangeables derrière des contrats communs.

Le passage de plusieurs adresses MAC derrière la même interface TAP et l’attribution d’un bail par le routeur physique restent à valider sur Ethernet et sur Wi-Fi. [Projet TAP-Windows6](https://github.com/OpenVPN/tap-windows6) · [Versions](https://github.com/OpenVPN/tap-windows6/releases)

### Adresses attribuées par la box en mode pont

Avec TAP-Windows6 relié à la carte Ethernet physique par le pont Windows, le serveur DHCP utilisé est celui de la box. Les équipements du LAN accèdent aux machines émulées via leur propre adresse, sans redirection de ports sur le PC hôte.

| Équipement | Exemple d’IPv4 attribuée par la box |
| --- | --- |
| PC hôte | 192.168.1.20 |
| Dreamcast émulée | 192.168.1.21 |
| Amiga émulé | 192.168.1.22 |
| Windows 98 émulé | 192.168.1.23 |

### Pilote TAP et raccordement

| Composant | Windows | Linux |
| --- | --- | --- |
| Pilote TAP | TAP-Windows6, fichiers `.sys`, `.inf` et `.cat` | Intégré au noyau |
| Interface de communication | API Windows | `/dev/net/tun` |
| Code de communication RML | C# | C# |
| Installation supplémentaire | Installation système avec droits administrateur | Généralement aucune |

La distribution du pilote TAP-Windows6 avec RML est envisagée sous réserve de respecter les licences applicables. La topologie demandée utilise une seule interface TAP pour le switch RML. Chaque machine conserve sa MAC et reçoit sa propre IP de la box, sans redirection de ports sur le PC hôte. Le fonctionnement réel de plusieurs MAC sur Windows 11, en particulier via Wi-Fi, reste à valider.

![Pont TAP-Windows6 et DHCP de la box](moteur-reseau-commun/pont-tap-windows.svg)

## Réglages disponibles dans SegaEmu

Dans l’onglet **Réseau** de la Dreamcast, activer l’émulation du BBA pour utiliser ces modes. La MAC de l’interface est enregistrée dans la configuration de la machine.

| Mode | Réglages utilisés |
| --- | --- |
| Automatique | Reprend le comportement des configurations existantes. |
| Désactivé | L’interface est déconnectée. |
| Connexion interne | Nom du switch et, si souhaité, serveur DHCP interne. |
| NAT | Nom du switch, passerelle IPv4/CIDR, DHCP interne facultatif et redirections TCP/UDP. |
| Pont réseau | Nom du switch, adaptateur TAP et choix DHCP ou IPv4 statique pour le BBA. |
| TCP | Nom du switch et une adresse de pair sortante ou une adresse d’écoute, au format `IP:port`. |
| UDP | Nom du switch, adresse locale et adresse du pair au format `IP:port`. Les adresses locale et distante sont inversées dans la configuration du pair. |

Pour le DHCP interne, renseigner l’adresse du serveur avec son préfixe CIDR et les bornes de la plage dynamique. Le DNS est facultatif. Les réservations s’écrivent sur des lignes distinctes, par exemple `02:00:00:00:00:01 192.168.100.10`.

En mode **Pont réseau**, activer **DHCP** pour demander au logiciel Dreamcast d’utiliser le serveur DHCP du LAN. Pour l’adressage statique, désactiver **DHCP**, saisir une adresse comme `192.168.1.50/24` et renseigner la passerelle si nécessaire. Si DHCP est désactivé et que les champs d’adresse et de passerelle sont vides, SegaEmu conserve la configuration BBA de la flash. Le test Release a confirmé la persistance des modes DHCP et statique dans la flash. L’attribution d’un bail par le routeur reste à tester avec une interface TAP raccordée au LAN.

Les règles NAT se saisissent sous la forme `protocole ports_hôte IPv4_invitée ports_invités`. Une ligne `[identifiant-du-jeu]` ouvre un profil spécifique. Les règles placées avant la première section s’appliquent au BIOS et aux jeux sans profil correspondant.

```text
TCP 8080 192.168.100.10 80
[MK-5100050]
UDP 20000-20003 192.168.100.10 20000-20003
```

Les essais Release ont confirmé l’attribution d’une réservation DHCP, la libération des ports NAT par interface, la transmission UDP et le changement de profil à l’insertion et à l’éjection de Sonic Adventure Europe. Deux sessions Dreamcast locales ont échangé des trames de test par tunnel TCP. Pour le tunnel UDP, deux switches ont échangé des trames dans les deux sens et une session Dreamcast a échangé avec un pair local, puis libéré son port à l’arrêt. Les essais sur pont physique et avec le DHCP du routeur restent à réaliser.
