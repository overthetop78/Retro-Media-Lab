# Analyse des surcoûts — Acorn Atom

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

2078 images en 30.004 s, soit 69.257 FPS sous instrumentation. CPU processus : 30.484 s ; **14.67 ms CPU/image**.

Thread 51240 : 19936 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847.TryAdvanceStableHalfClocks(int32) | 9,20 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ClockNmos() | 7,25 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.AtomVideo.AdvanceClocks(int32) | 6,22 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847DataPath.Load(unsigned int8,int32,value class RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Enums.Mc6847Mode) | 4,86 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847Timing.get_ActiveLine() | 4,82 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 4,23 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847.UpdateOutput() | 3,89 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847Timing.get_Scanline() | 3,55 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847Timing.get_Active() | 3,53 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847.ClockMemory() | 2,62 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine.Read(unsigned int16) | 2,45 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847Timing.get_HalfClock() | 2,43 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine.ClockVideo() | 2,35 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847.SetClock(bool) | 2,21 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.AdvanceInputClocksCore(int64) | 2,11 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine.RunFrame() | 99,76 % |
| AcornAtomFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine,int32) | 99,76 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,19 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 96,81 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.AdvanceInputClocks(int64) | 95,05 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.AdvanceInputClocksCore(int64) | 94,57 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 86,43 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ClockNmos() | 85,49 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.CompletePreparedClockCycle() | 80,87 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 78,24 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 68,65 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 67,15 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine.Tick() | 66,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine.ClockVideo() | 63,59 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.AtomVideo.AdvanceClocks(int32) | 61,17 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

284 images en 30.008 s, soit 9.464 FPS sous instrumentation. CPU processus : 30.297 s ; **106.679 ms CPU/image**.

Thread 41320 : 19907 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 67,10 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 31,38 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,17 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,12 % |
| System.Array.Clone() | 0,07 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 0,06 % |
| System.Threading.Thread.Sleep(int32) | 0,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 0,06 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.get_Portable6502Mode() | 0,04 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,04 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ImportPortable6502() | 0,03 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Key.Equals(value class Key) | 0,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.ReadCycle(value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,03 % |
| RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services.Mc6847.TryAdvanceStableHalfClocks(int32) | 0,03 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,93 % |
| AcornAtomFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine,int32) | 99,93 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Services.AtomMachine.RunFrame() | 99,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 99,92 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.AdvanceInputClocks(int64) | 99,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.AdvanceInputClocksCore(int64) | 99,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 99,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunPortableClockPhase() | 99,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunOnePhase() | 99,88 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,87 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 89,11 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.CompletePreparedClockCycle() | 60,90 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.PrepareAdvancedClockCycle() | 39,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 21,16 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 19,62 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 14,670 ms CPU/image ; dynarec : 106,679 ms CPU/image ; ecart observe : 627,19 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 20,05 | 21,15 | 23,34 |
| CPU processus (%) | 76,09 | 100,80 | 104,46 |
| Defauts de page/s | 130,84 | 153,08 | 317,05 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 45,32 | 49,23 | 58,27 |
| CPU processus (%) | 54,78 | 98,82 | 107,10 |
| Defauts de page/s | 318,52 | 472,54 | 1218,95 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Complement AMD TBP avec piles natives

Les deux passages utilisent --config tbp --call-graph 1:64:user:fpo, pendant 20 secondes de chaque fenetre de jeu. Rapports avec piles : Profiling/Surcouts/Interpreter/AMD.Report.csv et Dynarec/AMD.Report.csv.

La collecte confirme les piles natives FPO activees, mais les noms et adresses presentes restent principalement ceux de coreclr.dll et des modules Windows. Le code JIT et les blocs emis ne sont pas identifies ; la couverture ne permet pas de repartir le temps entre traduction native, callbacks et machine. Les adresses non resolues ne sont pas des fonctions RML identifiees.

Piste d observation : disposer d une cartographie des plages natives et de symboles utilisables par le profileur avant de conclure que RunNative lui-meme est couteux. Aucun changement de production applique.

### Piste de progression video

