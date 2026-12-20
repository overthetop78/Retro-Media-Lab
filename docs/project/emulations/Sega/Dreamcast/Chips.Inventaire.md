# Dreamcast — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Sh4 — Hitachi SH-4 | CPU, FPU, MMU, caches, DMA, timers et interruptions internes. |
| GPU | Holly — NEC / VideoLogic | PowerVR2, Tile Accelerator, bus système, DMA, interruptions et interfaces intégrées. |
| GPU | PowerVr2 — module graphique interne de Holly | Rasterisation, textures et traitement des commandes graphiques. |
| Audio | AICA — Yamaha | ARM7, DSP audio, synthèse PCM/ADPCM, timers et interruptions. |
| CPU | Arm7Di (module ARM7 intégré à AICA) | Cœur ARM7 interne à AICA, sous Modules/ARM/ARM7DI. |
| Controller | Chip3156137 — Sega 315-6137 | Interface d’accès aux registres du modem et signal de réinitialisation du modem. |
| Controller | GAPS — Sega, extension BBA | Pont G2 vers PCI ; fabricant du silicium non identifié. |
| Network | RTL8139 — Realtek, extension BBA | MAC Ethernet, DMA et registres PCI. |
| Network | R6785 — Rockwell, modem selon équipement | Contrôle du modem et interface de communication. |
| Memory | Flash — modèle générique de flash BIOS/configuration | Commandes flash et stockage non volatil ; référence dépendante de la carte. |

## Appartenance matérielle

Les modules ARM7DI et DSP appartiennent à AICA ; le module PowerVR2 appartient à Holly. Leurs consommateurs passent par les API des puces propriétaires. Les backends de rendu hôte ne représentent pas des circuits externes.

## Relecture des appartenances et raccordements

- `Audio/Yamaha/AICA/Services/Aica.Interface.State.cs`, `AicaRtc.cs` et `SoundGenerator/AicaSoundGenerator.Mixer.cs` accèdent encore à des types SH-4 pour la plateforme, le rollback et les diagnostics : fournir ces données par le raccordement machine.
- `Audio/Yamaha/SCSP/` ne concerne pas la Dreamcast : ne pas y déplacer le DSP AICA.
- `Controllers/NEC/Holly/Modules/PowerVR2/` contient encore des accès SH-4, et des consommateurs importent directement ce module. Le déplacement physique est fait ; l’encapsulation des appels par Holly et le routage machine restent à terminer.
- `Controllers/Sega/GAPS/Services/Gaps.cs` conserve un `IRtl8139` et appelle ses ports PCI : faire transiter ces opérations par le raccordement BBA de la machine, avec un contrat de bus du GAPS.
- `CPU/Hitachi/SH4/` contient encore des accès AICA/PowerVR2 et des services Dreamcast. Les transferts inter-puces et la politique de la carte doivent revenir au raccordement Dreamcast.
- La gestion des fichiers BIOS/NVRAM, les partitions firmware et les modèles mémoire associés appartiennent à `Machines/Dreamcast/Hardware/Firmware/`. Ces modèles logiciels ne constituent pas une identification du silicium flash monté sur une carte donnée.
- L’ARM7 est déplacé sous `Audio/Yamaha/AICA/Modules/ARM/ARM7DI/`. Les références source sont actualisées ; ce déplacement n’est pas une validation du frontend dynarec.

## Corrections effectuées

- Le CPU ARM7DI intégré à AICA utilise `RegionBuilder`, `NativeRuntime` et treize services matériels typés ; les accès mémoire continuent de passer par les opérations du module ARM7DI. Le frontend emprunte les registres stables de la puce et reste lié à son thread propriétaire. Les horloges invitées restent dans `CYCL_CNT` et le pilote d’échantillons AICA ; le budget du moteur compte ici les corps d’instructions. Les invalidations demandées pendant un corps sont appliquées après son retour. Ce portage conserve la granularité d’un corps par entrée native ; aucune amélioration de performances ni validation fonctionnelle n’est revendiquée. Aucun build ni test exécuté.
- Le DSP intégré à AICA utilise désormais le frontend `IRegionFrontend` et `NativeRuntime`. Les buffers DSP, registres et RAM audio sont empruntés au propriétaire AICA et mappés dans le moteur ; les services de lecture/écriture sont typés. Les adresses émises respectent le contrat I64 de l’IR. La traduction existante des 128 pas et son activation par l’API AICA sont conservées. Aucun build, test ou gain de performance validé.
- Les entrées de compatibilité AICA sont fournies par la machine à partir des API publiques SH4 ; l’initialisation ne consulte plus Sh4Configuration ni Sh4DreamcastRuntime.

- Les six fichiers Dreamcast auparavant sous `Chips/Memory/Flash/` sont déplacés dans le matériel firmware de la machine, avec noms à points. Le code de stockage, les schémas de partitions et les formats d’état sont conservés. Les accès RTC et diagnostics passent par les API publiques des puces ; aucune référence à une classe interne SH-4/AICA n’est nécessaire à ces fichiers.

- ARM7 déplacé sous `Audio/Yamaha/AICA/Modules/ARM/ARM7DI/`, avec les namespaces et noms de fichiers actualisés.
- PowerVR2 déplacé sous `Controllers/NEC/Holly/Modules/PowerVR2/`. SegaEmu n’importe plus ce module : configuration, mémoire et cycle de vie passent par l’API de Holly. Les contrats de présentation graphique appartiennent à cette API.
- Les entrées machine utilisées par AICA sont fournies par `AicaHostInputs` ; AICA n’appelle plus les types SH-4 pour ces entrées ou ses diagnostics.
- GAPS utilise son contrat `IGapsPciBus`, implémenté par le montage BBA. Le pont ne possède plus de référence RTL8139.
- L’horloge audio est déplacée dans `Dreamcast.Audio.Clock.cs`, avec son calibrage dans les constantes machine. Les mises à jour ARM7/RTC passent par l’API AICA.
- Les mappings externes des zones vidéo, RAM et périphériques sont déplacés dans `Dreamcast.Memory.Areas.cs`. Les fautes sur les mémoires de périphériques et les transferts de store queue sont routés par `ISh4MemoryMap` et la machine vers Holly.
- Les accès du contexte graphique aux types de plateforme et d’ordonnancement SH-4 sont remplacés par des entrées publiques fournies par la machine. Aucun test ni build exécuté.
- Les diagnostics du module graphique passent par Holly, puis par les callbacks raccordés par Dreamcast. Les appels directs à `Sh4HostRuntime.Verify/Die` sont retirés ; les informations de provenance des diagnostics sont conservées et les callbacks sont détachés lors de la fermeture graphique.
- Le scheduler graphique passe par `IHollyClock`, fourni par Dreamcast avec le compteur de cycles. Le module graphique n’importe plus `Sh4Scheduler` pour enregistrer ses événements ou calculer ses échéances.
- La taille et le masque de mémoire vidéo ainsi que les capacités graphiques du montage sont fournis à Holly par `HollyGraphicsHardware`, avant les mappings. Les modules graphiques ne lisent plus la plateforme du SH-4 pour ces valeurs.
- Le contenu courant, l’avance rapide, les chemins de stockage, la traduction et les transitions d’arrondi hôte sont fournis par `HollyGraphicsHostInputs`. Les changements d’arrondi utilisent les opérations existantes du CPU via deux points d’entrée publics, raccordés par la machine. Aucun type SH-4 n’est désormais référencé dans les sources de Holly.

- Le helper `Sh4VirtualMemory` est interne. Les mappings, leur libération, les protections de pages et le retrait des tags passent par les points d’entrée de `Sh4Machine`, avec son contrat `MemoryMapping`. Le layout du contrat et les opérations de mémoire hôte sont conservés. Aucun build ni test exécuté.
- Le watcher RAM est interne au SH-4. La Dreamcast utilise les operations publiques de suivi RAM et les contrats `Sh4Machine.MemoryWatcher`/`MemoryWatchPage` pour les autres regions, sans importer le helper interne. Algorithmes de protection et de copie conserves ; aucun build ni test execute.

## Durée de vie des ressources natives SH-4

Le frontend natif est créé au premier `Run()` sur le thread qui exécute le CPU. `Sh4Execution.ReleaseExecutionResources()` libère ce frontend sur son propriétaire en conservant l’état invité. La machine l’appelle avant de changer de thread et dans les `finally` de ses deux producteurs d’exécution. Les producteurs sont terminés et joints lors de l’arrêt ou du retour au parcours direct ; les commandes destinées à un propriétaire actif lui sont envoyées. Ces changements de sources ne sont ni compilés ni testés ; les autres raccordements multithreading restent en cours.

L’AICA expose également `ReleaseExecutionResources()` : elle libère les frontends de son ARM7 intégré et de son DSP, sans remettre à zéro leur état invité. La Dreamcast appelle cette API dans le même nettoyage propriétaire. Les erreurs de nettoyage du producteur sont restituées après sa jonction.

Le producteur VBlank utilise désormais `ExecutionWorker` et `ManagedExecution` de `Chips/Common/Multithreading`. La machine fournit le travail d’un VBlank, son annulation et le nettoyage du propriétaire ; le module commun crée et rejoint le worker. Les options existantes de rendu conservent le choix entre exécution directe et producteur séparé. Aucun thread n’est ajouté au parcours direct. Le calibrage et les événements graphiques restent dans la Dreamcast. Raccordement source non compilé et non testé.

Le producteur continu utilise le même adaptateur `Dreamcast.Execution.Worker.cs`, à la place de sa `Task` longue durée. Son travail reste la boucle `RunThread()` existante. L’arrêt, le retour au parcours direct et la destruction joignent le worker après son nettoyage propriétaire. Les deux modes conservent leurs décisions et leurs échéances dans la machine ; le module commun ne décide ni de la cadence ni du découpage SH-4/AICA. Aucun build, test ou benchmark exécuté.

La boucle continue consulte la demande de sortie publiée par le worker : l’annulation arrête son travail même si l’état de la machine reste `Running`. Une commande exécutée sur le propriétaire VBlank ne détruit pas son propre producteur. Les options CPU SH-4, ARM7 et DSP conservent leur exigence existante de redémarrage.

Avec un producteur séparé, les commandes extérieures `Reset`, `LoadState` et `SetNetworkState` passent par `InvokeOwner()`. Le travail courant est interrompu et la commande s’exécute sur son propriétaire sans ouvrir de nouvelle session native. Pour le producteur continu, la machine consomme le travail interrompu et en redemande si elle reste `Running`. Pour le producteur VBlank, le rendu conserve la consommation du résultat de sa frame. Les commandes déjà sur le propriétaire suivent leur parcours direct. Le module commun reste inchangé ; ce raccordement n’a pas été exécuté ni compilé.

