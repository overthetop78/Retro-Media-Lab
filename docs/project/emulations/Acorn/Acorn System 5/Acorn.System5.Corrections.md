# Acorn System 5 — préparation du scénario VDU80

Le profil utilise Fast6502A 2 MHz, VDU80 monochrome, NOS80, VIA et carte 8271. Sa RAM vidéo commence en 1000, celle de la VDU40 en 0400. SPACEIN utilise directement des adresses de la VDU40 ; il ne constitue donc pas un scénario compatible VDU80 sans modification du logiciel, qui n'est pas faite.

Le disque System 3 Utilities original contient aussi ZOMBY. Ce jeu en Atom BASIC construit son plateau par PRINT et les services du moniteur, sans les adresses VDU40 relevées dans SPACEIN. Il est retenu comme candidat à vérifier sur NOS80 : chargement ATBASIC, sélection du qualificateur x par USEx puis LOAD ZOMBY et RUN. Sa compatibilité n'est pas encore présentée comme validée.

Le montage reprend SystemFunctions.RamCards : 1 Kio CPU et 48 Kio en 2000–DFFF. Les firmwares restent les fichiers originaux d'AppData. Le contexte System n'est pas exposé ; la même recette sera rejouée avant chaque passage. Aucun changement de production ni patch du jeu.

## Attente du plateau

Le lancement affiche l'introduction de Zombie Island dans la VDU80 ; après 400 champs, le plateau n'est pas encore visible. La durée de préparation est augmentée pour vérifier la suite du programme, avant toute mesure. Aucune valeur FPS n'est publiée sur cette introduction.

Fichier : `artifacts/Tests_Machines/Acorn/Acorn System 5/Benchmarks/Acorn.System5.Fps.Reference.cs`.

### Code remplacé
```csharp
Type(machine, "RUN\r"); Frames(machine, 400);
```

### Nouveau code
```csharp
Type(machine, "RUN\r"); Frames(machine, 1500);
```

## Blocage de ZOMBY après l'introduction

Après 1500 champs, l'écran reste identique : le plateau n'est pas atteint. Les FPS restent non mesurés. La cause n'est pas encore attribuée à la machine ou au logiciel. Le banc est complété temporairement pour sauvegarder le contexte CPU et la RAM juste après cette attente, sans callback ni modification de production.

### Code remplacé dans le bloc Prepare
```csharp
Capture(machine, "Acorn.System5.Zomby.Scene");
return 0;
```

### Code de diagnostic temporaire
```csharp
Capture(machine, "Acorn.System5.Zomby.Scene");
File.WriteAllText(Root + "/Results/Acorn.System5.Zomby.Diagnostic.json",
    JsonSerializer.Serialize(Cpu(machine).CaptureState(), new JsonSerializerOptions { WriteIndented = true }));
File.WriteAllBytes(Root + "/Results/Acorn.System5.Zomby.Ram.bin",
    (byte[])typeof(AcornSystemMachine).GetField("_ram", Hidden)!.GetValue(machine)!);
return 0;
```

## Cause du blocage : graine BASIC non initialisée

Le relevé donne PC C641, routine de recherche GOTO dans ATBASIC ; le pointeur texte 0005–0006 est 2D8B, ligne 350. Les variables de l'interpréteur montrent R=0, N=0 et G=-1599 ; les octets 0008–000C sont tous nuls. ZOMBY produit donc une population initiale sans zombie puis boucle dans la suppression : `G=G-1;GOTO350`.

