# Analyse des surcoûts — BBC Micro Model A

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1407 images en 30.01 s, soit 46.885 FPS sous instrumentation. CPU processus : 31.234 s ; **22.199 ms CPU/image**.

Thread 35068 : 19765 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 7,76 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.TickCore() | 6,15 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 5,71 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 4,84 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 3,36 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 2,70 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 2,64 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 2,53 % |
| RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services.BbcVideoUla.ClockMasterPeriods(unsigned int32) | 2,49 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 2,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 1,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 1,94 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.ClockInputs(bool,bool) | 1,88 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.AdvanceCharacter() | 1,84 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.RefreshCrtcSignals() | 1,76 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,92 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,07 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 97,00 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 94,83 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 76,82 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 72,50 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 69,81 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 40,17 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 9,75 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Disks.Tick() | 9,74 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.WriteNmosCycle(unsigned int16,unsigned int8) | 9,33 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.Tick() | 9,06 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 8,44 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Serial.Tick() | 8,12 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 7,98 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C. Aucune correction de production.

## Mesure Debug Dynarec

424 images en 30.06 s, soit 14.105 FPS sous instrumentation. CPU processus : 38.797 s ; **91.502 ms CPU/image**.

Thread 51604 : 19696 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 90,58 % |
| System.Array.Clone() | 1,32 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 1,28 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 1,10 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,66 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.UpdateRenderLine(value class System.ReadOnlySpan`1<unsigned int32>,int32,value class System.Span`1<unsigned int64>) | 0,35 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,23 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,20 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,20 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,17 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,17 % |
| System.Runtime.InteropServices.NativeMemory.Free(void*) | 0,11 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,11 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,10 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,96 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,46 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,46 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,46 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 91,45 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ObserveForCompilation(value class Key) | 5,86 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 2,30 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.Capture(value class Key) | 1,78 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.CaptureInstructions(value class Key) | 1,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CompilationQueue.Pump(class System.Action`1<class CompilationWork>) | 1,45 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.PublishCompilation(class CompilationWork) | 1,44 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+BindingRegistry.ReclaimCapacity(int32) | 1,36 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend+PhaseEmitter.Compile(value class System.ReadOnlySpan`1<unsigned int8>) | 1,30 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 1,20 % |
| RetroMediaLab.Chips.Common.Dynarec.Native+SharedCodeCache`1[System.__Canon].TrimIdle() | 1,20 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 22,199 ms CPU/image ; dynarec : 91,502 ms CPU/image ; ecart observe : 312,18 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 28,01 | 29,31 | 30,45 |
| CPU processus (%) | 67,19 | 103,15 | 111,92 |
| Defauts de page/s | 1118,25 | 1775,22 | 2078,67 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 129,95 | 146,92 | 153,80 |
| CPU processus (%) | 92,30 | 127,62 | 163,06 |
| Defauts de page/s | 322,95 | 728,42 | 3624,21 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19765 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19696 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

