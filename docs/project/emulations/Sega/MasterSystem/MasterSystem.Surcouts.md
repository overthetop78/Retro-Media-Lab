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

## Trace structurelle de quatre instructions

Comparaison demandee sans chronometrage : meme etat initial, meme borne de quatre instructions invitees, sans regroupement / blocs de 1 / bloc de 4. La trace distingue entrees natives, compilations, instructions commencees/terminees, lectures/ecritures, E/S et sorties. Instrumentation temporaire avec sauvegarde exacte des sources ; elle sera retiree apres collecte.

L effet eventuel du build Debug est conserve comme hypothese secondaire. Ce relevé compare des sequences et des nombres de passages, pas des FPS ni des durees.

### Resultat de la trace sur quatre instructions

Etat initial issu du meme etat Space Harrier apres la trame commune. Les quatre instructions observees sont :

| Ordre execute | PC | Instruction | PC suivant |
|---|---|---|---|
| 1 | 005D | JR NZ,-6 | 0059 |
| 2 | 0059 | LD A,(C108) | 005C |
| 3 | 005C | OR A | 005D |
| 4 | 005D | JR NZ,-6 | 0059 |

Le retour a 005D est une repetition voulue par le programme, presente aussi dans la reference interpretee. Le premier branchement termine necessairement une region : le plafond 4 ne signifie donc pas ici une region unique de quatre instructions.

| Evenement | Sans regroupement | Plafond 1 | Plafond 4 |
|---|---:|---:|---:|
| Instructions commencees | 4 | 4 | 4 |
| Instructions terminees | 4 | 4 | 4 |
| Lectures de code | 8 | 8 | 8 |
| Lectures de donnees | 1 | 1 | 1 |
| Ecritures / entrees-sorties | 0 | 0 | 0 |
| Regions compilees | 3 | 3 | 2 |
| Corps d instructions traduits | 3 | 3 | 4 |
| Entrees natives executant des instructions | 4 | 4 | 2 |
| Entree finale pour constater l arret | 1 | 1 | 1 |
| Sorties natives totales | 5 | 5 | 3 |

Sans regroupement et plafond 1 : instructions executees par entree = 1, 1, 1, 1, puis 0 pour constater la borne.
Plafond 4 : instructions executees par entree = 1, 3, puis 0. La region 0059 execute bien 0059, 005C et 005D successivement sans revenir au dispatcher entre ces instructions.

La sequence exacte des lectures est identique :
- Code : 005D=20, 005E=FA, 0059=3A, 005A=08, 005B=C1, 005C=B7, 005D=20, 005E=FA.
- Donnees : C108=0A.

Les trois etats finaux CPU et machine correspondent exactement a ceux obtenus apres les quatre instructions de reference :
- CPU initial : CF98CBFB80F84333B647C142074EC12753304BCE2415DAF8D911270222B0B3D6.
- Etat initial : F66A2373451344D089FEA5DB3B57313708E71AC70A33914D91AB04BA907789A7.
- CPU final : EAD87E0A63AD610C453DE3A58CE99CD1A1AB272217E849A6BBFAD70160DFDF04.
- Etat final : 1480DE51D1B52C945F6842F5FE1AB551E111EAE330B462C4F3C1C684A9840220.

### Doublon effectivement observe

Sans regroupement / plafond 1 : traduction de 005D, puis 0059, puis 005C ; le second passage a 005D reutilise sa region.
Plafond 4 : traduction de la region 005D contenant 005D, puis de la region 0059 contenant 0059, 005C, 005D.

Le corps de 005D est donc traduit deux fois dans deux images, alors qu il n est traduit qu une fois avec le plafond 1. Le regroupement fonctionne a l execution dans cet echantillon, mais il duplique du code deja traduit au lieu de terminer la capture sur cette entree existante.

Ce releve prouve ce recouvrement sur l echantillon et n identifie pas a lui seul toute la cause de la chute FPS. Il ne montre ni quatre executions du bloc pour obtenir une instruction, ni lectures supplementaires, ni perte de resultats. Aucune conclusion generale sur les autres parcours ne doit etre tiree de quatre instructions.

Trace structuree : artifacts/Tests_Machines/Sega/MasterSystem/Results/MasterSystem.BlockTrace.Debug.json. Aucun chronometrage ni FPS calcule dans ce test.

