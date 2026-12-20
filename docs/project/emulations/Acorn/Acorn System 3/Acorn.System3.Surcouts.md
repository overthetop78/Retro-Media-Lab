# Analyse des surcoûts — Acorn System 3

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

2513 images en 30.003 s, soit 83.759 FPS sous instrumentation. CPU processus : 30.734 s ; **12.23 ms CPU/image**.

Thread 37388 : 19933 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.ClockTeletext() | 24,46 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.TickCore() | 5,03 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.TickCharacter() | 5,01 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 4,73 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 4,43 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 4,16 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemVideoConstants.get_TeletextColours() | 3,62 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.Read(unsigned int16) | 3,33 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.Character(int32,int32,int64) | 2,88 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.AdvanceHalfDot() | 2,61 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TickReferenceClock(bool,bool) | 2,60 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.UpdateSerialOutputs() | 2,29 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.UpdateSynchronizations() | 2,15 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 1,93 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 1,78 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.RunFrame() | 99,90 % |
| AcornSystem3FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine,int32) | 99,90 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,60 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 97,54 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 95,63 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 82,73 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 79,00 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.Tick() | 77,45 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.TickReferenceClock(bool,bool) | 76,80 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.TickCharacter() | 66,42 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.ClockTeletext() | 49,43 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 14,50 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 11,52 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.AdvanceHalfDot() | 9,29 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.Tick() | 7,58 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Mesure Debug Dynarec

412 images en 30.008 s, soit 13.73 FPS sous instrumentation. CPU processus : 30.25 s ; **73.422 ms CPU/image**.

