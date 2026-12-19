# Analyse des surcoûts — Acorn Archimedes

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

515 images en 30.017 s, soit 17.157 FPS sous instrumentation. CPU processus : 30.297 s ; **58.829 ms CPU/image**.

Thread 8840 : 19951 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 61,37 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock() | 3,56 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 3,21 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.DrawPixel(int32,int32) | 1,95 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 1,86 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RefreshControlInputs() | 1,59 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 1,58 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Tick() | 1,57 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 0,98 % |
| RetroMediaLab.Chips.IO.Acorn.Archimedes.IOC.Services.ArchimedesIoc.Advance(int32) | 0,97 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Step() | 0,93 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.NextVideoColor() | 0,92 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.StartDma() | 0,74 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Advance(int32) | 0,67 % |
| RetroMediaLab.Chips.IO.Acorn.Archimedes.IOC.Services.ArchimedesIoc.SetFiq(unsigned int8,bool) | 0,63 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| ArchimedesFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26Machine,int32) | 99,98 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RunFrame() | 99,96 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Step() | 99,68 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 88,76 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 85,99 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 74,55 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 62,43 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.SampleSound() | 61,46 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Constants.ArchimedesVidcConstants.get_LeftStereoWeights() | 60,94 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.ReadWord(unsigned int32,bool,bool,bool,unsigned int32&) | 58,45 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.TryReadWord(unsigned int32,bool,bool,bool,unsigned int32&) | 58,08 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Execute(unsigned int32) | 54,15 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.BlockTransfer(unsigned int32) | 17,98 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.BlockTransferDecoded(unsigned int32,int32,unsigned int32,unsigned int32) | 17,95 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.WriteWord(unsigned int32,unsigned int32,bool,bool) | 15,33 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

### AMD TBP — Debug interpreteur

Collecte sur le PID 38648 du 19/12/2026, 13:41:47 a 13:42:08 ; duree annoncee 21,055 s, event CPU_TIME, intervalle 1 ms. Mode timer uniquement : assess refuse avec WSL2. Aucun parametre Windows modifie.

Le rapport attribue 4,577 s echantillonnees aux modules nommes, dont coreclr.dll 2,672 s, ntoskrnl.exe 1,464 s et ntdll.dll 0,364 s. Couverture incomplete : le code JIT et les blocs generes ne sont pas identifies ; la pile d appels n etait pas activee dans cette collecte. Ces valeurs ne representent pas tout le temps CPU de l emulation et ne permettent pas de declarer le runtime responsable de l ensemble du cout.

Le thread 51944 porte 4,251 s attribuees ; le thread d emulation 8840 seulement 0,259 s attribuees. Confronter ce resultat aux piles EventPipe et aux compteurs du processus ; ne pas assimiler la part manquante a une absence de travail.

Rapport conserve : Profiling/Surcouts/Interpreter/AMD.Report.csv. Les donnees natives brutes restent disponibles pour cette investigation.

## Mesure Debug Dynarec

294 images en 30.016 s, soit 9.795 FPS sous instrumentation. CPU processus : 30.219 s ; **102.785 ms CPU/image**.

Thread 42220 : 19930 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 91,83 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 3,31 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,40 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock() | 0,25 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 0,24 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 0,16 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 0,16 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Tick() | 0,14 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.BeginInstruction(value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,12 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.DrawPixel(int32,int32) | 0,11 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 0,10 % |
| RetroMediaLab.Chips.Memory.Acorn.Archimedes.MEMC.Services.ArchimedesMemc.Translate(unsigned int32,bool,bool,unsigned int32&) | 0,10 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,09 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RefreshControlInputs() | 0,09 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.StartDma() | 0,09 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RunFrame() | 99,95 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.RunWhile(class System.Func`1<bool>) | 99,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,95 % |
| ArchimedesFpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26Machine,int32) | 99,95 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.RunWhile(class System.Func`1<bool>) | 99,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 99,29 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 7,42 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Invoke(value class ExecutionFrame*,value class Slot*) | 7,42 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 7,23 % |
| RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 6,23 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32) | 5,28 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool) | 5,25 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32) | 4,20 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32) | 3,37 % |
| RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.SampleSound() | 3,31 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 58,829 ms CPU/image ; dynarec : 102,785 ms CPU/image ; ecart observe : 74,72 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 52,11 | 52,64 | 53,29 |
| CPU processus (%) | 41,53 | 98,94 | 105,08 |
| Defauts de page/s | 90,51 | 103,13 | 322,99 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 68,63 | 73,07 | 74,19 |
| CPU processus (%) | 80,79 | 100,28 | 110,09 |
| Defauts de page/s | 318,74 | 457,21 | 1315,20 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### AMD TBP — Debug dynarec

Collecte de 20 secondes demandee sur le PID 37388 ; rapport conserve dans Profiling/Surcouts/Dynarec/AMD.Report.csv. Le rapport attribue 4,441 s aux modules nommes, dont coreclr.dll 2,476 s et ntoskrnl.exe 1,474 s. La couverture du code JIT reste incomplete, comme en interpreteur ; ces valeurs ne decrivent pas tout le cout de l emulation. Aucun compteur IPC/PMU disponible dans le mode TBP retenu.


### Couverture de trace — Debug Interpreter

19951 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19930 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Correspondance avec le code actuel

Les symboles des relevés désignent le binaire profilé au commit de référence. Le montage à puces distinctes utilise `Memory/VLSI/MEMC/VL86C110/`, `IO/VLSI/IOC/VL86C410/` et `Video/VLSI/VIDC/VL86C310/`. La logique de chaque famille est dans son `Common` ; les raccordements entre composants sont dans AcornEmu. Les anciens noms de symboles désignent les profils historiques ; ils ne sont pas les références du code courant.