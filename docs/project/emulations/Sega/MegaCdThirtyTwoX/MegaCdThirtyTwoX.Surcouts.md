# Analyse des surcoûts — MegaCdThirtyTwoX

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `BD588AA0590314A8F243E728285EA98F3DE4B484AE225A1403826A1201BF1DB3`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

269 images en 30.03 s, soit 8.958 FPS sous instrumentation. CPU processus : 30.344 s ; **112.802 ms CPU/image**.

Thread 40532 : 19891 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 80,04 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 3,53 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 2,73 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.Compose32XLine(int32) | 2,11 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 1,40 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 1,35 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteLoop() | 0,55 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.UInt32].get_Item(int32) | 0,45 % |
| RetroMediaLab.Chips.Video.Sega.VDP32X.Vdp32X.RenderLine(int32,value class System.Span`1<unsigned int16>) | 0,35 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.render_bg_m5(int32) | 0,28 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.YM2612Update(value class System.Span`1<int32>,int32) | 0,24 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].step(int32) | 0,21 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteOpcode(unsigned int16) | 0,18 % |
| RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612.chan_calc(class State[],int32) | 0,18 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.RemapLineCore(int32) | 0,17 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| MegaCdThirtyTwoXFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,86 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaCdFrameScheduler.Execute(int32) | 99,09 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.Synchronize(unsigned int32) | 74,22 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.RunProcessor(int32,unsigned int64) | 74,16 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.Execute(int32) | 74,13 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].Execute(int32) | 74,11 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteSelected(int32) | 74,11 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteLoop() | 51,45 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.SynchronizeOther(int32) | 51,16 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X+Sh2Bus.Read16Core(unsigned int32,bool) | 51,12 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteOpcode(unsigned int16) | 49,13 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].readLong(int64) | 47,92 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : BD588AA0590314A8F243E728285EA98F3DE4B484AE225A1403826A1201BF1DB3. Aucune correction de production.

## Mesure Debug Dynarec

30 images en 30.099 s, soit 0.997 FPS sous instrumentation. CPU processus : 30.25 s ; **1008.333 ms CPU/image**.

Thread 53124 : 19853 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 48,68 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 47,19 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.merge(value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,value class RetroMediaLab.Chips.Common.Memory.ArrayPointer`1<unsigned int8>,int32) | 0,75 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 0,50 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line_32(int32) | 0,31 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.Compose32XLine(int32) | 0,28 % |
| RetroMediaLab.Chips.Video.Sega.VDP.Vdp.remap_line(int32) | 0,14 % |
| RetroMediaLab.Chips.Common.Memory.ArrayPointer`1[System.Byte].get_Item(int32) | 0,10 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].GetPortableKey() | 0,09 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 0,09 % |
| System.Threading.Thread.Sleep(int32) | 0,06 % |
| System.Delegate.InternalEqualMethodHandles(class System.Delegate,class System.Delegate) | 0,06 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,06 % |
| RetroMediaLab.Chips.Video.Sega.VDP32X.Vdp32X.RenderLine(int32,value class System.Span`1<unsigned int16>) | 0,05 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 0,05 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,94 % |
| MegaCdThirtyTwoXFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard.RunFrame(value class System.Span`1<int16>,bool) | 99,93 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards.SegaBoard+MegaCdFrameScheduler.Execute(int32) | 99,86 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 96,46 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 87,32 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.Synchronize(unsigned int32) | 85,96 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware.Mega32X.RunProcessor(int32,unsigned int64) | 85,95 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.Execute(int32) | 85,94 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteSelected(int32) | 85,94 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].Execute(int32) | 85,94 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecutePortableBatch() | 85,28 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecutePortableLoop() | 85,21 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2`1+PortableFrontend[RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095+CpuBus].ExecuteBody(unsigned int16,unsigned int32) | 85,17 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : BD588AA0590314A8F243E728285EA98F3DE4B484AE225A1403826A1201BF1DB3. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 112,802 ms CPU/image ; dynarec : 1008,333 ms CPU/image ; ecart observe : 793,90 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 72,23 | 80,67 | 96,82 |
| CPU processus (%) | 82,69 | 100,80 | 105,99 |
| Defauts de page/s | 102,31 | 299,50 | 902,42 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 136,62 | 139,60 | 140,03 |
| CPU processus (%) | 83,99 | 100,24 | 109,93 |
| Defauts de page/s | 315,90 | 412,05 | 1184,03 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 40532 | 29,141 | 96,04 % |
| 51664 | 1,062 | 3,50 % |
| 28320 | 0,078 | 0,26 % |
| 37480 | 0,000 | 0,00 % |
| 49800 | 0,000 | 0,00 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 53124 | 28,969 | 95,76 % |
| 30816 | 0,859 | 2,84 % |
| 45732 | 0,094 | 0,31 % |
| 39376 | 0,094 | 0,31 % |
| 27248 | 0,062 | 0,21 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Couverture de trace — Debug Interpreter

19891 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19853 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