Thread 51516 : 19929 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 76,16 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 23,54 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,04 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,02 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.InvokeHelper(int32,value class System.ReadOnlySpan`1<value class Slot>,value class Slot&) | 0,02 % |
| System.Array.Clone() | 0,02 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32) | 0,02 % |
| System.Threading.Thread.Sleep(int32) | 0,02 % |
| System.Buffer.ZeroMemoryInternal(unsigned int8&,unsigned int) | 0,02 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 0,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 0,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.AfterCallback(value class ExecutionFrame*,value class CallbackEffect) | 0,01 % |
| System.Threading.Monitor.Enter(class System.Object,bool&) | 0,01 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionClock.CommitTo(unsigned int64) | 0,01 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.SystemVideo.ClockTeletext() | 0,01 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| AcornSystem3FpsReference.Frames(class RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine,int32) | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Clock() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunPortableClockPhase() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunOnePhase() | 99,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunClockCycle() | 99,98 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services.AcornSystemMachine.RunFrame() | 99,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 91,49 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.GetFrame() | 15,14 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.Acquire(int32,int32) | 13,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory+Lease.Dispose() | 8,41 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine+NativeSession.Dispose() | 8,41 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory.End(unsigned int64) | 8,41 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+FrameMemory+Lease.get_Pointer() | 1,35 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 12,230 ms CPU/image ; dynarec : 73,422 ms CPU/image ; ecart observe : 500,34 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 20,50 | 21,47 | 23,16 |
| CPU processus (%) | 92,82 | 102,44 | 106,10 |
| Defauts de page/s | 104,18 | 134,53 | 150,01 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 51,91 | 52,34 | 52,99 |
| CPU processus (%) | 85,14 | 100,33 | 103,74 |
| Defauts de page/s | 317,19 | 327,47 | 361,26 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Piste video teletexte

ClockTeletext represente environ 24 % exclusifs du thread echantillonne. SystemVideo.Teletext.cs avance deja la puce par ClockHalfDots, puis calcule le curseur, les coordonnees et la couleur pour chaque demi-point. Piste : mutualiser les calculs constants sur une cellule et simplifier l ecriture du raster, tout en conservant la succession RGB produite par la puce. Aucun gain n est encore mesure.


### Couverture de trace — Debug Interpreter

19933 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19929 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Correction A4 — curseur télétexte par cellule visible

Fichier : `Machines/AcornSystem/Common/Services/SystemVideo.Teletext.cs`, méthode `ClockTeletext`. Le remplacement fourni regroupe les pixels visibles par cellule et conserve un seul résultat de `CursorForCell` pour chacune. La progression du SAA5050 et des douze demi-points est conservée même hors cadre. Le CRTC reste inchangé ; `CursorForCell` ne fait que lire son état.

Validation ciblée : **21/21 cas réussis en Debug et 21/21 en Release** dans `AcornEmu.System.Tests.cs`. Quinze nouveaux cas comparent directement l’ancienne boucle et le nouveau rendu : clipping gauche/droite/vertical, deux cellules chevauchées avec le curseur dans chacune, framebuffer complet, compteur de demi-points et état SAA5050 complet sérialisé. Les autres cas existants vérifient les champs natifs, leur parité, la transmission des quarante caractères et les lignes des glyphes.

Protocole intrinsèque : vrai appel `ClockTeletext`, delegate lié hors chronométrage ; le compteur de position est rétabli par un accès de champ direct avant chaque appel, à coût identique dans A et B. Aucun accès par réflexion dans la boucle. Chauffe de 1 000 caractères, cinq échantillons de 50 000 caractères par scénario et passage, ordre A/B/B/A. A utilise AcornEmu recompilé avant le seul changement A4 ; B ajoute ce changement. Tiered compilation et ReadyToRun sont désactivés dans les seuls processus du benchmark. Chaque mesure enregistre les ns/caractère, les allocations, les empreintes de la DLL, du framebuffer et de tout le pipeline SAA5050, ainsi que la position finale.

Cette mesure concerne le service vidéo télétexte partagé par les System 3 et 4 ; elle ne constitue pas un relevé FPS de cette machine. Le chemin monochrome du System 5 et les cartes BBC restent inchangés.

### Mesure A4 — Debug

SHA-256 A : `7B42913CBB0BB774DF93088A13117212D52E095416AED24010AD1E11C2EF3AAD`. SHA-256 B : `D07644340D850CB243DFECBD6DFFCCE7655AAB9D93410550517688098040EB1C`.

| Premier X | Ligne | Cellule du curseur | Avant médiane ns | Après médiane ns | Écart | Avant min–max ns | Après min–max ns | Octets après |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| -1 | 0 | 0 | 457,786 | 302,483 | -33,92 % | 441,538–485,872 | 291,676–314,740 | 0 |
| 0 | 0 | 0 | 488,123 | 309,197 | -36,66 % | 456,462–531,926 | 287,336–337,320 | 0 |
| 0 | 250 | 0 | 255,528 | 191,629 | -25,01 % | 235,958–276,176 | 178,624–208,592 | 0 |
| 1 | 0 | 1 | 480,441 | 321,037 | -33,18 % | 457,942–495,694 | 313,146–332,706 | 0 |
| 479 | 0 | 39 | 274,726 | 272,560 | -0,79 % | 260,532–291,758 | 243,082–296,366 | 0 |
| 480 | 0 | 39 | 250,517 | 201,367 | -19,62 % | 236,036–263,534 | 187,650–239,956 | 0 |

Empreintes identiques dans les quatre passages de chaque scénario :

| Premier X | Ligne | SHA-256 image | SHA-256 pipeline | Position finale |
| ---: | ---: | --- | --- | ---: |
| -1 | 0 | `D14C256820D4AAF8FB2D51573E3A3A8C61C107A367A7F324D92C2C4BD2082A4D` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 42 |
| 0 | 0 | `2292BC0C554C96B27F338996118B1C288CC5A6176333D458CB991BF2B39D90DD` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 43 |
| 0 | 250 | `0EC9B16A68C76590719EFE465E1F9CC6C7187DB6C523487E6A825A429451CBA9` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 43 |
| 1 | 0 | `C1B8044F420F82D5312C4CDA07F760F5EA56B305603322712CCF47F50C3E4E35` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 44 |
| 479 | 0 | `0E08C4E862DD6D7533C4AB14BF8312E3C3E76F1DFDC8456DF575FAC071E683EC` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 522 |
| 480 | 0 | `0EC9B16A68C76590719EFE465E1F9CC6C7187DB6C523487E6A825A429451CBA9` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 523 |

### Mesure A4 — Release

SHA-256 A : `FE8003FACE81FF2F11C7BBF9A1B07A7450FD6B2D7BAE139D2BAE5897B804A857`. SHA-256 B : `658A431285897BD4F981A71938DB64AC9707EBA3584E978264CE2768718CC848`.

| Premier X | Ligne | Cellule du curseur | Avant médiane ns | Après médiane ns | Écart | Avant min–max ns | Après min–max ns | Octets après |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| -1 | 0 | 0 | 60,748 | 43,251 | -28,80 % | 60,448–74,792 | 43,088–52,880 | 0 |
| 0 | 0 | 0 | 63,075 | 44,585 | -29,31 % | 62,080–83,988 | 44,016–66,014 | 0 |
| 0 | 250 | 0 | 43,654 | 34,810 | -20,26 % | 43,066–51,708 | 34,720–43,072 | 0 |
| 1 | 0 | 1 | 62,867 | 49,568 | -21,15 % | 61,992–80,880 | 47,910–56,226 | 0 |
| 479 | 0 | 39 | 45,523 | 38,190 | -16,11 % | 43,462–51,466 | 37,878–44,574 | 0 |
| 480 | 0 | 39 | 43,130 | 36,140 | -16,21 % | 42,230–50,352 | 34,686–44,814 | 0 |

Empreintes identiques dans les quatre passages de chaque scénario :

| Premier X | Ligne | SHA-256 image | SHA-256 pipeline | Position finale |
| ---: | ---: | --- | --- | ---: |
| -1 | 0 | `D14C256820D4AAF8FB2D51573E3A3A8C61C107A367A7F324D92C2C4BD2082A4D` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 42 |
| 0 | 0 | `2292BC0C554C96B27F338996118B1C288CC5A6176333D458CB991BF2B39D90DD` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 43 |
| 0 | 250 | `0EC9B16A68C76590719EFE465E1F9CC6C7187DB6C523487E6A825A429451CBA9` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 43 |
| 1 | 0 | `C1B8044F420F82D5312C4CDA07F760F5EA56B305603322712CCF47F50C3E4E35` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 44 |
| 479 | 0 | `0E08C4E862DD6D7533C4AB14BF8312E3C3E76F1DFDC8456DF575FAC071E683EC` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 522 |
| 480 | 0 | `0EC9B16A68C76590719EFE465E1F9CC6C7187DB6C523487E6A825A429451CBA9` | `79B58EC9164729FDF9C67ED687230409622B9FE913C0706EC2BA77A5136562F7` | 523 |

Chaque médiane regroupe dix échantillons. Les allocations après modification valent zéro sur les 500 000 caractères mesurés par scénario. Le cas du dernier pixel visible apporte peu ou pas de bénéfice dans cette mesure ; il reste présenté. Le remplacement A4 est conservé pour le bénéfice intrinsèque constaté sur les cellules visibles et les zones hors cadre. Les FPS des scénarios réels System 3 et 4 restent à mesurer avant toute conclusion sur le gain de la machine.

### Code remplacé A4

```csharp
    private void ClockTeletext()
    {
        var chip = _teletext!;
        chip.Data = _ram[_crtc.MemoryAddress & (_ram.Length - 1)];
        chip.SetLoadOutputShiftEnable(_crtc.DisplayEnabled);
        chip.SetCharacterClock(true);
        chip.SetCharacterClock(false);
        var pixels = MemoryMarshal.Cast<byte, uint>(_drawing.AsSpan());
        var line = _crtc.Scanline;
        var lineAddress = _crtc.MemoryAddress - _crtc.Column;
        // The chip owns TR6 and its pipeline phase; the packed result retains
        // the RGB produced after every real half-dot of the 6 MHz input.
        var samples = chip.ClockHalfDots(C.TeletextHalfDotsPerCharacter);
        for (var halfDot = 0; halfDot < C.TeletextHalfDotsPerCharacter; halfDot++)
        {
            var x = ++_teletextLineHalfDot - C.TeletextViewportHalfDots;
            if ((uint)x >= C.Width || (uint)line >= C.Height) continue;
            var cursor = _crtc.CursorForCell(lineAddress + x / C.TeletextCellPixels);
            var rgb = (int)(samples >> (halfDot * S.ColourBits)) & S.ColourMask;
            pixels[line * C.Width + x] = C.TeletextColours[rgb ^ (cursor ? C.White : 0)];
        }
    }
```

### Code appliqué A4

```csharp
    private void ClockTeletext()
    {
        var chip = _teletext!;
        chip.Data = _ram[_crtc.MemoryAddress & (_ram.Length - 1)];
        chip.SetLoadOutputShiftEnable(_crtc.DisplayEnabled);
        chip.SetCharacterClock(true);
        chip.SetCharacterClock(false);

        int line = _crtc.Scanline;
        int lineAddress = _crtc.MemoryAddress - _crtc.Column;
        var samples = chip.ClockHalfDots(C.TeletextHalfDotsPerCharacter);

        int firstX = _teletextLineHalfDot + 1 - C.TeletextViewportHalfDots;
        _teletextLineHalfDot += C.TeletextHalfDotsPerCharacter;
        if ((uint)line >= C.Height) return;

        int start = Math.Max(0, -firstX);
        int end = Math.Min(C.TeletextHalfDotsPerCharacter, C.Width - firstX);
        if (start >= end) return;

        Span<uint> row = MemoryMarshal.Cast<byte, uint>(_drawing.AsSpan())
            .Slice(line * C.Width, C.Width);
        ReadOnlySpan<uint> colours = C.TeletextColours;

        int halfDot = start;
        while (halfDot < end)
        {
            int x = firstX + halfDot;
            int cell = x / C.TeletextCellPixels;
            int groupEnd = Math.Min(end,
                halfDot + C.TeletextCellPixels - x % C.TeletextCellPixels);
            int colourMask = _crtc.CursorForCell(lineAddress + cell) ? C.White : 0;

            for (; halfDot < groupEnd; halfDot++, x++)
            {
                int rgb = (int)(samples >> (halfDot * S.ColourBits)) & S.ColourMask;
                row[x] = colours[rgb ^ colourMask];
            }
        }
    }
```
