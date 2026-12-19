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


## Correction A2 — cache de classification du mapping RAM Z80

Référence de code : `757c535b0`. Dans `Buses/Sega.Board.Chip.Wiring.cs`, `NativeZ80RamMapped` conserve désormais le résultat de l’égalité des delegates tant que les quatre références de lecture/écriture courantes et RAM demeurent identiques. Une référence remplacée réexécute l’égalité structurelle antérieure ; deux delegates distincts mais égaux restent donc reconnus. `TryGetNativeMemoryVersion` et `GetNativeMemory` restent inchangés.

Trois cas permanents vérifient Master System, Game Gear et Mega Drive : références identiques, delegates distincts mais égaux, changement de lecture, changement d’écriture, retour au mapping RAM, identité des fenêtres et de la version. Résultats : **3/3 en Debug et 3/3 en Release**, sur le fichier `Sega.Machine.Integration.Tests.cs` compilé isolément. Les cartes sont libérées dans `finally`.

Le projet global LocalEmulationTests échoue avant l’exécution sur des références SH-2 de `Mega32XIntegrationTests.cs` et `Arm7Di.Interpret` de `Dreamcast.Memory.Tests.cs`. Ces fichiers hors périmètre ne sont pas modifiés. Les deux appels `Dispose` incorrects dans les tests ARM250, introduits pendant la séparation des cartes, sont corrigés via le contrat `IDisposable` réellement porté par les instances.

Protocole de la mesure intrinsèque : appel réel à `ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion`, après 250 000 consultations de chauffe, cinq échantillons de 2 000 000 consultations par scénario, ordre A/B/B/A. A recompilé uniquement le bloc antérieur sans cache ; B conserve le remplacement fourni. Les autres sources et dépendances sont identiques. Tiered compilation et ReadyToRun désactivés dans les seuls processus de mesure. Chaque résultat enregistre le SHA-256 de la DLL Sega effectivement chargée, les ns/appel et les octets alloués dans la boucle. Aucun gain FPS n’est encore établi.

### Mesure intrinsèque A2 — Debug

SHA-256 A : `66BE8A7A4D0CE158EC1DB4F97A22554EB2938AC5FCF561E11E51E01677965F00`. SHA-256 B : `F37A7C5E0118849EE021C8E212E16457F088FA4C9E7BC96F4D1234CE16D00839`.

| Machine | Mapping | Avant, médiane ns | Après, médiane ns | Écart | Avant min–max ns | Après min–max ns | Octets mesurés après |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| GameGear | EqualRamDelegates | 37,413 | 16,757 | -55,21 % | 36,890–39,003 | 16,626–17,890 | 0 |
| GameGear | OriginalMapping | 58,211 | 45,926 | -21,10 % | 56,396–61,586 | 44,572–47,810 | 0 |
| GameGear | SameRamDelegates | 14,724 | 16,707 | +13,47 % | 14,251–15,575 | 16,634–18,987 | 0 |
| MasterSystem | EqualRamDelegates | 37,191 | 16,103 | -56,70 % | 36,650–39,696 | 15,870–17,363 | 0 |
| MasterSystem | OriginalMapping | 57,946 | 45,147 | -22,09 % | 57,081–58,825 | 43,500–47,947 | 0 |
| MasterSystem | SameRamDelegates | 13,837 | 16,100 | +16,36 % | 13,182–14,411 | 15,923–17,027 | 0 |
| MegaDrive | EqualRamDelegates | 38,102 | 16,379 | -57,01 % | 37,065–40,312 | 16,227–17,273 | 0 |
| MegaDrive | OriginalMapping | 38,774 | 16,307 | -57,94 % | 37,408–39,975 | 16,253–16,811 | 0 |
| MegaDrive | SameRamDelegates | 13,949 | 16,286 | +16,75 % | 13,390–14,920 | 16,236–17,677 | 0 |

### Mesure intrinsèque A2 — Release

SHA-256 A : `44A6E9AD636FFA6B1C28048B204C998C1CA504813A6D65C5C534B3B56E1AADF4`. SHA-256 B : `D897F3538099BA67369F42B23ACAD4B6AC70AB6365B4E0255D25731C2FB2AF57`.