TryAdvanceStableHalfClocks est le premier poste exclusif de l interpreteur, suivi du 6502 et de AtomVideo.AdvanceClocks. Mc6847.StableClocks.cs contient deja une progression regroupee, limitee par les frontieres video et les changements de couleur. Piste : relever les longueurs effectivement regroupees et les retours zero, puis etudier le cout des controles de frontiere dans l appelant. Preserver les lectures memoire et transitions visibles.


### Couverture de trace — Debug Interpreter

19936 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19907 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Correction A5 — sorties anticipées du préfixe stable

Référence de code : `757c535b0`. Dans `Mc6847.StableClocks.cs`, `TryAdvanceStableHalfClocks` retourne immédiatement pour une demande nulle, après la première limitation devenue nulle, puis après la limitation par le prochain fetch devenue nulle. Le calcul des nibbles de couleur reste inchangé lorsqu’une progression est possible. Les avances, les frontières, le récepteur `AtomVideo` et les couleurs ne sont pas modifiés.

Validation : **76/76 tests MC6847 existants réussis en Debug et 76/76 en Release**, sans tests ignorés. Aucun test redondant ajouté. Les cas existants comparent les préfixes à l’avance unitaire, dans les quatorze modes et avec changements de contrôles, reset depuis DD, transactions datées, limites de ligne/champ et tous les pixels du récepteur sur des intervalles partiels.

Protocole intrinsèque : vraie méthode appelée sur six états canoniques obtenus par `SetClock` : demande nulle inactive/active, dernier demi-point de ligne, frontière de fetch, avance positive inactive/active. Les trois seuls champs modifiés par une avance stable positive — demi-horloge, parité CLK et position de cellule — sont rétablis directement dans le banc avant chaque appel ; ce coût de restauration est inclus et identique dans A et B. Aucun accès par réflexion dans la boucle. Chauffe de 10 000 appels puis cinq échantillons de 200 000 appels par passage, ordre A/B/B/A.

Le contrôle du récepteur synthétique utilise `AtomVideo.AdvanceClocks` sur des champs complets : texte variable, GM0 variable, GM7 variable et GM7 constant. Deux champs de chauffe, puis cinq fenêtres de quatre champs par passage. Les callbacks RAM et les remplissages RGB sont inclus. Ce contrôle vérifie la combinaison des avances nulles/positives dans la charge vidéo ; il ne mesure ni le CPU Atom ni ses FPS en jeu.

A et B utilisent les mêmes autres sources et dépendances ; B ajoute seulement les trois sorties anticipées A5. Tiered compilation et ReadyToRun sont désactivés dans les seuls processus du benchmark. Chaque résultat enregistre la DLL chargée, les temps, les allocations et les empreintes des états/sorties ; les lectures RAM sont également comptées dans le contrôle du récepteur.

### Mesure A5 — Debug

SHA-256 A : `9348F7CCC7DB9F5299344431DC9EBA36112C743F20BF74F92AD4C5E34A93A157`. SHA-256 B : `5F1B22506435D61771EA35FADFEFCA1666F6CA334CF72D92DBAFCA50833BD1CC`.

| Appel | Demande | Retour | Avant médiane ns | Après médiane ns | Écart | Avant min–max ns | Après min–max ns | Octets après |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| EndOfLine | 8 | 0 | 34,0990 | 28,1725 | -17,38 % | 30,8325–38,3305 | 27,5310–28,8515 | 0 |
| FetchBoundary | 8 | 0 | 44,5310 | 23,7395 | -46,69 % | 41,8945–45,3955 | 23,5900–27,3075 | 0 |
| PositiveActive | 2 | 2 | 63,6620 | 67,0205 | +5,28 % | 61,7735–72,8195 | 66,4675–74,2865 | 0 |
| PositiveInactive | 8 | 8 | 33,8855 | 38,3222 | +13,09 % | 32,6545–37,5235 | 36,9140–40,5100 | 0 |
| ZeroActive | 0 | 0 | 56,3345 | 5,7603 | -89,77 % | 55,4395–58,2290 | 5,7250–7,1560 | 0 |
| ZeroInactive | 0 | 0 | 25,6358 | 5,7423 | -77,60 % | 23,5725–32,0810 | 5,7050–5,8265 | 0 |

#### Récepteur vidéo seul — Debug

