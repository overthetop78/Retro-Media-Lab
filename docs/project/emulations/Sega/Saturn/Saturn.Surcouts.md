# Analyse des surcoûts — Saturn

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `B986F6066E11399F6E6541DFA38BCA248CDE63C75FC4F77CF286B0A1B51B4FA1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

446 images en 30.044 s, soit 14.845 FPS sous instrumentation. CPU processus : 75.453 s ; **169.177 ms CPU/image**.

Thread 608 : 19792 echantillons dans la fenetre Go/Measured. Thread selectionne par son temps CPU observe ; les cinq principaux threads sont detailles dans Piles.CpuThreads.json. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 86,50 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.DigPixel(int32,int32,unsigned int16) | 4,05 % |
| System.Threading.Monitor.Wait(class System.Object) | 1,80 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.PublishSaturnVideo(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware) | 1,63 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.RenderLines(value class System.Span`1<unsigned int32>,int32,int32,unsigned int16,bool,bool) | 0,65 % |
| System.Buffer.ZeroMemoryInternal(unsigned int8&,unsigned int) | 0,46 % |
| RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp.MixLegacySlot8BitLR(class RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp,value class LegacySlot&,value class System.Span`1<int32>,value class System.Span`1<int32>,int32) | 0,45 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,32 % |
| RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp.UpdateLegacyEnvelope(value class LegacySlot&) | 0,30 % |
| RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp.GetLegacyOutput8(value class LegacySlot&) | 0,28 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.EraseFrameBuffer(class RetroMediaLab.Chips.Controllers.Sega.Vdp1,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,unsigned int8[]) | 0,28 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.PutBackHLine(int32,unsigned int32) | 0,22 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.BlendPixelsAdd(unsigned int32,unsigned int32) | 0,18 % |
| RetroMediaLab.Chips.Common.Memory.MemoryAccess.ReadByteWordSwapped(value class System.ReadOnlySpan`1<unsigned int8>,unsigned int32) | 0,18 % |
| RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp.MixLegacySlot16BitLR(class RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp,value class LegacySlot&,value class System.Span`1<int32>,value class System.Span`1<int32>,int32) | 0,16 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| SaturnInputGames.RunFpsReference(class System.String[],class System.Action`2<class RetroMediaLab.Emulation.Contracts.VideoFrame,class System.String>) | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnMachine.ExecuteFrame() | 98,12 % |
| RetroMediaLab.Chips.Audio.Yamaha.SCSP.Scsp.ExecuteSoundCpu(int32) | 56,14 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.C68kInterface.Execute(int32) | 56,13 % |
| RetroMediaLab.Chips.CPU.Motorola.M68000.C68k.Execute(int32) | 56,13 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Core.Execute(class RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus,unsigned int32) | 31,54 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Core.ExecuteSelected(class RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus,unsigned int32,bool,class RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces.ISerialDevice) | 31,54 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.Render(unsigned int32[],value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,bool,bool) | 6,97 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.RenderThreads(unsigned int32[],bool,unsigned int16,bool,bool) | 6,97 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.EndVdp2Draw(class RetroMediaLab.Chips.Controllers.Sega.Vdp2,class RetroMediaLab.Chips.Controllers.Sega.Vdp1) | 6,97 % |
| RetroMediaLab.Chips.Controllers.Sega.Vdp2.VBlankIn() | 6,97 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.RenderLines(value class System.Span`1<unsigned int32>,int32,int32,unsigned int16,bool,bool) | 5,12 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.RenderSimplifiedCheck(value class System.Span`1<unsigned int32>,int32,int32,bool,unsigned int16,bool,bool) | 5,12 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : B986F6066E11399F6E6541DFA38BCA248CDE63C75FC4F77CF286B0A1B51B4FA1. Aucune correction de production.

### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 608 | 27,859 | 36,92 % |
| 46532 | 12,312 | 16,32 % |
| 33624 | 7,125 | 9,44 % |
| 49408 | 6,688 | 8,86 % |
| 51628 | 6,375 | 8,45 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le classement de piles a ete corrige sur le thread le plus consommateur CPU ; les cinq principaux threads sont detailles dans Piles.CpuThreads.json.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 74,15 | 81,18 | 88,75 |
| CPU processus (%) | 216,23 | 251,94 | 288,51 |
| Defauts de page/s | 356,70 | 764,53 | 1665,95 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


## Mesure Debug Dynarec

41 images en 30.198 s, soit 1.358 FPS sous instrumentation. CPU processus : 36.094 s ; **880.335 ms CPU/image**.

Thread 16280 : 19741 echantillons dans la fenetre Go/Measured. Thread selectionne par son temps CPU observe ; les cinq principaux threads sont detailles dans Piles.CpuThreads.json. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 52,08 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 37,05 % |
| System.Array.Clone() | 4,66 % |
| System.Runtime.InteropServices.NativeMemory.Free(void*) | 1,50 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 1,48 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 1,19 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.DigPixel(int32,int32,unsigned int16) | 0,38 % |
| System.Threading.Monitor.Wait(class System.Object) | 0,19 % |
| System.Runtime.InteropServices.NativeMemory.AllocZeroed(unsigned int) | 0,13 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.PublishSaturnVideo(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware) | 0,13 % |
| System.Threading.LowLevelLifoSemaphore.ReleaseCore(int32) | 0,10 % |
| System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object) | 0,07 % |
| System.Collections.Generic.Dictionary`2[RetroMediaLab.Chips.Common.Dynarec.Jit+Key,System.__Canon].TryGetValue(!0,!1&) | 0,06 % |
| System.Threading.Thread.Sleep(int32) | 0,05 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.EraseFrameBuffer(class RetroMediaLab.Chips.Controllers.Sega.Vdp1,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,unsigned int8[]) | 0,04 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| SaturnInputGames.RunFpsReference(class System.String[],class System.Action`2<class RetroMediaLab.Emulation.Contracts.VideoFrame,class System.String>) | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,95 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnMachine.ExecuteFrame() | 99,81 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 97,93 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Core.Execute(class RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus,unsigned int32) | 92,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Core.ExecuteSelected(class RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus,unsigned int32,bool,class RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces.ISerialDevice) | 92,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Core.ExecutePortable(class RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus,unsigned int32,bool) | 92,22 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2PortableFrontend.ExecuteBatch(class RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus,unsigned int32,bool) | 92,17 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2PortableFrontend.ExecuteAcquired() | 92,13 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 70,80 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 33,63 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 29,86 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.End(unsigned int64) | 13,83 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory+Lease.Dispose() | 13,83 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : B986F6066E11399F6E6541DFA38BCA248CDE63C75FC4F77CF286B0A1B51B4FA1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 169,177 ms CPU/image ; dynarec : 880,335 ms CPU/image ; ecart observe : 420,36 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Principaux threads CPU depouilles — Debug Interpreter

Piles detaillees : Profiling/Surcouts/Interpreter/Piles.CpuThreads.json. Les pourcentages ci-dessous sont internes a chaque thread echantillonne ; les secondes CPU sont mesurees independamment.

Thread 608 : 27,859 s CPU.

- System.Threading.Monitor.Enter_Slowpath(class System.Object) : 86,50 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.DigPixel(int32,int32,unsigned int16) : 4,05 % des echantillons de ce thread.
- System.Threading.Monitor.Wait(class System.Object) : 1,80 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.PublishSaturnVideo(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware) : 1,63 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnTitan.RenderLines(value class System.Span`1<unsigned int32>,int32,int32,unsigned int16,bool,bool) : 0,65 % des echantillons de ce thread.

Thread 46532 : 12,312 s CPU.

- System.Threading.WaitHandle.WaitOne() : 57,56 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.DrawLineCallback(int32,int32,int32,value class DrawLineData&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,unsigned int8[],unsigned int8[]) : 9,63 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.GetPixel(int32,value class DrawLineData&,unsigned int8[]) : 8,48 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.PutPixel(int32,int32,value class LineClipping&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,value class System.Span`1<unsigned int16>) : 6,76 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.IterateOverLine(int32,int32,int32,int32,bool,!!0&,fnptr int32(int32,int32,int32,!!0&,required_modifier System.Runtime.InteropServices.InAttribute value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,required_modifier System.Runtime.InteropServices.InAttribute value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,unsigned int8[],unsigned int8[]),value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,unsigned int8[],unsigned int8[]) : 3,54 % des echantillons de ce thread.

