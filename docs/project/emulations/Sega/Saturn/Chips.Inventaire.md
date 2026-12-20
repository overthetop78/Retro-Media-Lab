# Saturn — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Deux SH7095 Hitachi ; implémentation actuelle Sh2Core à raccorder derrière l’API Sh7095 | CPU et périphériques internes de chaque SH-2. |
| CPU | Sh7034 — Hitachi SH7034, chemin CD LLE | Cœur SH-1 et périphériques internes, possédés par la même puce. |
| CPU | Mc68000 — Motorola 68000 audio | CPU externe au SCSP, possédé par le montage Saturn. |
| Controller | Scu — Yamaha SCU | DMA, interruptions et DSP programmable intégré. |
| Audio | Scsp — Yamaha YMF292-F / SCSP | Synthèse PCM/FM, DSP audio, timers et interruptions ; aucun 68000 intégré. |
| Controller | Smpc — Hitachi SMPC | Contrôle système, horloge et interfaces périphériques ; implémentation fonctionnelle des commandes. |
| Controller | Ygr019a — Hitachi YGR019A / Sega 315-5873 | Registres OCU, FIFO, transferts, signaux DMA/interruptions et interfaces MPEG propres au YGR. |
| Video | Vdp1 — VDP1 Sega ; référence de révision à préciser | Commandes graphiques, sprites/polygones et framebuffer. |
| Video | Vdp2 — VDP2 Sega ; référence de révision à préciser | Plans vidéo, rotation, fenêtres, composition et palette. |

## Appartenance matérielle

Le DSP SCU appartient au SCU et le DSP SCSP au SCSP. Le 68000 audio est une puce externe possédée et raccordée par la Saturn. Le SH7034 du CD est externe au YGR019A ; les composants de la carte MPEG restent distincts.

## Relecture des appartenances et raccordements

- Le DSP SCSP est interne au SCSP, et le DSP SCU interne au SCU : aucun déplacement de ces DSP vers un CPU autonome.
- `Saturn.Machine.cs` assemble les SH-2, le SH7034, le YGR et le SCU : conserver ce rôle de raccordement dans SegaEmu.

## Intégration du cœur SH-1 dans le SH7034

- Le chemin CD LLE possède une seule instance `ISh7034`, conservée dans `_sh7034`. Le cœur, son état et sa traduction native sont internes sous `SH7034/Modules/SH1/`. Les périphériques sont internes sous `SH7034/Modules/Peripherals/`, avec leur IRQ raccordée au cœur par la puce propriétaire. Les instances `_sh1` et `_sh1Memory` séparées de la machine sont supprimées.
- Les lectures d’instructions passent par la même table de 256 fonctions et les mêmes masques mémoire, fournis dans `Sh7034CpuConnections`. L’API du SH7034 réalise l’exécution, le reset CPU et la lecture des vecteurs de démarrage. L’ordre CPU/DMA/périphériques et le format des états restent ceux du chemin existant. Les deux SH-2 principaux ne sont pas modifiés par cette intégration.
- Les tests de périphériques existants ciblent directement le module interne avec leurs callbacks et assertions conservés. Les anciens dossiers périphériques vides sont supprimés un par un. Reprise des sources uniquement : aucun build, test ou benchmark exécuté.
- Le module SH-1 ne crée pas la table d’opcodes SH-2 de l’ancien cœur combiné. Son entrée d’exécution est fixée au chemin SH-1 existant ; les routines d’attente propres au parcours SH-2 ne sont pas copiées dans le montage final. Le décodage natif porte le nom `Sh1InstructionSet`. Aucun gain temporel n’est revendiqué sans mesure.

## Corrections effectuées