| Charge | Avant médiane ms/champ | Après médiane ms/champ | Écart | Avant min–max ms | Après min–max ms | Octets après |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Gm0Variable | 6,920350 | 6,071787 | -12,26 % | 6,347625–7,598425 | 5,874825–6,515775 | 0 |
| Gm7Constant | 5,517263 | 4,952063 | -10,24 % | 5,151750–6,104275 | 4,894150–5,315650 | 0 |
| Gm7Variable | 13,871500 | 12,687450 | -8,54 % | 12,917075–14,335125 | 12,101675–13,950050 | 0 |
| TextVariable | 6,250113 | 5,591513 | -10,54 % | 5,987250–6,884750 | 5,552425–5,714125 | 0 |

États observables communs aux quatre passages :

| Appel | SHA-256 état |
| --- | --- |
| EndOfLine | `90248028B9D79733E8EE2B83FAE5710CB725708DF255A2182CEDE4AB6B81FFFA` |
| FetchBoundary | `1AD8B704F2E5FBE1FF6F542863C8914BB9E1A0C4881F0A1FF36693419D620DE9` |
| PositiveActive | `BB919018CFCB387383C4D6848F1524E8FDDCAD91EB437FCE1A32B41E5913C81F` |
| PositiveInactive | `0E0575C6ED6DACE955222D11FD444E9C2177A9143E64CF6962416F6329EE0761` |
| ZeroActive | `E8A8BFE65050A26AF0ECC5E4010266783CF4DCFD6A497FD33162921A53E53066` |
| ZeroInactive | `E362DB21B1BB486CB2CEFEAD64F4F8E7B8E991D0BBCA55E2F54AB9BEA4525561` |

Sorties du récepteur communes aux quatre passages :

| Charge | Lectures RAM | Somme des octets | Champs | SHA-256 RGB |
| --- | ---: | ---: | ---: | --- |
| Gm0Variable | 88704 | 11193600 | 22 | `7DE02AD5A3359697B8AB784BF4BD75B307DB0B23357762E695B133F236473329` |
| Gm7Constant | 173184 | 44161920 | 22 | `57CB519A6BA8C9CA3AE7CB1C19F4308CBB88E6FCD427109B5B30A5CA1A81FEBA` |
| Gm7Variable | 173184 | 21914112 | 22 | `1037D8FD668B0415327FFB95627460FE4959D3244F19CA9F68C82C31A21734BA` |
| TextVariable | 173184 | 21914112 | 22 | `AEA59D88F14085CA4FB10E01051DD0447A4E06286153108C4F7C832C976CECC5` |

### Mesure A5 — Release

SHA-256 A : `0E080E6B75D3437DB3007B610FEBB0A4CE88BAA19BB66E8BC1DD96466A67A841`. SHA-256 B : `DCA95AAB9261EB1162E80D9425EFAE95C05DF19E8C7C9211F44E21217F6B6052`.

| Appel | Demande | Retour | Avant médiane ns | Après médiane ns | Écart | Avant min–max ns | Après min–max ns | Octets après |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| EndOfLine | 8 | 0 | 7,2600 | 4,5388 | -37,48 % | 7,1100–7,3400 | 4,5245–7,1970 | 0 |
| FetchBoundary | 8 | 0 | 6,0210 | 3,6683 | -39,08 % | 5,4095–8,5425 | 3,6630–3,7845 | 0 |
| PositiveActive | 2 | 2 | 6,6705 | 7,1327 | +6,93 % | 6,4980–8,6790 | 7,1140–9,1100 | 0 |
| PositiveInactive | 8 | 8 | 5,6297 | 6,4798 | +15,10 % | 5,6020–6,6615 | 6,3080–8,6350 | 0 |
| ZeroActive | 0 | 0 | 6,4772 | 2,1683 | -66,53 % | 6,0450–8,3635 | 2,1600–2,1920 | 0 |
| ZeroInactive | 0 | 0 | 5,5103 | 2,1667 | -60,68 % | 5,3870–5,8515 | 2,1620–2,6825 | 0 |

#### Récepteur vidéo seul — Release

