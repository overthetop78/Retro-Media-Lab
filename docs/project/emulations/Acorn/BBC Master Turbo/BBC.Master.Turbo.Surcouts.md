# Analyse des surcoûts — BBC Master Turbo

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

847 images en 30.01 s, soit 28.224 FPS sous instrumentation. CPU processus : 31.031 s ; **36.637 ms CPU/image**.

Thread 53112 : 19875 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ClockCmos() | 6,72 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 6,47 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 6,32 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 3,78 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 3,67 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 3,04 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 2,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 2,88 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 2,55 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 2,16 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services.TurboBoard.RunHostCycle() | 1,96 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.RefreshCrtcSignals() | 1,89 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.ReadBus(unsigned int16) | 1,87 % |
| RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services.BbcVideoUla.ClockMasterPeriods(unsigned int32) | 1,82 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Tick() | 1,73 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,95 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,26 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 98,37 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 95,42 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 87,60 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 82,38 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 80,97 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 36,27 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services.TurboBoard.RunHostCycle() | 29,07 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 26,66 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 22,73 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ClockCmos() | 22,10 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 9,19 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 7,06 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 6,89 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

78 images en 30.203 s, soit 2.583 FPS sous instrumentation. CPU processus : 34.188 s ; **438.301 ms CPU/image**.

Thread 38560 : 14927 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 77,85 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 19,82 % |
| System.Array.Clone() | 0,56 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 0,45 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,31 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,09 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,07 % |
| System.Threading.Thread.Sleep(int32) | 0,07 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,07 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,04 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity.get_Options() | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.RefreshHorizon(value class ExecutionFrame*) | 0,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ImportPortable6502() | 0,03 % |
| System.Runtime.InteropServices.NativeMemory.Free(void*) | 0,03 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,90 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,90 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,89 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 99,39 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 72,33 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 72,33 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 72,31 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 72,31 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunPortableClockPhase() | 72,30 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunOnePhase() | 72,29 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services.TurboBoard.RunHostCycle() | 72,29 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 72,05 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Invoke(value class ExecutionFrame*,value class Slot*) | 72,05 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 72,04 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 36,637 ms CPU/image ; dynarec : 438,301 ms CPU/image ; ecart observe : 1096,35 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 28,67 | 29,97 | 32,25 |
| CPU processus (%) | 86,64 | 103,08 | 109,50 |
| Defauts de page/s | 663,68 | 1011,05 | 1365,33 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 92,71 | 124,84 | 151,04 |
| CPU processus (%) | 86,30 | 113,09 | 144,26 |
| Defauts de page/s | 36,36 | 854,11 | 1901,24 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Master Turbo : origine des piles Monitor lentes

Sur les 2 959 echantillons du thread dans Monitor.Enter_Slowpath, 56,94 % passent par FrameMemory.Acquire, 33,42 % par FrameMemory.End et 6,22 % par FrameMemory.GetPointer ; 2,67 % passent par SharedCodeCache.TryAcquire. Ces proportions portent sur les seuls echantillons Monitor, pas sur tout le temps CPU.

Services/Jit.Frame.Memory.cs verrouille _gate dans Acquire, GetPointer, End et EnsureCapacity. ExecutionEngine possede sa propre instance FrameMemory. Les piles montrent des sessions successives depuis PortableFrontend.RunOnePhase ; elles ne prouvent pas qu un verrou de frame est partage entre les deux moteurs ni que 19,82 % du temps est bloque. Piste : mesurer le cout des acquisitions repetées et etudier la duree de la session/lease, en conservant protection SafeHandle, epoch et proprietaire d execution. Aucune suppression de verrou ni correction dans cette campagne.

Piles detaillees : Profiling/Surcouts/Dynarec/Contention.Piles.json du Master Turbo.

### Couverture de trace — Debug Interpreter

19875 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

14927 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

