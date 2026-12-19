# Analyse des surcoûts — Dreamcast

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

179 images en 30.111 s, soit 5.945 FPS sous instrumentation. CPU processus : 30.625 s ; **171.089 ms CPU/image**.

Thread 46936 : 19912 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.ExecuteInstruction(unsigned int32,int32&,bool) | 29,61 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 11,43 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.Run() | 10,70 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4AddressSpace.Read16(unsigned int32) | 3,36 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.CalculateInnerProduct(class RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context,value class System.ReadOnlySpan`1<float32>,value class System.ReadOnlySpan`1<float32>,int32,value class RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4FpuCause&) | 2,80 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_FloatingRegisters() | 2,31 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.GeneralRegister(int32) | 2,30 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_Data() | 2,17 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.FloatingBits(int32) | 2,14 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4AddressSpace.Read(unsigned int32) | 1,73 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.get_ArmNextPC() | 1,62 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Cycles.CountCycles(class RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4OpcodeDescriptor) | 1,59 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_Fpscr() | 1,41 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.RunInterpreter(unsigned int32) | 1,38 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_NativeAddress() | 1,37 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,94 % |
| DreamcastFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.RunInternal() | 98,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.ExecuteDreamcastFrame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator) | 98,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Render() | 98,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Run() | 98,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.Run() | 98,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Execution.Run() | 98,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.UpdateSystemInterrupts() | 47,96 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Scheduler.Tick(int32) | 47,57 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Scheduler.HandleCallback(int32) | 47,40 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.RunSelected(unsigned int32) | 47,12 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.Run(unsigned int32) | 47,12 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4DreamcastAudioClock.AicaUpdate(int32,int32,int32,int) | 47,12 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1. Aucune correction de production.

## Mesure Debug Dynarec

37 images en 30.846 s, soit 1.2 FPS sous instrumentation. CPU processus : 46.781 s ; **1264.358 ms CPU/image**.

Thread 5576 : 20054 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 73,43 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 11,50 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 1,86 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 1,85 % |
| System.Array.Clone() | 1,43 % |
| System.Buffer.BulkMoveWithWriteBarrier(unsigned int8&,unsigned int8&,unsigned int) | 1,19 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 0,91 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,38 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,37 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,32 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 0,27 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableFrontend.RefreshControlKey() | 0,24 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,22 % |
| Vortice.Direct3D11.ID3D11DeviceContext.Map(class Vortice.Direct3D11.ID3D11Resource,unsigned int32,value class Vortice.Direct3D11.MapMode,value class Vortice.Direct3D11.MapFlags,value class Vortice.Direct3D11.MappedSubresource&) | 0,19 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.ExecuteOpcode(unsigned int16) | 0,16 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| DreamcastFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Render() | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.ExecuteDreamcastFrame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator) | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Run() | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.RunInternal() | 99,68 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Execution.Run() | 99,68 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4RecompilerDriver.Run() | 99,68 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,49 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableFrontend.RunSlice() | 89,65 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 81,48 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ObserveForCompilation(value class Key) | 11,07 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Scheduler.HandleCallback(int32) | 10,02 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.UpdateSystemInterrupts() | 10,02 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 171,089 ms CPU/image ; dynarec : 1264,358 ms CPU/image ; ecart observe : 639,00 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 46936 | 28,766 | 93,93 % |
| 32280 | 1,422 | 4,64 % |
| 34164 | 0,203 | 0,66 % |
| 38400 | 0,078 | 0,26 % |
| 29320 | 0,062 | 0,20 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 5576 | 28,844 | 61,66 % |
| 53132 | 3,328 | 7,11 % |
| 52476 | 3,328 | 7,11 % |
| 47688 | 2,953 | 6,31 % |
| 22932 | 2,906 | 6,21 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 339,35 | 370,27 | 428,43 |
| CPU processus (%) | 78,10 | 101,05 | 108,38 |
| Defauts de page/s | 314,76 | 1199,77 | 2433,06 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 281,70 | 315,43 | 339,20 |
| CPU processus (%) | 4,63 | 147,59 | 182,61 |
| Defauts de page/s | 318,32 | 1937,17 | 8878,85 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Pistes AICA et compilation

En interpreteur, Arm7Di.ExecuteInstruction represente 29,61 % exclusifs du thread echantillonne, contre 10,70 % pour Sh4Interpreter.Run ; Read16 du SH4 represente aussi 3,36 %. Le CPU audio ARM7DI est donc un poste a examiner dans cette scene, avec ses appels et budgets fournis par AICA. Une optimisation du SH4 seul ne cible pas tous les postes mesures.

En dynarec, RunNative masque une grande partie du detail natif. Jit.Verify et les copies memoire apparaissent aussi dans les fonctions nommees. Piste : distinguer compilation/verification du travail des blocs chauds et examiner les petits budgets du CPU audio ; conserver les echeances audio et le PCM. Ces profils ne permettent pas de compter precisement les instructions ni callbacks.

### Couverture de trace — Debug Interpreter

19912 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

20054 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.