Nettoyage termine : les sept fichiers preexistants ont ete restaures avec verification de leurs empreintes sauvegardees. Le fichier temporaire Z80.Dynarec.Trace.cs et les sauvegardes temporaires ont ete supprimes. Current/Debug a ete reconstruit sans instrumentation : 0 erreur, avertissement NU1900 concernant le service de vulnerabilites NuGet. Les resultats de la trace sont conserves dans ce document et dans son JSON machine.

## Trace structurelle de seize instructions

Nouvelle comparaison demandee : seize instructions invitees consecutives sans branchement, dans le programme charge, depuis le meme etat pour les plafonds 0, 1, 4, 8 et 16. Releves de passages et de sequences uniquement, sans duree ni FPS. Instrumentation temporaire retiree apres collecte.

### Resultat sur seize instructions consecutives sans branchement

Sequence selectionnee dans une execution interpretee reelle de Space Harrier, a l interieur d une seule tranche CPU, sans changement de mapping. Les seize instructions vont de 4E34 a 4E49 ; le PC final est 4E4A. Chaque cas est froid et repart du meme etat complet, restaure avant execution.

| Plafond | Instructions executees | Lectures code | Lectures donnees | Ecritures / E/S | Entrees utiles | Entree finale sans instruction | Regions compilees | Corps traduits | Corps traduits apres la 16e instruction |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Sans blocs (0) | 16 | 22 | 5 | 0 | 16 | 1 | 17 | 17 | 1 |
| 1 | 16 | 22 | 5 | 0 | 16 | 1 | 17 | 17 | 1 |
| 4 | 16 | 22 | 5 | 0 | 4 | 1 | 5 | 20 | 4 |
| 8 | 16 | 22 | 5 | 0 | 2 | 1 | 3 | 24 | 8 |
| 16 | 16 | 22 | 5 | 0 | 1 | 1 | 2 | 26 | 10 |

Instructions executees par entree :
- Sans blocs / 1 : seize entrees executant une instruction chacune, puis une entree executant zero instruction.
- 4 : 4, 4, 4, 4, puis 0.
- 8 : 8, 8, puis 0.
- 16 : 16, puis 0.

Aucun rejeu supplementaire d instruction ni d acces n est observe sur cette sequence. Les sequences ordonnees des seize PC et de tous les acces code/donnees sont identiques dans les cinq cas. Les etats finaux CPU et machine correspondent exactement a la reference interpretee.

### Passage supplementaire confirme a la fin de la borne

Apres la seizieme instruction, le frontend sort de sa region avec None vers 4E4A. Le runtime cherche ce binding, qui n existe pas encore dans ce test froid : il compile une region a 4E4A et y entre. Le premier controle de cette region constate que la cible emulee est deja atteinte et sort avec Stop sans executer sa premiere instruction.

Le surplus de traduction sur cet appel est de 1, 1, 4, 8 et 10 corps pour les plafonds 0/1/4/8/16. Le dernier cas s arrete a dix corps traduits dans la region suivante parce qu une frontiere de controle du programme est rencontree pendant cette capture.

Le point de raccordement visible est la sortie normale du frontend, qui demande encore la destination suivante, puis le controle de cible place a l entree de cette destination. Il ne s agit pas d une boucle rejouant le bloc quatre, huit ou seize fois. Le runtime repond a la destination demandee.

Cette region non executee pendant l appel pourra eventuellement servir a l appel suivant. La trace ne prouve donc ni sa suppression ni sa reconstruction repetee, et n attribue pas toute la chute FPS a cette anticipation. Elle isole un surplus de traitement et son emplacement sans mesure de duree.

### Sequence choisie

| Ordre | PC | Opcode | PC suivant |
|---|---|---|---|| 1 | 4E34 | 3A | 4E37 |
| 2 | 4E37 | 6F | 4E38 |
| 3 | 4E38 | 26 | 4E3A |
| 4 | 4E3A | 29 | 4E3B |
| 5 | 4E3B | 11 | 4E3E |
| 6 | 4E3E | 19 | 4E3F |
| 7 | 4E3F | 7E | 4E40 |
| 8 | 4E40 | 23 | 4E41 |
| 9 | 4E41 | 66 | 4E42 |
| 10 | 4E42 | 6F | 4E43 |
| 11 | 4E43 | 5E | 4E44 |
| 12 | 4E44 | 23 | 4E45 |
| 13 | 4E45 | 6E | 4E46 |
| 14 | 4E46 | 26 | 4E48 |
| 15 | 4E48 | 29 | 4E49 |
| 16 | 4E49 | 29 | 4E4A |