| Charge | Avant médiane ms/champ | Après médiane ms/champ | Écart | Avant min–max ms | Après min–max ms | Octets après |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Gm0Variable | 0,780475 | 0,748025 | -4,16 % | 0,758675–0,873150 | 0,741600–0,872575 | 0 |
| Gm7Constant | 0,574550 | 0,553925 | -3,59 % | 0,570125–0,679100 | 0,540500–0,617425 | 0 |
| Gm7Variable | 1,434775 | 1,410975 | -1,66 % | 1,381850–1,729000 | 1,351975–1,507025 | 0 |
| TextVariable | 0,632450 | 0,601850 | -4,84 % | 0,626400–0,772675 | 0,597700–0,763975 | 0 |

États observables communs aux quatre passages :

| Appel | SHA-256 état |
| --- | --- |
| EndOfLine | `90248028B9D79733E8EE2B83FAE5710CB725708DF255A2182CEDE4AB6B81FFFA` |
| FetchBoundary | `1AD8B704F2E5FBE1FF6F542863C8914BB9E1A0C4881F0A1FF36693419D620DE9` |
| PositiveActive | `BB919018CFCB387383C4D6848F1524E8FDDCAD91EB437FCE1A32B41E5913C81F` |
| PositiveInactive | `0E0575C6ED6DACE955222D11FD444E9C2177A9143E64CF6962416F6329EE0761` |
| ZeroActive | `E8A8BFE65050A26AF0ECC5E4010266783CF4DCFD6A497FD33162921A53E53066` |
| ZeroInactive | `E362DB21B1BB486CB2CEFEAD64F4F8E7B8E991D0BBCA55E2F54AB9BEA4525561` |

Sorties du récepteur communes aux quatre passages :

| Charge | Lectures RAM | Somme des octets | Champs | SHA-256 RGB |
| --- | ---: | ---: | ---: | --- |
| Gm0Variable | 88704 | 11193600 | 22 | `7DE02AD5A3359697B8AB784BF4BD75B307DB0B23357762E695B133F236473329` |
| Gm7Constant | 173184 | 44161920 | 22 | `57CB519A6BA8C9CA3AE7CB1C19F4308CBB88E6FCD427109B5B30A5CA1A81FEBA` |
| Gm7Variable | 173184 | 21914112 | 22 | `1037D8FD668B0415327FFB95627460FE4959D3244F19CA9F68C82C31A21734BA` |
| TextVariable | 173184 | 21914112 | 22 | `AEA59D88F14085CA4FB10E01051DD0447A4E06286153108C4F7C832C976CECC5` |

Chaque médiane regroupe dix échantillons. Le récepteur utilise une ROM de caractères synthétique de 280 octets nuls, la RAM `(byte)(adresse * 17)` ou constante `0xff`, et les entrées de mode `0x00`, `0x10`, `0xf0`. Les mesures après modification allouent zéro octet : 2 000 000 appels par scénario de préfixe et 40 champs par charge de récepteur. Les empreintes et les lectures RAM sont identiques dans les quatre passages de chaque scénario.

Les sorties nulles accélèrent ; les appels positifs seuls ralentissent de 5 à 15 % dans ce banc. Ce surcoût des tests supplémentaires est conservé dans les tableaux. Le bilan du récepteur complet reste favorable sur les quatre charges : −8,54 à −12,26 % en Debug et −1,66 à −4,84 % en Release. A5 est conservé sur cette preuve intrinsèque, sans en déduire un gain identique pour la machine Atom. Ses FPS en jeu restent à mesurer.

### Code remplacé A5

