# Analyse des surcoûts — Acorn A3010

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

230 images en 30.006 s, soit 7.665 FPS sous instrumentation. CPU processus : 30.484 s ; **132.541 ms CPU/image**.

Thread 39428 : 19912 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 29,85 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Advance(int32) | 4,19 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock() | 3,16 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.get_NextEventTicks() | 3,13 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 3,12 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.Advance(int32) | 2,52 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250Board.Advance(int32) | 2,49 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.PrepareEvent() | 2,28 % |
| RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Upc82C711.MotorEnabled(int32) | 1,80 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 1,68 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Motor(int32) | 1,59 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765DriveControl.Advance(int32) | 1,54 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.DrawPixel(int32,int32) | 1,46 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765DriveControl.get_NextEventUnits() | 1,44 % |
| RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Upc82C711.Advance(int32) | 1,43 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| A3010FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26Machine,int32) | 99,94 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RunFrame() | 99,93 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Step() | 99,58 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 87,10 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 83,02 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.ReadWord(unsigned int32,bool,bool,bool,unsigned int32&) | 69,67 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.TryReadWord(unsigned int32,bool,bool,bool,unsigned int32&) | 69,11 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Execute(unsigned int32) | 45,28 % |
| RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250.AdvanceVideo(int32) | 42,31 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 41,15 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250Board.Advance(int32) | 37,87 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Advance(int32) | 32,16 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 30,69 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.SampleSound() | 29,85 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Constants.ArchimedesVidcConstants.get_LeftStereoWeights() | 29,60 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

162 images en 30.027 s, soit 5.395 FPS sous instrumentation. CPU processus : 31.172 s ; **192.419 ms CPU/image**.

Thread 42880 : 19914 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 97,01 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 1,58 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 0,14 % |
| System.Array.Clone() | 0,13 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,09 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,07 % |
| System.Threading.Thread.Sleep(int32) | 0,04 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Advance(int32) | 0,04 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock() | 0,03 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.Advance(int32) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,02 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.get_NextEventTicks() | 0,02 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.ExportPortableControl() | 0,02 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.RunWhile(class System.Func`1<bool>) | 99,95 % |
| A3010FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26Machine,int32) | 99,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,95 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.RunWhile(class System.Func`1<bool>) | 99,95 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RunFrame() | 99,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 98,93 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 2,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 1,91 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Invoke(value class ExecutionFrame*,value class Slot*) | 1,91 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 1,90 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 1,84 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 1,81 % |
| RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250.AdvanceVideo(int32) | 1,68 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 1,68 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 1,58 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 132,541 ms CPU/image ; dynarec : 192,419 ms CPU/image ; ecart observe : 45,18 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Limite d attribution du profil natif

Une pile qui se termine dans ExecutionEngine.RunNative represente la frontiere geree du code natif. Sa part ne mesure pas exclusivement la methode C# ni le dispatcher ; elle peut inclure le code compile et ses callbacks non visibles. Une collecte native est necessaire pour repartir ce cout. Les tableaux EventPipe restent des parts de temps de thread et non des compteurs CPU materiels.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 388,32 | 389,60 | 391,83 |
| CPU processus (%) | 70,84 | 100,85 | 106,04 |
| Defauts de page/s | 95,16 | 118,63 | 178,17 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 215,94 | 246,29 | 314,59 |
| CPU processus (%) | 63,46 | 102,54 | 118,87 |
| Defauts de page/s | 318,01 | 518,80 | 1477,23 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Piste VIDC observee dans l interpreteur

Les getters de ponderation stereo apparaissent dans les piles suivantes :
- RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Constants.ArchimedesVidcConstants.get_LeftStereoWeights() : 29,60 % inclusifs.

Les coefficients ReadOnlySpan sont definis dans src/RetroMediaLab.Chips/CPU/ARM/ARM250/Constants/Video/Arm250.Vidc.Constants.cs et consultes dans Services/Video/Arm250.Vidc.Sound.cs. Piste : examiner le cout Debug de leur acces repete. Il ne s agit ni d un nombre d allocations ni d un gain prouve ; aucun changement de production.

### Piste de raccordement disquette

Arm250FloppyDrive.Advance figure parmi les couts exclusifs mesures, avec les acces NextEventTicks/Upd765. Le code de Common/Hardware/Arm250/Services/Disk/Arm250.Floppy.Timing.cs utilise deja des echeances de cellule et d INDEX. Piste : mesurer la granularite des appels du scheduler et les consultations/PrepareEvent repetes ; conserver ce regroupement et les frontieres observables DRQ, IRQ et INDEX.


### Couverture de trace — Debug Interpreter

19912 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19914 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Correspondance avec le code actuel

Les symboles des relevés désignent le binaire profilé au commit de référence. Leurs blocs actuels sont privés dans ARM250 : `CPU/ARM/ARM250/Services/Memory/Arm250.Memc.*.cs`, `Services/IO/Arm250.Ioc.*.cs` et `Services/Video/Arm250.Vidc.*.cs`. Les constantes vidéo sont dans `CPU/ARM/ARM250/Constants/Video/Arm250.Vidc.Constants.cs`. Les blocs intégrés ne dérivent pas des services des contrôleurs externes. Le câblage interne appartient à ARM250 ; la carte emprunte leurs contrats matériels.