Empreintes partagees par les cinq cas :
- CPU initial : 083A3C9A1906544B5D7647CB430A2C2AE9A90BE85530CB3D5B63AA136E4D2471.
- Etat initial : DFF6C935DA18FC6370C0D652963B503DBB2AE173F7D0B3F2864ED5CFB85E5E86.
- CPU final : BE7C444618BCBF6163DB2F3565D2D544448B98F669C2B0B49451ED315E48CAFF.
- Etat final : 03F6DB4976583084B287AF9F820B254A482C1CD9D524EB15C7448FB5D377633F.

Trace structuree : artifacts/Tests_Machines/Sega/MasterSystem/Results/MasterSystem.BlockTrace16.Debug.json. Aucun chronometrage ni FPS dans ce test.

Nettoyage du test seize instructions termine : huit fichiers restaures avec verification de leurs empreintes ; fichier de trace et sauvegardes temporaires supprimes. Current/Debug reconstruit sans instrumentation : 0 erreur, avertissement NU1900 concernant le service de vulnerabilites NuGet.

## Recherche de repetitions avec cache conserve

Rejouer les memes 16 instructions consecutives, puis les rejouer deux fois avec le meme runtime et les memes bindings. Comparer les PC de debut et de fin effectivement executes et les lectures adresse/valeur. Restaurer uniquement les registres CPU entre passages ; verifier que la memoire et les etats machine sont identiques. Aucun rechargement de machine ni liberation du cache entre passages chauds. Les observateurs sont temporaires et ne servent pas a mesurer les FPS.

### Résultat : aucune instruction répétée sur les trois passages

Même parcours réel de 16 instructions, de 4E34 à 4E4A, sans branchement. Passage froid puis deux reprises identiques en conservant le même runtime, les mêmes bindings et mappings. Seuls les registres CPU et la continuation de frontière sont restaurés entre les reprises ; aucun LoadState ni ReleaseExecutionResources entre les trois passages. L'état machine initial est vérifié identique avant chaque passage.

| Plafond | Instructions exécutées, chaque passage | Corps traduits à froid | Corps traduits à chaud, passage 2 / 3 | Entrées natives par passage | Instructions répétées |
|---|---:|---:|---:|---:|---:|
| Sans blocs (0) | 16 | 16 | 0 / 0 | 16 | 0 |
| 1 | 16 | 16 | 0 / 0 | 16 | 0 |
| 4 | 16 | 16 | 0 / 0 | 4 | 0 |
| 8 | 16 | 16 | 0 / 0 | 2 | 0 |
| 16 | 16 | 16 | 0 / 0 | 1 | 0 |

Les 15 passages ont la même séquence de PC exécutés et les mêmes lectures dans le même ordre : 22 lectures de code et 5 lectures de données, adresses et valeurs identiques. Les empreintes CPU et machine finales correspondent au parcours de référence. Aucun retrait de binding observé. Aucune instruction supplémentaire exécutée, ni répétition du début du bloc à chaque instruction, ni reconstruction lors des deux reprises à cache conservé.

Le contrôle d'arrêt ajouté au frontend Z80 supprime aussi la traduction après la borne : les corps traduits passent de 17/17/20/24/26 à 16/16/16/16/16, respectivement pour les plafonds 0/1/4/8/16. Le prochain bloc n'est plus compilé ni appelé à vide.

Cette trace exclut la répétition des instructions et des lectures pour ce parcours de 16 instructions. Elle ne localise pas encore la chute FPS sur le jeu complet et ne permet pas de généraliser aux parcours avec branchements, écritures ou invalidations. Les observations sont structurelles ; aucun FPS mesuré et aucune conclusion sur le coût propre du code natif.

Relevé : artifacts/Tests_Machines/Sega/MasterSystem/Results/MasterSystem.BlockTrace.Warm.Debug.json. Les compteurs des observateurs temporaires ne sont pas des mesures de performance.
Instrumentation supprimée : les sept fichiers préexistants sont restaurés à leur empreinte exacte de sauvegarde, en conservant la correction du contrôle de fin de bloc. Le fichier observateur, le script temporaire et ses sauvegardes sont supprimés. Le banc normal Current/Debug est reconstruit : zéro erreur, avertissement NU1900 de consultation NuGet. Le manifeste contient les empreintes actuelles.