Thread 33624 : 7,125 s CPU.

- System.Threading.WaitHandle.WaitOne() : 75,45 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2DrawScroll(value class Vdp2Draw&,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers>,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2CellScrollData>,value class Vdp2DrawInput&,value class System.Nullable`1<unsigned int16>,int32) : 8,68 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2FetchPixel(value class Vdp2Draw&,int32,int32,unsigned int32&,unsigned int32&,value class System.ReadOnlySpan`1<unsigned int8>,int32,int32,int32,value class System.ReadOnlySpan`1<unsigned int8>) : 2,60 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.ColorRamGetColor(int32,value class System.ReadOnlySpan`1<unsigned int8>,unsigned int32) : 2,44 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.AddColorOffset(unsigned int32,int32,int32,int32) : 1,54 % des echantillons de ce thread.

Thread 49408 : 6,688 s CPU.

- System.Threading.WaitHandle.WaitOne() : 76,68 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2DrawScroll(value class Vdp2Draw&,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers>,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2CellScrollData>,value class Vdp2DrawInput&,value class System.Nullable`1<unsigned int16>,int32) : 7,63 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.ColorRamGetColor(int32,value class System.ReadOnlySpan`1<unsigned int8>,unsigned int32) : 2,42 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2FetchPixel(value class Vdp2Draw&,int32,int32,unsigned int32&,unsigned int32&,value class System.ReadOnlySpan`1<unsigned int8>,int32,int32,int32,value class System.ReadOnlySpan`1<unsigned int8>) : 2,34 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2MapCalcXY(value class Vdp2Draw&,int32&,int32&,value class ScreenInfo&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,bool) : 1,85 % des echantillons de ce thread.

Thread 51628 : 6,375 s CPU.

- System.Threading.WaitHandle.WaitOne() : 77,99 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2DrawScroll(value class Vdp2Draw&,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers>,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2CellScrollData>,value class Vdp2DrawInput&,value class System.Nullable`1<unsigned int16>,int32) : 7,34 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2FetchPixel(value class Vdp2Draw&,int32,int32,unsigned int32&,unsigned int32&,value class System.ReadOnlySpan`1<unsigned int8>,int32,int32,int32,value class System.ReadOnlySpan`1<unsigned int8>) : 2,21 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.ColorRamGetColor(int32,value class System.ReadOnlySpan`1<unsigned int8>,unsigned int32) : 2,15 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2MapCalcXY(value class Vdp2Draw&,int32&,int32&,value class ScreenInfo&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,bool) : 1,80 % des echantillons de ce thread.

### Principaux threads CPU depouilles — Debug Dynarec

Piles detaillees : Profiling/Surcouts/Dynarec/Piles.CpuThreads.json. Les pourcentages ci-dessous sont internes a chaque thread echantillonne ; les secondes CPU sont mesurees independamment.

Thread 16280 : 28,859 s CPU.

- System.Threading.Monitor.Enter_Slowpath(class System.Object) : 52,08 % des echantillons de ce thread.
- RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) : 37,05 % des echantillons de ce thread.
- System.Array.Clone() : 4,66 % des echantillons de ce thread.
- System.Runtime.InteropServices.NativeMemory.Free(void*) : 1,50 % des echantillons de ce thread.
- System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) : 1,48 % des echantillons de ce thread.

Thread 33688 : 1,109 s CPU.