- Les routes de remplissage du cache et de DMA passent par `Sh2ExternalBusConnections`, fourni par la Saturn. Le bus ne conserve plus le bus master ni une instance du CPU slave. La capture DMA et la lecture de priorité de division passent par les signaux et ports publics raccordés par la machine. Le choix de priorité master existant et les plages d’attente sont conservés ; aucune correction fonctionnelle de ces choix n’est revendiquée. Les sources de tests existantes sont adaptées aux signatures ; aucun build ni test exécuté.
- La machine ne raccorde plus séparément le cœur SH-1 aux périphériques du SH7034. Les routes entre ces modules sont créées dans la puce ; seuls les fetchs externes, notifications d’écriture et paramètres d’attente proviennent de la Saturn. Aucun build ni test exécuté.
- Le 68000 audio est retiré du SCSP. Le montage `Saturn.Scsp.Host.Sound.Cpu.cs` possède son instance et son exécution ; `Saturn.Scsp.Host.cs` gère sa fermeture après l’arrêt du traitement audio.
- Le montage utilise l’API publique `Mc68000` et son contrat `M68000MemoryBus`. Le moteur C68k et son adaptateur restent internes à la puce CPU.
- Le SCSP expose ses signaux IRQ/RAM par `RegisterConnections`, et sa fenêtre mémoire par `ScspSoundMemory`. Son DSP reste interne.
- La composition vidéo Titan utilise `ExecutionWorker` et `ManagedExecution` pour les plages de lignes choisies par le réglage machine existant. Les workers sont créés au premier travail ; le nombre demandé et la répartition des lignes restent inchangés. Tous les travaux lancés sont attendus même si l’un échoue, avant de détacher le tampon de sortie. Aucune compilation ni exécution de validation effectuée.
- Les six couches du renderer logiciel utilisent également les workers communs, créés au premier travail d’une couche. Les snapshots vidéo et la sélection des couches restent ceux du montage existant. La fin de rendu attend tous les résultats ; la fermeture libère tous les workers de couches avant le renderer et le compositeur. Aucune compilation ni exécution de validation effectuée.
- Le rendu VDP1 utilise un worker commun créé au premier dessin parallèle demandé. Les copies de RAM, registres et framebuffer restent celles du renderer existant ; le mode mono appelle directement le rendu. La fermeture attend les workers VDP1, de couches et de composition, même après une erreur. Les gains et la fidélité de ce raccordement ne sont pas validés par exécution.
- Les routes SH-2 de registres audio passent par `SaturnScspHost` : les lectures et écritures de registres sont exécutées sur le propriétaire en mode worker. Les accès RAM audio et l’emprunt de RAM par le DMA SCU attendent la fin du travail audio en cours ; les accès directs restent sérialisés par la machine. Aucune compilation ni exécution de validation effectuée.
- `Scsp.ReleaseExecutionResources()` libère le runtime du DSP inactif sur son propriétaire en conservant son état audio. Un refus de fermeture ne détache plus le frontend de la puce. Cette modification des sources n’a pas été compilée ni exécutée.
- Le traitement audio SCSP2 utilise `ExecutionWorker` et `ManagedExecution`. La Saturn fournit les échéances et conserve sa limite d’avance audio ; Common ne calibre pas les cycles. La réinitialisation du SCSP, le démarrage et l’arrêt du 68000 et les écritures SCSP passent par les commandes du propriétaire après synchronisation. La fermeture du travail libère ses runtimes SCSP et 68000 avant la terminaison du worker, puis le thread appelant le rejoint. Le raccordement des sauvegardes/restaurations reste à terminer. Aucune compilation ni exécution de validation effectuée.
- Le découpage aux frontières d’échantillon est piloté par le montage Saturn. Le test d’intégration 68000–SCSP existant est déplacé dans `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Saturn.Sound.Cpu.Tests.cs`, avec ses assertions conservées.
- Aucun test ni build exécuté ; les adaptations au nouveau dynarec et au module multithreading restent une étape distincte.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Deux SH7095 Hitachi ; implémentation actuelle Sh2Core à raccorder derrière l’API Sh7095 | Intérêt potentiel fort | Charge programmable distincte ; prévoir un propriétaire dédié et coordonner RAM partagée, interruptions, DMA et échéances avant exécution simultanée. |
| Sh7034 — Hitachi SH7034, chemin CD LLE | Intérêt potentiel fort | Charge programmable distincte ; prévoir un propriétaire dédié et coordonner RAM partagée, interruptions, DMA et échéances avant exécution simultanée. |
| Mc68000 — Motorola 68000 audio | Intérêt potentiel fort | Charge programmable distincte ; prévoir un propriétaire dédié et coordonner RAM partagée, interruptions, DMA et échéances avant exécution simultanée. |
| Scu — Yamaha SCU | Intérêt potentiel DSP / gros transferts | Le DSP est programmable ; les transferts demandent l’arbitrage des bus et mémoires. Les simples registres d’interruption ne justifient pas un worker. |
| Scsp — Yamaha YMF292-F / SCSP | Intérêt potentiel fort | Synthèse, CPU associé et DSP peuvent former un travail audio conséquent ; commandes horodatées, buffers et interruptions coordonnés par la machine. |
| Smpc — Hitachi SMPC | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Ygr019a — Hitachi YGR019A / Sega 315-5873 | Aucun intérêt identifié pour FIFO / registres seuls | Les échanges DMA suivent le contrôleur CD et les échéances bus ; ne pas créer un rendez-vous de worker par mot FIFO. |
| Vdp1 — VDP1 Sega ; référence de révision à préciser | Intérêt potentiel fort | Commandes graphiques, rasterisation ou composition par lots ; figer les entrées et attendre les résultats aux échéances vidéo et lectures observables. |
| Vdp2 — VDP2 Sega ; référence de révision à préciser | Intérêt potentiel fort | Commandes graphiques, rasterisation ou composition par lots ; figer les entrées et attendre les résultats aux échéances vidéo et lectures observables. |