## Temps du meme parcours de 16 instructions

Plafonds 0/1/4/8/16. Aucun observateur appele depuis le code natif. Premier passage chronometre avec compilation, puis 10 reprises de chauffe et 1000 reprises avec cache conserve. Restaurer les registres hors du chronometrage, sans recharger la machine ni vider les bindings. Chronometrer Cpu.Run seulement ; verifier CPU final apres chaque passage et etat machine a la fin. Relever les tailles IR, code natif et spills lors de la compilation pour suivre aussi le chemin de generation. Les temps a froid incluent la premiere utilisation des methodes JIT et ne sont pas un classement equilibre des compilateurs.

### Résultats chronométrés — 16 instructions, Debug dynarec

| Plafond | Froid µs | Chaud min µs | Médiane µs | Moyenne µs | P95 µs | Max µs | Recompilations sur 1000 reprises | Octets natifs compilés | Spill maximal octets |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 158921,1 | 2,0 | 2,1 | 2,287 | 3,4 | 12,9 | 0 | 54576 | 96 |
| 1 | 25927,3 | 1,9 | 2,1 | 2,148 | 2,2 | 6,8 | 0 | 54576 | 96 |
| 4 | 21219,2 | 1,9 | 2,0 | 2,042 | 2,1 | 2,5 | 0 | 47330 | 96 |
| 8 | 18751,7 | 1,9 | 2,0 | 2,224 | 3,2 | 9,2 | 0 | 46124 | 96 |
| 16 | 18208,5 | 1,9 | 2,0 | 2,016 | 2,1 | 6,2 | 0 | 45522 | 112 |

Toutes les empreintes CPU finales sont identiques sur les 1000 reprises de chaque plafond ; l'état machine final est identique. Le temps chaud ne reproduit pas l'effondrement FPS : aucune augmentation avec la taille du bloc sur cet échantillon. Le premier cas à froid comporte notamment la première compilation JIT du processus ; ne pas attribuer son écart à son plafond.

Le code du bloc 16 comporte 303 blocs IR internes, 2897 instructions IR optimisées, 528 LoadState, 245 StoreState et 43 sites de service. Ces sites incluent les chemins conditionnels et replis : ce ne sont pas 43 callbacks réellement exécutés. Le volume natif total de ce parcours diminue avec le regroupement ; les spills restent entre 80 et 112 octets par région. Ces constats ne prouvent pas le comportement du cache sur le jeu entier.

### Parcours complet du jeu : relevé en cours

Même état initial, 24 images de jeu par plafond, points tous les quatre images : compilation, exécution incluant dispatch/helpers, accès bus, cache, répétitions des clés PC/Mode et code natif produit. Les points permettent de voir si les compilations s'arrêtent avec la chauffe ou continuent. Les compteurs de retrait du frontend ne comptent pas nécessairement les évictions internes de capacité ; ne pas assimiler zéro retrait frontend à zéro éviction native.

### Relevé du jeu sur 24 images

| Plafond | Installations | Clés recompilées | Entrées natives | Octets natifs produits | Part compilation cumulée |
|---|---:|---:|---:|---:|---:|
| 0 | 1669 | 0 | 181230 | 5829632 | 82,04 % |
| 1 | 1669 | 0 | 181230 | 5829632 | 82,48 % |
| 4 | 833 | 0 | 82785 | 7530942 | 84,18 % |
| 8 | 751 | 0 | 81089 | 8542968 | 84,40 % |
| 16 | 723 | 0 | 80487 | 9569918 | 84,61 % |

Les empreintes machine et CPU correspondent aux mêmes points de progression. Aucune clé PC/Mode recompilée sur ces 24 images. La compilation continue avec de nouvelles adresses ; les blocs 16 produisent 9,57 Mo de code contre 5,83 Mo pour le plafond 1. L'arène est de 16 Mio : cette courte durée ne teste pas encore son comportement une fois remplie. Les accès bus sont cumulatifs sur l'instance entre cas ; seules leurs différences entre points sont comparables. L'exécution inclut dispatch et helpers ; elle n'est pas le temps pur des instructions x64. La collecte des tailles IR ajoute du travail à la compilation et ne remplace pas un benchmark FPS normal.


### Recompilations sur 240 images — différence localisée après remplissage

