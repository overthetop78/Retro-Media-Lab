# Analyse des surcoûts — MarkIII

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

6125 images en 30.004 s, soit 204.138 FPS sous instrumentation. CPU processus : 30.578 s ; **4.992 ms CPU/image**.

Thread 29692 : 19886 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 37,87 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 6,97 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 6,81 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m4(int32) | 5,78 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 5,29 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 4,90 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 3,42 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.parse_satb_m4(int32) | 3,01 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ROP() | 2,30 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Dispatch_op(int32) | 1,81 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ReadOpcode(int32) | 1,73 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 1,34 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 1,19 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge.SmsCartridge.read_mapper_default(unsigned int32) | 0,99 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].op_Increment(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<!0>) | 0,98 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| MarkIIIFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,90 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,90 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,90 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,09 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+EightBitFrameScheduler.Execute(int32) | 98,23 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_line(int32) | 67,45 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.render_line(int32) | 63,77 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RenderLine(int32) | 63,76 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 55,43 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 55,37 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 50,44 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.z80_run(unsigned int32) | 33,98 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 33,97 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Execute_op(int32) | 27,95 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Dispatch_op(int32) | 20,68 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

973 images en 30.025 s, soit 32.406 FPS sous instrumentation. CPU processus : 30.797 s ; **31.651 ms CPU/image**.

Thread 35008 : 1913 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 54,99 % |
| System.MulticastDelegate.Equals(class System.Object) | 24,41 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 16,52 % |
| System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle) | 1,05 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 0,21 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,16 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].ImportPortable() | 0,16 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,16 % |
| System.Array.Clone() | 0,10 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,10 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 0,10 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 0,10 % |
| System.Collections.Generic.Dictionary`2[System.IntPtr,System.__Canon].TryGetValue(!0,!1&) | 0,10 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.RefreshHorizon(value class ExecutionFrame*) | 0,10 % |
| System.Threading.Monitor.Enter(class System.Object,bool&) | 0,10 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| MarkIIIFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,74 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+EightBitFrameScheduler.Execute(int32) | 99,58 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.z80_run(unsigned int32) | 99,01 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].RunNative(unsigned int32) | 99,01 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1[System.__Canon].Run(unsigned int32) | 99,01 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1+PortableFrontend[System.__Canon].Run(unsigned int32) | 98,95 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 90,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 82,59 % |
| RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.CpuZ80`1+PortableFrontend[System.__Canon].RefreshWindows() | 24,52 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge.SmsCartridge.get_NativeMemoryPolicy() | 24,41 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion(int64&) | 24,31 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 17,04 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste : examiner les materialisations repetees de tables ReadOnlySpan et leurs appelants ; aucune allocation ou suppression possible n est deduite du seul nom de la fonction.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 4,992 ms CPU/image ; dynarec : 31,651 ms CPU/image ; ecart observe : 534,00 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 29692 | 29,312 | 95,86 % |
| 49080 | 1,078 | 3,53 % |
| 49256 | 0,078 | 0,26 % |
| 51528 | 0,047 | 0,15 % |
| 46732 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 35008 | 29,500 | 95,79 % |
| 40116 | 0,297 | 0,96 % |
| 43820 | 0,203 | 0,66 % |
| 16804 | 0,188 | 0,61 % |
| 50996 | 0,141 | 0,46 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Couverture de trace — Debug Interpreter

19886 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

1913 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

Densite de piles reduite : interpreter les pourcentages avec prudence et ne pas les assimiler a une couverture CPU exhaustive.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 43,23 | 48,71 | 60,71 |
| CPU processus (%) | 18,44 | 99,01 | 105,95 |
| Defauts de page/s | 253,75 | 2381,63 | 4574,88 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 84,43 | 90,62 | 97,81 |
| CPU processus (%) | 39,89 | 100,22 | 118,40 |
| Defauts de page/s | 22,52 | 397,01 | 1441,01 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.

