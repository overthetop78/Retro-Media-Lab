# Analyse des surcoûts — BBC Master ET

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1346 images en 30.014 s, soit 44.845 FPS sous instrumentation. CPU processus : 31.016 s ; **23.043 ms CPU/image**.

Thread 608 : 13679 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 9,62 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 4,75 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 4,63 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.ClockInputs(bool,bool) | 4,01 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 3,95 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 3,54 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.ReadBus(unsigned int16) | 3,28 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 3,09 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.RefreshCrtcSignals() | 2,45 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.AdvanceCharacter() | 2,42 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.UpdateSynchronizations() | 2,36 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 2,31 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.ReadVideoMemory(int32,int32) | 2,22 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 2,14 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.TickSynthesis(bool,bool) | 2,14 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| BbcMasterEtFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine,int32) | 99,98 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,44 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepCmos() | 97,17 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteCmosPhase() | 93,84 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 80,76 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 74,27 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 72,13 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 50,52 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 11,47 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 10,99 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Serial.Tick() | 9,70 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 9,23 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.Tick() | 8,69 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 8,66 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 20,78 | 22,16 | 24,69 |
| CPU processus (%) | 73,67 | 102,64 | 111,04 |
| Defauts de page/s | 5473,58 | 6959,74 | 7552,39 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


## Mesure Debug Dynarec

291 images en 30.06 s, soit 9.681 FPS sous instrumentation. CPU processus : 30.078 s ; **103.361 ms CPU/image**.

Thread 10744 : 13863 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 98,38 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,19 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,17 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.UpdateRenderLine(value class System.ReadOnlySpan`1<unsigned int32>,int32,value class System.Span`1<unsigned int64>) | 0,11 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 0,08 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,07 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 0,05 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity.get_Options() | 0,04 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,04 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ImportPortable6502() | 0,04 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.get_Portable6502Mode() | 0,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.get_CyclesUntilEvent() | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.CommitTo(unsigned int64) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+IrBlock.get_Terminal() | 0,03 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 0,02 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,98 % |
| BbcMasterEtFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine,int32) | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,65 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,65 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,65 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 99,45 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 1,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Invoke(value class ExecutionFrame*,value class Slot*) | 1,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 1,00 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,49 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.ReadCycle(value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,33 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Render() | 0,32 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.RenderCachedScanout() | 0,32 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadCmosCycle(unsigned int16,unsigned int8&,bool) | 0,28 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 0,23 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 23,043 ms CPU/image ; dynarec : 103,361 ms CPU/image ; ecart observe : 348,56 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 75,99 | 89,72 | 105,21 |
| CPU processus (%) | 47,90 | 98,49 | 111,31 |
| Defauts de page/s | 921,91 | 1662,47 | 2582,77 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

13679 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

13863 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

