# Analyse des surcoûts — MegaCdII

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

951 images en 30.026 s, soit 31.672 FPS sous instrumentation. CPU processus : 30.562 s ; **32.137 ms CPU/image**.

Thread 35504 : 19853 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 39,25 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 15,91 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 9,53 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 7,03 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 6,61 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 3,06 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,85 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte]..ctor(!0[],int32) | 1,68 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,52 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_obj_m5(int32) | 1,52 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,86 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].Cast() | 0,75 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 0,74 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 0,71 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.chan_calc(class State[],int32) | 0,67 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,96 % |
| MegaCdIIFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,71 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaCdFrameScheduler.Execute(int32) | 96,83 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.render_line(int32) | 52,60 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 52,59 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RenderLine(int32) | 52,59 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.scd_update(unsigned int32) | 41,84 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.Update(unsigned int32) | 41,80 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.scd_update(unsigned int32) | 41,80 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 32,99 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].Run(unsigned int32) | 24,99 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 24,98 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.m68k_run(unsigned int32) | 23,91 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03. Aucune correction de production.

## Mesure Debug Dynarec

198 images en 30.001 s, soit 6.6 FPS sous instrumentation. CPU processus : 30.969 s ; **156.408 ms CPU/image**.

Thread 29016 : 19829 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 46,28 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 35,83 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 7,87 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 1,97 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 1,80 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 1,05 % |
| System.Delegate.InternalEqualMethodHandles(class System.Delegate,class System.Delegate) | 0,53 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,29 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+NativeMemoryKernel.Unmap(unsigned int64,unsigned int64,class System.Action`1<class BlockBinding>) | 0,24 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_obj_m5(int32) | 0,23 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 0,18 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+NativePageTable.get_Layout() | 0,16 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 0,15 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+DependencyIndex.BeforeWrite(value class Dependency,class System.Action`1<class BlockBinding>) | 0,14 % |
| System.Array.Clone() | 0,14 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| MegaCdIIFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,97 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,97 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,97 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,92 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaCdFrameScheduler.Execute(int32) | 99,36 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 87,61 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 78,70 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.scd_update(unsigned int32) | 70,99 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.Update(unsigned int32) | 70,98 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.scd_update(unsigned int32) | 70,98 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 70,74 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunInterpreted(unsigned int32) | 66,70 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].ExecuteInstruction() | 66,69 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1+PortableFrontend[System.__Canon].ExecuteBody() | 66,66 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.Scd.s68k_run(unsigned int32) | 41,86 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 32,137 ms CPU/image ; dynarec : 156,408 ms CPU/image ; ecart observe : 386,69 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 62,81 | 73,98 | 84,46 |
| CPU processus (%) | 60,13 | 100,30 | 106,41 |
| Defauts de page/s | 90,08 | 916,92 | 2650,58 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 120,90 | 148,71 | 170,90 |
| CPU processus (%) | 58,28 | 101,89 | 111,81 |
| Defauts de page/s | 329,32 | 852,42 | 1652,11 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 35504 | 29,219 | 95,60 % |
| 39600 | 1,203 | 3,94 % |
| 45020 | 0,047 | 0,15 % |
| 34696 | 0,047 | 0,15 % |
| 52788 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 29016 | 29,016 | 93,69 % |
| 42740 | 0,859 | 2,77 % |
| 5576 | 0,219 | 0,71 % |
| 29692 | 0,203 | 0,66 % |
| 40456 | 0,156 | 0,50 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Couverture de trace — Debug Interpreter

19853 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19829 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

