# Analyse des surcoûts — Acorn A3020

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

233 images en 30.091 s, soit 7.743 FPS sous instrumentation. CPU processus : 30.547 s ; **131.102 ms CPU/image**.

Thread 21756 : 19906 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 28,87 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Advance(int32) | 4,08 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 3,01 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.Advance(int32) | 2,94 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.get_NextEventTicks() | 2,90 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock() | 2,83 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.PrepareEvent() | 2,59 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250Board.Advance(int32) | 2,54 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Motor(int32) | 1,81 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 1,75 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.DrawPixel(int32,int32) | 1,58 % |
| RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Upc82C711.MotorEnabled(int32) | 1,55 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765DriveControl.Advance(int32) | 1,51 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 1,49 % |
| RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Upc82C711.get_NextEventTicks() | 1,25 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| A3020FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26Machine,int32) | 99,94 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RunFrame() | 99,93 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Step() | 99,63 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 87,07 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 82,99 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.ReadWord(unsigned int32,bool,bool,bool,unsigned int32&) | 68,61 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.TryReadWord(unsigned int32,bool,bool,bool,unsigned int32&) | 68,05 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Execute(unsigned int32) | 46,18 % |
| RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250.AdvanceVideo(int32) | 41,13 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 40,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250Board.Advance(int32) | 39,21 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Advance(int32) | 31,37 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 29,89 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.SampleSound() | 28,94 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Constants.ArchimedesVidcConstants.get_LeftStereoWeights() | 28,73 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

160 images en 30.166 s, soit 5.304 FPS sous instrumentation. CPU processus : 31.172 s ; **194.824 ms CPU/image**.

Thread 38824 : 20012 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 97,27 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 1,52 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 0,12 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,10 % |
| System.Array.Clone() | 0,08 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,06 % |
| System.Threading.Thread.Sleep(int32) | 0,05 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.Advance(int32) | 0,03 % |
| RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services.Upd765.get_NextEventTicks() | 0,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250Board.Advance(int32) | 0,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Hardware.Arm250.Services.Arm250FloppyDrive.Advance(int32) | 0,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,02 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 0,02 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.RunWhile(class System.Func`1<bool>) | 99,95 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RunFrame() | 99,95 % |
| A3020FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26Machine,int32) | 99,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,95 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.RunWhile(class System.Func`1<bool>) | 99,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 98,98 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 1,92 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 1,77 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 1,70 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Invoke(value class ExecutionFrame*,value class Slot*) | 1,70 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 1,70 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 1,64 % |
| RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250.AdvanceVideo(int32) | 1,62 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 1,60 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 1,54 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 131,102 ms CPU/image ; dynarec : 194,824 ms CPU/image ; ecart observe : 48,60 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Limite d attribution du profil natif

Une pile qui se termine dans ExecutionEngine.RunNative represente la frontiere geree du code natif. Sa part ne mesure pas exclusivement la methode C# ni le dispatcher ; elle peut inclure le code compile et ses callbacks non visibles. Une collecte native est necessaire pour repartir ce cout. Les tableaux EventPipe restent des parts de temps de thread et non des compteurs CPU materiels.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 377,07 | 377,86 | 378,81 |
| CPU processus (%) | 81,57 | 101,15 | 105,48 |
| Defauts de page/s | 96,59 | 126,08 | 243,32 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 266,80 | 286,38 | 361,76 |
| CPU processus (%) | 86,03 | 102,83 | 119,16 |
| Defauts de page/s | 320,64 | 502,72 | 1455,10 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Piste VIDC observee dans l interpreteur

Les getters de ponderation stereo apparaissent dans les piles suivantes :
- RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Constants.ArchimedesVidcConstants.get_LeftStereoWeights() : 28,73 % inclusifs.

Les coefficients ReadOnlySpan sont definis dans src/RetroMediaLab.Chips/CPU/ARM/ARM250/Constants/Video/Arm250.Vidc.Constants.cs et consultes dans Services/Video/Arm250.Vidc.Sound.cs. Piste : examiner le cout Debug de leur acces repete. Il ne s agit ni d un nombre d allocations ni d un gain prouve ; aucun changement de production.

### Piste de raccordement disquette

Arm250FloppyDrive.Advance figure parmi les couts exclusifs mesures, avec les acces NextEventTicks/Upd765. Le code de Common/Hardware/Arm250/Services/Disk/Arm250.Floppy.Timing.cs utilise deja des echeances de cellule et d INDEX. Piste : mesurer la granularite des appels du scheduler et les consultations/PrepareEvent repetes ; conserver ce regroupement et les frontieres observables DRQ, IRQ et INDEX.


### Couverture de trace — Debug Interpreter

19906 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

20012 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Correspondance avec le code actuel

Les symboles des relevés désignent le binaire profilé au commit de référence. Leurs blocs actuels sont privés dans ARM250 : `CPU/ARM/ARM250/Services/Memory/Arm250.Memc.*.cs`, `Services/IO/Arm250.Ioc.*.cs` et `Services/Video/Arm250.Vidc.*.cs`. Les constantes vidéo sont dans `CPU/ARM/ARM250/Constants/Video/Arm250.Vidc.Constants.cs`. Les blocs intégrés ne dérivent pas des services des contrôleurs externes. Le câblage interne appartient à ARM250 ; la carte emprunte leurs contrats matériels.