# Analyse des surcoûts — BBC Master 512

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

656 images en 30.042 s, soit 21.836 FPS sous instrumentation. CPU processus : 30.562 s ; **46.589 ms CPU/image**.

Thread 34404 : 19913 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.AdvanceTimers(int64) | 6,02 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.ExecuteStep() | 5,68 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 4,70 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 2,34 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 2,31 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 2,22 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 2,14 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.SelectBusTargets(int32,bool) | 2,12 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 1,90 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.Step() | 1,73 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.BeginExternalBus(int32,bool,bool) | 1,63 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 1,59 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.Execute(unsigned int8) | 1,59 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.IncrementTimer(int32) | 1,54 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.FetchPrefetched() | 1,46 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,94 % |
| BbcMaster512FpsReference.DrawFrame(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine,int64) | 99,94 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,39 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 98,80 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 96,50 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 92,54 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 86,24 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 85,08 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services.Master512Board.RunHostCycle() | 45,37 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.Step() | 44,24 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.ExecuteStep() | 33,23 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 28,57 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.Execute(unsigned int8) | 12,46 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.AdvancePrefetch(int32) | 9,72 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.PrefetchDuringExecution(int32) | 9,65 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 25,11 | 25,80 | 27,35 |
| CPU processus (%) | 92,80 | 101,55 | 105,60 |
| Defauts de page/s | 1432,23 | 1754,54 | 2062,99 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


## Mesure Debug Dynarec

65 images en 30.153 s, soit 2.156 FPS sous instrumentation. CPU processus : 45.859 s ; **705.529 ms CPU/image**.

Thread 2300 : 19824 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 57,53 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 30,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 5,41 % |
| System.Array.Clone() | 2,81 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 1,28 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,52 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,42 % |
| System.Runtime.InteropServices.NativeMemory.Free(void*) | 0,25 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,21 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,17 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,17 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ValidateCapture(value class Key,class CodeIdentity) | 0,09 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,08 % |
| System.Buffer.BulkMoveWithWriteBarrier(unsigned int8&,unsigned int8&,unsigned int) | 0,07 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 0,06 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,94 % |
| BbcMaster512FpsReference.DrawFrame(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine,int64) | 99,94 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,92 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,91 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 76,21 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 57,53 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 57,53 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services.Master512Board.RunHostCycle() | 57,51 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.Step() | 57,51 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186.RunPortable80186Step() | 57,50 % |
| RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services.Cpu80186+PortableFrontend.RunInstruction() | 57,50 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 56,92 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Invoke(value class ExecutionFrame*,value class Slot*) | 40,44 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 40,44 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 46,589 ms CPU/image ; dynarec : 705,529 ms CPU/image ; ecart observe : 1414,36 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 122,82 | 168,57 | 205,30 |
| CPU processus (%) | 83,79 | 149,31 | 200,48 |
| Defauts de page/s | 322,47 | 1191,73 | 3494,07 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Piste commune : pression du cache natif

Le profil dynarec expose Monitor.Enter_Slowpath (30,03 % exclusifs de temps de thread), ReclaimCapacity (21,88 % inclusifs), TrimIdle (13,09 % inclusifs) et Unwind.Unregister (5,41 % exclusifs). Les parts inclusives se recouvrent ; les attentes ne sont pas du temps CPU de calcul. Le code confirme une boucle de recuperation de capacite et une purge complete des entrees inactives. Piste : mesurer besoins, retraits, recompilations et concurrence avant de modifier cette politique. Analyse rattachee au composant dans docs/chips/Common/Dynarec.Common.Problemes.Corrections.md. Aucun code de production modifie.


### Couverture de trace — Debug Interpreter

19913 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19824 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

