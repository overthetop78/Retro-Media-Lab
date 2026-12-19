# Analyse des surcoûts — Pico

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1705 images en 30.007 s, soit 56.82 FPS sous instrumentation. CPU processus : 30.547 s ; **17.916 ms CPU/image**.

Thread 6068 : 19843 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 32,35 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 16,14 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 13,57 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 7,28 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 5,77 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.parse_satb_m5(int32) | 3,84 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 3,55 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 2,34 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_obj_m5(int32) | 1,94 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,88 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,67 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte]..ctor(!0[],int32) | 1,20 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 1,10 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 1,05 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.chan_calc(class State[],int32) | 1,03 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,95 % |
| PicoFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,52 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaDriveFrameScheduler.Execute(int32) | 95,78 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.render_line(int32) | 56,87 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RenderLine(int32) | 56,86 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 56,85 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.m68k_run(unsigned int32) | 33,44 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].Run(unsigned int32) | 33,40 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 33,40 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 26,87 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 21,63 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 21,59 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 21,43 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03. Aucune correction de production.

## Mesure Debug Dynarec

643 images en 30.034 s, soit 21.409 FPS sous instrumentation. CPU processus : 30.5 s ; **47.434 ms CPU/image**.

Thread 43696 : 19885 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 51,64 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 32,46 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 4,71 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 2,97 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 1,51 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.parse_satb_m5(int32) | 1,30 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,68 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,48 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,48 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_obj_m5(int32) | 0,41 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 0,40 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.chan_calc(class State[],int32) | 0,39 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,39 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt16].get_Item(int32) | 0,28 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 0,18 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,94 % |
| PicoFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,77 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaDriveFrameScheduler.Execute(int32) | 98,40 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.m68k_run(unsigned int32) | 84,61 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].Run(unsigned int32) | 84,58 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunCore(unsigned int32,bool) | 84,58 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].RunInterpreted(unsigned int32) | 72,69 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1[System.__Canon].ExecuteInstruction() | 72,67 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.Cpu68000`1+PortableFrontend[System.__Canon].ExecuteBody() | 72,63 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 72,61 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 64,62 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 32,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 29,93 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 8257D26FA855300587276829AE4750716359274578894C0E9F6F81C11082FF03. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 17,916 ms CPU/image ; dynarec : 47,434 ms CPU/image ; ecart observe : 164,76 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 47,72 | 56,73 | 66,50 |
| CPU processus (%) | 4,56 | 98,52 | 106,51 |
| Defauts de page/s | 171,37 | 2011,29 | 3985,62 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 72,23 | 87,17 | 105,42 |
| CPU processus (%) | 89,36 | 101,16 | 115,67 |
| Defauts de page/s | 191,11 | 1093,67 | 2087,44 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 6068 | 29,172 | 95,50 % |
| 27636 | 1,141 | 3,73 % |
| 33608 | 0,062 | 0,20 % |
| 20468 | 0,016 | 0,05 % |
| 38672 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 43696 | 29,000 | 95,08 % |
| 50324 | 0,969 | 3,18 % |
| 42744 | 0,109 | 0,36 % |
| 47668 | 0,062 | 0,20 % |
| 45244 | 0,062 | 0,20 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Couverture de trace — Debug Interpreter

19843 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19885 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

