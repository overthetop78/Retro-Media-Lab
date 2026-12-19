# Analyse des surcoûts — 32X

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `BD588AA0590314A8F243E728285EA98F3DE4B484AE225A1403826A1201BF1DB3`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

250 images en 30.091 s, soit 8.308 FPS sous instrumentation. CPU processus : 30.141 s ; **120.562 ms CPU/image**.

Thread 48228 : 19982 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 84,95 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 3,67 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 2,27 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.Compose32XLine(int32) | 1,90 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 1,46 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 1,37 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,48 % |
| System.Runtime.CompilerServices.CastHelpers.Box(value class System.Runtime.CompilerServices.MethodTable*,unsigned int8&) | 0,43 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 0,40 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 0,28 % |
| RetroMediaLab.Chips.Video.Sega.VDP32X.Vdp32X.RenderLine(int32,value class System.Span`1<unsigned int16>) | 0,26 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,19 % |
| RetroMediaLab.Chips.Video.Sega.VDP32X.Vdp32X.ToXrgb8888(unsigned int16) | 0,18 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,14 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,13 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,96 % |
| ThirtyTwoXFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,87 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaDriveFrameScheduler.Execute(int32) | 99,67 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.m68k_run(unsigned int32) | 83,30 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].Run(unsigned int32) | 83,29 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 83,29 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.Synchronize(unsigned int32) | 80,54 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.RunProcessor(int32,unsigned int64) | 80,50 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.Execute(int32) | 80,49 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].Execute(int32) | 80,48 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteSelected(int32) | 80,48 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunInterpreted(unsigned int32) | 77,87 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].m68k_read_immediate_16(unsigned int32) | 77,68 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : BD588AA0590314A8F243E728285EA98F3DE4B484AE225A1403826A1201BF1DB3. Aucune correction de production.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 65,32 | 78,45 | 99,87 |
| CPU processus (%) | 53,67 | 98,70 | 104,36 |
| Defauts de page/s | 49,11 | 452,18 | 862,54 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


## Mesure Debug Dynarec

33 images en 30.038 s, soit 1.099 FPS sous instrumentation. CPU processus : 29.75 s ; **901.515 ms CPU/image**.

Thread 41936 : 19845 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 53,68 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 43,63 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 0,48 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 0,31 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.Compose32XLine(int32) | 0,27 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 0,18 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 0,11 % |
| System.Runtime.CompilerServices.CastHelpers.Box(value class System.Runtime.CompilerServices.MethodTable*,unsigned int8&) | 0,07 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 0,05 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,05 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].GetPortableKey() | 0,05 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,04 % |
| RetroMediaLab.Chips.Common.Dynarec.Native+SharedCodeCache`1+Lease[System.__Canon].get_Address() | 0,04 % |
| RetroMediaLab.Chips.Video.Sega.VDP32X.Vdp32X.RenderLine(int32,value class System.Span`1<unsigned int16>) | 0,04 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,96 % |
| ThirtyTwoXFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaDriveFrameScheduler.Execute(int32) | 99,93 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 95,14 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.m68k_run(unsigned int32) | 90,69 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].Run(unsigned int32) | 90,68 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 90,68 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunInterpreted(unsigned int32) | 90,04 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.Synchronize(unsigned int32) | 88,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.RunProcessor(int32,unsigned int64) | 88,00 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].Execute(int32) | 87,99 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.Execute(int32) | 87,99 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteSelected(int32) | 87,99 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : BD588AA0590314A8F243E728285EA98F3DE4B484AE225A1403826A1201BF1DB3. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 120,562 ms CPU/image ; dynarec : 901,515 ms CPU/image ; ecart observe : 647,76 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 48228 | 29,234 | 96,99 % |
| 46256 | 0,719 | 2,38 % |
| 43288 | 0,016 | 0,05 % |
| 49832 | 0,016 | 0,05 % |
| 49792 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 41936 | 28,547 | 95,96 % |
| 50388 | 0,891 | 2,99 % |
| 37808 | 0,078 | 0,26 % |
| 50720 | 0,062 | 0,21 % |
| 44840 | 0,047 | 0,16 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 94,70 | 101,16 | 105,65 |
| CPU processus (%) | 30,89 | 96,77 | 106,78 |
| Defauts de page/s | 332,89 | 429,15 | 805,74 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19982 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19845 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