| Plafond | Installations | PC distincts | Recompilations PC/Mode | Code natif cumulé produit | Premières répétitions |
|---|---:|---:|---:|---:|---|
| 1 | 2284 | 1985 | 0 | 7835348 | Aucune |
| 16 | 3145 | 1322 | 1823 | 46317603 | Images 89 à 92 |

Les empreintes machine correspondent aux 60 points des deux plafonds. Le plafond 1 ne recompile aucune clé. Au plafond 16, les répétitions apparaissent entre les images 88 et 92, après 16 611 475 octets natifs produits à l'image 88. Le compteur frontend CachedBlocks reste un inventaire historique de clés et ne prouve pas leur présence effective dans le runtime. Les compteurs Evictions et TailInvalidations du profil sont codés à zéro ; ne pas les présenter comme des évictions mesurées nulles.

Chaîne à vérifier directement : PublishWithCapacityRecovery intercepte Capacity puis TryRetireForCapacity retire le binding le plus ancien installé, sans prise en compte de sa fréquence de réutilisation. BindingDomain.Remove révoque le dispatch et libère son code ; la prochaine visite exige une nouvelle traduction et compilation. Le relevé suivant observe les exceptions Capacity pour confirmer cette cause plutôt que la déduire du seul volume produit.

### Cause confirmée : capacité native, retrait puis recompilation

Observation sans changement du moteur Common : abonnement temporaire à FirstChanceException, comptage des objets d'exception distincts dont DynarecException.Code vaut Capacity, désabonnement dans finally. Cette observation ajoute du travail aux seuls chemins exceptionnels ; elle confirme les événements, pas leur temps propre.

| Plafond | Image | Exceptions Capacity cumulées | Clés PC/Mode recompilées |
|---|---:|---:|---:|
| 1 | 88 | 0 | 0 |
| 1 | 104 | 0 | 0 |
| 16 | 88 | 0 | 0 |
| 16 | 92 | 134 | 100 |
| 16 | 96 | 329 | 280 |
| 16 | 100 | 403 | 378 |
| 16 | 104 | 542 | 488 |

Le relevé confirme le mécanisme de pression de capacité : les blocs plus gros remplissent l'arène, PublishWithCapacityRecovery retire des bindings, puis les mêmes clés repassent effectivement dans backend.Compile. Le plafond 1 n'atteint pas ce cas sur la même progression. Une exception Capacity peut précéder un retrait et une nouvelle tentative de publication ; plusieurs retraits peuvent être nécessaires. Les nombres d'exceptions ne sont donc pas des nombres de blocs recompilés.

Fichiers concernés par le parcours constaté :
- Z80.Compilation.Instructions.cs et Z80.Compilation.Builder.cs : capture, contrôles et mémoire par instruction ; le regroupement conserve plusieurs chemins conditionnels par accès.
- Z80.Dynarec.Frontend.cs : passage au runtime, compilation et inventaire frontend des clés. Cet inventaire n'est pas actualisé par les retraits internes de capacité ; ses valeurs ne décrivent donc pas l'occupation native réelle.
- Common/Dynarec/Runtime/Dynarec.Execution.cs : PublishWithCapacityRecovery et TryRetireForCapacity déclenchent les retraits lors de Capacity.
- Common/Dynarec/Runtime/Dynarec.Bindings.cs : retrait selon l'ordre d'installation ; aucun suivi de l'utilisation récente dans ce choix. Le binding retiré est révoqué du dispatch.
- Common/Dynarec/Runtime/Dynarec.Cache.cs : le dernier lease libéré retire l'image ; la visite suivante recompilera si elle n'est plus disponible.
- Common/Dynarec/Runtime/Dynarec.Code.cs : réservation de plages, échec Capacity si aucune plage libre assez grande.
- Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs et Compilation/Dynarec.Registers.cs : génération, sorties, préservation et spills. Sur l'échantillon de 16 instructions, aucune explosion du temps chaud ni du spill n'est mesurée ; cela n'exclut pas d'autres parcours coûteux.

La correction à concevoir doit réduire la pression réelle du code généré et les retraits de régions réutilisées. Augmenter arbitrairement l'arène masquerait le seuil sans traiter le volume de code ni la politique de retrait. Aucun correctif de cache appliqué dans ce relevé. La fraction exacte de toute la baisse FPS causée par ce mécanisme n'est pas mesurée par cette campagne.

