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


Les six callbacks mémoire auparavant définis dans `Sh2Bus.MemoryHandlers` sont déplacés sans changement dans le contrat public `SH2/Contracts/Sh2.Memory.Handlers.cs` (`Sh2MemoryHandlers`). Les raccordements Saturn utilisent ce contrat ; ils ne dépendent plus d’un type imbriqué dans l’implémentation du bus CPU. Le bus existant consomme le même contrat. Les fonctions, tailles et adresses d’accès ne changent pas avec ce déplacement ; le remplacement effectif du bus Saturn reste à effectuer.


`Saturn.Cpu.External.Bus.cs` contient le nouveau bus externe destiné à `Sh7095`. Il appartient à la machine et ne contient ni cœur CPU, ni cache, ni registres internes de puce. Ses routes réutilisent les six callbacks de `Sh2MemoryHandlers` et le découpage de pages existant. Fetch, remplissage de ligne, lecture DMA, attentes, avance temporelle, échéances et version du code sont fournis explicitement par la machine ; le bus n’invente pas leur cadence ou leur politique. L’interception des instructions non décodées est également fournie par la machine.

Ce type est écrit mais pas encore instancié par Saturn : la composition des deux puces, le raccordement des échéances, le BIOS HLE et les contextes doivent être migrés ensemble. Les anciennes instances `Sh2Core` restent actives à cette étape. Ce fichier seul ne constitue donc pas une migration fonctionnelle ni une preuve de performance.


La cartographie externe n’est pas recopiée : les routes de l’ancien `MappedMemoryInit()` sont déplacées, dans le même ordre, dans `Saturn.Memory.Mapping.External.Cpu.cs` (`MapCpuMemory`). L’ancien raccordement SH2 appelle cette méthode ; `MapExternalCpuMemory()` la rend utilisable par le nouveau bus externe. Les wrappers de coordination des accès conservent leur emplacement lors du remplissage des pages. La liste des périphériques, les intervalles d’adresses et les callbacks routés sont repris de la carte existante. Le nouveau bus n’est toujours pas instancié tant que la composition CPU et le BIOS ne sont pas migrés.


L’indexeur `Sh7095[registre]` reprend les méthodes de lecture/écriture des registres généraux, avec leur contrôle d’index. Il permet de conserver les écritures composées utilisées par le BIOS sans publier le tableau du moteur. `MultiplyAccumulatorHigh` (MACH) et `MultiplyAccumulatorLow` (MACL) permettent d’accéder séparément aux deux moitiés de l’accumulateur ; chaque écriture conserve l’autre moitié. Ces points d’entrée n’imposent aucun traitement BIOS à la puce et ne modifient pas son format de contexte. Le BIOS Saturn actuel n’est pas encore basculé sur cette API.


Le BIOS HLE ne dépend plus de `SaturnCartridge<Sh2Core>` : la machine lui fournit la lecture de l’identifiant courant et le formatage de la cartouche par deux callbacks vers la même instance existante. Les routines et l’instant de lecture de l’identifiant sont conservés. Le BIOS reste encore lié à `Sh2State` et à l’ancien bus pour ses opérations CPU ; cette suppression de dépendance cartouche ne réalise pas leur migration.


Les routines HLE sont maintenant regroupées dans `SaturnBios<TCpu, TMemory>`. Elles utilisent un accès architectural aux registres et un accès mémoire fournis par la machine. Les corps des routines et leurs charges de cycles sont conservés ; `sh.R[index]` devient `sh[index]` et `sh.SR.All` devient `sh.StatusRegister`.

`Saturn.Bios.Cpu.Access.cs` et `Saturn.Bios.Memory.Access.cs` contiennent les accès par valeur : le raccordement actuel emprunte les registres et le bus existants, sans créer un autre CPU ni copier ses registres. Le raccordement Sh7095 utilise uniquement ses points d’entrée publics et ses lectures/écritures mémoire, afin de conserver le cache dans la puce. Les accès historiques sont transitoires et devront être supprimés avec l’ancienne composition CPU. Le choix n’est pas un repli à l’exécution après erreur : le type de raccordement est fixé lors de la composition de la machine.

La composition actuelle conserve encore `Sh2Core` et utilise les accès historiques. Les deux vues sont des structs passées aux paramètres génériques ; leur création à l’appel du BIOS ne crée pas d’instance de classe. Leur coût, la compilation et le comportement des routines après ce changement ne sont pas mesurés ni exécutés.


La cartouche Saturn, ses sélections CS0/CS1/CS2 et les réponses du modem japonais ne transportent plus un paramètre CPU inutilisé. Les paramètres génériques `TSh2` et les arguments `sh`, qui étaient seulement retransmis jusqu’aux handlers sans être consultés, sont retirés. `SaturnCartridge` ne dépend donc plus de `Sh2Core` comme paramètre de type. Les wrappers d’accès byte du bloc CD et la composition du module sont actualisés.

La machine construit une seule liste des handlers de cartouche, par méthodes directement raccordées, puis la fournit aux deux bus. La cartographie n’a plus besoin de recevoir les deux contextes CPU pour construire ces routes. Le contenu des réponses ROM/RAM/modem, les registres et les opérations de sauvegarde sont conservés dans leurs handlers. La suppression des paramètres et des closures est structurelle ; aucun gain de performances n’est mesuré et aucune exécution n’est effectuée.


