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