Résultats autonomes : tableaux ci-dessus. Relevés structurés dans Results/MasterSystem.BlockTiming16.Debug.json, MasterSystem.BlockPath.Debug.json, MasterSystem.BlockPath.Long.Debug.json et MasterSystem.BlockPath.Capacity.Debug.json sous artifacts/Tests_Machines/Sega/MasterSystem.
Nettoyage effectué : trois fichiers préexistants restaurés à leur empreinte de sauvegarde, instrumentation et journaux temporaires supprimés. Banc Debug normal reconstruit, manifeste actualisé. La correction Z80 de fin de bloc reste présente ; aucun changement supplémentaire aux sources de production pour ces mesures.

## Réutilisation des entrées — validation en cours

Contrôle Common exécuté en x64 : A/B/C partagent une image ; appels directs B et C sans nouvelle traduction ; D ne compile que son corps et rejoint B. Rejet des contextes Mode, Variant, MemoryView et Continuation différents. Invalidation sur B révoque A/B/C ensemble, préserve D, puis B est recompilé à la demande. Retrait de capacité révoque également les trois entrées du propriétaire. Sur 24 images et les plafonds 0/1/4/8/16, les 30 couples d'empreintes CPU et machine correspondent au relevé précédent. À 16 : 723 → 495 installations ; 80 487 → 112 998 entrées natives. Le découpage est plus court devant une entrée existante : la réduction des doublons augmente certains chaînages. Le gain FPS n'est pas déduit de ces compteurs.

### Réutilisation appliquée — parcours de 240 images

| Indicateur, plafond 16 | Avant réutilisation | Après réutilisation |
|---|---:|---:|
| Installations de régions | 3 145 | 597 |
| Clés PC/Mode recompilées | 1 823 | 0 |
| Propriétaires de code vivants à la fin | Non relevé | 597 |
| Entrées natives vivantes à la fin | Non relevé | 1 850 |
| Erreurs Capacity | Présentes dès les images 89–92 | 0 sur 240 images |
| Arène libre à la fin | Non relevé | 9 492 688 octets |
| Entrées natives exécutées | 798 706 | 1 084 179 |

Les 597 installations correspondent aux 597 PC de compilation distincts et aux 597 propriétaires encore vivants. Les 1 850 entrées sont 597 racines et 1 253 accès internes qui partagent leur code ; il n'y a pas une image indépendante par entrée. Le regroupement s'arrête devant une entrée compatible disponible, ce qui explique davantage de passages entre régions mais supprime les duplications observées et la saturation dans ce scénario. L'arène n'a pas été agrandie.

Les 60 couples d'empreintes CPU/machine sont identiques à l'ancien relevé, jusqu'à la même image 240. Les scénarios Common d'accès à un suffixe, de contexte incompatible, d'invalidation et de retrait de capacité passent en exécution x64. Les trois backends compilent ; les exécutions ARM64 et x86 ne sont pas validées sur cet hôte x64.

Les tableaux ne constituent pas une nouvelle campagne FPS. Le relevé antérieur ajoutait une collecte des tailles IR pendant les compilations ; les durées globales ne constituent donc pas une comparaison FPS strictement identique. Le mécanisme confirmé ici est la disparition des recompilations dues au manque de capacité sur la progression contrôlée.

Code ancien/nouveau : docs/chips/Common/Dynarec/Dynarec.Blocs.Instructions.md, rubrique Réutilisation des entrées natives. Le mécanisme est dans Common ; seul le raccordement des frontières d'instructions et les règles de capture sont dans le Z80.
## Blocs 32 avec cache Z80 de 32 Mio

Debug dynarec, même état Space Harrier, chauffe 10 s puis mesure 30 s. Cache 16 Mio : 409,131 FPS ; cache 32 Mio : 576,649 FPS. Écart sur ces passages : +40,94 %. Même empreinte initiale CPU/vidéo, ROM, BIOS et état. Modification de production limitée à ArenaBytes du Z80 ; aucun agrandissement imposé aux autres puces. Build : 4d2393fa5 + worktree. Résultat chiffré consigné ; aucun comptage de capacité ou profilage supplémentaire sur ce passage FPS.

Blocs 16, cache Z80 32 Mio, Debug dynarec : 577,627 FPS (415,493 [11,497]). Même protocole 10 s de chauffe et 30 s de mesure, build et empreintes d'entrée identiques au passage blocs 32 à 32 Mio. Blocs 32 : 576,649 FPS ; écart de 0,17 % sur ces deux passages, sans avantage établi entre ces plafonds.
