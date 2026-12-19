# Analyse des surcoûts — MegaCd

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

971 images en 30.001 s, soit 32.366 FPS sous instrumentation. CPU processus : 30.5 s ; **31.411 ms CPU/image**.

Thread 49760 : 19888 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 40,53 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 16,22 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 10,10 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 6,51 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 6,35 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 2,61 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_obj_m5(int32) | 1,71 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte]..ctor(!0[],int32) | 1,50 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,28 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,05 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,79 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 0,78 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 0,73 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte]..ctor(value class System.Span`1<!0>,int32) | 0,61 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.chan_calc(class State[],int32) | 0,58 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,93 % |
| MegaCdFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaCdFrameScheduler.Execute(int32) | 96,83 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.render_line(int32) | 51,12 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 51,11 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RenderLine(int32) | 51,11 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.scd_update(unsigned int32) | 43,33 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.Update(unsigned int32) | 43,31 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.scd_update(unsigned int32) | 43,31 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 31,75 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].Run(unsigned int32) | 26,63 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 26,63 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.m68k_run(unsigned int32) | 25,55 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03. Aucune correction de production.

### Couverture de trace — Debug Interpreter

19888 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Mesure Debug Dynarec

193 images en 30.136 s, soit 6.404 FPS sous instrumentation. CPU processus : 31.219 s ; **161.755 ms CPU/image**.

Thread 35588 : 19884 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 46,99 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 34,66 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 7,46 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 2,11 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 2,08 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 1,07 % |
| System.Delegate.InternalEqualMethodHandles(class System.Delegate,class System.Delegate) | 0,46 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,26 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,26 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+NativeMemoryKernel.Unmap(unsigned int64,unsigned int64,class System.Action`1<class BlockBinding>) | 0,23 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_obj_m5(int32) | 0,23 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,22 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,18 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 0,16 % |
| System.Array.Clone() | 0,15 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,99 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,99 % |
| MegaCdFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,99 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,91 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaCdFrameScheduler.Execute(int32) | 99,37 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 87,10 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 77,86 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.scd_update(unsigned int32) | 70,21 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.scd_update(unsigned int32) | 70,19 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.Update(unsigned int32) | 70,19 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 69,93 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunInterpreted(unsigned int32) | 66,16 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].ExecuteInstruction() | 66,13 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1+PortableFrontend[System.__Canon].ExecuteBody() | 66,07 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.s68k_run(unsigned int32) | 40,67 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 31,411 ms CPU/image ; dynarec : 161,755 ms CPU/image ; ecart observe : 414,96 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 63,00 | 74,20 | 82,45 |
| CPU processus (%) | 1,54 | 98,11 | 104,97 |
| Defauts de page/s | 88,56 | 917,71 | 3282,24 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 117,42 | 144,19 | 166,99 |
| CPU processus (%) | 60,37 | 102,30 | 119,29 |
| Defauts de page/s | 319,04 | 823,64 | 1644,57 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 49760 | 29,266 | 95,95 % |
| 50840 | 1,125 | 3,69 % |
| 20468 | 0,016 | 0,05 % |
| 46732 | 0,016 | 0,05 % |
| 47136 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 35588 | 29,172 | 93,44 % |
| 46020 | 1,062 | 3,40 % |
| 43696 | 0,203 | 0,65 % |
| 43976 | 0,141 | 0,45 % |
| 31768 | 0,141 | 0,45 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Couverture de trace — Debug Dynarec

19884 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