- System.Threading.WaitHandle.WaitOne() : 96,15 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.DrawLineCallback(int32,int32,int32,value class DrawLineData&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,unsigned int8[],unsigned int8[]) : 0,83 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.GetPixel(int32,value class DrawLineData&,unsigned int8[]) : 0,74 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.PutPixel(int32,int32,value class LineClipping&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,value class System.Span`1<unsigned int16>) : 0,58 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.IterateOverLine(int32,int32,int32,int32,bool,!!0&,fnptr int32(int32,int32,int32,!!0&,required_modifier System.Runtime.InteropServices.InAttribute value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,required_modifier System.Runtime.InteropServices.InAttribute value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,unsigned int8[],unsigned int8[]),value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Registers&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp1Command&,unsigned int8[],unsigned int8[]) : 0,36 % des echantillons de ce thread.

Thread 41832 : 0,641 s CPU.

- System.Threading.WaitHandle.WaitOne() : 97,84 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2DrawScroll(value class Vdp2Draw&,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers>,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2CellScrollData>,value class Vdp2DrawInput&,value class System.Nullable`1<unsigned int16>,int32) : 0,74 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.ColorRamGetColor(int32,value class System.ReadOnlySpan`1<unsigned int8>,unsigned int32) : 0,24 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2FetchPixel(value class Vdp2Draw&,int32,int32,unsigned int32&,unsigned int32&,value class System.ReadOnlySpan`1<unsigned int8>,int32,int32,int32,value class System.ReadOnlySpan`1<unsigned int8>) : 0,21 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.AddColorOffset(unsigned int32,int32,int32,int32) : 0,18 % des echantillons de ce thread.

Thread 42312 : 0,641 s CPU.

- System.Threading.WaitHandle.WaitOne() : 97,74 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2DrawScroll(value class Vdp2Draw&,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers>,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,value class System.ReadOnlySpan`1<value class RetroMediaLab.Chips.Controllers.Sega.Vdp2CellScrollData>,value class Vdp2DrawInput&,value class System.Nullable`1<unsigned int16>,int32) : 0,73 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.ColorRamGetColor(int32,value class System.ReadOnlySpan`1<unsigned int8>,unsigned int32) : 0,22 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.Vdp2MapCalcXY(value class Vdp2Draw&,int32&,int32&,value class ScreenInfo&,value class RetroMediaLab.Chips.Controllers.Sega.Vdp2Registers&,value class System.ReadOnlySpan`1<unsigned int8>,bool) : 0,21 % des echantillons de ce thread.
- RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnVideoSoftware.AddColorOffset(unsigned int32,int32,int32,int32) : 0,19 % des echantillons de ce thread.

### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 119,82 | 136,75 | 156,10 |
| CPU processus (%) | 3,07 | 115,60 | 138,12 |
| Defauts de page/s | 531,78 | 1007,58 | 2048,29 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 16280 | 28,859 | 79,96 % |
| 33688 | 1,109 | 3,07 % |
| 51020 | 0,969 | 2,68 % |
| 41832 | 0,641 | 1,77 % |
| 42312 | 0,641 | 1,77 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Pistes apres repartition par thread CPU

Le passage interpreteur consomme 75,453 s CPU pour 30,044 s murales ; le thread 608 porte 27,859 s CPU, puis les workers 46532, 33624, 49408 et 51628 portent respectivement 12,313, 7,125, 6,688 et 6,375 s. Les piles de rendu nomment DrawLineCallback, Vdp2DrawScroll et DigPixel ; les attentes des workers sont comptées comme temps de thread, pas comme CPU consomme.

En dynarec, le thread 16280 porte 28,859 s CPU ; les principaux workers suivants ne portent que 1,109 s, 0,641 s et 0,641 s. Le debit de production des images devient une piste prioritaire avant de conclure a un probleme du parallelisme de rendu. Le cadre gere montre Monitor et RunNative, mais la repartition interne du code natif reste incomplete.

Pistes : examiner les entrees CPU et la duree des budgets d execution, les publications et synchronisations d image ; pour les workers, examiner les boucles de pixels/scroll identifiees en conservant les regles de priorite et de melange. Les pourcentages echantillonnes ne prouvent pas une contention ; aucune correction appliquee.

### Couverture de trace — Debug Interpreter

19792 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19741 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

