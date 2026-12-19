# Analyse des surcoûts — MasterSystemII

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

5739 images en 30.004 s, soit 191.273 FPS sous instrumentation. CPU processus : 30.453 s ; **5.306 ms CPU/image**.

Thread 50728 : 19744 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 36,52 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 8,24 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 6,24 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m4(int32) | 5,06 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 4,62 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 3,28 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 3,20 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.parse_satb_m4(int32) | 3,09 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ROP() | 2,88 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ReadOpcode(int32) | 2,15 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 1,67 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Dispatch_op(int32) | 1,47 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 1,44 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 1,12 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ARG() | 0,95 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| MasterSystemIIFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,18 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+EightBitFrameScheduler.Execute(int32) | 98,23 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 63,77 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.render_line(int32) | 61,05 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RenderLine(int32) | 61,03 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 52,31 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 52,21 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 48,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.z80_run(unsigned int32) | 36,54 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 36,51 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 28,90 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Dispatch_op(int32) | 20,47 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

864 images en 30.005 s, soit 28.795 FPS sous instrumentation. CPU processus : 30.641 s ; **35.464 ms CPU/image**.

Thread 16612 : 19859 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 59,25 % |
| System.MulticastDelegate.Equals(class System.Object) | 23,27 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 15,96 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 0,25 % |
| System.Array.Clone() | 0,16 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 0,16 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,14 % |
| System.SpanHelpers.Memmove(unsigned int8&,unsigned int8&,unsigned int) | 0,07 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 0,07 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ExportPortable() | 0,06 % |
| System.Threading.Thread.Sleep(int32) | 0,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,05 % |
| System.Buffer.ZeroMemoryInternal(unsigned int8&,unsigned int) | 0,05 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,03 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.AfterCallback(value class ExecutionFrame*,value class CallbackEffect) | 0,02 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,92 % |
| MasterSystemIIFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,92 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,92 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,77 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+EightBitFrameScheduler.Execute(int32) | 99,69 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.z80_run(unsigned int32) | 99,57 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].RunNative(unsigned int32) | 99,57 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 99,57 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1+PortableFrontend[System.__Canon].Run(unsigned int32) | 99,56 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 90,47 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 83,17 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1+PortableFrontend[System.__Canon].RefreshWindows() | 23,44 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge.SmsCartridge.get_NativeMemoryPolicy() | 23,28 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion(int64&) | 23,17 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 14,35 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 5,306 ms CPU/image ; dynarec : 35,464 ms CPU/image ; ecart observe : 568,33 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Couverture de trace — Debug Interpreter

19744 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19859 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 42,88 | 48,65 | 60,40 |
| CPU processus (%) | 60,48 | 100,39 | 105,89 |
| Defauts de page/s | 1040,11 | 2031,77 | 4972,83 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 84,83 | 94,47 | 102,18 |
| CPU processus (%) | 93,29 | 102,36 | 110,88 |
| Defauts de page/s | 191,49 | 617,64 | 1534,68 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 50728 | 28,766 | 94,46 % |
| 38376 | 1,391 | 4,57 % |
| 35756 | 0,125 | 0,41 % |
| 13416 | 0,047 | 0,15 % |
| 30208 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 16612 | 28,828 | 94,08 % |
| 25696 | 0,969 | 3,16 % |
| 10016 | 0,156 | 0,51 % |
| 45236 | 0,156 | 0,51 % |
| 27556 | 0,109 | 0,36 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.
