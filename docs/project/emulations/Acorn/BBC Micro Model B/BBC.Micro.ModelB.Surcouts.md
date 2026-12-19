# Analyse des surcoûts — BBC Micro Model B

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1422 images en 30.012 s, soit 47.381 FPS sous instrumentation. CPU processus : 31.484 s ; **22.141 ms CPU/image**.

Thread 36144 : 19875 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 11,56 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.TickCore() | 5,97 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 4,48 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 4,20 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 3,42 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.Tick() | 2,50 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 2,35 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.ClockInputs(bool,bool) | 2,21 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 2,09 % |
| RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services.BbcVideoUla.ClockMasterPeriods(unsigned int32) | 2,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 1,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 1,89 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 1,84 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 1,80 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.ReadBus(unsigned int16) | 1,75 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,96 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,81 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 97,51 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 95,42 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 77,41 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 73,48 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 71,59 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 40,37 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.WriteNmosCycle(unsigned int16,unsigned int8) | 10,44 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 10,10 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Serial.Tick() | 9,32 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Disks.Tick() | 9,02 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.Tick() | 8,37 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 8,34 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.Tick() | 8,32 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C. Aucune correction de production.

## Mesure Debug Dynarec

431 images en 30.021 s, soit 14.357 FPS sous instrumentation. CPU processus : 38.406 s ; **89.11 ms CPU/image**.

Thread 50484 : 19770 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 89,38 % |
| System.Array.Clone() | 1,82 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 1,55 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 1,24 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,76 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,23 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,21 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,21 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,20 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,17 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,14 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 0,11 % |
| System.Buffer.BulkMoveWithWriteBarrier(unsigned int8&,unsigned int8&,unsigned int) | 0,10 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ValidateCapture(value class Key,class CodeIdentity) | 0,10 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,81 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,81 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,81 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 90,08 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ObserveForCompilation(value class Key) | 7,08 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 2,89 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.Capture(value class Key) | 1,83 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.CaptureInstructions(value class Key) | 1,83 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CompilationQueue.Pump(class System.Action`1<class CompilationWork>) | 1,54 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.PublishCompilation(class CompilationWork) | 1,52 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+IrBlock..ctor(value class Key,int32,value class Instruction[],value class IrType[],value class Access[],class CallSite[],value class Dependency[],value class System.ReadOnlySpan`1<unsigned int8>,value class Terminal,bool) | 1,52 % |
| RetroMediaLab.Chips.Common.Dynarec.Native+SharedCodeCache`1[System.__Canon].TryAcquire(!0,class Lease<!0>&) | 1,47 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 1,45 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity.Clone(class IrBlock,bool) | 1,40 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 22,141 ms CPU/image ; dynarec : 89,110 ms CPU/image ; ecart observe : 302,47 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 27,53 | 28,66 | 31,15 |
| CPU processus (%) | 15,34 | 101,77 | 111,04 |
| Defauts de page/s | 415,28 | 1731,73 | 2103,02 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 121,64 | 148,63 | 168,45 |
| CPU processus (%) | 107,10 | 127,99 | 190,34 |
| Defauts de page/s | 342,81 | 1078,87 | 4031,47 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19875 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19770 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

