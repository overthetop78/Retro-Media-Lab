# Nettoyage des fichiers Dreamcast

Procédure : `docs/directives/nettoyage-de-fichier.md`.

Référence de comparaison HLE : [Flycast — gdrom_hle.cpp](https://raw.githubusercontent.com/flyinghead/flycast/master/core/reios/gdrom_hle.cpp).
Exemple 
``` 
## Nom du fichier
### Bloc 
- **question** : réponse + corrections effectuées
...
```

il est inutile de répondre à toutes les questions si :
- le fichier a été reconnu inutile et esdt supprimé 
- le fichier est correct et ne nécessite aucune correction
- les questions ne sont pas pertinentes pour le fichier traité
- la réponse a la question confirme que tout est correct et ne nécessite aucune correction (pas besoin de l'écrire)

Il faut simplement mettre les réponses qui indique des modifications ou des corrections effectuées, ou des remarques importantes sur le fichier.
Il ne faut pas remplir le fichier inutilement. Il ne faut pas écrire des taches. Les questions sont en elles-memes les tachesà effectuer. Il faut simplement répondre aux questions et indiquer les corrections effectuées. Il ne faut pas écrire de taches à effectuer dans le rapport.


## DcNet.Service.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Le mode Ethernet de `SendBuffer` était fixé par son constructeur puis retransmis à chacun des trois appels `Post`. Ce paramètre redondant est retiré ; émission, capture et préfixage utilisent désormais tous le mode du buffer.

### Bloc 3 — Découpage et nommage

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Les identifiants de jeux et le symbole Wireshark étaient classés parmi les messages. Ils appartiennent maintenant aux constantes privées DcNet, avec les tailles de buffers, la signature de connexion et les valeurs du protocole Ethernet/IPv4/UDP/DHCP. Les valeurs sont conservées ; les imports devenus inutiles sont retirés.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Non. Le callback de traduction SH-4 n’a aucun fournisseur dans les sources. Les douze messages DcNet utilisent maintenant les ressources communes du module, complétées dans les 30 catalogues par le script Argos existant. Les messages de découverte fragmentés ont été remplacés par des phrases complètes avec paramètres.

### Bloc 6 — Boucles et progression

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : La détection DHCP utilisait des positions UDP fixes et parcourait incorrectement les options de remplissage ou tronquées. `IsDhcpRelease` tient maintenant compte de la taille réelle de l’en-tête IPv4, des longueurs IPv4 et UDP, du cookie DHCP, des options PAD et END et de la longueur de chaque option. Les fragments ne sont pas interprétés comme des messages DHCP complets. La déconnexion exige une option de type de message valide. Les réponses de ping de découverte vérifient également leur signature de protocole avant de modifier le compteur et le temps de réponse.


### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : La réception modem alimentait une file sans limite, y compris pendant une pause de la machine. Elle utilise maintenant un `Channel` borné à la taille de trame PPP déjà employée. Seule la tâche réseau attend lorsque la file est pleine ; `ReadModem` reste non bloquant. Les écritures en attente utilisent le token de connexion, annulé à l’arrêt. L’ordre des octets est conservé.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Les rejets du buffer d’émission n’étaient signalés qu’en Debug. Ils utilisent maintenant `TraceWarning`, également présent en Release. La politique de rejet d’émission existante n’est pas changée.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Après une fin naturelle de connexion, `_worker` restait renseigné et empêchait toute reconnexion. `StartThread` vérifie maintenant si la tâche est terminée, observe son résultat et libère son `CancellationTokenSource` dans un `finally` avant de créer la connexion suivante. Une tâche encore active est conservée.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Le jeton d’annulation était créé avant la préparation et le lancement du worker, sans nettoyage si ces opérations échouaient. Il est maintenant créé après la préparation et libéré dans un `finally` si le lancement échoue.

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Si réception et émission échouaient ensemble, l’exception de la seconde tâche pouvait remplacer celle de la première dans le `finally`. L’erreur initiale est maintenant conservée et l’erreur secondaire journalisée. Les erreurs de lecture et les tailles de trames invalides utilisent également `TraceWarning` pour rester visibles en Release.

Remarque : corrections examinées dans les sources ; aucun test ni compilation exécuté.
## Dreamcast.Audio.Output.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Après retrait du catalogue arcade, `MuteAudio` n’avait plus de producteur autre que des remises à `false`. Sa condition par échantillon, l’objet de configuration vide après suppression et les remises à zéro sont retirés. Le callback et la propriété SH-4, qui n’avaient eux-mêmes aucun lecteur, sont également supprimés. L’appel de la fixture AICA est actualisé sans exécuter de test. Le callback SH-4 d’avance rapide, également sans lecteur, est retiré. Le mode avance rapide de la machine reste traité par la sortie audio et le module graphique.

### Bloc 3 — Découpage et nommage

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : `FramesPerBlock` est déplacé dans `Audio/Constants/Dreamcast.Audio.Output.Constants.cs`. Sa valeur reste 512 ; la taille du tampon et la granularité de livraison ne changent pas.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : L’erreur de nombre d’échantillons en attente était écrite en anglais dans le fichier. Elle utilise maintenant `ExceptionText` et la clé `DreamcastAudioInvalidPendingSampleCount`, traduite dans les 30 catalogues avec Argos.

### Bloc 14 — Synchronisation et propriété

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Dans le raccordement ManagedCore, `VblankPacing` est toujours activé. `RenderVblankBudget()` attend le producteur avant la lecture des échantillons collectés. Aucun verrou supplémentaire ajouté au collecteur.
### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Dans la route VMU, une erreur de fermeture du fichier était ignorée sans diagnostic. Elle est maintenant journalisée avec le port et le message d’erreur. Les messages d’erreur d’écriture et d’initialisation d’une VMU vide sont également raccordés aux ressources et traduits dans les 30 catalogues. La politique de fermeture et les nettoyages en `finally` sont conservés.

## Dreamcast.Content.Lifecycle.cs

### Bloc 3 — Découpage et nommage

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les messages de chargement, de BIOS absent et de firmware HLE utilisaient des textes anglais ou le callback de traduction non raccordé. `Dreamcast.Content.Load.cs` utilise maintenant les ressources communes, complétées dans les 30 catalogues avec Argos. Le refus du média réutilise `ErrorMessages.MediaRefused()`.

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Dans `Dreamcast.Content.Unload.cs`, une erreur de nettoyage pouvait remplacer une erreur précédente à travers les `finally` imbriqués. Le déchargement réutilise maintenant le mécanisme `Release` de la machine : toutes les libérations restent dans le `finally` et les erreurs sont conservées ensemble. L’ordre de nettoyage est maintenu ; la remise à zéro du mode par jeu est également tentée si la remise à zéro des options échoue.
## Dreamcast.Emulator.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : La board Dreamcast créait et sauvegardait les identifiants série Naomi alors que le chemin GPIO Dreamcast ne les consulte jamais. Cet état, son initialisation par la cartographie et son contenu de sauvegarde sont retirés de Dreamcast. Les callbacks SH-4 correspondants acceptent explicitement l’absence de raccordement ; une utilisation arcade sans fournisseur lève une erreur au lieu de renvoyer une valeur fictive. Sources : `Sh4.Bus.State.Controller.cs` et la référence Flycast `core/hw/sh4/modules/bsc.cpp`.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Le fichier qui possède et assemble les composants est renommé `Dreamcast.Board.cs`. Le type `DreamcastEmulator` et les appels existants sont conservés.

### Bloc 17 — Cycle de vie et ressources

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : `GdRomHle.Term()` interrompait les terminaisons suivantes s’il levait une exception. Cet appel passe maintenant par `Release`, comme les autres terminaisons, pour conserver l’erreur et poursuivre les libérations audio et mémoire.
## Dreamcast.State.Serializer.Contracts.cs

### Bloc 2 — Utilité réelle

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Suppression de l’énumération Flycast V16 à V67, de l’enveloppe RetroArch et des branches historiques dans les routes AICA, Holly/PowerVR2, SH-4, GD-ROM, BBA/RTL8139 et Maple/JVS. Les composants lisent maintenant les champs écrits par leurs méthodes de sauvegarde actuelles. Retrait du callback `LegacyStatePadding`, du bip global de compatibilité jamais activé et des blocs de remplissage arcade. Les appels dans les tests existants sont actualisés ; seuls les cas exclusivement liés aux formats supprimés sont retirés. Aucun test ni compilation exécuté.

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Le fichier Contracts mélangeait services, tampon et exception. Il est supprimé. Lecteur, écrivain, base et tampon sont rangés dans `State/Services`, l’exception dans `State/Exceptions`. Les méthodes génériques et paramètres privés sans appelant sont retirés. La validation de taille RAM et les contrôles de bornes restent présents.
## Dreamcast.Switch.Transport.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé de la racine Dreamcast vers `Network/Dreamcast.Switch.Transport.cs`. Les imports SH-4 et BBA inutilisés sont retirés. Le transport conserve son contrat réseau et ses appelants existants.
## Dreamcast.Thread.Runner.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans `Scheduling/Dreamcast.Thread.Runner.cs`, avec les autres services d’exécution. Le type et ses appels sont conservés ; ce service met des actions en file et ne crée pas de thread.
## Dreamcast.Video.Output.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Tous les moteurs de `PvrFrameBackend` sont couverts par la lecture XRGB de `PvrFrameOutput`. Le champ `_directXrgb`, toujours vrai après initialisation, le tampon RGB et sa conversion abandonnée sont retirés. Les deux appels utilisent directement `ReadVideoFrame`. Aucun gain FPS revendiqué.

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans `Video/Dreamcast.Video.Output.cs`. Les appels de ManagedCore et le contrat public de Holly restent inchangés.
## Dreamcast.Vmu.Image.cs

### Bloc 1 — Responsabilité et emplacement

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Ce modèle de mémoire initiale n’a qu’un appelant, l’initialisation VMU. Il est déplacé avec la VMU : service `Hardware/Maple/Devices/VMU/Services/Maple.Vmu.Image.cs`, données compressées dans `Constants/Maple.Vmu.Image.Data.cs`. Le type devient `MapleVmuImage` et son appelant est actualisé.

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Les erreurs de décompression étaient avalées puis remplacées par une vérification fatale du SH-4. Le service utilise maintenant `ReadExactly`, conserve les exceptions de lecture et rejette une taille excessive avec un diagnostic traduit dans les 30 catalogues. La dépendance au CPU est retirée.
## Dreamcast.Windows.Video.Surface.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans `Video/Windows/Dreamcast.Windows.Video.Surface.cs`, avec la sortie vidéo qui possède cette surface.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les trois erreurs d’acquisition du contexte et d’initialisation WGL utilisent maintenant les ressources communes, traduites dans les 30 catalogues avec Argos. Le nettoyage existant dans les `finally` est conservé.
## Hks0100.Touch.Screen.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans `Hardware/Serial/Hks0100.Touch.Screen.cs`, près du raccordement `Dreamcast.Serial.Peripherals.cs`. La board conserve la création et le raccordement au contrat série du SH-4 ; le protocole et les appels restent inchangés.

## Dreamcast.Execution.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans `Scheduling/Dreamcast.Execution.cs`, avec le contrôle d’exécution et les workers. Aucun changement de boucle ni de sélection du moteur dans ce déplacement.

## Dreamcast.State.Serializer.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans `State/Services/Dreamcast.State.Serializer.cs`, avec le lecteur, l’écrivain, la capture et la restauration. Le retrait des routes Flycast est décrit au bloc 2 de `Dreamcast.State.Serializer.Contracts.cs`.
## Dreamcast.Game.Patch.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Ses appelants contenaient un catalogue et une branche arcade sans consommateur dans cette board exclusivement Dreamcast. Ils sont retirés de `Dreamcast.Game.Patches.cs` et `Dreamcast.Game.Patch.Apply.cs`. L’ordre d’application des corrections Dreamcast est conservé.
### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : `Reason` n’avait aucun consommateur. Les champs `Region` et `MuteAudio` ne servaient qu’au catalogue arcade retiré au bloc 1. Ces trois champs et les traitements correspondants sont supprimés du contrat et de son application.

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : L’identifiant du jeu utilisant l’écran tactile est retiré du dictionnaire et placé dans `Compatibility/Constants/Dreamcast.Game.Patch.Constants.cs`. Le raccordement série utilise cette constante dédiée.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les quatorze messages du catalogue, le diagnostic d’identifiant de jeu et les sept messages de région étaient en anglais. Le contrat porte maintenant une clé de ressource (`TraceMessageKey`), résolue lors du log par `ExceptionText`. Les 22 messages sont présents dans les 30 catalogues après traduction avec le script Argos existant. `Dreamcast.Content.Configuration.cs` réutilise également la clé VGA du catalogue. Les réglages appliqués restent inchangés.

### Bloc 5 — Méthodes et traitements

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : La sélection BIOS effectuait `ContainsKey` puis `TryGetValue` sur le même catalogue et le même identifiant. `ApplyGamePatches` retourne maintenant la présence de l’entrée après sa recherche unique. Le choix BIOS réel, MIL CD puis HLE conserve son ordre et ses conditions. Aucun gain FPS revendiqué.

## Dreamcast.Configuration.Constants.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : `WidescreenCheatStretching` n’avait aucun lecteur dans les sources ni les tests. Cette constante sans consommateur est supprimée.

## Dreamcast.Options.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : `GDB` et `GDBWaitForConnection` n’avaient aucun lecteur. `WidescreenGameHacks` ne recevait que des écritures sans aucun consommateur. Ces trois options et leurs callbacks de remise à zéro sont retirés. Les deux entrées du catalogue exclusivement destinées à cette dernière option, son champ dans le contrat et le filtre de quatrième disque devenu sans effet sont également supprimés. Le débogueur SH-4 n’est pas modifié.

## Dreamcast.Audio.Clock.Constants.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : `AicaTick` n’avait aucun lecteur. Cette constante est retirée ; les 4 535 cycles par échantillon et les lots de 16 sont conservés.

## Dreamcast.Network.Diagnostics.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Ce fichier résout les ressources réseau à l’exécution et ne définit pas de constantes. Il est déplacé de `Constants` vers `Network`, avec ses consommateurs. Le type et le namespace sont conservés ; l’indentation des membres est harmonisée.

## Dreamcast.Media.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Les deux retours anticipés arcade sont inaccessibles sur cette board, dont `ConfigurePlatform` fixe toujours le modèle Dreamcast. Ils sont retirés des commandes d’insertion et d’éjection.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Le fichier contient uniquement le contrôle du lecteur et ses changements de disque. Il est renommé `Content/Dreamcast.Disc.Control.cs`. Les méthodes et leurs appelants sont conservés.

## Dreamcast.Events.cs

### Bloc 5 — Méthodes et traitements

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : `Listen`, `Unlisten` et `Broadcast` ne faisaient que transmettre leurs arguments à trois méthodes privées. Les corps sont réunis dans les points d’entrée existants ; les relais sont supprimés. La déduplication des abonnements et l’ordre réaction machine puis callbacks sont conservés. Aucun gain mesuré annoncé.

## IBba.Host.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Le raccordement Dreamcast proposait encore un choix Atomiswave par `IsSupported`. Cette propriété et son test sont retirés ; le BBA reste activé par l’option `Enabled` de la board. La fixture existante suit le contrat, sans exécution de test.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : `IBbaHost` était public alors que son adaptateur, son consommateur et le montage BBA sont internes au module. Le contrat devient interne. Les échanges GAPS/RTL8139 continuent de passer par le raccordement de la machine.

## Bba.Context.cs

### Bloc 3 — Découpage et nommage

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : La taille d’adresse Ethernet utilisée par la restauration, la réception et la configuration MAC est réunie dans `EthernetAddressLength`, sans changer sa valeur de six octets.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les erreurs de taille de file et de trame BBA sont raccordées aux ressources communes et traduites dans les 30 catalogues avec Argos. La validation MAC réutilise le diagnostic unicast existant.

## Bba.Control.cs

### Bloc 3 — Découpage et nommage

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : L’adresse MAC initiale est déplacée dans `Bba.Constants.cs` comme vue en lecture seule. Les six octets et la priorité à l’adresse configurée sont conservés. Le RTL8139 conserve sa propre copie de configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Les `finally` imbriqués de l’arrêt BBA pouvaient remplacer l’erreur d’arrêt réseau par une erreur de libération. Les erreurs d’arrêt, de destruction du RTL8139 et de retrait du timer sont maintenant conservées ensemble et relancées après les nettoyages. Les libérations restent dans les `finally` ; les buffers sont vidés même si une étape échoue.

## Bba.Timing.cs

### Bloc 6 — Boucles et progression

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : La boucle n’avait pas de borne de travail propre : un producteur réseau pouvait remplir les places libérées pendant la livraison et prolonger le rappel. Chaque passage traite désormais au plus `RxQueueMax` trames, soit la capacité de file existante de 64. `CanReceive`, la génération, l’ordre FIFO et le drapeau des trames restantes sont conservés. Le délai de rappel n’est pas changé ; aucune mesure de gain n’est revendiquée.

## Dreamcast.Firmware.Flash.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Ce fichier contient la validation des zones programmables et les traitements de lecture/écriture des paramètres firmware. Il est déplacé de `Hardware/Firmware/Contracts` vers `Hardware/Firmware/Services`. Le type, le namespace et les raccordements restent inchangés.

## Dreamcast.Flash.Contracts.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Il mélangeait six structures binaires, les services mémoire et la logique de la flash. Les structures restent dans `Contracts`. Les services mémoire et leurs opérations de fichier sont réunis dans `Services/Dreamcast.Memory.cs` ; le noyau flash est déplacé dans `Services/Dreamcast.Flash.Core.cs`, aux côtés de ses opérations existantes. Les types et algorithmes sont conservés.

### Bloc 3 — Découpage et nommage

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : L’énumération privée `FlashState` est isolée dans `Enums/Dreamcast.Flash.State.cs`, avec ses valeurs dans le même ordre. Les déclarations restent internes au firmware Dreamcast.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Les constantes de partitionnement et les deux valeurs de méthode réseau sont placées dans `Constants/Dreamcast.Flash.Constants.cs`.

## Dreamcast.Memory.cs

### Bloc 2 — Utilité réelle

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : `DreamcastSramChip` n’avait aucun consommateur et est supprimé. L’overload `Load(ReadOnlySpan<byte>)`, également sans appelant, est retiré.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : `LoadFilename` n’était jamais lu. Le préfixe `WriteProtectSize` valait toujours zéro dans la seule construction flash existante. Le champ, les paramètres et les tests associés sont retirés. Les buffers chargés, sauvegardés et restaurés restent les mêmes ; les protections de la partition usine sont conservées.

### Bloc 3 — Découpage et nommage

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les quatorze diagnostics de stockage, sélection, programmation et validation flash sont raccordés aux ressources communes et traduits dans les 30 catalogues avec Argos. Le numéro de partition invalide provoque une exception du module au lieu de passer par le diagnostic fatal du CPU SH-4.

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Le message de sauvegarde réussie était écrit même après un échec. La méthode de fichier retourne maintenant un booléen ; le succès n’est journalisé qu’après écriture et fermeture réussies. Les erreurs d’ouverture, d’écriture ou de fermeture sont journalisées comme échecs. Le fichier reste libéré par le `finally` produit par `using`.

## Dreamcast.Nv.Memory.Contracts.cs

### Bloc 5 — Méthodes et traitements

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les prototypes `partial` répétaient les signatures des implémentations mémoire et flash. Les services mémoire réunis dans un même fichier portent maintenant leurs méthodes directement ; les méthodes flash et NvMemory n’ont plus de prototype dupliqué. Le contrat NvMemory conserve seulement ses types de raccordement et de configuration. Les signatures effectives des appels sont inchangées ; aucun gain d’exécution n’est revendiqué.

## Dreamcast.Reios.cs

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : La réinstallation du firmware HLE conservait `_bootSectors` du chargement précédent. Le démarrage ELF ne réécrit pas ce compteur, alors que `SysMisc` l’utilise pour calculer l’adresse DMA GD-ROM. `Reset` le remet maintenant à zéro ; un chargement de disque ou une restauration rétablit ensuite sa valeur propre. Aucun test exécuté.

## Dreamcast.GdRom.Hle.Syscalls.cs

### Bloc 3 — Découpage et nommage

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : La lecture des paramètres réutilise `CommandWordCount`, comme les tableaux du contexte, au lieu de répéter la borne littérale quatre. La quantité lue et les adresses restent identiques.

## Dreamcast.Nv.Memory.cs

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : La tentative de BIOS natif chargeait et préparait la flash ; en cas d’échec, `LoadHle` recommençait le même chargement et les mêmes réglages. `LoadFiles(useHleOnFailure: true)` réinstalle maintenant le firmware HLE avec la flash déjà préparée. La route de chargement distingue ce cas du choix HLE explicite. Les autres appels gardent le comportement natif seul par défaut ; les diagnostics sont conservés. Une préparation flash au lieu de deux dans cette branche, sans mesure de durée ni gain FPS annoncé.

## GdRom.Constants.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Sept constantes privées n’avaient aucun lecteur : `PioEvenByteMask`, `GD_RETRY`, `GD_ERROR` et les quatre adresses `GD_IMPEDHI*_Read`. Elles sont supprimées. Les imports inutilisés des deux fichiers de constantes ATA et GD-ROM sont retirés. Aucun traitement exécuté ni adresse de routage n’est supprimé par ce nettoyage.

## GdRom.Diagnostics.cs

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Les quatre vues de données du lecteur (`DriveInformation`, `SystemVersion`, `SystemDate`, `MediaCatalogNumber`) sont déplacées dans `GdRom.Responses.cs`, avec les réponses matérielles. Les octets sont conservés. Le résolveur de messages est déplacé de `Constants` vers `Services`.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Onze alias qui répétaient les noms de commandes sont remplacés par `nameof` sur les constantes concernées. Le log fréquent de STATUS conserve une forme technique registre/valeur/IRQ dans les constantes, sans recherche de traduction par lecture.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les 43 messages en langue naturelle utilisent les ressources communes, résolues dans la langue courante. Ils sont présents dans les 30 catalogues après traduction avec Argos ; leurs paramètres de formatage sont conservés. Les données renvoyées au matériel ne sont pas traduites. Aucun test ni compilation exécuté.

## GdRom.Packet.Command.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** La structure `SpiCommandInfo` n’avait aucun consommateur dans les sources ni les tests. Elle est supprimée avec les imports inutilisés ; la structure `PacketCommand` utilisée par le lecteur est conservée.

## GdRom.State.cs

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Une erreur d’initialisation de Holly peut appeler `G1.Terminate()` puis `RegTerm()` avant `RegInit()`. L’identifiant du lecteur valait alors zéro sans lui appartenir. Il est initialisé à `-1` ; `RegTerm()` ignore l’absence d’enregistrement et abandonne sa référence avant la désinscription. Aucun changement du contexte binaire.

## GdRom.Spi.Mode.cs

### Bloc 6 — Boucles et progression

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** `10u - offset` débordait lorsque l’offset dépassait la zone modifiable de dix octets. La commande est maintenant rejetée avant cette soustraction par le traitement SPI d’erreur existant. La limite est nommée dans les constantes.

## GdRom.Spi.Read.cs

### Bloc 6 — Boucles et progression

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Une lecture de zéro secteur atteignait le remplissage DMA, dont la précondition exige au moins un secteur. Elle termine maintenant la commande sans transfert, en vidant les tampons PIO/DMA précédents. Les lectures non vides conservent leur chemin.

## GdRom.Context.Restore.cs

### Bloc 18 — Erreurs et diagnostics

- **Les validations nécessaires sont-elles placées au bon niveau ?** L’index du paquet restauré pouvait dépasser son tableau fixe, puis servir à une écriture par pointeur. La restauration rejette maintenant cet index, y compris un paquet déjà plein encore déclaré en attente. Elle vérifie aussi les bornes de la zone `SET MODE` lorsqu’un transfert correspondant est restauré. Réutilisation du diagnostic traduit existant ; aucune modification du format binaire.

## Dreamcast.Holly.Bindings.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Retrait du choix Naomi 2 : le raccordement Dreamcast indique directement l’absence de banque secondaire d’interruptions. Le contrat générique de Holly reste inchangé.

### Bloc 17 — Cycle de vie et ressources

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Une exception pendant l’arrêt du BBA empêchait celui du modem. L’arrêt du modem est maintenant garanti dans `finally` ; la première erreur conserve sa pile et deux erreurs sont regroupées sans en masquer une.

## Dreamcast.Memory.Areas.cs

### Bloc 2 — Utilité réelle

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Suppression de `InitializeArea3Map()` vide et de son appel, ainsi que de `MapArea6()` vide et sans appelant. Le mapping RAM effectif reste dans `MapArea3()`.

### Bloc 3 — Découpage et nommage

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Les deux diagnostics d’accès au périphérique externe utilisent désormais les ressources communes traduites.

## Dreamcast.Memory.Area0.cs

### Bloc 3 — Découpage et nommage

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Les cinq diagnostics d’accès non assigné ou de tentative d’écriture ROM ne contiennent plus de texte anglais dans les méthodes ; ils passent par les ressources communes.

## Dreamcast.Memory.Mappings.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Le mapping Dreamcast gérait encore la RAM ELAN Naomi 2 alors que `ConfigurePlatform()` désactive explicitement la géométrie correspondante. Suppression de cette allocation, de son mapping, de sa surveillance et de la réservation supplémentaire de 32 Mio ; la fenêtre `0x0A000000–0x0BFFFFFF` reste non assignée. L’allocation de pages devenue sans consommateur est supprimée. Aucun gain FPS annoncé.

### Bloc 3 — Découpage et nommage

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Les constantes de réservation rejoignent le fichier existant `Constants/Dreamcast.Memory.Constants.cs`, renommé depuis `Dreamcast.Memory.Code.Constants.cs` pour refléter son contenu.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Les deux diagnostics de pointeurs/régions rejoignent les ressources communes. Les neuf messages mémoire ajoutés sont traduits par Argos dans les trente catalogues. Les paramètres de formatage sont conservés. Aucun test ni compilation exécuté.

## Dreamcast.Memory.Watch.cs

### Bloc 1 — Responsabilité et emplacement

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Retrait du surveillant ELAN et de la branche Naomi 2 ; seules les mémoires présentes sur Dreamcast restent surveillées.

### Bloc 3 — Découpage et nommage

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les méthodes du surveillant AICA et ses champs rejoignent ce fichier ; suppression des déclarations `partial` intermédiaires et de `Dreamcast.Memory.Watch.Regions.cs` devenu redondant. La propriété `PageSize` sans lecteur est retirée.

## Dreamcast.Modem.Context.cs

### Bloc 3 — Découpage et nommage

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** L’erreur de version du contexte et le diagnostic d’accès DSP non représenté utilisent deux ressources traduites dans les trente catalogues avec Argos. Le texte brut est retiré des constantes et le raccordement du log reste dans `Dreamcast.Modem.Host.cs`.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Une restauration déconnectée ne fermait pas un transport actuellement connecté. Réutilisation de `SetLineState()` pour appliquer les deux états restaurés, après restauration de la puce et des protocoles. Le format binaire reste identique.

## Dreamcast.Network.cs

### Bloc 3 — Découpage et nommage

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Le diagnostic d’état réseau restant utilise une ressource commune traduite par Argos dans les trente catalogues.

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les `finally` de libération garantissaient les tentatives de nettoyage mais pouvaient masquer la première erreur. `Release()` conserve maintenant les erreurs de chaque nettoyage, dans l’ordre existant, et les regroupe en cas d’échecs multiples. Les références aux services, tunnel et transport restent retirées même après erreur.

## Dreamcast.Video.Scheduling.cs

### Bloc 18 — Erreurs et diagnostics

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** L’erreur de rendu pouvait être remplacée par une erreur d’annulation ou d’arrêt du worker. Le traitement conserve maintenant les erreurs du rendu, de l’annulation, de l’attente et de l’arrêt. L’attente du worker reste garantie dans `finally`. Aucun callback ajouté au parcours normal.

## Dreamcast.Host.Storage.cs

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** L’ouverture VMU utilisait `Open`, puis `Create` après toute erreur d’E/S : ce second mode pouvait tronquer un fichier existant. Une seule ouverture `OpenOrCreate` conserve maintenant son contenu. La migration depuis l’ancien chemin reste déclenchée pour une destination vide après lecture complète. Le flux est libéré dans `finally` si sa préparation échoue, puis appartient au périphérique VMU après retour réussi.

## GdRom.Cdda.State.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Suppression des vues `B0`, `B1`, `B2`, sans consommateur. `Fad` et la taille explicite de quatre octets sont conservés.

## GdRom.Read.Parameters.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Suppression des vues `CommandCode`, `Block` et `Bytes` non utilisées dans `ReadBlock`. L’octet de paramètres reste à l’offset un et la taille explicite reste douze octets : le paquet et sa sauvegarde ne changent pas.

## GdRom.Cdda.Control.cs

### Bloc 2 — Utilité réelle

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Suppression de `CddaPaused`, propriété sans lecteur dans les sources et les tests concernés.
