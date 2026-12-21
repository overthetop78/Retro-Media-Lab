# Acorn A3000 - constats et pistes

## Montage et scenario

ARM2 8 MHz, RAM 4 Mio, MEMC1A, VIDC, IOC, WD177x, un lecteur et absence de port serie, selon ArchimedesFunctions. ROM originale RISC OS 3.11 dans AppData, ADF Elite (Hybrid Technology, 1991) originale en lecture seule. La recette reprend le lancement Archimedes, avec controle visuel propre a l'A3000 avant mesure. Le profil ARM2 ne propose pas de contexte machine complet : demarrage identique rejoue.

Aucune modification de production. Les eventuels problemes et leurs pistes seront consignes dans ce document ; le referentiel conserve uniquement scenario et FPS.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 18,962 | 10,545 |
| DebugOptimized | 185,326 | 97,030 |
| Release | 178,322 | 97,629 |

## Verification du lancement

Les captures du banc A3000 confirment la meme demande de verification du commandant (28/2/3/2), satisfaite par le mot `single` du manuel original conserve dans les references Archimedes, puis le vol face a la planete apres Espace et F1. Le jeu et les ROM restent inchanges. L'ADF a pour SHA-256 `DDA043EFDAB153746715E1C1F8E47DC737F9F2C3BE16A11EF097A07FFCFBE863`. Six passages : chauffe 10 s et mesure 30 s, compteur de champs VIDC.

## Controle final et pistes

Six resultats verifies : durees d'au moins 30 s, champs VIDC positifs, empreintes des DLL conservees concordantes. CPU initial commun `63AB6A5052D76C05E9B34F117E746C648013998C5A7BBE6E6B1DAA7EE677FAF8` ; video initiale commune `8EE6B9E5EF4E16FFCEF58C4FFF4E8C2FBE56C1384839C943B81C4D44A111D597`. Zero instruction native dans les trois interpreteurs ; 12 446 980 / 126 294 216 / 127 094 691 dans les dynarecs Debug / DebugOptimized / Release. Chargement, mesure et liberation termines sans erreur signalee.

Le dynarec reste plus lent dans les trois configurations sur ce releve ; charge hote non maitrisee, aucune attribution a un commit particulier. Piste concrete commune ARM26 : `Arm26.Jit.Callbacks.cs` appelle `TryBeginInstruction` puis exporte le controle portable au debut de chaque instruction compilee ; les deux compteurs NativeInstructions et CompiledInstructions sont incrementes ensemble. Ils n'indiquent ni le nombre d'entrees de blocs, ni la part de temps natif. Cout des callbacks et synchronisations, acces bus et avancement materiel a profiler dans un chantier ulterieur ; aucune optimisation speculative ici. Aucune correction de production necessaire au lancement. Les empreintes initiales identiques ne prouvent pas une identite image/PCM exhaustive des trajectoires apres chauffe.


## Pourquoi RefreshControlInputs ne retrouve-t-il plus IocChip ?

Build Debug du commit `fe7e2ea355` : deux CS0103, ligne 179 des boards ARM2 et ARM3. La puce externe est Vl86C410 ; PinDescription est son API publique existante. Remplacer le nom obsolète, sans importer ses constantes internes.

**Corrections appliquées ; compilation non relancée.**

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3000/A3000.Board.cs`

Code remplacé :
```csharp
        var pins = IocChip.PinDescription.ControlInputMask;
```

Nouveau code appliqué :
```csharp
        var pins = Vl86C410.PinDescription.ControlInputMask;
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3000/A3000.Arm3.Board.cs`

Code remplacé :
```csharp
        var pins = IocChip.PinDescription.ControlInputMask;
```

Nouveau code appliqué :
```csharp
        var pins = Vl86C410.PinDescription.ControlInputMask;
```