## Sources du montage

- Les ressources natives des SH-2 et du SH7034 peuvent être libérées hors exécution par `ReleaseExecutionResources()`, sur leur thread propriétaire. Le SH7034 relaie cette opération à son module SH-1 interne ; la machine n’accède pas à ce module. Les registres, les raccordements et le choix interpréteur/dynarec sont conservés. Sources modifiées, sans compilation ni exécution de validation.

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs`
- `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.cs`
## Raccordement Sh2Core au dynarec

La sélection des workers CPU utilise le paramètre explicite `useCpuThreads` du constructeur Saturn. Le paramètre historique `useThreads` conserve ses fonctions audio/vidéo et n’active pas implicitement les workers SH-2. L’option utilisateur `segaemu_saturn_cpu_threads`, dans l’onglet CPU, est transmise par `ManagedCore` à ce paramètre ; elle est indépendante du choix interpréteur/dynarec et prend effet au redémarrage de la machine. Son libellé est présent dans tous les catalogues de langue Sega, traduit avec Argos puis corrigé pour les formulations erronées.

### Routes à coordonner pour les workers CPU

`Saturn.Machine.cs` exécute actuellement le master puis le slave dans chaque tranche SH-2. Les workers audio et vidéo ne rendent pas ces deux CPU parallèles.

| Route actuelle | Raccordement nécessaire dans la machine |
| --- | --- |
| `Saturn.Memory.Mapping.SH2.cs` : captures aux zones 0x100–0x17F et 0x180–0x1FF, et `AccessDma` | Transmettre la capture au propriétaire du CPU destinataire ; appliquer les événements dans l’ordre du temps émulé. |
| `Saturn.Machine.cs` : SCU vers `_master.SendInterrupt` et VDP2 vers `_slave.SendInterrupt` | Publier l’interruption au propriétaire concerné, sans modifier sa file d’interruptions depuis un autre worker. |
| `Saturn.Memory.Mapping.SH2.cs` : callbacks de bus externe | Les callbacks de remplissage et de DMA du slave utilisent désormais son propre bus. L’arbitrage des transactions partagées reste à raccorder avant l’exécution simultanée. |
| RAM de travail, registres SMPC/SCU/VDP et mappings directs | Coordonner les lectures, écritures, DMA et invalidations du code aux échéances définies par la machine ; un verrou autour des seuls callbacks ne protège pas les vues natives directes. |
| Réinitialisation, sauvegarde et fermeture des CPU | Achever les tranches, appliquer les commandes sur chaque propriétaire et libérer ses ressources avant de rejoindre les workers. |

Le raccordement des deux workers SH-2 est écrit dans `Saturn.Cpu.Workers.cs`. La machine soumet une tranche au master et au slave actif, puis attend les deux résultats avant d’avancer les périphériques. Les modes interpréteur et dynarec utilisent ces mêmes propriétaires selon l’option machine. Le reset ferme et rejoint les workers ; leurs ressources natives sont libérées par `ManagedExecution` sur leur propriétaire avant sa terminaison. Le démarrage et l’arrêt du slave passent par une commande propriétaire. Le BIOS HLE partagé et les lectures d’attente utilisent le verrou du bus. Cette intégration reste non compilée et non testée ; son comportement et son coût ne sont pas validés. Le moteur dynarec commun n’est pas responsable de cet arbitrage matériel.

`Saturn.Memory.Cpu.Bus.cs` coordonne les handlers mémoire des deux SH-2, leurs fetchs, remplissages et transactions DMA avec le verrou fourni par la machine quand l’option multithreading est sélectionnée. Le mode mono conserve ses delegates directs. Cette protection des transactions CPU ne couvre pas à elle seule les opérations de reset, de sauvegarde ou les accès des autres unités : leur coordination aux frontières des tranches reste nécessaire avant de démarrer les deux CPU en parallèle. Le coût et le comportement de ce raccordement restent à valider.

Le frontend `Sh2PortableFrontend` valide l’opcode acquis (`JitOpcode`) pour ses dépendances natives. Son cache actuel n’exige pas une invalidation globale de tous les blocs à chaque écriture RAM. Cette propriété ne remplace pas la coordination des accès mémoire entre CPU.

Le bus slave lit désormais la priorité DIVU de son propre CPU. Son ancien callback lisait le registre IPRA du master, introduisant une dépendance vers l’état mutable de l’autre instance.

La NMI du SMPC passe également par la route du master et partage sa file avec les captures et interruptions masquables. Chaque instance CPU conserve ses signaux propres ; la présence de ces routes ne crée aucun worker et ne constitue pas encore une exécution parallèle.

`Saturn.Cpu.Signals.cs` raccorde les interruptions SCU vers le master et VDP2 vers le slave, ainsi que les captures FRT des deux zones et du DMA : le propriétaire applique directement ses signaux ; les appels étrangers sont mis en file et consommés avant sa tranche CPU. Interruptions et captures partagent une file par CPU, conservant leur ordre de réception. La réinitialisation vide les signaux du CPU concerné. Les six entrées du scheduler passent par ces routes. Les transactions DMA et la coordination temporelle des accès partagés restent à réaliser avant l’exécution parallèle des CPU. Cette modification source n’a pas été compilée ni testée.

- Les instructions SH-1/SH-2 acquises sont traduites par `Sh2NativeInstructionEmitter` avec `RegionBuilder`. Le registre général est directement accessible dans une vue mémoire épinglée ; les opérations de bus utilisent huit services typés, complétés par deux services internes de lecture et écriture des registres pour le chemin mémoire lent.
- `Sh2PortableFrontend` utilise `NativeRuntime`. Les budgets comptent un corps acquis ; le compteur matériel `Cycles`, les périphériques et les DMA restent pilotés par le chemin SH-1/SH-2 existant. Les delay slots conservent leur acquisition et l’ajustement du PC.
- L’objet scalaire reste épinglé par `ExecutePortable` pendant le batch. Le frontend emprunte cette adresse et libère seulement ses propres ressources sur son thread propriétaire. Il ne crée aucun worker.
- Les fichiers du chemin `Sh2Core` portent les noms `Sh2.Compilation.*` et `Sh2.Dynarec.*`. L’autre implémentation `Sh2<TBus>` est également portée au nouveau runtime ; le raccordement multithreading de la machine reste à traiter.
- Portage source effectué sans compilation, test ni mesure de performances ; fonctionnement natif à valider sur instruction utilisateur.
## Raccordement C68k du Mc68000 au dynarec

- Le backend C68k du Mc68000 utilise `RegionBuilder` et `NativeRuntime`. Ses dix services matériels sont complétés par cinq services internes de fetch et de registres. Les calculs des instructions, des flags et des débits de cycles restent ceux de ce backend.
- Les registres sont accessibles dans des vues natives épinglées. Le buffer de fetch est remappé entre les corps acquis ; un changement de buffer pendant un helper désactive la vue directe pour la suite du corps et utilise `FetchWord()` existant. Les clés de PC conservent leurs 32 bits, comme `SetExecutionProgramCounter()`.
- Les instructions non traduites conservent leur chemin interprété existant, signalé par une sortie `Unsupported` ; ce chemin ne constitue pas une traduction native. La limite privée des bindings reste appliquée par le frontend.
- Les deux champs de travail ajoutés appartiennent au frontend natif. La révision de son layout est portée à 2 ; aucun format de sauvegarde machine n’est modifié.
- Les ressources du runtime sont libérées sur leur propriétaire. La machine reste responsable de ses workers et de ses échéances ; aucun thread n’est créé par C68k.
- Les fichiers du backend portent les noms `C68k.Compilation.*` et `C68k.Dynarec.*`. Le portage du cœur générique `Cpu68000<TBus>` reste à effectuer.
- Portage source effectué sans compilation, test ni mesure de performances ; fonctionnement natif à valider sur instruction utilisateur.

La fermeture tente de rejoindre les deux propriétaires CPU même si la première libération échoue. Si les deux fermetures échouent, leurs exceptions sont conservées ensemble au lieu de masquer la première.


## API des deux CPU et cœur SH-2 partagé

La référence locale `artifacts/References/Machines/Sega/Saturn/Mednafen/src/ss/sh7095.h` déclare la puce `SH7095` ; son implémentation `sh7095.inc` contient le CPU et les périphériques internes. Dans RML, `CPU/Hitachi/SH2/Sh2.Core.cs` contient encore ces périphériques : cache, division, timers, watchdog et registres de contrôle, en plus de l’exécution des instructions. Ce type n’est donc pas uniquement un cœur SH-2 commun.

Le moteur générique précédemment interne à SH7095 est maintenant dans `SH2/Common`, mais Saturn utilise encore l’autre implémentation, `Sh2Core`. Le raccordement Saturn à l’API de puce `Sh7095` reste à réaliser en conservant ses accès cache, DMA, interruptions et contextes. Le déplacement des 24 fichiers du moteur générique ne réalise pas cette migration et ne supprime pas encore les deux implémentations d’exécution. La machine devra posséder deux instances de la puce complète ; elle ne devra pas atteindre un module SH-2 directement.


L’API `Sh7095` expose maintenant `ReadGeneralRegister()` et `WriteGeneralRegister()` avec vérification d’index, ainsi que SR (`StatusRegister`), PR (`ProcedureRegister`) et l’accumulateur MACH/MACL (`MultiplyAccumulator`). PC, GBR et VBR étaient déjà exposés. Ces points d’entrée accèdent aux registres architecturaux existants sans publier le moteur interne ni ses tableaux. Ils préparent le raccordement des opérations de démarrage et du BIOS ; Saturn utilise encore `Sh2Core` à cette étape. Aucun changement de format de contexte ni d’algorithme d’instruction n’est effectué par ces ajouts.


L’ancien `Sh2Interpreter.Undecoded()` demande à la machine si son BIOS HLE traite l’instruction avant de lever l’exception. Le moteur générique ne possédait pas ce raccordement. Le contrat optionnel `ISh2UnhandledInstructionBus` est maintenant consulté par `illegalInstruction()`, uniquement hors delay slot. Le bus interne de SH7095 le transmet à son bus externe. Le traitement HLE doit publier le PC de reprise par l’API de la puce ; s’il refuse l’instruction, l’exception existante est conservée. Le service natif `Illegal` appelle cette même méthode, sans changement du moteur Dynarec commun.

Ce contrat n’exécute aucun BIOS et ne change aucun firmware. Le raccordement du BIOS Saturn au nouveau bus reste à effectuer pendant la migration effective de la machine ; le chemin Saturn actuel reste inchangé à cette étape. Modification non compilée ni exécutée.


## Correction des captures DMA entre les deux CPU

Le raccordement initial n’installait `CaptureDmaSlave` que sur le bus maître. `AccessDma()` recevait pourtant le bus émetteur, y compris le bus esclave. Le DMA esclave vers la fenêtre esclave pouvait donc invoquer un callback non initialisé. La fenêtre maître utilisait quant à elle le cœur du bus émetteur, qui pouvait être l’esclave.

La méthode reçoit maintenant directement les callbacks `captureMaster` et `captureSlave` fournis par la machine. Les deux bus installent leur DMA avec les mêmes routes de capture ; le signal est ensuite appliqué par le propriétaire du CPU destinataire. Les champs intermédiaires `CaptureDmaMaster`/`CaptureDmaSlave` sont supprimés des bus. La propriété `Sh2Bus.Core` est également supprimée.

Avant, dans `Saturn.Memory.Mapping.Dma.cs` :
```csharp
else if (address is >= 0x1000000 and <= 0x17FFFFF)
{
    if (!read && size == 1)
        master.CaptureDmaSlave();
    return 0;
}
else if (address is >= 0x1800000 and <= 0x1FFFFFF)
{
    if (!read && size == 1)
        master.Core.InputCaptureWriteWord();
    return 0;
}
```
Après :
```csharp
else if (address is >= 0x1000000 and <= 0x17FFFFF)
{
    if (!read && size == 1)
        captureSlave(0, 0);
    return 0;
}
else if (address is >= 0x1800000 and <= 0x1FFFFFF)
{
    if (!read && size == 1)
        captureMaster(0, 0);
    return 0;
}
```
Installation courante dans `Saturn.Memory.Mapping.SH2.cs` :
```csharp
space.DmaAccess = (address, data, read, size) =>
    AccessDma(captureMaster, captureSlave, peripherals, cartridge, address, data, read, size);
