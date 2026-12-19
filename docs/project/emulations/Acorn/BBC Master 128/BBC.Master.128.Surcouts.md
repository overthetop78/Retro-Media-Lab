# Analyse des surcoûts — BBC Master 128

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `2F33E0FB9A621639508DFF546471B546F64426A9E613E7160D166153E3DAE509`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1289 images en 30.023 s, soit 42.933 FPS sous instrumentation. CPU processus : 31.25 s ; **24.244 ms CPU/image**.

Thread 2132 : 19840 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 8,55 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 4,60 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 4,07 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 3,90 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 3,75 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 3,73 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.RefreshCrtcSignals() | 3,08 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Tick() | 2,65 % |
| RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services.BbcVideoUla.ClockMasterPeriods(unsigned int32) | 2,52 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 2,41 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 2,35 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.AdvanceCharacter() | 2,31 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 2,29 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.ReadBus(unsigned int16) | 2,07 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.ReadVideoMemory(int32,int32) | 2,03 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,94 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,88 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 97,47 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 92,73 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 78,25 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 73,58 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 71,30 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 50,06 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 12,49 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 9,07 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 9,00 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.WriteCmosCycle(unsigned int16,unsigned int8) | 8,69 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 8,41 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Disks.Tick() | 7,00 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Tick() | 6,36 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 2F33E0FB9A621639508DFF546471B546F64426A9E613E7160D166153E3DAE509. Aucune correction de production.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 28,29 | 28,98 | 30,43 |
| CPU processus (%) | 99,24 | 104,33 | 109,17 |
| Defauts de page/s | 471,49 | 649,55 | 896,19 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


## Mesure Debug Dynarec

257 images en 30.05 s, soit 8.552 FPS sous instrumentation. CPU processus : 35.047 s ; **136.369 ms CPU/image**.

Thread 38364 : 19848 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 95,51 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 0,85 % |
| System.Array.Clone() | 0,81 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,60 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 0,56 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,25 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,14 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,13 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,09 % |
| System.Threading.Thread.Sleep(int32) | 0,07 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,07 % |
| System.Buffer.BulkMoveWithWriteBarrier(unsigned int8&,unsigned int8&,unsigned int) | 0,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ValidateCapture(value class Key,class CodeIdentity) | 0,05 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,04 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,78 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 95,79 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ObserveForCompilation(value class Key) | 3,15 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 1,27 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.CaptureInstructions(value class Key) | 0,88 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.CompilePhase(value class Key) | 0,88 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.Capture(value class Key) | 0,88 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend+PhaseEmitter.Compile(value class System.ReadOnlySpan`1<unsigned int8>) | 0,87 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CompilationQueue.Pump(class System.Action`1<class CompilationWork>) | 0,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.PublishCompilation(class CompilationWork) | 0,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Native+SharedCodeCache`1[System.__Canon].TryAcquire(!0,class Lease<!0>&) | 0,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+IrBlock..ctor(value class Key,int32,value class Instruction[],value class IrType[],value class Access[],class CallSite[],value class Dependency[],value class System.ReadOnlySpan`1<unsigned int8>,value class Terminal,bool) | 0,77 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 2F33E0FB9A621639508DFF546471B546F64426A9E613E7160D166153E3DAE509. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 24,244 ms CPU/image ; dynarec : 136,369 ms CPU/image ; ecart observe : 462,50 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Piste de rendu video

Video.Tick arrive en tete de l interpreteur ; PublishOutputs du CRTC fait aussi partie des postes mesures. Le Tick video fait progresser le teletexte et l ULA avant la selection du rendu. Piste : verifier le travail necessaire dans le mode bitmap et les possibilites de traitement regroupe, en preservant phase du teletexte, historiques DE/curseur et retards d adresse du CRTC lors des changements de mode.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 112,41 | 126,43 | 134,73 |
| CPU processus (%) | 53,91 | 115,53 | 140,56 |
| Defauts de page/s | 323,00 | 925,85 | 2450,04 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19840 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19848 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