```csharp
    public int TryAdvanceStableHalfClocks(int halfClocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(halfClocks);
        var half = _timing.HalfClock;
        var count = Math.Min(halfClocks, C.HalfClocksPerLine - half - 1);
        if (half >= C.ActiveHalfClockStart && half < C.ActiveHalfClockEnd)
            count = Math.Min(count, C.ActiveHalfClockEnd - half - 1);
        else
        {
            // Frontières conservatives des sorties numériques et du composite nominal.
            var boundary = half < C.EqualisingPulseHalfClocks ? C.EqualisingPulseHalfClocks
                : half < C.HorizontalSyncEnd ? C.HorizontalSyncEnd
                : half < C.BurstHalfClockStart ? C.BurstHalfClockStart
                : half < C.RowPresetStart ? C.RowPresetStart
                : half < C.RowPresetEnd ? C.RowPresetEnd
                : half < C.BurstHalfClockEnd ? C.BurstHalfClockEnd
                : half < C.BorderHalfClockStart ? C.BorderHalfClockStart
                : half < C.ActiveHalfClockStart ? C.ActiveHalfClockStart
                : half < C.ActiveHalfClockEnd ? C.ActiveHalfClockEnd
                : half < C.HalfClocksPerLine - C.HorizontalSyncEnd
                    ? C.HalfClocksPerLine - C.HorizontalSyncEnd : C.HalfClocksPerLine;
            count = Math.Min(count, boundary - half - 1);
        }
        if (_timing.ActiveLine && _nextFetchHalfClock > half)
            count = Math.Min(count, _nextFetchHalfClock - half - 1);
        if (Active && _displayValid && _cellDot < _pixels.PixelCount)
        {
            var remaining = _pixels.PixelCount - _cellDot - 1;
            if (remaining == 0) return 0;
            // Comparer les nibbles au niveau courant, sans nouvelle lecture mémoire.
            var next = _pixels.Pixels >> ((_cellDot + 1) * C.PackedColourBits);
            var repeated = (ulong)Colour * 0x1111111111111111UL;
            var run = BitOperations.TrailingZeroCount(next ^ repeated) / C.PackedColourBits;
            count = Math.Min(count, Math.Min(remaining, run));
        }
        if (count <= 0) return 0;
        _timing.AdvanceStableHalfClocks(count);
        if (_displayValid) _cellDot += count;
        return count;
    }
```

### Code appliqué A5

```csharp
    public int TryAdvanceStableHalfClocks(int halfClocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(halfClocks);
        if (halfClocks == 0) return 0;
        var half = _timing.HalfClock;
        var count = Math.Min(halfClocks, C.HalfClocksPerLine - half - 1);
        if (half >= C.ActiveHalfClockStart && half < C.ActiveHalfClockEnd)
            count = Math.Min(count, C.ActiveHalfClockEnd - half - 1);
        else
        {
            // Frontières conservatives des sorties numériques et du composite nominal.
            var boundary = half < C.EqualisingPulseHalfClocks ? C.EqualisingPulseHalfClocks
                : half < C.HorizontalSyncEnd ? C.HorizontalSyncEnd
                : half < C.BurstHalfClockStart ? C.BurstHalfClockStart
                : half < C.RowPresetStart ? C.RowPresetStart
                : half < C.RowPresetEnd ? C.RowPresetEnd
                : half < C.BurstHalfClockEnd ? C.BurstHalfClockEnd
                : half < C.BorderHalfClockStart ? C.BorderHalfClockStart
                : half < C.ActiveHalfClockStart ? C.ActiveHalfClockStart
                : half < C.ActiveHalfClockEnd ? C.ActiveHalfClockEnd
                : half < C.HalfClocksPerLine - C.HorizontalSyncEnd
                    ? C.HalfClocksPerLine - C.HorizontalSyncEnd : C.HalfClocksPerLine;
            count = Math.Min(count, boundary - half - 1);
        }
        if (count <= 0) return 0;
        if (_timing.ActiveLine && _nextFetchHalfClock > half)
            count = Math.Min(count, _nextFetchHalfClock - half - 1);
        if (count <= 0) return 0;
        if (Active && _displayValid && _cellDot < _pixels.PixelCount)
        {
            var remaining = _pixels.PixelCount - _cellDot - 1;
            if (remaining == 0) return 0;
            // Comparer les nibbles au niveau courant, sans nouvelle lecture mémoire.
            var next = _pixels.Pixels >> ((_cellDot + 1) * C.PackedColourBits);
            var repeated = (ulong)Colour * 0x1111111111111111UL;
            var run = BitOperations.TrailingZeroCount(next ^ repeated) / C.PackedColourBits;
            count = Math.Min(count, Math.Min(remaining, run));
        }
        if (count <= 0) return 0;
        _timing.AdvanceStableHalfClocks(count);
        if (_displayValid) _cellDot += count;
        return count;
    }
```
