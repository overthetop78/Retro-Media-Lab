# Analyse des surcoûts — Acorn Electron

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1200 images en 30.008 s, soit 39.99 FPS sous instrumentation. CPU processus : 30.594 s ; **25.495 ms CPU/image**.

Thread 10092 : 19931 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronRamSequencer.Drive(unsigned int8,bool,bool,bool) | 9,01 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.RenderPoint(int32) | 7,19 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.TickAlignedClock(int32) | 5,02 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Interfaces.IElectronRamPins.Drive(unsigned int8,bool,bool,bool,unsigned int8) | 4,96 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.FinishClock(int32) | 3,90 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideoTiming.Advance(int32,bool) | 3,14 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.BeginRamClock(int32) | 2,58 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 2,27 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.NextVideoAddress(int32,unsigned int16&) | 2,18 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronUla.TickSerial() | 2,18 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronRamSequencer.LoadOddData() | 1,96 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.TickCpuClock(int32) | 1,93 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronRamSequencer.LoadEvenData() | 1,92 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.get_Dot() | 1,91 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronRamSequencer.get_Busy() | 1,79 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| AcornElectronFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine,int32) | 99,86 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.RunFrame() | 99,86 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,56 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 99,01 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 97,95 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 83,05 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.Tick() | 81,80 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronUla.Tick() | 80,52 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.Tick() | 68,42 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.TickAlignedClock(int32) | 66,52 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 47,48 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.SynchronizeBus(unsigned int16,bool,unsigned int8) | 40,38 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.Read(unsigned int16) | 36,39 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronRamSequencer.Drive(unsigned int8,bool,bool,bool) | 16,23 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.WriteNmosCycle(unsigned int16,unsigned int8) | 11,35 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

322 images en 30.011 s, soit 10.729 FPS sous instrumentation. CPU processus : 31.016 s ; **96.322 ms CPU/image**.

Thread 8704 : 19896 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 78,78 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 20,09 % |
| System.Array.Clone() | 0,23 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,11 % |
| System.Threading.Thread.Sleep(int32) | 0,05 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,05 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,04 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.RenderPoint(int32) | 0,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Interfaces.IElectronRamPins.Drive(unsigned int8,bool,bool,bool,unsigned int8) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,03 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.TickAlignedClock(int32) | 0,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.get_Portable6502Mode() | 0,02 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronUla.TickSerial() | 0,02 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronVideo.TickCpuClock(int32) | 0,02 % |
| RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services.ElectronRamSequencer.Drive(unsigned int8,bool,bool,bool) | 0,02 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| AcornElectronFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine,int32) | 99,95 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,95 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services.ElectronMachine.RunFrame() | 99,95 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 99,95 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 99,94 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunPortableClockPhase() | 99,94 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunOnePhase() | 99,93 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,92 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 92,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 13,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 11,96 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.Dispose() | 6,85 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.End(unsigned int64) | 6,85 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory+Lease.Dispose() | 6,85 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.GetPointer(unsigned int64) | 1,04 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 25,495 ms CPU/image ; dynarec : 96,322 ms CPU/image ; ecart observe : 277,81 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 113,06 | 113,89 | 114,25 |
| CPU processus (%) | 1,53 | 98,83 | 105,18 |
| Defauts de page/s | 94,04 | 114,10 | 279,01 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 156,36 | 164,60 | 170,71 |
| CPU processus (%) | 79,87 | 102,75 | 116,35 |
| Defauts de page/s | 338,15 | 567,69 | 1562,13 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Piste ULA/RAM

Les premiers postes exclusifs interpreteur sont ElectronRamSequencer.Drive, le rendu video et le raccordement IElectronRamPins.Drive. ElectronRamSequencer.cs relaie les phases de transaction DRAM a travers les broches ; la periode video alignee connait deja ces phases. Piste : etudier le cout des relais et la possibilite de regrouper les etats stables, en conservant contention RAM, adressage, ecritures et donnees observables. Aucune simplification appliquee.


### Couverture de trace — Debug Interpreter

19931 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19896 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