```
Les tailles, les fenêtres d’adresses et les valeurs de retour sont conservées. Correction source non compilée ni exécutée.

## Table de classification SH-2 commune

La classification du chemin Saturn utilise désormais `SH2/Common/Services/Sh2.Instruction.Set.cs`, comme le traducteur du moteur générique. Ce fichier contient la correspondance immuable des 143 types de `Sh2OpcodeTable.Types` vers `Sh2InstructionKind` ; le switch de correspondance du moteur générique est remplacé par cette table de données. Le décodeur dupliqué `SH2/Services/Dynarec/Sh2.Instruction.Set.cs` est supprimé. L’interpréteur Saturn construit ses handlers depuis cette classification commune ; son traducteur l’utilise à la compilation.

Les neuf exclusions SH-1 présentes dans l’ancien décodeur sont conservées dans la surcharge de profil : BSRF, BRAF, MUL.L, MAC.L, DMULU.L, DMULS.L, DT, BT/S et BF/S. Le profil SH-2 consulte directement la table commune. Les handlers et les deux moteurs d’exécution restent distincts à cette étape ; cette mutualisation ne constitue pas encore le raccordement Saturn à la classe Sh7095.

La correspondance de types est reprise du décodeur Common existant. L’équivalence exhaustive de l’ancien arbre Saturn et de la table pour tous les encodages, notamment les alias réservés, n’a pas été exécutée : aucun test ni compilation. Les gains de performances ne sont pas mesurés.


Le module SH1 intégré à SH7034 utilise également la classification commune avec le profil SH1. Son enum possédait les mêmes 143 membres et son décodeur les mêmes neuf exclusions ; le fichier dupliqué `SH7034/Modules/SH1/Services/Dynarec/Sh1.Instruction.Kind.cs` est supprimé. Seules la définition des instructions et leur classification sont partagées : les registres, handlers, périphériques et ressources de SH7034 restent dans cette puce, accessibles extérieurement par son API. Aucune instance SH2 n’est créée dans SH7034 par ce changement. Les limites de validation du nouveau classement des encodages restent celles décrites ci-dessus.


## Composition CPU et routes de la carte

`Saturn.Machine.cs` crée deux `Sh7095`, chacun avec son état, ses modules internes et ses ressources natives. `SaturnCpuExternalBus` appartient à la carte ; il contient les routes mémoire, fetch, refill et DMA externes. La machine accède aux registres et fonctions internes exclusivement par l’API publique du SH7095. Les contrats `Sh2MemoryHandlers` décrivent les six accès matériels ; ils ne publient aucun module CPU.

Les mappings et la ROM BIOS sont installés avant les lectures des vecteurs effectuées par les constructeurs CPU. Les réglages cache, DMA temporisé et dynarec sont transmis à chaque instance. Le CD LLE conserve l’activation du cache et du DMA temporisé. Le nettoyage de construction partielle ferme les instances déjà créées.

### BIOS et chargement rapide

`SaturnBios<SaturnChipBiosCpu, SaturnChipBiosMemory>` utilise l’indexeur et les registres architecturaux publics. Aucun état invité ni tableau de registres n’est exposé. Les routines et les valeurs de démarrage restent dans la machine ; les cycles de leurs services sont transmis par `Sh7095.Idle`. Les anciennes vues `SaturnLegacyBiosCpu` et `SaturnLegacyBiosMemory` sont supprimées. Les anciens fichiers `Saturn.Memory.Mapping.SH2.cs` et `Saturn.Memory.Mapping.Instruction.cs`, ainsi que `CoordinateCpuFetch`, sont supprimés après remplacement de leurs consommateurs. Les opérations du chargement rapide qui accèdent à la RAM externe restent routées par le bus de la carte.

### Exécution et propriétaires

Les workers maître et esclave exécutent leur propre instance. Chaque propriétaire utilise le `SaturnCpuExecutionBudget` existant : les cycles réellement retournés par `Execute` sont comptabilisés, un dépassement reste un crédit et une exécution partielle conserve son reste. Le résultat du worker ne compte pas les cycles encore dus comme exécutés. Les demandes d’arrêt appellent `RequestExecutionExit` ; les ressources natives sont relâchées par leur propriétaire avant la terminaison du worker. Les interruptions et captures reçues d’un autre propriétaire sont mises en file par la machine.

La machine conserve les interruptions externes jusqu’à leur acquittement par la puce, avec la déduplication par vecteur et l’ordre de priorité précédents. L’INTC du SH7095 conserve les interruptions de ses modules internes. Les NMI et captures passent par les entrées publiques de la puce.

### DMA et attente A-bus

Le SH7095 reçoit `UseDmaTiming` à la construction. Le mode immédiat reprend les boucles de transfert existantes et la notification de plage écrite avant TE. Le DMA et l’INTC restent dans la puce. Le chemin immédiat termine aussi la transition CPU différée demandée depuis un transfert hors exécution CPU.

Le contrat facultatif `ISh2ReadWaitBus` transmet la disponibilité du YGR pour la plage `0x05800000` sous le masque `0x0ff00000`. Le cœur SH2 vérifie cette disponibilité avant `MOV.W @Rm,Rn` et `MOV.L @Rm,Rn`, dans les boucles interprétée et native. Une tentative bloquée conserve PC, delay slot et registres et charge le cycle de tentative existant. Sans ce contrat actif à la création, aucune requête de disponibilité n’est exécutée.

Le DMA temporisé diffère ses lectures logiques lorsque le YGR est indisponible, avant tout effet de lecture ou mise à jour des compteurs. Les codes YGR 0/1/2 correspondent aux largeurs 1/2/4 octets. Le SH7034 reçoit les mêmes routes externes et la priorité DIVU publique du SH7095 (nibble haut d’IPRA, comme son INTC) ; le SCU utilise les accès externes de la carte, sans consulter le cache CPU.

Cette migration est écrite dans les sources. Aucune compilation, exécution ni mesure de performance n’a été effectuée. L’identité de comportement entre l’ancien cœur et le modèle SH7095, notamment pour l’INTC et les périphériques internes, reste à valider.

### Routes entre VDP1 et VDP2

VDP2 ne détient plus d’instance VDP1 et ne modifie plus ses registres. Les sorties de début/fin de trame sont raccordées dans `Saturn.Video.Signals.cs`. La carte appelle les entrées publiques `Vdp1.VBlankIn` et `Vdp1.VBlankOut`, qui conservent dans VDP1 les opérations COPR, EDSR, PTMR et d’effacement. Les notifications au SCU et au CPU esclave sont également routées par la carte. Leur ordre relatif est repris des appels précédents.

Le rendu composé VDP1/VDP2 reste dans `SaturnVideoSoftware`. L’ancien contrat `IVdp2Video`, qui mélangeait les deux puces et le rendu MPEG, est retiré de Chips. La sortie de pixels MPEG appartient au contrat machine `ISaturnVideoOutput`. Les algorithmes de rendu et de dessin restent identiques. Modifications non compilées et non exécutées.

### API physique CPU

Les machines utilisent les instances publiques `Sh7095`. Les anciennes classes `Sh2Core` et `Sh2Bus`, leur frontend et leurs deux fixtures spécifiques sont retirés après le remplacement de leurs consommateurs de production. Le cœur partagé réellement utilisé par SH7095 reste interne sous `SH2/Common` ; ses tables, son décodeur et ses handlers sont conservés.

Les API vidéo sont déclarées sous `RetroMediaLab.Chips.Video.Sega.VDP1` et `RetroMediaLab.Chips.Video.Sega.VDP2`, conformément à leurs dossiers.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

Deux SH7095 : deux contextes du frontend SH2/Common. Le SH7034 du CD LLE utilise son frontend SH1. Le CPU sonore 68000, le DSP SCSP et le DSP SCU ont leurs raccordements et sélections propres ; les modules restent atteints par leur puce propriétaire.

### Boards

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs`