| Machine | Mapping | Avant, médiane ns | Après, médiane ns | Écart | Avant min–max ns | Après min–max ns | Octets mesurés après |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| GameGear | EqualRamDelegates | 24,625 | 5,985 | -75,70 % | 23,993–26,101 | 5,658–6,115 | 0 |
| GameGear | OriginalMapping | 37,799 | 29,140 | -22,91 % | 36,899–38,800 | 28,659–30,710 | 0 |
| GameGear | SameRamDelegates | 4,291 | 6,001 | +39,85 % | 3,932–5,182 | 5,647–9,122 | 0 |
| MasterSystem | EqualRamDelegates | 24,135 | 5,714 | -76,33 % | 23,523–24,981 | 5,433–7,860 | 0 |
| MasterSystem | OriginalMapping | 36,985 | 33,075 | -10,57 % | 36,245–38,537 | 28,160–38,635 | 0 |
| MasterSystem | SameRamDelegates | 3,881 | 5,816 | +49,84 % | 3,470–4,250 | 5,462–6,534 | 0 |
| MegaDrive | EqualRamDelegates | 25,659 | 6,098 | -76,23 % | 24,250–27,289 | 5,647–6,512 | 0 |
| MegaDrive | OriginalMapping | 25,583 | 6,086 | -76,21 % | 24,694–26,763 | 5,640–7,846 | 0 |
| MegaDrive | SameRamDelegates | 4,117 | 6,118 | +48,58 % | 3,921–4,620 | 5,654–7,787 | 0 |

Chaque médiane regroupe les dix échantillons des deux passages de la même version. `OriginalMapping` conserve les delegates installés par la carte chargée avec le programme synthétique en mémoire. `SameRamDelegates` affecte exactement les instances des delegates RAM ; `EqualRamDelegates` affecte des instances distinctes de même méthode/cible. La réflexion et la construction des delegates sont exclues de la fenêtre chronométrée. Les octets correspondent aux 20 000 000 consultations mesurées pour chaque couple machine/scénario.

Le cache réduit le coût du mapping initial de ces trois cartes et des delegates égaux distincts. Il ajoute un surcoût au cas des instances RAM exactement identiques ; ce cas ne doit pas être masqué par les autres gains. La mesure porte sur des consultations stables, pas sur la fréquence des changements de mapping en jeu. Les FPS des jeux restent à mesurer avant de conclure sur leur gain global. Les empreintes et FPS historiques de référence restent inchangés.

### Code remplacé A2

```csharp
    private bool NativeZ80RamMapped => z80_readmem == _nativeZ80RamRead && z80_writemem == _nativeZ80RamWrite;
```

### Code appliqué A2

```csharp
    private Delegate? _nativeZ80LastRead;
    private Delegate? _nativeZ80LastWrite;
    private Delegate? _nativeZ80LastRamRead;
    private Delegate? _nativeZ80LastRamWrite;
    private bool _nativeZ80RamMappingKnown;
    private bool _nativeZ80RamMapping;

    private bool NativeZ80RamMapped
    {
        get
        {
            var read = z80_readmem;
            var write = z80_writemem;
            var ramRead = _nativeZ80RamRead;
            var ramWrite = _nativeZ80RamWrite;

            if (_nativeZ80RamMappingKnown &&
                ReferenceEquals(read, _nativeZ80LastRead) &&
                ReferenceEquals(write, _nativeZ80LastWrite) &&
                ReferenceEquals(ramRead, _nativeZ80LastRamRead) &&
                ReferenceEquals(ramWrite, _nativeZ80LastRamWrite))
                return _nativeZ80RamMapping;

            bool mapped = read == ramRead && write == ramWrite;
            _nativeZ80LastRead = read;
            _nativeZ80LastWrite = write;
            _nativeZ80LastRamRead = ramRead;
            _nativeZ80LastRamWrite = ramWrite;
            _nativeZ80RamMapping = mapped;
            _nativeZ80RamMappingKnown = true;
            return mapped;
        }
    }
```
