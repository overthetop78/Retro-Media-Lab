# Analyse des surcoûts — Acorn System 5

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1050 images en 30.013 s, soit 34.985 FPS sous instrumentation. CPU processus : 30.656 s ; **29.196 ms CPU/image**.

Thread 41664 : 19924 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ClockNmos() | 8,29 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 3,82 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.SetDotClock(bool) | 3,41 % |
| RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services.Sn74Ls165.ResolveGatedClock() | 2,66 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.Read(unsigned int16) | 2,62 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.AdvanceLinearCharacters(int32,class System.Func`3<int32,int32,bool>) | 2,32 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.TryAdvanceSettledCharacterPeriods(int32,bool&) | 2,29 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.AdvanceStableDotClockPeriods(int32) | 2,24 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.AdvanceLocalTime(int64) | 2,07 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.SetExternalClockInput(bool) | 1,92 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TryRunPrivateClockPrefix() | 1,88 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 1,78 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.PrepareAdvancedClockCycle() | 1,78 % |
| RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Services.Sn74Ls374.PublishOutputs() | 1,63 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.Handles(int32) | 1,61 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| AcornSystem5FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine,int32) | 99,91 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.RunFrame() | 99,91 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TryRunPrivateClockPrefix() | 99,83 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.AdvanceIndependentCharacterPeriods(int32,bool) | 47,81 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.SetPhaseZeroInput(bool) | 40,32 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.SetExternalClockInput(bool) | 39,01 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 28,51 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ClockNmos() | 27,84 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemClock.Interfaces.IIndependentClockPeriodReceiver.AdvancePeriods(int32,bool) | 25,02 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.CompletePreparedClockCycle() | 21,88 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 19,13 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.SetDotClock(bool) | 16,44 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.SetDotClock(bool) | 13,91 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 13,40 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.AdvanceMonochromePeriods(int32,bool) | 9,54 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

136 images en 30.052 s, soit 4.525 FPS sous instrumentation. CPU processus : 30.016 s ; **220.703 ms CPU/image**.

Thread 48180 : 19928 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 59,62 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 35,36 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.SetDotClock(bool) | 0,26 % |
| RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services.Sn74Ls165.ResolveGatedClock() | 0,24 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.AdvanceLinearCharacters(int32,class System.Func`3<int32,int32,bool>) | 0,21 % |
| RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services.Sn74Ls165.SetClock(bool) | 0,18 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.AdvanceStableDotClockPeriods(int32) | 0,18 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.AdvanceLocalTime(int64) | 0,18 % |
| RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services.Sn74Ls165.PublishOutputs() | 0,17 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.TryAdvanceSettledCharacterPeriods(int32,bool&) | 0,14 % |
| RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services.Mm52116.FirstDeadline() | 0,12 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 0,11 % |
| RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services.Mm52116.AdvanceTo(int64) | 0,11 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.Vdu80.Services.Vdu80CharacterGenerator.PublishVideo() | 0,10 % |
| RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services.Mm52116.PublishNextEvent(value class System.Nullable`1<int64>) | 0,10 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| AcornSystem5FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine,int32) | 99,97 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.RunFrame() | 99,97 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TryRunPrivateClockPrefix() | 99,95 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.SetPhaseZeroInput(bool) | 95,61 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.SetExternalClockInput(bool) | 95,61 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 95,57 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunPortableClockPhase() | 95,57 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunOnePhase() | 95,56 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 95,55 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 84,97 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.CompletePreparedClockCycle() | 57,94 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.PrepareAdvancedClockCycle() | 37,65 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 24,96 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 22,88 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.Dispose() | 10,44 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 29,196 ms CPU/image ; dynarec : 220,703 ms CPU/image ; ecart observe : 655,93 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 20,86 | 21,52 | 21,98 |
| CPU processus (%) | 90,47 | 102,08 | 107,06 |
| Defauts de page/s | 104,88 | 113,41 | 122,93 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 23,32 | 24,12 | 25,54 |
| CPU processus (%) | 85,11 | 99,66 | 102,82 |
| Defauts de page/s | 92,06 | 169,04 | 336,27 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19924 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19928 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