Le [manuel Atomic Theory and Practice, entrée RND](https://theoddys.com/acorn/acorn_system_computers/atom/Atomic%20Theory%20and%20Practice.pdf#page=156) indique que la séquence n'est pas initialisée à l'entrée de BASIC et que la graine se trouve aux adresses 8–12, réglable par `!`. Les cinq octets nuls proviennent ici de l'état initial de la RAM du montage ; ils ne sont pas présentés comme une valeur garantie sur le matériel physique.

La recette choisit la graine non nulle 1, via le langage invité, pour obtenir la même partie dans chaque configuration. C'est un paramètre du scénario, pas un patch du fichier ZOMBY, du firmware, du générateur BASIC ou de la RAM depuis le code hôte.

### Code remplacé dans le banc
```csharp
Type(machine, "RUN\r"); Frames(machine, 1500);
```

### Nouveau code
```csharp
Type(machine, "!8=1;?12=0\rRUN\r"); Frames(machine, 1500);
```

## Scène validée et retrait du diagnostic

La commande BASIC de graine permet d'atteindre le plateau : zombies Z, trous O, joueur X et invite Your move visibles. Cette scène confirme le diagnostic de graine nulle ; aucune correction du CPU, de la VDU80 ni du logiciel ZOMBY. Les lignes temporaires de sauvegarde CPU/RAM du bloc Prepare sont retirées pour retrouver le bloc initial Capture/return. Les faits utiles sont consolidés ci-dessus ; les deux relevés temporaires peuvent être supprimés.

## Mesures

Scénario : plateau initial ZOMBY avec graine BASIC 1. Chauffe 10 s puis mesure 30 s, différence du compteur CRTC. Base Git 36107b1f9 + worktree, charge hôte non isolée ; empreintes ROM, disque, CPU et vidéo initiale dans chaque JSON. Le même démarrage est rejoué ; les trois builds et la capture sont conservés.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 36,892 | 4,726 |
| DebugOptimized | 292,978 | 37,751 |
| Release | 287,505 | 39,451 |

## Granularité native observée

Release : 94 568 448 entrées / 1184 champs ; DebugOptimized : 90 494 976 / 1133. Dans les deux cas, **79 872 entrées natives par champ**. Ce sont les compteurs d'entrée du moteur, pas des instructions invitées ni des callbacks C#.

Piste : le 6502 de la carte rapide est cadencé par ses phases d'horloge externes ; examiner la granularité de ce raccordement et les synchronisations associées avant d'attribuer le coût au seul cache ou au compilateur. Aucune optimisation n'est engagée dans la campagne FPS.

## Contrôle final de la matrice

Six passages terminés. Les empreintes initiales CPU et vidéo concordent, ainsi que le disque et les ROM. Zéro entrée native en interpréteur ; dynarec : 11341824 entrées Debug, 90494976 DebugOptimized, 94568448 Release. Le ratio 79872 entrées par champ se retrouve dans les trois configurations. Les DLL correspondent aux empreintes publiées ; builds et captures conservés, code et relevés CPU/RAM temporaires supprimés après consolidation.

La lenteur du dynarec reste nette. Les pistes de granularité d'horloge, synchronisations et callbacks sont consignées ci-dessus ; leur coût n'est pas isolé ici. Aucune optimisation de production appliquée. La scène mesure le plateau de ZOMBY attendant le déplacement ; elle ne constitue pas une validation exhaustive du jeu, du second lecteur ou du PCM.


## Pourquoi la VDU80 appelle-t-elle quatre membres internes du SN74LS165 ?

Build Debug du commit `fe7e2ea355` : quatre CS1061 dans la VDU80. Les membres existaient dans la puce, mais étaient internal. Le raccordement utilise désormais des points d’entrée publics conservant les phases et les traitements par lots existants.

**Correction appliquée ; compilation non relancée.**

### Nouveau fichier créé

`src/RetroMediaLab.Chips/Logic/TexasInstruments/SN74xx/SN74LS165/Services/Sn74Ls165.Clock.Api.cs`

Code complet :
```csharp
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services;

public sealed partial class Sn74Ls165
{
    /// <summary>Stable periods available while retaining the current CLK phase.</summary>
    public long StablePeriodsAtCurrentPhase => StableClockPeriodsAtCurrentPhase;

    /// <summary>Advance stable periods without changing the initial CLK phase.</summary>
    public long AdvanceStablePeriods(long maximumClocks)
        => AdvanceStableClockPeriods(maximumClocks);

    /// <summary>Advance up to eight represented periods and return pre-edge QH
    /// samples, first in bit 7, with their known-bit mask. Inputs must remain
    /// stable; the consumer represents observations instead of replaying callbacks.
    /// CLK ends in its original phase.</summary>
    public void AdvanceSampledPeriods(int periods, out byte values, out byte known)
        => RepresentSampledPeriods(periods, out values, out known);

    /// <summary>Try to represent constant loaded periods and SH/LD pulses.
    /// The caller bounds the interval before any unrepresented input or output
    /// change. A rejected request leaves the state unchanged.</summary>
    public bool TryAdvanceLoadedPeriods(long clocks, long loadPulses)
        => TryAdvanceConstantLoadedPeriods(clocks, loadPulses);
}
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/System5/Hardware/Vdu80/Services/Vdu80.Character.Generator.Character.Period.cs`

Code remplacé :
```csharp
        _serializer.RepresentSampledPeriods((int)(Vdu80CharacterConstants.DotPeriodsPerCharacter / 2), out var serial, out var serialKnown);
```

Nouveau code appliqué :
```csharp
        _serializer.AdvanceSampledPeriods((int)(Vdu80CharacterConstants.DotPeriodsPerCharacter / 2), out var serial, out var serialKnown);
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/System5/Hardware/Vdu80/Services/Vdu80.Character.Generator.Settled.Characters.cs`

Code remplacé :
```csharp
        if (!_serializer.TryAdvanceConstantLoadedPeriods(periods * Vdu80CharacterConstants.DotPeriodsPerCharacter, periods)) return false;
```

Nouveau code appliqué :
```csharp
        if (!_serializer.TryAdvanceLoadedPeriods(periods * Vdu80CharacterConstants.DotPeriodsPerCharacter, periods)) return false;
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/System5/Hardware/Vdu80/Services/Vdu80.Character.Generator.Stable.Clock.cs`

Code remplacé :
```csharp
        maximumClocks = (int)Math.Min(maximumClocks, _serializer.StableClockPeriodsAtCurrentPhase);
```

Nouveau code appliqué :
```csharp
        maximumClocks = (int)Math.Min(maximumClocks, _serializer.StablePeriodsAtCurrentPhase);
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/System5/Hardware/Vdu80/Services/Vdu80.Character.Generator.Stable.Clock.cs`

Code remplacé :
```csharp
        var accepted = (int)_serializer.AdvanceStableClockPeriods(count);
```

Nouveau code appliqué :
```csharp
        var accepted = (int)_serializer.AdvanceStablePeriods(count);
```

Les algorithmes internes, états, compteurs, masques de bits connus et tables restent inchangés. Aucun fichier supprimé.
