# Analyse des surcoûts — MasterSystem

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

5624 images en 30.005 s, soit 187.437 FPS sous instrumentation. CPU processus : 30.609 s ; **5.443 ms CPU/image**.

Thread 41376 : 19812 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 35,82 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 8,42 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 6,06 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 5,62 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m4(int32) | 5,46 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 3,45 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 2,66 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ROP() | 2,64 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.parse_satb_m4(int32) | 2,41 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ReadOpcode(int32) | 2,14 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,68 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Dispatch_op(int32) | 1,67 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 1,46 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 1,38 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,15 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| MasterSystemFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,26 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+EightBitFrameScheduler.Execute(int32) | 98,30 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 63,53 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.render_line(int32) | 61,10 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RenderLine(int32) | 61,09 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 52,09 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 52,02 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 49,33 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.z80_run(unsigned int32) | 36,58 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 36,55 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 29,31 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Dispatch_op(int32) | 20,73 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

837 images en 30.031 s, soit 27.871 FPS sous instrumentation. CPU processus : 31.094 s ; **37.149 ms CPU/image**.

Thread 50364 : 19894 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 58,77 % |
| System.MulticastDelegate.Equals(class System.Object) | 23,38 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 16,34 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 0,27 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 0,20 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 0,15 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,11 % |
| System.Array.Clone() | 0,10 % |
| System.Buffer.ZeroMemoryInternal(unsigned int8&,unsigned int) | 0,06 % |
| System.SpanHelpers.Memmove(unsigned int8&,unsigned int8&,unsigned int) | 0,06 % |
| System.Threading.Thread.Sleep(int32) | 0,06 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,04 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,04 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ExportPortable() | 0,04 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,04 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,93 % |
| MasterSystemFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,81 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+EightBitFrameScheduler.Execute(int32) | 99,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.z80_run(unsigned int32) | 99,45 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].RunNative(unsigned int32) | 99,44 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 99,44 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1+PortableFrontend[System.__Canon].Run(unsigned int32) | 99,44 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 90,18 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 82,65 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1+PortableFrontend[System.__Canon].RefreshWindows() | 23,60 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge.SmsCartridge.get_NativeMemoryPolicy() | 23,39 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion(int64&) | 23,31 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 14,40 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 5,443 ms CPU/image ; dynarec : 37,149 ms CPU/image ; ecart observe : 582,56 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 41376 | 29,156 | 95,25 % |
| 46640 | 1,266 | 4,13 % |
| 52424 | 0,109 | 0,36 % |
| 50380 | 0,047 | 0,15 % |
| 37008 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 50364 | 29,125 | 93,67 % |
| 29692 | 0,688 | 2,21 % |
| 49764 | 0,266 | 0,85 % |
| 32300 | 0,250 | 0,80 % |
| 5576 | 0,141 | 0,45 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Couverture de trace — Debug Interpreter

19812 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19894 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 46,16 | 51,07 | 60,02 |
| CPU processus (%) | 89,67 | 101,82 | 106,00 |
| Defauts de page/s | 38,10 | 282,43 | 1572,24 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 83,67 | 91,49 | 97,32 |
| CPU processus (%) | 23,11 | 100,90 | 113,23 |
| Defauts de page/s | 179,62 | 523,69 | 1500,42 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.