La restauration n’appelle plus l’ancien `Arm7DiRecompiler.Flush()` derrière `ARM7_DYNAREC_JIT`. Ce type n’existe plus et ne constitue pas une API de l’AICA. La désérialisation reste dans la puce ; le frontend ARM7 vérifie ses dépendances adresse/opcode et le DSP conserve son indicateur de programme à redécoder après restauration.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Sh4 — Hitachi SH-4 | Intérêt potentiel fort | Charge programmable distincte ; prévoir un propriétaire dédié et coordonner RAM partagée, interruptions, DMA et échéances avant exécution simultanée. |
| Holly — NEC / VideoLogic | Intérêt potentiel fort | Commandes graphiques, rasterisation ou composition par lots ; figer les entrées et attendre les résultats aux échéances vidéo et lectures observables. |
| PowerVr2 — module graphique interne de Holly | Intérêt potentiel fort, via Holly | Rasterisation et textures par lots ; travail interne à Holly, soumis par son API et terminé avant consommation du framebuffer. |
| AICA — Yamaha | Intérêt potentiel fort | Synthèse, CPU associé et DSP peuvent former un travail audio conséquent ; commandes horodatées, buffers et interruptions coordonnés par la machine. |
| Arm7Di (module ARM7 intégré à AICA) | Intérêt potentiel, dans le worker AICA | CPU interne à AICA : exécution et échanges avec RAM/DSP restent derrière l’API AICA, avec échéances audio. |
| Chip3156137 — Sega 315-6137 | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| GAPS — Sega, extension BBA | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Flash — modèle générique de flash BIOS/configuration | Aucun intérêt isolé identifié | Stockage et petits protocoles de registres ; un thread par mémoire ajouterait des échanges sans calcul indépendant. |

## Reprise SH4 après accès mémoire ou service

Le frontend SH4 sauvegarde le résultat d’un accès effectué et reprend les opérations restantes par une clé de continuation. Les recettes restent dans le SH4 ; le moteur commun conserve son API existante. Le service d’interruption de fin de bloc restitue le PC final. La reprise d’Illegal ou RaiseException sort immédiatement vers le PC d’exception, sans poursuivre l’instruction interrompue. Correction écrite dans les sources, en cours de vérification statique ; comportement et performances non validés.

Les recettes de reprise périmées sont retirées après ajout, éviction ou invalidation. Le nettoyage vérifie les générations du code source, préserve la recette en cours et réutilise sa liste de retraits ; les tranches sans changement ne recopient pas le dictionnaire.

## Sources du montage


- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs`
- `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Aica.Machine.cs`
- `src/RetroMediaLab.Chips/Controllers/NEC/Holly/Services/Holly.cs`


## Accès G1 et indépendance des instances Holly

La machine utilise désormais `Holly.ReadG1DeviceRegister()`, `WriteG1DeviceRegister()` et `ResetG1Device()` pour les accès G1 de `Dreamcast.Memory.Area0.cs`. Le type `HollyG1Port` et la propriété `G1` sont internes ; la machine ne récupère plus le périphérique au moyen du module interne. Les opérations du périphérique raccordé et leur ordre restent ceux des méthodes remplacées.

Avant :
```csharp
_holly.G1.RequireDevice().ReadRegister(address, size);
_holly.G1.RequireDevice().WriteRegister(address, value, size);
_holly.G1.Reset(hard);
```
Après :
```csharp
_holly.ReadG1DeviceRegister(address, size);
_holly.WriteG1DeviceRegister(address, value, size);
_holly.ResetG1Device(hard);
```

L’indépendance complète de deux instances Holly reste à réaliser. `Holly.Graphics.Host.cs`, `Holly.Graphics.Input.cs`, `Holly.Graphics.Clock.cs` et `Holly.Graphics.Hardware.cs` possèdent encore des bindings statiques. `Power.Vr2.Ta.Context.cs` possède encore un contexte courant, une file de rendu et des pools statiques. `Pvr.Memory.cs` et `Pvr.Memory.Host.cs` partagent encore la VRAM, les compteurs YUV, les modes de bus et les callbacks de protection. Ces données doivent appartenir à l’instance graphique de la puce, avec son propriétaire de rendu ; ni un verrou global ni ThreadStatic ne rendraient deux instances indépendantes. Cette correction reste ouverte ; les accès G1 ci-dessus ne la résolvent pas.
À la fermeture graphique, le `finally` de `Holly.GraphicsTerm()` détache maintenant les callbacks VBlank et arrêt CPU de `PvrRuntime`, ainsi que les callbacks de pointage. Le raccordement du pointage est réalisé explicitement par `MapleSettings.BindGraphicsPointingInput()` à chaque initialisation Dreamcast, à la place du constructeur statique qui ne s’exécutait qu’une fois. Les valeurs d’entrée neutres sont celles présentes avant le premier raccordement. Ce détachement évite que le runtime graphique conserve les delegates d’une machine fermée ; il ne rend pas encore le runtime graphique indépendant par instance. Modification source non exécutée.

## Données de traduction propres à chaque SH-4

`Sh4RecompilerDriver` possède déjà son `Sh4Decoder`. Dans `CPU/Hitachi/SH4/Sh4.Decoder.cs`, le bloc en cours, le compteur de cycles, l’état de décodage et les trois registres temporaires de reconnaissance des séquences de division deviennent des champs de ce décodeur au lieu de champs statiques. Deux décodeurs ne partagent donc plus ces données modifiables. Les tables de classification et les helpers sans état conservent leur partage ; les algorithmes de reconnaissance, le calcul des cycles et les opérations émises ne sont pas remplacés.

Cette correction locale ne suffit pas à rendre deux CPU SH-4 indépendants : le contexte actif, les bindings mémoire et le runtime machine comportent encore des accès statiques, comme les ressources graphiques Holly décrites ci-dessus. La modification n’a pas été compilée ni exécutée.


Les services `FloatProtected` et `Fallback` du frontend portable transmettent maintenant `_driver` et `_context` à `Sh4OpcodeTable.ExecuteProtectedFallback()`. Ce traitement ne sélectionne plus `Sh4RecompilerDriver.Current`/`Sh4Interpreter.Instance` et ne retrouve plus le contexte par `Sh4Context.Active`. Il appelle le même handler de `OpcodeDescriptors`, avec le même traitement des exceptions, du delay slot et des cycles. Les continuations et le prépaiement du frontend sont conservés. Les anciens trampolines de la table ont ensuite été retirés comme décrit ci-dessous ; d’autres services de la puce dépendent encore des sélecteurs globaux. Aucune modification du moteur Common ; aucune validation d’exécution effectuée.


## Retrait du dispatch natif obsolète du SH-4

La recherche des consommateurs dans `src` et `tests` montre que `NativeOpcodeHandlers` et `NativeInterpreterOpcode` étaient seulement construits par la table SH-4 ; le nouveau frontend ne les consulte pas. Le tableau de pointeurs, le champ correspondant du descripteur, les trampolines `Entry_*`/`EntryX86_*` et le traitement `ExecuteProtectedStoreQueue` sans appelant sont retirés de `Sh4.Opcode.Table.cs` et `Sh4.Opcode.Table.Contracts.cs`. La sentinelle des adresses natives est remplacée par le parcours direct des définitions présentes.

`OpcodeDescriptors`, les masques, les valeurs, les cycles, les delegates interprétés et de décodage, les métadonnées de traduction et le désassemblage sont conservés. Le nouveau moteur exécute toujours les régions produites par le frontend ; les services nécessaires emploient leurs handlers existants. `Sh4Interpreter.Instance`, qui ne servait plus qu’aux trampolines supprimés, est retiré avec ses écritures dans les boucles et la création d’interpréteur. Le contexte actif et `Sh4RecompilerDriver.Current` restent à traiter dans les autres routes mémoire et matérielles ; leur retrait n’est pas déclaré effectué. Aucun gain mesuré ni validation fonctionnelle annoncé pour ce nettoyage source.


## Mappings mémoire propres à chaque espace SH-4

Les six fichiers `Memory/Native/Sh4.Memory.Native.Read8/Read16/Read32/Write8/Write16/Write32.cs` ne possédaient aucun consommateur de leurs tables privées de pointeurs. Ils sont supprimés avec leur dossier vide. Les entrées `Read8Entry` à `Write64Entry` et leurs trampolines, eux aussi sans appelant dans les sources, sont retirés de `Sh4.Memory.Contracts.cs`. Les lectures et écritures du frontend portable restent raccordées à leurs services et à l’espace mémoire propriétaire.

Dans `Memory/AddressSpace`, les six tableaux de handlers, le compteur de handlers et `MemoryInformation` sont désormais des champs de `Sh4AddressSpace`. L’initialisation, l’enregistrement, la lecture, l’écriture, les miroirs et l’effacement utilisent ces mêmes tables d’instance. Les vues directes de code et de RAM utilisent également cet espace dans le driver et le frontend ; la façade publique actuelle délègue à son espace mémoire. Aucun handler ni mapping matériel n’est supprimé et aucun verrou global n’est ajouté.

La RAM et les pointeurs propres à l’espace sont ensuite traités ci-dessous ; la gestion OS de l’allocation virtuelle et plusieurs bindings matériels demeurent encore statiques. L’indépendance complète de deux puces SH-4 n’est donc pas acquise. Ces modifications de sources ne sont ni compilées ni exécutées.


La RAM `MainRam`, les delegates mémoire, le choix du parcours cache interprété, les bases RAM/contexte et la région de mémoire protégée appartiennent maintenant à `Sh4AddressSpace`. Les écritures préparées et les copies utilisent les données de cet espace. Le driver est attaché à son espace lors de sa création/initialisation, puis détaché à la fermeture uniquement si cette référence le désigne encore. Les notifications d’écriture et de changement de mode RAM utilisent cette référence, au lieu du dernier driver stocké globalement.

La façade publique actuelle délègue à son espace pour ces ressources ; aucune nouvelle politique de mapping ou de threading n’est introduite. Le runtime statique de la façade, les allocations OS, les handlers de faute, le contexte actif et les bindings Dreamcast restent à isoler avant de pouvoir déclarer deux puces SH-4 complètement indépendantes. Les opérations mémoire et leurs protections existantes sont conservées ; les sources ne sont pas compilées ni exécutées.


Les deux entrées `QueueAddressTranslation` des Store Queues appartiennent aussi à leur espace mémoire. Le handler SQ mappé conserve sa signature statique requise par le pointeur de fonction, mais prépare désormais l’écriture via `context.AddressSpace` ; il ne consulte plus de mémoire protégée globale. Le choix du handler et les calculs des destinations restent identiques.


`Sh4AddressSpace` reçoit explicitement sa configuration, sa plateforme, son debugger et le callback de reset du cache. Les contrôleurs internes et les propriétés de taille/masque RAM utilisent ces références, au lieu de relire le runtime statique. Le runtime actuel fournit les mêmes dépendances qu’avant ; les constructions des tests existants sont actualisées sans changer leurs attentes ni les exécuter. Cette étape permet de fournir des dépendances distinctes, mais la façade et l’assemblage `Sh4DreamcastRuntime` restent encore globaux.


Les instances `InstructionCacheInstance` et `OperandCacheInstance` de `Sh4.Cache.cs` deviennent propres à l’espace mémoire, ainsi que les méthodes utilisées par ses delegates de parcours cache. Le tableau `OnChipRam` de `Sh4.Memory.Mapped.Registers.cs` devient aussi un champ d’instance. Les lignes, tags, writebacks et compteurs restent dans les mêmes implémentations de cache ; les accès, le reset et la sérialisation de la RAM interne conservent leurs offsets, longueurs et ordre. Les tableaux de classification d’aires restent partagés car ils ne portent aucun état invité. Modifications source uniquement ; le runtime global restant empêche encore de déclarer l’ensemble multi-instance terminé.


Le constructeur de `Sh4RecompilerDriver` reçoit désormais son espace mémoire et son debugger. La factory actuelle transmet explicitement les dépendances existantes. `Sh4MemoryWatch`, son `RamWatcher` et les pages capturées appartiennent à cet espace. Le suivi RAM utilise son driver attaché, son buffer et ses tailles ; les opérations publiques de suivi passent par ce watcher. La logique de protection et de copie des pages reste identique. Les handlers de faute OS et l’assemblage runtime global demandent encore leur propre isolation ; ils ne sont pas déclarés traités par ce changement. Modification source non compilée et non exécutée.


## Module série interne au propriétaire SH-4

`Sh4.SerialRegisters.cs` est renommé `Sh4.Serial.Registers.cs`. Les registres SCI/SCIF et le port FIFO ne sont plus des singletons ; ils sont possédés par l’espace SH-4. Le port reçoit ses registres, son scheduler et ses interruptions. Les handlers du banc de registres appellent ce port interne, et la façade de la puce passe par son espace pour attacher ou détacher le transport fourni par la machine. Les callbacks série ne recherchent plus le scheduler dans `Sh4Context.Active`. Les registres, seuils, FIFO et ordre de sérialisation sont conservés.

Le transport console créé par le port lui appartient. Sa fermeture est effectuée dans le `finally` de terminaison, après les tentatives de désinscription des deux événements ; un transport emprunté à la machine n’est pas détruit. Les réglages console sont ensuite rattachés à la configuration de l’espace, comme indiqué ci-dessous ; les autres bindings runtime restent à isoler. Sources modifiées, sans compilation ni exécution.


`SerialConsole`, `SerialPty` et `RollbackEnabled` deviennent des propriétés de `Sh4Configuration` par instance. Le port et son transport console reçoivent la configuration propriétaire ; la façade du rollback utilise celle de son espace. Les valeurs par défaut et conditions d’activation restent identiques. L’assemblage runtime actuel fournit encore une configuration globale ; cette étape permet des configurations distinctes sans avoir déjà migré cette façade.


`Sh4RecompilerDriver.Current` et ses écritures sont retirés après le remplacement de leurs consommateurs. `Sh4AddressSpace.HandleRamWriteAccess()` consulte son propre recompiler attaché. Les entrées OS et la façade de protection passent par le même espace que leurs autres opérations. Elles restent aujourd’hui raccordées à `Sh4DreamcastRuntime.AddressSpace` : le choix du runtime des handlers OS reste donc global, mais il ne sélectionne plus le dernier driver créé pour traiter la RAM d’un autre espace. Aucun nouveau registre global ni verrou de chemin critique n’est introduit.


Les anciennes adresses `Sh4Interrupts.UpdateEntry`/`RaiseExceptionEntry` et les pointeurs natifs SQ n’avaient plus de consommateur. Ces entrées et leurs trampolines sont supprimés ; les méthodes d’interruption par instance et les handlers SQ gérés recevant leur `Sh4Context` restent utilisés. Le sélecteur SQ met à zéro le slot de pointeur hérité, dont le champ, l’offset et la taille restent présents dans le contexte pour ne pas déplacer son format binaire. L’accesseur de ce pointeur et `Sh4Context.FromNative`, devenus sans appelant, sont retirés. `Sh4Context.Active` demeure utilisé par la façade firmware de la machine ; cette dépendance n’est pas déclarée supprimée. Aucun changement dans Common/Dynarec, aucune exécution réalisée.


Les fichiers concernés suivent la nomenclature à points : `Sh4.Opcode.Table.cs`, `Sh4.Opcode.Table.Contracts.cs`, `Sh4.Recompiler.Driver.cs`, `Sh4.Memory.Mapped.Registers.cs`, `Sh4.Memory.Mapped.Registers.Contracts.cs`, `Sh4.Dreamcast.Runtime.cs` et `Sh4.Serial.Registers.cs`. Les types conservent leurs noms C# ; ces déplacements ne modifient pas les instructions ni les interfaces.


Le callback de trap firmware est maintenant stocké dans `Sh4AddressSpace`. Le handler de l’opcode reçoit déjà le contexte ; il rejoint ce callback via `context.AddressSpace`, sans sélection globale du callback au moment de l’exécution. Le raccordement actuel lui fournit le même handler machine. L’état et les accès implicites du HLE Dreamcast restent à migrer séparément : cette étape ne les déclare pas multi-instance.


## Allocations RAM OS propres à l’espace SH-4

`Sh4AddressSpace` possède son `Sh4VirtualMemory`. Les handles et listes de mappings Windows, le descripteur de fichier POSIX, les bases et tailles réservées ne sont plus partagés entre les espaces. La réservation, la création des miroirs et la destruction sont routées vers cet allocateur. Les opérations OS de protection sans état invité restent statiques. Le chemin de données appartient à la plateforme et est fourni à l’allocateur. Les tailles, protections et algorithmes de mapping RAM existants sont conservés. Si la réservation POSIX échoue après création du fichier, le descripteur fermé est remis à -1 pour éviter qu’une destruction ultérieure referme un descripteur réutilisé.

Les fonctions privées/publiques d’allocation de code JIT et de flush sans consommateur dans les sources sont retirées de cette ancienne couche SH-4, avec leurs handles et code de flush ARM. Elles n’alimentaient plus le nouveau frontend, qui possède son runtime et ses allocations natives via Common. Le moteur Common n’est pas modifié ; ses mécanismes de compilation et de cohérence du code restent utilisés. Le retrait concerne l’ancien parcours inutilisé de la puce, pas son raccordement natif actuel.

La façade runtime et les handlers de faute OS restent à rendre indépendants. Ces changements d’allocation ne sont pas compilés ni testés sur les plateformes hôtes.


La création POSIX du fichier RAM emploie un nom unique par allocation, y compris pour le fichier de secours. La création est exclusive ; l’unlink est tenté uniquement pour un fichier effectivement ouvert par cet appel. Le fichier reste supprimé immédiatement après ouverture, avant le mapping, avec son descripteur conservé par l’allocateur. Deux instances ne partagent donc plus volontairement le nom fixe de l’ancien fichier de secours. Cette adaptation de propriété reste à valider sur POSIX.


## Assemblage interne du runtime SH-4

`Sh4DreamcastRuntime` devient un objet : ses callbacks, sa configuration, sa plateforme, son debugger et son espace mémoire appartiennent à cette instance. La façade actuelle `Sh4Machine` possède explicitement son runtime, et ses consommateurs source accèdent à cet objet. Les snapshots de bindings des fixtures existants suivent les champs de cet objet, sans exécuter les tests ni changer leurs attentes.

Le runtime interne peut ainsi posséder des ressources distinctes, mais la façade de consommation reste à migrer : `Sh4Machine.Runtime` est encore un point global pour le montage actuel, les handlers OS et certains accès firmware. Ce raccordement intermédiaire ne suffit pas à autoriser deux exécutions indépendantes de la machine. Aucun changement de comportement des callbacks ni de politique de threads n’est revendiqué.


## Enregistrement des espaces pour les fautes mémoire OS

`Sh4.Fault.Memory.Registry.cs` enregistre les espaces lors du binding de leur contexte natif. Les handlers Windows/POSIX consultent un snapshot des enregistrements et utilisent, pour chaque candidat vivant, son contrat mémoire, son manager RAM et ses périphériques. La recherche ne choisit plus directement `Sh4Machine.Runtime.AddressSpace`. Ce parcours concerne les fautes OS ; les instructions, services et accès mémoire ordinaires ne passent pas par ce registre.

Chaque traitement acquiert un bail sur son enregistrement. Le retrait publie l’état retiré, enlève l’enregistrement du snapshot et attend les baux déjà engagés avant de détacher l’adresse native. Un ancien snapshot ne peut donc pas réutiliser les buffers d’un espace après ce retrait. La machine doit avoir arrêté et rejoint le propriétaire avant ce détachement ; le retrait ne doit pas être demandé depuis le handler de faute lui-même. Le contexte actif n’est effacé que s’il correspond au contexte détaché.

La gestion d’installation des handlers OS au niveau du processus, la façade publique et plusieurs callbacks machine/graphique restent à migrer. Le registre ne rend pas à lui seul ces consommateurs indépendants. Sources écrites, sans compilation ni exécution sur les plateformes hôtes.


## Objet SH-4 possédé par la machine

`Sh4Machine` devient une façade d’instance. `DreamcastEmulator` possède son objet `Sh4`, qui crée ses exécutants interprété et natif sur son runtime et ses contrats publics. Les constantes, types de contrats et opérations hôtes sans état invité restent statiques. La cartographie `DreamcastMemoryMap` reçoit cet objet et le conserve dans `_sh4` ; les handlers mémoire ne recherchent pas la puce par un singleton. Ses watchers gardent leur cartographie propriétaire. Les autres helpers du montage actuel rejoignent explicitement l’objet possédé par `DreamcastEmulator.Instance`, conformément à leur assemblage actuel ; ils restent eux-mêmes à isoler lorsqu’ils portent des données globales.

L’accès firmware est fourni par `Sh4.FirmwareContext`. Le sélecteur `Sh4Context.Active` et les échanges de contexte global autour des boucles d’exécution sont retirés. Les services natifs continuent de recevoir leur contexte propriétaire ; le trap firmware passe par cet espace. Le setup POSIX reçoit explicitement son callback de signal processus. L’option interpréteur/dynarec et les décisions de workers restent dans la machine.

Les consommateurs et fixtures sont adaptés aux points d’entrée d’instance ; le fixture RenderDone fournit maintenant une horloge Holly sur son scheduler local et restaure les bindings dans son finally, avec les mêmes résultats attendus. Les champs globaux de Holly/AICA et de certains helpers HLE restent à traiter : cette migration de la façade CPU ne déclare pas toute la Dreamcast indépendante ni validée. Aucune compilation ou exécution effectuée.


## Contexte Direct3D propriétaire des renderers Holly

Le renderer Direct3D et sa variante OIT reçoivent leur `PvrDx11Context` lors de la création. Leurs opérations de rendu, shaders, samplers, présentation et cibles utilisent ce champ, au lieu de relire `PvrDx11Context.Instance`. Le driver d’overlay reçoit aussi ce contexte et son overlay ; sa terminaison utilise cette même référence. La création depuis la sortie de frames et la recréation après perte du device transmettent le contexte effectivement concerné. Les tables de comparaison/blending immuables restent partagées.

Le backend global, le sélecteur de contexte graphique et les états TA/VRAM restent à rendre propriétaires. Ce raccordement local ne déclare pas les sorties graphiques indépendantes. Les algorithmes graphiques et les choix de backend ne sont pas remplacés ; aucune exécution ou mesure effectuée.


Les caches d’états depth/stencil et blending reçoivent le contexte du renderer. Les textures et leur cache gardent ce contexte ; une copie/transfert de texture conserve son propriétaire. Les samplers appartiennent au contexte qui les crée. Les shaders reçoivent la capacité de cache du même contexte ; leurs tableaux de macros, modifiés pendant la compilation, ne sont plus statiques. Les tables de correspondance immuables restent communes. Les formats, critères de cache et opérations GPU restent identiques.

Le choix global du backend, la mémoire graphique/TA, l’ordre des couleurs des textures et les bindings d’overlay restent à isoler. Ces références de device propriétaires ne constituent pas une validation complète du rendu multi-instance. Sources modifiées, sans compilation ni exécution.


L’accesseur `PvrDx11Context.Instance`, devenu sans consommateur après ces raccordements, est supprimé. Le sélecteur générique `PvrGraphicsContext.Instance` et le backend global restent ouverts : ils ne sont pas déclarés isolés par le retrait de cet accesseur spécifique.


## Contexte Vulkan propriétaire des renderers Holly

La base du renderer Vulkan, ses variantes standard/OIT et le driver d’overlay reçoivent leur contexte. `GetContext()` retourne cette référence ; le driver garde aussi son overlay. La sortie de frames transmet le contexte effectivement créé, y compris au contrôle de capacité OIT. L’allocateur VMA reçoit ce même contexte à son initialisation au lieu de relire le sélecteur global. Les algorithmes de rendu et les capacités demandées à Vulkan sont conservés.

Les pools de commandes, buffers, descripteurs, textures et drawers contiennent encore des sélections globales à reprendre ; le backend, TA et la VRAM restent également globaux. Ce raccordement est écrit dans les sources, sans compilation ni exécution.

### Pools de commandes Vulkan : contexte propriétaire

Les deux pools de commandes du renderer reçoivent désormais son contexte à leur construction. La création des pools, le choix de la famille de queue et la soumission des commandes utilisent cette référence immuable. Les attentes de fin de travail des renderers standard et OIT utilisent également leur contexte propriétaire. Les mécanismes de fences et de recyclage restent conservés. Modification des sources uniquement ; compilation et exécution non réalisées. Les autres dépendances graphiques globales restent à isoler.

### Drawers Vulkan : contexte transmis à la construction

Les drawers standard et OIT conservent le contexte de leur renderer au lieu de consulter le contexte global. Leurs packers prennent les alignements uniform/storage dans ce même contexte. Les algorithmes de dessin et de packing restent conservés. Les allocations de buffers et les autres helpers graphiques globaux restent à raccorder. Sources modifiées, sans compilation ni exécution.

### Descripteurs OIT et samplers Vulkan

Les trois descripteurs de buffers OIT sont désormais propres à chaque instance ; ils ne partagent plus leurs handles entre renderers. Les buffers OIT et les gestionnaires de samplers conservent le contexte fourni par leur renderer pour les barrières, attentes et créations de samplers. Le constructeur générique des buffers consulte encore le contexte global et reste à adapter avec ses consommateurs. Sources modifiées, sans compilation ni exécution.

### Textures Vulkan : contexte des ressources

Les textures reçoivent leur contexte à la construction et le conservent lors du transfert de leurs ressources. Les vérifications de format, allocations d’images et noms de ressources utilisent ce contexte. Leur cache et l’overlay reçoivent aussi un contexte explicite ; les renderers et le driver le transmettent aux textures créées. Les attachments de framebuffer et le constructeur des buffers restent à raccorder. Sources modifiées, sans compilation ni exécution.

### Attachments Vulkan : allocation sur le propriétaire

Les attachments de framebuffer reçoivent le contexte qui possède leurs device et physical device. Leurs allocations d’images et noms de ressources utilisent ce contexte, transmis par les drawers et le contexte de présentation. Le staging buffer utilise encore son ancien constructeur global à ce stade. Sources modifiées, sans compilation ni exécution.

### Buffers de transfert et quads Vulkan

Le constructeur des buffers reçoit désormais le contexte d’allocation ; tous ses appels dans les textures, attachments, drawers et buffers OIT transmettent leur propriétaire. Les quads, leurs pipelines et leurs drawers conservent aussi un contexte explicite, y compris les ressources de capture et de présentation partagée. Les algorithmes et tailles de buffers restent conservés. Sources modifiées, sans compilation ni exécution. Le contexte graphique global, les autres helpers et l’état invité Holly restent à isoler.

### Allocateurs de descripteurs Vulkan

Les managers de descripteurs standard et OIT reçoivent le contexte du drawer lors de leur initialisation, avec les layouts. Leurs allocateurs utilisent ce contexte pour la taille de swapchain, les allocations et les mises à jour des descripteurs. Leur terminaison avant initialisation reste possible pour la libération des collections vides. Les managers de pipelines et le compilateur de shaders utilisent encore le contexte global. Sources modifiées, sans compilation ni exécution.

### Pipelines et render passes Vulkan

Les managers de pipelines standard/RTT et OIT/RTT reçoivent le contexte de leur drawer. Les render passes OIT conservent ce même contexte. Les créations de pipelines, layouts et render passes utilisent désormais le propriétaire explicite. Le compilateur de shaders et le wrapper de présentation Swappy restent encore liés au contexte global. Sources modifiées, sans compilation ni exécution.

### Suppression du sélecteur global de contexte Vulkan

Les managers de shaders transmettent leur device au compilateur pour créer les modules. Le compteur de durée de vie du processus glslang est protégé pendant l’initialisation et la fermeture. Le wrapper de présentation reçoit son contexte explicitement. La sortie vidéo conserve le contexte Vulkan qu’elle a créé pour ses présentations et captures ; l’accesseur statique PvrVulkanContext.Instance est supprimé après raccordement de ses consommateurs. Le renderer et le contexte graphique génériques restent globaux, notamment pour leur terminaison ; cette étape ne suffit donc pas encore à isoler deux sorties Holly. Sources modifiées, sans compilation ni exécution.

### Fermeture du contexte possédé par la sortie vidéo

La sortie conserve le contexte Direct3D, OpenGL ou Vulkan qu’elle a créé et le libère dans son finally. Elle ne ferme plus le dernier contexte enregistré globalement. La destruction d’un contexte ne retire la référence globale que si celle-ci désigne encore cette instance. La terminaison du renderer utilise encore le gestionnaire global ; sa propriété reste à isoler, en tenant compte du remplacement Direct3D lors d’une perte de device. Sources modifiées, sans compilation ni exécution.

### Renderer rattaché au contexte de sortie

La sortie vidéo utilise le renderer conservé par son contexte pour les présentations, captures et fermeture. Le gestionnaire peut initialiser et terminer explicitement ce renderer sans retirer celui d’un autre contexte. La reconstruction Direct3D après perte de device remplace le renderer du contexte concerné ; les appels suivants de la sortie retrouvent ce remplacement. Le dispatch des commandes, les files et l’état invité restent encore globaux dans PvrRenderer/Holly : la prise en charge complète de plusieurs instances n’est pas achevée. Sources modifiées, sans compilation ni exécution.

### Renderers et driver OpenGL : contexte explicite

Les renderers OpenGL et OpenGL OIT reçoivent leur contexte à la construction. Les capacités et le swap interval utilisent ce contexte. Le driver conserve le contexte et l’overlay fournis, et utilise le renderer de ce contexte pour redessiner la dernière image. L’accesseur PvrGlGraphicsContext.Instance est supprimé après raccordement des consommateurs. Les fonctions GL, le cache GL et les ressources PvrGles/PvrGl4 restent encore globaux. Sources modifiées, sans compilation ni exécution.

### Retrait du contexte graphique global

Après raccordement des renderers, drivers et sorties vidéo, la classe de base ne conserve plus de dernière instance globale. La construction et la destruction d’un contexte ne remplacent ni n’effacent un autre contexte. Les états de rendu GL et le dispatch global PvrRenderer restent à isoler. Sources modifiées, sans compilation ni exécution.

### Extensions Vulkan par instance et device

L’extension de surface est conservée par le contexte Vulkan et transmise aux opérations de surface. L’extension de swapchain appartient au device et est libérée dans son finally. Les opérations de swapchain ne consultent plus une extension globale remplacée par le dernier device créé. Le chargement de l’API Vulkan et la sélection d’instance des helpers de debug restent globaux et sont encore à traiter. Sources modifiées, sans compilation ni exécution.

### Chargeur Vulkan partagé : durée de vie

Chaque contexte mémorise son acquisition réussie du chargeur et la rend une seule fois à sa fermeture. Un compteur protégé conserve la bibliothèque et l’API tant qu’un contexte les utilise ; une acquisition échouée nettoie uniquement ses ressources partielles. Le verrou intervient au chargement et à la libération. Les helpers de debug sélectionnent encore une instance globale et restent à adapter. Sources modifiées, sans compilation ni exécution.

### Diagnostics Vulkan sans instance globale

Les scopes de labels et les noms d’objets reçoivent l’instance de leur contexte propriétaire. Les transitions d’image transmettent ce contexte à leur scope. Le wrapper PvrVk ne conserve plus une dernière instance globale pour résoudre les fonctions de debug. L’API du chargeur reste partagée avec sa durée de vie comptée ; l’état invité Holly et les ressources GL restent à isoler. Sources modifiées, sans compilation ni exécution.

### Formats de conversion conservés par texture

Chaque texture conserve sa table de formats : Direct3D sélectionne explicitement sa table BGRA, les textures OpenGL/Vulkan utilisent la table RGBA. Le transfert d’une texture conserve sa table, y compris pour la conversion 565 utilisée lors du décodage. La création d’un cache ne remplace plus un sélecteur global de formats. La demande existante de mise à jour des palettes est maintenue. Les tableaux de palettes et l’état temporaire des convertisseurs restent globaux et sont encore à isoler. Sources modifiées, sans compilation ni exécution.

### Paramètres de décodage de texture locaux

L’index de palette et le pointeur du codebook VQ ne sont plus des champs globaux. Un contexte readonly est construit pour chaque décodage de texture et transmis aux conversions, y compris les petites mips et les conversions de palettes. Les tables de délégués restent partagées ; les paramètres variables appartiennent à l’appel. Les sources des tests existants ont été raccordées au paramètre explicite, sans changer les assertions ni exécuter les tests. Les tableaux de palettes, leurs hashes et la VRAM restent globaux et sont encore à isoler. Sources modifiées, sans compilation ni exécution.

### Palettes fournies aux convertisseurs

Les convertisseurs de tiles et unpackers palettés lisent les tableaux reçus dans leur contexte de décodage. Ils ne sélectionnent plus eux-mêmes les tableaux globaux. Les données sont transmises par référence, sans copie des tableaux par tile. Le cache fournit encore les palettes globales actuelles : leur production et leur propriété restent à déplacer avec l’état de la puce. Sources modifiées, sans compilation ni exécution.

### Cache de textures OpenGL propre au contexte

Chaque contexte OpenGL construit son cache. Les textures conservent le cache qui les possède, notamment pour la suppression différée ; le readback RTT reçoit ce cache explicitement. Les renderers utilisent le cache de leur contexte et sa fermeture le vide/nettoie avant la libération GL, avec finally imbriqués. Le cache statique PvrGles.TexCache est supprimé. Les fonctions GL, leurs caches de commandes et les autres états PvrGles/PvrGl4 restent globaux. Sources modifiées, sans compilation ni exécution.

### Upload OpenGL choisi par texture

Chaque texture choisit à sa construction le chemin GL2 ou stockage immutable selon les capacités de son contexte propriétaire, puis conserve ce délégué readonly lors d’un transfert. Un autre contexte ne remplace plus son chemin d’upload. Le format monocanal dépend aussi de la version de ce contexte. Les conditions de sélection existantes sont conservées. Les tables de fonctions et caches de commandes GL restent globaux. Sources modifiées, sans compilation ni exécution.

### Palettes décodées propres aux contextes

Pvr.Texture.Palette.cs porte les conversions existantes et possède les tableaux de couleurs 16/32 bits et leurs hashes. Chaque contexte graphique possède sa palette avec son ordre de couleurs ; ses textures conservent cette palette, y compris lors du transfert de ressources. Les uploads Direct3D, OpenGL et Vulkan utilisent ces tableaux propriétaires. Les fixtures existantes utilisent des palettes locales explicites. Les registres bruts, la VRAM et le dispatch restent globaux ; le point de déclenchement de mise à jour utilise encore le renderer sélectionné et doit suivre leur isolation. Sources modifiées, sans compilation ni exécution.

### Table de fonctions GL liée au thread hôte

La sélection PvrGl est déjà ThreadStatic : elle représente les fonctions du contexte GL courant sur le thread hôte, pas l’état invité de la puce. Le contexte conserve maintenant la table obtenue par Bind et ne la détache que si elle est encore sélectionnée. L’acquisition est dans le try du constructeur pour que les inscriptions et ressources partielles soient nettoyées après un échec. Les états invités PvrGles/PvrGl4 et le cache de commandes GL restent distincts de cette table et encore à isoler. Sources modifiées, sans compilation ni exécution.

### Cache de commandes GL propre à la table hôte

La table de fonctions PvrGl possède maintenant son cache de commandes. Les helpers GL consultent ce cache via la table courante du thread hôte ; l’instance PvrGlCache partagée entre tous les contextes est supprimée. Le détachement de la table sélectionnée nettoie aussi les identifiants de textures préalloués. Les appels et la fermeture restent à effectuer sur le propriétaire avec son contexte GL natif courant. Les ressources invitées PvrGles/PvrGl4, les registres et la VRAM restent à isoler. Sources modifiées, sans compilation ni exécution.

### Capacités fournies aux sources des quads OpenGL

Les quads reçoivent le contexte et construisent leurs sources depuis sa cible GLSL et son header. La source fragment des modifier volumes GLES suit le même raccordement. Les cibles et headers reprennent les sélections existantes GL2/GL3/GLES2/GLES3. Les sources de vertex et autres shaders qui utilisent encore le constructeur historique restent à raccorder, avec l’état global PvrGles/PvrGl4. Sources modifiées, sans compilation ni exécution.

### Sources des pipelines GLES avec contexte explicite

La sélection et la compilation de programme GLES reçoivent le contexte du renderer depuis DrawStrips. Les sources vertex ordinaires/Naomi 2 et les fragments utilisent sa cible GLSL et son header, y compris les modifier volumes. Les états de dessin et dictionnaires de programmes restent encore statiques : ce raccordement de capacités ne constitue pas leur isolation complète. Les sources GL4/OIT restent également à raccorder. Sources modifiées, sans compilation ni exécution.

### Sources GL4/OIT avec contexte explicite

Les sources GL4 et Naomi 2 reçoivent leur contexte pour choisir GLSL desktop/ES. La compilation de pipeline, les modifier volumes et les passes de l’A-buffer reçoivent ce contexte depuis le renderer. La caractéristique Nouveau utilisée par les sources provient aussi du driver propriétaire. Le constructeur de source implicite lisant PvrGles.Gl est supprimé après raccordement des consommateurs. Les ressources et dictionnaires PvrGles/PvrGl4 restent statiques et sont encore à isoler. Sources modifiées, sans compilation ni exécution.

### Framebuffers OpenGL : capacités du propriétaire

Les framebuffers conservent le contexte fourni et utilisent sa version GLES/desktop et ses extensions de profondeur pour choisir leurs attachments. Les helpers RTT, sortie, blit, scaling et capture transmettent ce contexte depuis le renderer. Les sélections de formats existantes sont conservées. Les emplacements qui conservent ces ressources dans PvrGles/PvrGl4 restent statiques et sont encore à déplacer vers leurs propriétaires. Sources modifiées, sans compilation ni exécution.

### Capacités propriétaires des vertex arrays

Les VAO reçoivent le contexte lors du binding et mémorisent la disponibilité des vertex arrays pour leur terminaison. Le détachement reçoit aussi le contexte. Les quads, dessins GLES, modifier volumes et passes OIT transmettent le propriétaire au lieu de lire la version dans PvrGles.Gl. Les objets de ressources conservés par les états statiques PvrGles/PvrGl4 restent à déplacer ; cette étape ne rend pas encore ces états indépendants. Sources modifiées, sans compilation ni exécution.

### Temporaires de dessin locaux

Les champs statiques de programme courant GLES et GL4 sont retirés : leur valeur est uniquement utilisée dans SetGpState et reste désormais locale à cet appel. La liste temporaire d’indices 16 bits appartient au contexte graphique et reste réutilisée entre les uploads. Les états de géométrie, programmes mis en cache et framebuffers PvrGles/PvrGl4 restent encore statiques. Sources modifiées, sans compilation ni exécution.

### Textures auxiliaires OpenGL par contexte

Les identifiants de textures fog et palette appartiennent au contexte graphique. Les uploads et la terminaison commune reçoivent ce propriétaire. Le contexte libère également ces deux ressources dans son finally avant le détachement GL, y compris si la terminaison du renderer n’a pas atteint leur nettoyage. Les autres framebuffers, VAO et programmes conservés dans les états statiques restent à isoler. Sources modifiées, sans compilation ni exécution.

### Ressources de sortie GLES déplacées vers le contexte

RTT, image système, framebuffers de sortie, scaling, routage vidéo et drawer des quads ne sont plus conservés dans PvrGles.Gl. Ils appartiennent au contexte graphique ; les helpers et renderers les atteignent par ce propriétaire. La fermeture du contexte libère chaque ressource dans une chaîne de finally, même après l’échec d’une autre libération. Les routines de présentation/routage du renderer utilisent ce contexte. Les shaders mis en cache, géométries, uniforms et ressources propres à l’OIT restent à isoler. Sources modifiées, sans compilation ni exécution.

### Programmes et uniforms OpenGL par contexte

Les dictionnaires de programmes GLES/OIT, shaders de modifier volumes et uniforms de dessin appartiennent au contexte graphique. La sélection, compilation et utilisation dans les passes de dessin passent par ce propriétaire. La fermeture remet les handles à zéro, tente chaque suppression et rapporte les erreurs de libération sans abandonner les autres programmes. La terminaison GL4 reçoit également le contexte utilisé par ses ressources de sortie. Les géométries, matrices et autres ressources spécifiques de l’A-buffer restent à isoler. Sources modifiées, sans compilation ni exécution.

### Géométries GLES/OIT propres au contexte

Les collections de buffers de vertices, indices, modifier volumes, paramètres de polygones et VAO appartiennent au contexte graphique. La création, l’upload et le binding utilisent ces collections propriétaires. La libération tente chaque ressource et rapporte les erreurs ; les finally de terminaison poursuivent le nettoyage des programmes et sorties. Les matrices, capacités/états de dessin restants et ressources spécifiques de l’A-buffer sont encore à isoler. Sources modifiées, sans compilation ni exécution.

### Matrices et frame courante par contexte

Les matrices et la référence de frame utilisée par GLES/OIT appartiennent au contexte graphique. Le renderer fournit la frame empruntée ; RTT, géométrie, clipping et passes OIT utilisent cette référence et ces matrices par leur propriétaire. La fermeture détache la référence sans détruire la frame empruntée. Les capacités et états de dessin résiduels, ressources spécifiques de l’A-buffer et états invités de Holly restent à isoler. Sources modifiées, sans compilation ni exécution.

### Suppression de PvrGles.Gl partagé

Les capacités résiduelles GLES appartiennent au contexte graphique. Découverte des capacités, liaison des programmes, dessin, capture, driver et création des textures OIT utilisent ce propriétaire. L’instance statique PvrGles.Gl est supprimée après raccordement des consommateurs. Les données encore statiques propres à PvrGl4/A-buffer, aux crosshairs et aux autres modules invités restent à isoler. Sources modifiées, sans compilation ni exécution.

### A-buffer OpenGL : ressources propres au contexte

Les tampons de fragments, pointeurs, compteur atomique, shaders de résolution, quad et lectures différées du compteur appartiennent désormais à `PvrGl4ABuffer`, possédé par `PvrGlGraphicsContext`. Les appels du renderer passent par cet objet interne. La fermeture tente de libérer toutes ces ressources, y compris après un échec partiel d’initialisation, avant de détacher le contexte natif. Le test existant du compteur est adapté à cet objet sans être exécuté.

Les dimensions, textures de profondeur/couleur, FBO et samplers GL4 restent encore statiques. Cette modification ne termine donc pas l’isolation complète de Holly. Sources modifiées ; aucune compilation, exécution ni mesure réalisée.

### Cibles de rendu GL4 par contexte

Les dimensions maximales, textures de profondeur/stencil/couleur, FBO de géométrie et samplers sont déplacés de `PvrGl4` statique vers `PvrGlGraphicsContext.OitTargets`. Les dessins, redimensionnements et initialisations utilisent les cibles de leur contexte. La fermeture remet les handles à zéro et tente chaque libération même après une erreur ; elle est également raccordée au nettoyage du contexte. L’ancien objet statique `PvrGl4.Gl`, devenu inutilisé, est supprimé.

Le routage global du renderer, les registres/VRAM, TA et les services globaux de Holly restent à isoler. Sources modifiées, sans compilation ni exécution.

### Texture de viseur OpenGL par contexte

La texture de viseur appartient au contexte graphique qui la crée et la dessine. Sa fermeture est raccordée au nettoyage des textures de ce contexte, y compris au chemin de fermeture après erreur. Les données graphiques du viseur et sa position ne sont pas modifiées. Le routage global des entrées/OSD reste à isoler avec le reste de Holly. Sources modifiées, sans compilation ni exécution.

### Recréation de l’OSD Vulkan

La recréation du swapchain réinitialise désormais l’OSD du renderer possédé par ce contexte Vulkan, au lieu de sélectionner `PvrRenderer.Backend`. Le helper de sélection globale correspondant est supprimé. Sources modifiées, sans compilation ni exécution.

### Textures personnalisées possédées par Holly

Le singleton `PvrCustomTexture.Instance` est retiré. Chaque instance de Holly possède son chargeur et expose ses opérations par son API publique d’instance. La sortie graphique créée par Holly et ses contextes OpenGL, Direct3D11 et Vulkan empruntent ce même chargeur ; leurs textures et caches le reçoivent explicitement. Les copies de textures conservent leur propriétaire. La terminaison de Holly arrête également ce chargeur. Le chargement préalable aux sorties vidéo est conservé. Les textures synthétiques des tests existants reçoivent un chargeur local, sans lancement des tests.

Les chemins de stockage, options et identifiant de contenu passent encore par `PvrRuntime` global ; la protection VRAM, les registres et le dispatch restent à isoler. La Dreamcast conserve encore son instance machine globale préexistante. Ces modifications ne permettent donc pas encore de déclarer Holly entièrement indépendante. Sources modifiées, sans compilation ni exécution.

L’export des textures utilise également l’ordre des couleurs de la palette propriétaire de la texture, au lieu du type de renderer global. Les conversions existantes sont conservées. Sources modifiées, sans compilation ni exécution.

### Événements graphiques propres à Holly

Chaque Holly possède son `PvrEventManager`. Sa sortie transmet ce canal aux contextes OpenGL, Direct3D11 et Vulkan, puis aux renderers. Les abonnements pause, fermeture et restauration d’état sont rattachés à ce propriétaire et retirés à la fermeture. Le canal global `PvrRuntime.Events` est supprimé. La machine diffuse par l’API de sa puce lorsqu’elle existe.

Le détecteur d’intervalle de présentation appartient également au renderer et reçoit ses événements ; ses calculs sont conservés. Le dispatcher utilise le détecteur du backend sélectionné. Les callbacks d’événement existants modifient seulement leurs indicateurs ; aucune nouvelle politique de thread n’est ajoutée. Le dispatcher, la file de messages, les horloges et les données matérielles restent encore globaux. Sources et fixture existante mises à jour, sans compilation ni exécution.

### Paramètres d’affichage propres à chaque sortie

`PvrFrameOutput` possède ses dimensions et paramètres d’affichage dans `PvrDisplaySettings`, transmis aux contextes, renderers, matrices et overlays. Les calculs de proportions, redimensionnements et positions des viseurs utilisent cet objet. Les valeurs initiales et calculs existants sont conservés ; `PvrRuntime.Display` et ses alias globaux sont retirés. Le dispatcher encore global transmet les paramètres du backend sélectionné au calcul des dimensions.

Le raccordement de l’overlay Direct3D11 est également complété : ses états de mélange et profondeur/stencil reçoivent le contexte demandé par leurs constructeurs. Les registres, options matérielles, VRAM, entrées et file de dispatch restent encore partagés. Sources et fixture existante mises à jour, sans compilation ni exécution.

### Modes d’accès VRAM fournis par l’instance

Les accès Area4 et store queue reçoivent désormais les valeurs `LMMODE0/1` du banc de registres de la Holly appelée. Le pointeur global vers le dernier banc lié, son tableau de remplacement et son index sont supprimés. Le contrat `IHollyPvrDevice` ne reçoit plus le tableau interne des registres ; les méthodes de liaison correspondantes sont retirées. Les branches 32/64 bits et leur transfert restent identiques. Le fichier de constante devenu inutile et son dossier vide sont supprimés.

Les fixtures existantes vérifient désormais la séparation par lectures/écritures des modes dans l’API de la puce, au lieu de contrôler le tableau interne exposé. Ces tests ne sont pas exécutés. La VRAM elle-même, ses protections et l’état YUV restent à isoler. Sources modifiées, sans compilation ni exécution.

### État du décodeur YUV possédé par Holly

Le tampon temporaire et les compteurs de progression YUV sont déplacés vers `PvrYuvDecoder`, possédé par Holly et utilisé par son module graphique interne. Les écritures de registres, transferts TA et store queue, reset et sauvegardes reçoivent explicitement ce décodeur. Les conversions 8×8/384 octets et l’ordre des octets de sauvegarde sont conservés. Les appels Dreamcast de reset et de sauvegarde passent par l’instance de Holly.

Les scénarios YUV existants utilisent leur décodeur local. Leur ancien appel interne `TaWriteSq` est actualisé vers `WriteStoreQueueData`, avec les modes nuls utilisés par ce scénario. Aucun test n’est lancé. Les registres YUV, la VRAM et le routage d’interruption sont encore globaux : l’isolation matérielle complète n’est pas encore acquise. Sources modifiées, sans compilation ni exécution.

### Propriétaire du module graphique interne

`PvrGraphicsModule`, interne à Holly, possède le décodeur YUV, le chargeur de textures personnalisées et le canal d’événements déjà isolés. Holly possède ce module ; les sorties, contextes et renderers l’empruntent. Il remplace la petite façade privée `GraphicsModule` et évite de transmettre séparément ses services à chaque constructeur. Les routes TA/tri/texture existantes sont conservées. La fermeture du propriétaire libère le module, tandis que les sorties ne détruisent pas cet objet emprunté.

La VRAM, les registres et leurs protections restent encore à raccorder à ce propriétaire. Aucun accès extérieur aux modules n’est ajouté. Sources et fixture existante mises à jour, sans compilation ni exécution.

### Protections VRAM et callbacks hôte par propriétaire

`PvrVramProtection` possède la table des textures protégées, son verrou et les callbacks de protection/déprotection/adresse hôte. Chaque module graphique en possède une instance. Les textures conservent leur module ; YUV, écritures Area4/store queue, framebuffers et RTT utilisent sa protection. Les callbacks fournis par la machine sont raccordés par l’API de la Holly de cette machine, puis détachés lors de sa fermeture. La table globale et `Pvr.Memory.Host.cs` sont retirés.

Les scénarios existants réutilisent le module de leurs textures pour provoquer les invalidations ; le scénario YUV emploie le même module pour le décodeur et ses textures protégées. Les calculs de pages, transferts et branches de protection existants sont conservés. Les octets VRAM et leur masque/taille restent encore globaux dans `PvrMemory` : cette étape ne termine pas l’isolation de la mémoire. Sources et fixtures mises à jour, sans compilation ni exécution.

### Stockage VRAM propre à chaque module Holly

La région VRAM appartient désormais à `PvrGraphicsModule.VideoRam`. Son pointeur, sa taille et son masque proviennent de cette région ; `RamRegion` expose en interne sa taille déjà enregistrée. Le module libère la région à sa fermeture. La cartographie de la machine conserve son API publique via l’instance de Holly raccordée. Le stockage statique de `PvrMemory` est supprimé.

Les accès 32/64 bits, textures, YUV, lectures framebuffer/RTT et lecteurs de listes/régions/sommets TA reçoivent leur module. La callback de balayage capture ce propriétaire à son enregistrement ; les calculs et échéances existants sont conservés. Les sauvegardes lisent et restaurent la région de ce même propriétaire. Les scénarios existants utilisent chacun un module commun pour leurs données et textures et le libèrent à leur fin ; aucun test n’est exécuté.

Le banc de registres PowerVR2, l’état TA, le dispatcher, le générateur de balayage et la configuration matérielle conservent encore des états globaux. Ils empêchent toujours de déclarer Holly entièrement indépendante. Sources modifiées, sans compilation ni exécution.

### Ordre de fermeture des consommateurs de VRAM

`DisposeDreamcast()` arrête d’abord la machine et ses producteurs, ferme ensuite la sortie vidéo, puis termine la machine qui libère Holly et sa VRAM. Chaque étape est protégée par les `finally` existants réorganisés pour exécuter aussi les détachements après une erreur. La sortie ne conserve ainsi plus ses caches graphiques pendant la destruction du stockage qu’ils empruntent. Sources modifiées, sans compilation ni exécution.

### Générateur de balayage et horloge par instance

Chaque module possède son `PvrScanGenerator`, ses compteurs de lignes/trames, informations lightgun et identifiants de scheduler. Son horloge et son lecteur de cycles sont liés par l’API de la Holly propriétaire. Le détecteur d’intervalle utilise également cette horloge. Les inscriptions sont nettoyées après une initialisation partielle ; la fermeture tente les deux désinscriptions et peut être répétée avant de détacher l’horloge. Les calculs de balayage, deadlines et octets de sauvegarde sont conservés.

Les appels machine/lightgun, sauvegardes, fréquence de sortie et décisions de file TA accèdent au générateur du module concerné. Le scénario existant de deadline utilise un module local, sans réflexion sur les anciennes variables globales. Aucun test n’est exécuté. Les registres, signaux d’interruption/vblank, l’état TA et le dispatcher restent encore globaux. Sources et fixtures mises à jour, sans compilation ni exécution.

### Signaux internes PowerVR2 raccordés dans Holly

Les IRQ PowerVR2, l’input latch et la sortie vblank sont désormais liés au module de leur Holly. Le mapping des IRQ vers le contrôleur d’interruptions Holly est déplacé du host Dreamcast vers la puce. Le détour module → host machine → contrôleur interne est retiré. La sortie vblank conserve son ordre : service Maple DMA interne, puis notification hôte aux périphériques Maple. Les véritables IRQ externes PCI/extension restent raccordées par le host.

Les chemins TA, YUV, balayage et fin de rendu transportent leur propriétaire. `Pvr.Runtime.Signals.cs` et `GraphicsBindSignals()` sont retirés. Les liaisons sont détachées après erreur de construction et à la fermeture. La sonde YUV existante cible son module, sans état d’interruption global. Les registres, états TA et dispatcher restent à isoler. Sources et fixtures mises à jour, sans compilation ni exécution.

### Banc de registres PowerVR2 propre au module

`PvrRegisterBank`, possédé par le module graphique, contient les octets de registres, leurs vues `ref`, les accès lecture/écriture/reset et le drapeau de palette. `PvrRegisters` conserve les constantes et les types de registres partagés. `Pvr.Registers.cs` est déplacé vers `Pvr.Register.Bank.cs` ; les vues du banc sont dans `Pvr.Register.Bank.Contracts.cs`. Les calculs, masques et valeurs de reset existants sont conservés.

YUV, balayage, TA, matrices, textures, palettes, uniforms et renderers lisent le banc de leur module. Les snapshots framebuffer et les helpers de dimensions/bordure/brouillard reçoivent ce propriétaire. L’API extérieure de Holly reste le passage pour les écritures. Les fixtures existantes utilisent des instantanés de leur banc local. Les registres ne sont plus stockés globalement.

Le dispatcher et l’état de traitement TA, les options/hardware/entrées et des services de runtime restent à isoler. La suppression des références globales concernées est contrôlée par lecture et recherche de source ; aucune compilation, exécution ni mesure ne valide encore l’ensemble.


### Dispatcher graphique propre à chaque Holly

Le module PowerVR2 possède désormais son `PvrRenderer` : backend sélectionné, file de messages, compteurs, suivi du framebuffer et attentes de rendu/rollback. Les contextes GL, Direct3D et Vulkan emploient le dispatcher de leur module. La sortie graphique conserve la responsabilité de libérer son backend sur son propriétaire ; le dispatcher n’ajoute pas de destruction depuis le thread de la machine.

La machine appelle les méthodes d’instance publiques de Holly pour réveiller le consommateur et arrêter ses attentes. Les traitements TA et les caches reçoivent le module concerné pour accéder au compteur et au backend. Les fixtures existantes ont suivi ces signatures.

Cette séparation ne termine pas l’isolation : les pools et le contexte courant TA, ainsi que plusieurs options et callbacks hôte, restent partagés. Aucune compilation ni exécution effectuée pour ces changements.


### File et pool des rendus TA

`PvrTaRenderQueue` appartient au module graphique : contexte en attente, signal de fin, compteurs de saut et pool de recyclage ne sont plus statiques. Le producteur TA et le dispatcher utilisent cette même instance. La terminaison des contextes vide son pool et la destruction du module libère aussi les contextes encore détenus par sa file.

Le contexte TA courant, sa liste d’adresses et le parseur restent statiques à ce stade. Cette étape ne suffit donc pas encore à exécuter deux Holly indépendantes. Les changements et l’adaptation des fixtures n’ont pas été compilés ni exécutés.


### Contexte TA et producteur par module

`Pvr.Ta.Context.Store.cs` remplace `Power.Vr2.Ta.Context.cs`. Son instance conserve le contexte courant, ses pointeurs de données, la liste des adresses et la sérialisation des contextes. L’état courant du producteur, le type de liste et le numéro de passe sont également propres au module ; la table de transitions partagée sert uniquement aux consultations.

La sérialisation conserve l’ordre et la taille des champs existants. Les helpers de production Naomi2 reçoivent explicitement le propriétaire du contexte. La fixture de lecture des paramètres TA retrouve le contexte de sa Holly plutôt qu’un champ statique.

Le parseur de sommets possède encore des états statiques à isoler. Les présents changements n’ont pas été compilés ni exécutés.


### Parseur de sommets propre au module

Les fichiers `Pvr.Ta.Vertex.Parser.cs`, `Pvr.Ta.Vertex.Parser.Tables.cs` et `Pvr.Ta.Vertex.Parser.Utilities.cs` remplacent les anciens fichiers TA Vertices, Constants et Utilities. Chaque module possède son parseur RGBA/BGRA, ses délégués de décodage, les états Naomi2, les références de listes et la liste temporaire de tri. Les décodeurs imbriqués appellent leur propriétaire explicite.

Les tables numériques immuables et les helpers purs restent partagés. Les backends passent par le parseur du module associé à leur contexte. Les fixtures existantes utilisent également leur module. Les algorithmes de décodage et de tri ont été conservés ; aucune mesure de performances ni compilation n’a été effectuée.

Les options graphiques et plusieurs callbacks hôte demeurent statiques dans Holly/PvrRuntime et restent à séparer avant de considérer toutes les instances de Holly indépendantes.


### Callbacks de boucle graphique

Les callbacks de Vblank et d’arrêt du CPU sont maintenant détenus par le module de la Holly raccordée par la machine. `GraphicsBind` est une méthode d’instance. Le dispatcher utilise ces callbacks propriétaires ; `PvrRuntime` ne conserve plus leurs références statiques. Leur détachement reste assuré à la terminaison et à la destruction du module.


### Synchronisation de présentation

Les callbacks de synchronisation de présentation sont liés à la Holly créée pendant le chargement, puis renouvelés lors du rechargement. Le dispatcher consulte ceux de son module. La terminaison détache ces références avec les autres callbacks de boucle ; la fermeture du ManagedCore n’agit plus sur un callback statique partagé.


### Entrées hôte et stockage graphique

Le module possède ses entrées hôte : avance rapide, identifiant et chemin du contenu, chemin inscriptible, traduction et changement du mode flottant. `GraphicsBindHostInputs` utilise la Holly concernée. Le dispatcher, les contextes GL/DX/Vulkan et le loader de textures consultent ce propriétaire.

`Pvr.Asset.Storage.cs` remplace le stockage statique de `Pvr.Runtime.Storage.cs`. Ses répertoires sont liés lors de la création de Holly et mis à jour lors de la configuration du stockage. Les caches DX/Vulkan et les textures personnalisées utilisent ces chemins d’instance. Les options de rendu et les diagnostics globaux restent à traiter. Ces changements n’ont pas été compilés ni exécutés.


### Pointage par instance

Les callbacks du lightgun, de la position de pointage et du type de jeu sont conservés dans le module de la Holly raccordée par Maple. Les overlays GL/DX/Vulkan transmettent leur module aux helpers de visée. La terminaison détache ces callbacks ; `PvrRuntime` ne fournit plus de sélecteur statique pour ces entrées.


### Cadence et traitement de la file

Le choix de rendu sur thread, la cadence Vblank et les paramètres de saut d’image appartiennent au module de chaque Holly. La machine applique les options utilisateur à sa puce à la création et lors de leurs modifications. Le dispatcher et la file TA consultent les mêmes réglages propriétaires. La fixture de la file modifie uniquement ceux de son module.


### Réglages de profondeur

L’échelle de profondeur et le masque de profondeur des polygones translucides appartiennent au module de chaque Holly. Les matrices et les backends emploient leurs valeurs propriétaires. `ApplyGraphicsOptions` applique désormais ces réglages avec ceux de cadence à la puce créée et lors des modifications d’options.


### Étirement et ratios de sortie

L’étirement est un réglage d’instance de Holly. Les helpers de ratio framebuffer reçoivent explicitement le module propriétaire, comme ceux de position de visée et de décalage vidéo. Les backends fournissent leur module et la machine applique la valeur de son option utilisateur.


### Réglages des textures personnalisées et de VSync

Les chemins des textures personnalisées, leurs options de chargement/export et VSync sont désormais des réglages du module. Le loader, les sources personnalisées, les caches et les contextes de présentation consultent leur instance. Les valeurs initiales restent celles des déclarations précédentes ; les fixtures existantes modifient uniquement le module qu’elles possèdent.


### Filtrage et mipmaps

Les réglages de mipmaps, d’agrandissement, de limite de taille filtrée, d’interpolation, de filtrage anisotrope et de filtre des textures appartiennent au module. Les caches, samplers et backends GL/DX/Vulkan consultent les valeurs de leur propriétaire. Les valeurs initiales et les algorithmes existants restent conservés ; aucune compilation ni mesure n’a été effectuée.


### Cadrage par instance

La rotation, les formats larges, la résolution de rendu et le cadrage à échelle entière appartiennent au module de Holly. Les matrices, overlays, contextes et le parseur utilisent ce propriétaire. Le helper de cadrage de fenêtre reçoit le module comme les helpers de ratio. Les valeurs initiales et la résolution de la fixture existante sont conservées.


### Tri, présentation différée et viseur

Le tri par strip, la présentation différée, la duplication d’images, la correction des bords après agrandissement ainsi que les couleurs et la taille des viseurs appartiennent au module de Holly. Les files, le parseur, les pipelines et overlays utilisent leur propriétaire. Le tableau mutable des couleurs n’est plus partagé entre instances.


### Limites des traitements et tampons

La limite de traitement des textures et la capacité du tampon de pixels OIT appartiennent au module de Holly. Les helpers reçoivent ces limites en paramètres et les ressources des backends utilisent la capacité de leur propriétaire. Le découpage OPENMP et les calculs de taille existants sont conservés.


### Sortie vidéo par instance

L’activation de la sortie vidéo, son redimensionnement et sa résolution verticale appartiennent au module de Holly. Les ressources et dimensions des sorties GL/DX/Vulkan utilisent les réglages de leur propriétaire.


### Brouillard et volumes

Le brouillard et les volumes modificateurs sont des réglages du module. Les backends et les hachages des pipelines Vulkan consultent leur propriétaire. Les hachages de polygones sont des méthodes d’instance pour utiliser le même réglage que la création du pipeline ; leur composition reste inchangée.


### Modes framebuffer et rendu vers texture

L’émulation du framebuffer et le rendu vers le tampon de texture sont des options d’instance de Holly. La machine les applique à sa puce ; les files, matrices, packers et backends GL/DX/Vulkan consultent le module propriétaire, y compris les ressources de passes et pipelines Vulkan. Le mode de la fixture des packers est également propre à son module. Les chemins et calculs existants restent conservés.


### Profondeur native et couches OIT

La profondeur native et le nombre de couches par pixel appartiennent au module de Holly. Les compilateurs de shaders et hachages de pipelines utilisent les réglages de leur propriétaire. La machine les applique à sa puce via l’API publique. Les expressions des hachages et les limites existantes de couches sont conservées.


### Sélection du backend

La sortie graphique sélectionne le backend dans le module de sa Holly. Le dispatcher et le parseur utilisent cette sélection propriétaire, notamment pour l’ordre des couleurs et le traitement OIT. La sélection des fixtures ne modifie plus une valeur statique partagée.


### Configuration matérielle et port de géométrie

Le descripteur matériel est configuré sur la Holly de la machine. Les drapeaux arcade/géométrie sont lus depuis son module par le producteur, le parseur, les contextes, shaders et pipelines. L’allocation des contextes TA reçoit explicitement le module pour ses capacités supplémentaires.

Le port de géométrie conserve maintenant son raccordement et son pointeur RAM dans une instance du module. La carte et ses watchers utilisent l’API publique de leur Holly. Le refus des plateformes de géométrie sans périphérique raccordé reste inchangé ; aucun support matériel supplémentaire n’a été introduit. Ces changements n’ont pas été compilés ni exécutés.


### Activation des contrôles OpenGL

Le réglage des contrôles OpenGL appartient au module de Holly. Les contrôles conditionnels reçoivent ce propriétaire depuis leur contexte ; les définitions de vertex arrays reçoivent également le contexte qui les crée. Le tampon OIT conserve son module. Les callbacks de signalement des diagnostics restent partagés à cette étape.


### Diagnostics par instance

`Pvr.Graphics.Diagnostics.cs` conserve les callbacks de vérification et d’erreur dans le module de Holly. L’API publique de liaison est une méthode d’instance. Les traitements TA, caches, protections VRAM et backends utilisent ce propriétaire ; les helpers de compilation et d’allocation Vulkan le reçoivent explicitement. Les métadonnées de diagnostic (expression, fonction, fichier et ligne) restent transmises. La terminaison détache les callbacks.

La table immuable des transitions TA reste partagée. Sa construction unique utilise le diagnostic du module qui la construit ; le module conserve ensuite directement la table et le traitement des paquets n’acquiert pas de verrou pour la consulter. Les contextes TA reçoivent leur propriétaire dès la construction.

Les sélecteurs statiques de diagnostic de Holly/PvrRuntime sont supprimés. Les fixtures existantes suivent les nouveaux constructeurs. Aucun test, build ou benchmark n’a été exécuté pour ces changements.


### Références d’overlay

Les références d’overlay frontend et GL/DX/Vulkan sont propres au module graphique. Les contextes et drivers utilisent ces références empruntées, puis leur détachement efface celles du module à sa fermeture. La propriété des ressources hôte reste chez leur appelant.


### Orientation du codec d’images

L’orientation verticale est fournie à chaque opération de lecture/export. Les deux drapeaux `ThreadStatic` du codec sont supprimés. Les textures personnalisées et les captures transmettent les mêmes orientations qu’auparavant, sans laisser un réglage implicite affecter l’opération suivante du thread.


### Nomenclature AICA

Les fichiers de configuration, mémoire, mémoire ARM, RTC, générateur sonore et registres de canaux AICA suivent maintenant les noms à points (`Aica.Configuration`, `Aica.Memory`, `Aica.Arm.Memory`, `Aica.Rtc`, `Aica.Sound.Generator`, `Aica.Channel.Registers`). Leurs contenus sont conservés à l’identique.

La façade AicaMachine, son interface de registres et plusieurs sous-ensembles restent statiques dans le code courant. Ces renommages ne constituent pas encore leur isolation par instance ; ce raccordement reste à effectuer.


### État RTC AICA

Le RTC est maintenant un objet possédant ses compteurs et son verrou d’écriture. Son propriétaire fournit la lecture de l’option rollback. Les fonctions natives de date et le format des deux champs sauvegardés sont conservés. Le cœur AICA détient ce RTC et la fixture existante possède une instance indépendante.

La façade AICA et les autres sous-ensembles restent statiques à cette étape. L’isolation du RTC prépare leur conversion mais ne permet pas encore deux AICA indépendantes.


### Configuration AICA

La configuration DSP et les entrées hôte sont maintenant portées par un objet de configuration détenu par le cœur AICA. Les traitements et fixtures consultent cet objet. Le cœur et sa façade demeurent statiques à ce stade ; cette étape ne constitue pas encore le raccordement final de plusieurs instances.


### Banc de registres AICA

Le banc de registres, ses vues et le récepteur MIDI sont maintenant détenus par un objet `AicaMemory`. Le cœur conserve ce banc ; les accès ARM, le DSP, le générateur sonore et les instantanés l’utilisent. Les constantes restent statiques et les algorithmes de lecture/écriture sont conservés. Les fixtures existantes et la réflexion du récepteur MIDI suivent ce propriétaire.

Le cœur AICA reste statique à cette étape. La conversion du banc ne suffit donc pas encore à exécuter plusieurs AICA indépendantes.


### Port mémoire et interruptions ARM AICA

Le port mémoire ARM possède maintenant ses états d’interruption dans un objet détenu par le cœur AICA. Les accès ARM, les mises à jour d’interruption et la sauvegarde/restauration emploient ce port. Les règles d’accès et d’alignement mémoire sont conservées.

L’ARM7DI, le générateur sonore et le DSP restent encore liés au cœur statique ; cette étape ne termine pas l’isolation de l’AICA.


### État et runtime DSP AICA

Le DSP possède désormais son état épinglé, son programme décodé, son mode d’exécution, son frontend et ses demandes d’arrêt dans une instance détenue par le cœur. Le frontend natif conserve explicitement ce DSP propriétaire. Les types d’instruction, constantes et conversions pures restent partagés.

Les chemins d’interprétation et de compilation existants sont conservés ; le Dynarec commun est inchangé. Le cœur global, l’ARM7DI et le générateur sonore restent à convertir avant de pouvoir exécuter plusieurs AICA indépendantes. Les fixtures suivent les accès d’instance ; aucune exécution n’a été effectuée.


### Générateur sonore et canaux AICA

Le générateur sonore possède ses 64 canaux et sa sortie PCM. Chaque canal connaît son générateur pour les opérations collectives et la lecture d’échantillons. La construction des tables de calcul reste partagée ; seuls les canaux sont créés par instance. Le cœur utilise le générateur qu’il détient et les fixtures suivent cet objet.

Les algorithmes PCM, ADPCM, enveloppes, filtres et mixage sont conservés. Le cœur global et l’ARM7DI restent à convertir avant l’utilisation de plusieurs AICA indépendantes. Aucun test ni build exécuté.


### ARM7DI intégré par instance

L’ARM7DI possède ses registres épinglés, ses flags, son frontend, son état de lot et sa porte de coordination dans une instance détenue par le cœur AICA. Les tables de compilation et de population de bits restent partagées. Les services natifs retrouvent une fois par appel leur CPU via le handle de propriétaire prévu par le Dynarec commun ; ce handle est libéré après le runtime.

Les accès AICA et les fixtures emploient l’ARM propriétaire. Les traitements interprétés et traduits restent ceux du code existant. Le cœur global et la façade de l’AICA restent à convertir ; plusieurs AICA ne sont donc pas encore isolées de bout en bout. Aucun test ni build exécuté.

### Port de registres AICA encapsulé

Le port `AicaInterface` est interne et possède sa RAM, sa géométrie et ses registres de contrôle. Le cœur détient ce port ; Dreamcast passe par les accès publics de `AicaMachine` pour la RAM, les registres, le RTC et l’interruption. Les appels internes utilisent le port du cœur. L’ordre de sérialisation et le traitement des registres sont conservés.

Le cœur et la façade sont désormais des instances ; le port appartient au cœur de chaque AICA.

### Banque de registres des timers AICA

Chaque timer conserve les pointeurs SCIPD et MCIPD de la banque fournie à son initialisation, comme son compteur existant. Le débordement met à jour cette banque, sans retrouver une banque globale. Les étapes de comptage et les bits d’interruption sont inchangés.

### Cœur AICA détenu par la machine

`AicaMachine` est désormais une façade d’instance possédant son cœur. Celui-ci construit son port, sa banque de registres, ses accès ARM, son ARM7DI, son DSP, son générateur audio, son RTC et ses diagnostics. Les modules conservent leur propriétaire ; les frontends DSP passent par leur DSP propriétaire. Les tables et adresses constantes restent partagées.

`DreamcastEmulator` possède `AicaChip` ; ses raccordements audio, mémoire, interruptions, options et sauvegardes utilisent cette instance. Les fixtures utilisent également des contextes d’instance. Compilation et exécution non réalisées.

Les fixtures AICA possèdent également leur cœur ; leurs accès aux registres, au DSP et à l’ARM utilisent ce contexte. Les fixtures d’intégration Dreamcast utilisent l’AICA de la carte. Aucun contexte invité global de remplacement n’est ajouté. Ces adaptations des sources de tests n’ont pas été exécutées.

Les deux déclarations partielles ARM7DI encore marquées statiques dans les contrats et l’interpréteur sont corrigées pour correspondre au cœur d’instance. Les constantes et tables communes restent statiques.

### Routage mémoire de l’AICA propriétaire

La carte mémoire reçoit l’AICA de sa machine au constructeur. Ses accès aux registres, au RTC, à la RAM audio et aux protections mémoire utilisent cette référence, y compris les watchers imbriqués. Ils ne recherchent plus l’AICA sur la machine globale.

Le port machine `DreamcastHollyHost` reçoit également ses instances SH-4 et AICA. Les interruptions audio, les accès RAM, les événements et le port DMA utilisent ces propriétaires explicites. Le raccordement reste réalisé dans la machine, sans référence d’une puce vers une autre.

### Tampon POSIX de nommage des threads SH-4

Sur demande utilisateur, le tampon partagé de `Sh4PosixHostRuntime.SetThreadName` est remplacé par 17 octets locaux sur la pile pour les noms tronqués, avec terminaison explicite. La longueur de troncature et le chemin des noms courts sont conservés. Deux appels simultanés ne partagent plus ce tampon. Aucun appel de cette fonction n’a été trouvé dans les sources, tests ou scripts actuels ; les workers utilisent `Thread.Name`. Aucun essai POSIX effectué.

### Sortie coopérative de l’AICA

L’API AICA expose `RequestExecutionExit()` et `LastAdvancedSamples`. La demande hôte utilise une génération propre à l’instance ; la boucle ARM/audio rend la main avant l’échantillon suivant et compte les échantillons entièrement avancés. L’instruction ARM courante, le DSP et la sortie audio de l’échantillon ne sont pas coupés. La demande ne détruit ni frontend ni cache et n’intervient pas dans le format de sauvegarde. Aucun thread n’est créé par la puce. Le choix du worker reste à la machine. Modification non compilée et non exécutée.

Le callback d’arrêt des producteurs Dreamcast demande la sortie du SH-4 puis de l’AICA et réveille le consommateur graphique dans les blocs `finally`. Les ressources natives restent libérées par `ReleaseCpuExecutionOwner` sur le worker propriétaire.