Les routes DMA de la carte reçoivent désormais les captures maître/esclave comme callbacks machine, plutôt qu’une instance `Sh2Bus`. Les adresses, tailles et opérations DMA restent dans la même méthode `AccessDma` ; les deux bus existants fournissent les mêmes signaux propriétaires.

`SaturnScuBus` reçoit les six accès mémoire non cachés et la vérification d’attente par contrats de callbacks. La machine lui fournit exactement les anciennes méthodes `MappedMemory* Nocache` : le SCU ne passe donc pas par les lectures CPU qui pourraient consulter son cache. Ce découplage prépare l’usage du nouveau bus externe sans modifier la logique de la puce SCU ni du moteur Dynarec commun.


`CreateExternalCpuBus()` assemble maintenant le bus externe avec les routes `ReadCacheRefill()` et `AccessDma()` déjà utilisées par la carte. Le fetch externe reprend les régions de l’ancien fetch sans cache : BIOS, RAM basse, CS0, VRAM VDP1 et RAM haute, avec 0xFFFF pour les autres régions. Le cache reste à la charge de Sh7095, avant ces accès externes.

La méthode reçoit explicitement les attentes, l’avance temporelle, les prochaines échéances, la version du code, les observations de code et le traitement HLE. Elle n’installe ni attente nulle arbitraire, ni cadence par défaut pour satisfaire la construction. En mode coordonné, les transactions mémoire, le refill, le DMA et les métadonnées de code utilisent le même verrou machine ; le chemin sans coordination conserve ses callbacks directs. La composition des deux puces doit encore fournir les politiques temporelles et les propriétaires correspondants.


Le raccordement d’interception ajouté pendant cette migration est complété : `illegalInstruction()` publie les cycles différés par `SynchronizeBusClock()` avant de demander le traitement externe. Le bus de SH7095 vérifie ensuite `_cpuTransition`, comme ses autres accès externes, et appelle `AbortCpuTransition()` si une transition a été demandée. Ainsi, l’ancien chemin d’instruction ne réécrit pas son PC de reprise après une réinitialisation demandée par le callback. Ces garanties concernent le raccordement nouvellement ajouté ; elles ne sont pas présentées comme un défaut reproduit de l’ancienne Saturn. Le moteur Dynarec commun est inchangé.


`Saturn.Cpu.Execution.Budget.cs` prépare la comptabilité de chaque propriétaire Sh7095 : la machine ajoute les cycles demandés, puis comptabilise ceux effectivement retournés par `Execute()`. Un dépassement d’instruction reste un crédit pour la tranche suivante. Une exécution partielle ou sans progression laisse au contraire un reste explicite ; elle n’est pas assimilée à une tranche terminée. Les appels int sont bornés par la capacité du type, sans ajouter de quantum matériel.

Cette comptabilité utilise les cycles consommés retournés par la puce, plutôt que son compteur de registres susceptible d’être remis à zéro. Elle appartient à la machine et ne choisit ni cadence ni événements. Elle n’est pas encore branchée : l’ancien `Sh2Core.ExecuteSelected()` continue actuellement de retrancher lui-même la tranche dans `State.Cycles`. La bascule devra utiliser un budget distinct pour chaque CPU et supprimer le double comptage avec cet ancien mécanisme.

### Registres du chargement rapide

Le chargement rapide utilise le contrat architectural CPU déjà employé par le BIOS HLE pour les registres généraux, SR, GBR, VBR, PR et MAC. Les deux moitiés MAC sont raccordées aux accès existants du SH7095. Les valeurs initialisées et leur ordre sont conservés. Les instances Saturn restent provisoirement reliées à leur état antérieur par l’adaptateur existant ; leur remplacement complet reste à effectuer. Le traitement DMA n’est pas modifié.

La fin du chargement rapide (PC/SP) et le démarrage du second CPU (SP/VBR/PC) utilisent également cet accès architectural. Les lectures des vecteurs et les valeurs de démarrage sont conservées. La liaison à l’état de l’ancienne composition reste limitée à la construction des vues ; elle sera remplacée avec les instances CPU. Aucune modification du DMA dans cette étape.

### Arrêt coopératif des workers CPU

Les callbacks d’arrêt des deux workers Saturn sont raccordés à une demande hôte atomique propre à chaque instance CPU. L’interpréteur consulte cette demande entre instructions, y compris dans la détection des boucles d’attente. Le frontend natif rend la main après l’instruction complète et son éventuel delay slot. La sortie conserve le frontend et son cache.

Une tranche interrompue comptabilise seulement les clocks consommées ; les périphériques reçoivent ce même avancement. Le résultat du worker indique cette consommation et l’interruption. La demande n’appartient pas au contexte invité sauvegardé. Le traitement DMA et le moteur Common/Dynarec ne sont pas modifiés. Modification non compilée et non exécutée.

La demande d’arrêt utilise une génération capturée au début de la tranche. Une demande reçue au repos ne supprime donc pas la première tranche après reprise ; les demandes survenues pendant une exécution sont observées entre instructions. Aucun effacement concurrent d’une demande n’est nécessaire à la sortie.

### État CPU interne

`Sh2State` et la propriété qui le détient sont internes au composant. Les callbacks du BIOS HLE et les vues de démarrage reçoivent l’API CPU, avec des accès architecturaux scalaires et un indexeur contrôlé ; aucun tableau de registres ni objet d’état n’est transmis à Saturn. Les accès natifs et les routines d’interprétation continuent d’utiliser leur état interne existant. La composition physique SH7095 reste à terminer ; cette étape ne modifie ni les opcodes, ni les formats sauvegardés, ni le DMA.
