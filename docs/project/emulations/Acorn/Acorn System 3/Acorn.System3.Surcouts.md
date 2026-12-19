# Analyse des surcoûts — Acorn System 3

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

2513 images en 30.003 s, soit 83.759 FPS sous instrumentation. CPU processus : 30.734 s ; **12.23 ms CPU/image**.

Thread 37388 : 19933 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.ClockTeletext() | 24,46 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.TickCore() | 5,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.TickCharacter() | 5,01 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 4,73 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 4,43 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 4,16 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemVideoConstants.get_TeletextColours() | 3,62 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.Read(unsigned int16) | 3,33 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.Character(int32,int32,int64) | 2,88 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.AdvanceHalfDot() | 2,61 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TickReferenceClock(bool,bool) | 2,60 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.UpdateSerialOutputs() | 2,29 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.UpdateSynchronizations() | 2,15 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 1,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 1,78 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.RunFrame() | 99,90 % |
| AcornSystem3FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine,int32) | 99,90 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,60 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 97,54 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 95,63 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 82,73 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 79,00 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.Tick() | 77,45 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TickReferenceClock(bool,bool) | 76,80 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.TickCharacter() | 66,42 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.ClockTeletext() | 49,43 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 14,50 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 11,52 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.AdvanceHalfDot() | 9,29 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.Tick() | 7,58 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

412 images en 30.008 s, soit 13.73 FPS sous instrumentation. CPU processus : 30.25 s ; **73.422 ms CPU/image**.

Thread 51516 : 19929 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 76,16 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 23,54 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,04 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,02 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,02 % |
| System.Array.Clone() | 0,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 0,02 % |
| System.Threading.Thread.Sleep(int32) | 0,02 % |
| System.Buffer.ZeroMemoryInternal(unsigned int8&,unsigned int) | 0,02 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 0,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 0,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.AfterCallback(value class ExecutionFrame*,value class CallbackEffect) | 0,01 % |
| System.Threading.Monitor.Enter(class System.Object,bool&) | 0,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.CommitTo(unsigned int64) | 0,01 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.ClockTeletext() | 0,01 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| AcornSystem3FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine,int32) | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunPortableClockPhase() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunOnePhase() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 99,98 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.RunFrame() | 99,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 91,49 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 15,14 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 13,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory+Lease.Dispose() | 8,41 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.Dispose() | 8,41 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.End(unsigned int64) | 8,41 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory+Lease.get_Pointer() | 1,35 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 12,230 ms CPU/image ; dynarec : 73,422 ms CPU/image ; ecart observe : 500,34 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 20,50 | 21,47 | 23,16 |
| CPU processus (%) | 92,82 | 102,44 | 106,10 |
| Defauts de page/s | 104,18 | 134,53 | 150,01 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 51,91 | 52,34 | 52,99 |
| CPU processus (%) | 85,14 | 100,33 | 103,74 |
| Defauts de page/s | 317,19 | 327,47 | 361,26 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Piste video teletexte

ClockTeletext represente environ 24 % exclusifs du thread echantillonne. SystemVideo.Teletext.cs avance deja la puce par ClockHalfDots, puis calcule le curseur, les coordonnees et la couleur pour chaque demi-point. Piste : mutualiser les calculs constants sur une cellule et simplifier l ecriture du raster, tout en conservant la succession RGB produite par la puce. Aucun gain n est encore mesure.


### Couverture de trace — Debug Interpreter

19933 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19929 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