### Propriétaires et workers

Les paramètres `useCpuWorkers` et `useThreads` sélectionnent les propriétaires prévus par la machine : les deux SH7095, le traitement sonore et les traitements de composition vidéo concernés. Les files de signaux, les budgets CPU et les commandes de propriété restent dans Saturn. Un worker CPU exécute sa propre instance ; il ne partage pas l’état invité de l’autre CPU.

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Cpu.Workers.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Scsp.Host.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Video.Software.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Titan.cs`

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.


La sélection du mode mémoire SH7095 utilise le contrat public `SH7095.Contracts.Sh7095MemoryMode`. Les enums de traitement interne restent séparés de cette API de configuration ; Cached et DirectMapped conservent leurs valeurs et leurs chemins existants.


## Retrait du cœur SH2 antérieur à la composition SH7095

Les machines Saturn et 32X utilisent l’API de leurs instances SH7095, avec le cœur interne de `CPU/Hitachi/SH2/Common`. L’ancien `Sh2Core`, son `Sh2Bus`, son cache, son interpréteur et son frontend natif n’avaient plus de consommateur de production. Ils sont retirés, sans toucher aux fichiers de Common ni de Contracts.

Fichiers supprimés :

- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Bus.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Cache.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Cache.State.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Core.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Idle.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Interpreter.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.State.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Compilation.Constants.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Sh2.Cpu.Access.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Arithmetic.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Branches.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Builder.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Compiler.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Logical.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.System.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Transfers.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.Execution.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.Frontend.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.Services.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.State.cs`

Les deux fixtures `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH2/Sh2.Idle.Tests.cs` et `Sh2.Bus.Wait.Tests.cs` sont également retirées : elles instancient exclusivement l’ancien cœur, testent son optimisation d’attente et son ancienne API de bus. Les fixtures existantes du cœur Common et du SH7095 restent présentes ; aucune équivalence de couverture supplémentaire n’est revendiquée. Aucun attendu de test n’est modifié.

Le type privé `Mega32X.Sh2Bus` reste un bus de carte distinct ; il ne s’agit pas de l’ancien type Chips supprimé. Les tables de classification des instructions, le décodeur et le frontend réellement utilisés par SH7095 et SH7034 restent dans Common. Les handlers du cœur courant sont conservés à l’identique.

Aucun build, test ou benchmark exécuté pour ce retrait.
