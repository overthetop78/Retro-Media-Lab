# BBC Micro Model A — problèmes et corrections

## 1. Forte sous-performance du dynarec sur Elite

Référence de code : `36107b1f96a804a04350301fc8e2940cd5003b0f`. Scénario : Elite (Acornsoft, 1984), Model A équipé de 32 Kio, ROM MOS 1.20/BASIC II/DFS 0.9H/SAA5050, état de vol conservé sous `artifacts/Tests_Machines/Acorn/BBC Micro Model A/States/`.

### Résultats constatés

| Configuration | Interpréteur (FPS) | Dynarec (FPS) | Écart dynarec/interpréteur | Entrées natives | Entrées / image CRTC |
|---|---:|---:|---:|---:|---:|
| Debug | 48.994 | 6.905 | -85.91 % | 8,182,449 | 39338.7 |
| DebugOptimized | 328.931 | 44.351 | -86.52 % | 52,862,907 | 39716.7 |
| Release | 308.140 | 42.231 | -86.29 % | 50,306,764 | 39705.4 |

Six passages effectués : 10 secondes réelles de chauffe, puis au moins 30 secondes réelles de mesure, un seul passage par configuration. Le compteur est celui du CRTC. L’état initial, son empreinte vidéo et le média sont identiques dans les six configurations. Les entrées natives sont des **entrées du moteur**, pas des instructions invitées. Les nombres d’images finales diffèrent puisque la durée réelle de mesure est fixe. Le résultat établit une sous-performance du mode dynarec sur ce scénario ; il ne quantifie pas isolément le coût de chaque fonction.

Résultats détaillés : les six `Results/Bbc.Micro.ModelA.Reference.<Configuration>.<Mode>.json` du dossier machine. Aucun blocage ni exception du cœur d’émulation constaté pendant les six passages. Cette campagne ne constitue pas une comparaison exhaustive de fidélité instruction par instruction.

### Chaîne d’appel vérifiée

1. `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs` : `RunFrame()` utilise `Cpu.Step()` même lorsque le dynarec est sélectionné.
2. `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Mos.6502.cs` : `Step()` exécute alors `Clock()` jusqu’à la fin de l’instruction.
3. `Services/Clock/Mos.6502.Clock.cs` : `RunClockCycle()` appelle `RunPortableClockPhase()`.
4. `Services/Execution/Dynarec/Mos.6502.Jit.Control.cs` : ce chemin appelle `PortableFrontend.RunOnePhase()`.
5. `Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs` : `RunOnePhase()` force `_portableSinglePhase = true` et appelle `_engine.Run(1)`. `CyclesUntilEvent` limite également ce mode à une unité. Chaque cycle refait ainsi l’entrée et la sortie du pilote commun ; les mesures comptent environ 40 000 entrées natives par image.
6. Le même frontend fournit déjà `RunWhile(Func<bool>)`, qui garde le pilote actif avec `_engine.Run(long.MaxValue)` et consulte la condition de poursuite. Son `finally` appelle `FinishPortableClock()` ; le traitement des horloges reste dans le frontend existant.

Le défaut de raccordement est établi : le BBC n’utilise pas le pilote continu disponible. Le coût exact qui lui est imputable et le bénéfice du remplacement restent à mesurer. La traduction par phases et ses callbacks peuvent conserver un coût après ce raccordement ; aucun second défaut distinct n’est affirmé sans preuve.

### Code à modifier

Fichier unique : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs`.

#### 1. Ajouter la condition de fin de frame, possédée par la carte

Avant :
```csharp
    private readonly int _cyclesPerFrame;
```

Après :
```csharp
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
```

#### 2. Initialiser le délégué une seule fois dans le constructeur

Avant :
```csharp
        _nextFrame = _cyclesPerFrame;
```

Après :
```csharp
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame;
```

Cette initialisation produit un seul délégué par carte, plutôt qu’une allocation à chaque frame. La condition lit les échéances courantes de l’instance.

#### 3. Remplacer RunFrame()

Avant :
```csharp
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
```

Après :
```csharp
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec) Cpu.RunWhile(_framePending);
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
```

La boucle interpréteur reste identique. Le chemin de chargement direct des cassettes garde l’interception `TryDirectLoad()` et ses limites d’instruction. Seul le mode natif hors chargement direct utilise `RunWhile()`. Les ticks matériels restent produits par le CPU et ses callbacks ; `CompleteViaBusCycle()`, l’échéance suivante et le rendu gardent leur position.

### État et validations de la correction

**Correction appliquée, avec l’ajustement de fin de frame décrit au point 2.** Aucun fichier du dynarec 6502 n’est modifié. Les nouvelles mesures seront consignées après les validations.

Pour valider ce remplacement : compiler AcornEmu et le banc dans les trois configurations, contrôler sur un nombre fixe de frames l’égalité des registres/RAM/CRTC/VIA/audio entre interpréteur et dynarec, préserver les tests existants de phases et de chargement direct, puis reprendre les six passages depuis le même état. Comparer les FPS et les entrées natives avec cette référence. Conserver les lignes de référence et ajouter une ligne de correction au tableau, sans les remplacer.

Les problèmes ultérieurs du BBC Micro Model A seront ajoutés à ce document unique.

## 2. Fin de frame : préserver la frontière d’instruction

Comparaison directe des DLL Reference Debug initiales avec la première application de RunWhile : **12 frames différentes sur 16** en mode RealTime ; **16/16 strictement identiques** en mode Direct. À la première divergence, frame 1, la référence finit à 81 748 993 cycles, le pilote continu à 81 748 992 ; X et la phase d’instruction diffèrent également. Il ne faut donc pas déclarer la première application neutre fonctionnellement.

La carte BBC incrémente `_ticks` dans son callback `Tick()` à chaque cycle CPU. Le dernier cycle du quota doit encore être exécuté par `Step()` : la boucle existante peut ainsi terminer la même instruction que la référence. Le pilote continu traite les cycles précédents ; aucun timing ni code du CPU n’est changé.

Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs`.

Avant (première application) :
```csharp
        _framePending = () => _ticks < _nextFrame;
```

Après :
```csharp
        _framePending = () => _ticks < _nextFrame - 1;
```

Avant :
```csharp
        else if (Cpu.UseDynarec) Cpu.RunWhile(_framePending);
```

Après :
```csharp
        else if (Cpu.UseDynarec)
        {
            Cpu.RunWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
```

La réserve d’un cycle représente la dernière itération de la boucle, pas une nouvelle temporisation matérielle. Elle évite aussi de forcer une instruction supplémentaire quand le quota finit déjà sur une frontière. Les instructions bloquées conservent la même boucle Step de fin de quota. Validation contre les DLL Reference à refaire avant les mesures.

### Écart préexistant à distinguer

La première comparaison interpréteur/dynarec a relevé `Cpu.ClockPhaseAdvanced`, y compris dans le chemin Direct qui n’a pas changé. Cet indicateur ne doit pas être corrigé arbitrairement dans ce lot. La comparaison native avant/après ci-dessus utilise les vraies DLL Reference et tous les champs du contexte, sans masquer ce champ.

### Validation du raccordement ajusté

Comparaison directe avec les DLL Debug initiales de `Reference/Debug/`, dont l’empreinte Acorn est vérifiée identique à celle chargée par le banc de référence : **32/32 frames identiques**, sur 16 frames successives en mode RealTime et 16 en mode Direct. Les contextes complets sont comparés sans filtrage, y compris les phases CPU et les horloges ; les empreintes des images et du PCM sont identiques. La cassette est vide dans les deux séries. Le mode Direct garde volontairement l’ancienne boucle même cassette vide.

L’état Elite utilisé pour les FPS contient `Tape.Settings.Mode = 0`, soit RealTime ; avec le dynarec activé, il emprunte donc le nouveau raccordement. Le contrôle ne prouve pas tous les usages des autres modèles BBC ni toutes les interactions cassette ; il couvre le scénario mesuré et le maintien du chemin Direct vide.

Détail conservé : `Results/Bbc.Micro.ModelA.RunWhile.Reference.Comparison.json` du dossier machine. Les états intermédiaires volumineux ont été consolidés en empreintes et compteurs.

### Résultat de l’application

La correction est écrite dans `BbcMicroMachine.cs` et compilée en Debug, DebugOptimized et Release sans erreur ni avertissement. La dernière itération du quota reste traitée par Step ; la comparaison contre les DLL Reference donne 32/32 contextes complets, images et PCM identiques sur le parcours contrôlé.

| Dynarec | Avant (FPS) | Après (FPS) | Écart observé |
|---|---:|---:|---:|
| Debug | 6,905 | 8,200 | +18,76 % |
| DebugOptimized | 44,351 | 55,696 | +25,58 % |
| Release | 42,231 | 49,440 | +17,07 % |

Les mesures restent indicatives : une charge hôte concurrente a été constatée, et l’utilisateur a demandé de poursuivre dans ces conditions. Le gain causal n’est pas isolé de cette charge. Le dynarec reste plus lent que l’interpréteur sur ce scénario. Aucun fichier du moteur 6502 n’a été modifié. Les builds initiaux sont intacts et les builds corrigés sont conservés dans `Reference/<Configuration>/RunWhile/`. Les lignes de contrôle supplémentaires du référentiel ont été retirées à la demande de l’utilisateur.

## Audits des composants responsables

Les problèmes du frontend CPU et des services partagés sont classés dans leurs documents :

- [Dynarec common — problèmes et corrections](../../../../chips/Common/Dynarec.Common.Problemes.Corrections.md).
- [MOS 6502 — problèmes et corrections du frontend dynarec](../../../../chips/CPU/MOS/Mos6502/Mos6502.Dynarec.Problemes.Corrections.md).

Le présent fichier conserve les problèmes et corrections du raccordement de la carte BBC. Les compilations et comparaisons antérieures ne constituaient pas un audit complet des deux composants ci-dessus.

## Contrôle après corrections Common et 6502

Les 32 frames du scénario Elite restauré ont des contextes complets, empreintes vidéo et PCM identiques entre le build RunWhile Release conservé et les premières corrections Common/6502. Les modes cassette RealTime et Direct sont couverts (16 frames chacun). Les nouvelles captures ne remplacent ni les états ni les screenshots de référence.

Le premier passage Release a produit 49,536 FPS puis une exception de saturation d’arène à la fermeture. Ce passage n’est pas un résultat de performance validé ; le défaut et sa correction appartiennent au [Dynarec Common](../../../../chips/Common/Dynarec.Common.Problemes.Corrections.md#8-saturation-de-larène-native-pendant-le-contrôle-machine). Les nouvelles mesures reprennent après la correction de capacité. Le tableau FPS de référence reste inchangé.

## FPS des prototypes documentés — Release

Protocole du banc BBC existant : état Elite conservé, 10 s de chauffe réelle puis 30 s de mesure réelle ; frames CRTC, même média, ROM et mémoire. Référence Git : `36107b1f96a804a04350301fc8e2940cd5003b0f`, avec le raccordement RunWhile préexistant. Les propositions Chips sont extraites des Markdown et compilées dans artifacts ; elles ne sont plus appliquées aux fichiers src.

| Prototype | FPS | Écart face à RunWhile (49,440 FPS) | Observation |
|---|---:|---:|---|
| Capacité et regroupement initial | 38.757 | -21.61 % | Régression : non retenu comme optimisation |
| Partage des kernels par PC d’entrée | 55.720 | +12.70 % | Fermeture réussie |
| Identité conservée dans le pont callbacks | 60.574 | +22.52 % | Fermeture réussie |
| Allocation des registres selon leur survie aux appels | 63.978 | +29.40 % | Fermeture réussie |

Dernier prototype : 1920 frames en 30.0105233 s ; 191105 entrées natives pendant la fenêtre. Bindings : 9520 → 10830 ; kernels de code partagé : 442 → 610 ; retraits pendant la mesure : 0. DLL Chips SHA-256 : `EAA8693B2276DED9B4DEA8880455B45E531199F051FFE39A4DEA15D16B0E6CA4`.

Ces passages successifs montrent des écarts observés, pas une attribution indépendante parfaite de chaque gain : la charge hôte concurrente autorisée n’est pas maîtrisée. Aucun FPS sous instrumentation n’est inclus. Debug/DebugOptimized ne sont pas poursuivis, conformément à la priorité suivante donnée au moteur commun. Le dynarec reste nettement plus lent que l’interpréteur historique ; le chantier n’est pas déclaré optimisé ni terminé.

Le prototype suivant, synchronisation d’état Common conditionnée aux écritures IR, atteint **77.912 FPS Release** (+57.59 % observés face à RunWhile). Fenêtre : 2338 frames en 30.0080741 s ; 0 retrait ; 634 kernels partagés pour 11046 bindings. SHA-256 Chips : `CBCAB33565B3CD80DE0CCFE0F75CDC5A5C59DD419B3E7782D0F1D0D981795E29`. Ce résultat porte uniquement sur le prototype documentaire ; aucun fichier Chips de production n’est modifié.

Le dernier passage déjà engagé avant l’arrêt des tests, partage de l’identité IR Common, termine à **81.129 FPS Release** (+64.09 % observés face à RunWhile). 655 identités IR sont retenues pour 11160 bindings. SHA-256 Chips : `930EB981B122D76435A6ECDAFB2963495C4BCCA97985971127C86E1AFF5932D5`. Aucun nouvel essai n’est lancé ; l’audit continue uniquement dans les documents.

## Document utilisateur — corrections du chemin natif Common

Les 26 remplacements Common et 15 déclarations de frontends entiers de `Chips.Common.Dynarec.Execution.Corrections.md` sont appliqués. Le raccordement RunWhile BBC préexistant est conservé. Aucune proposition supplémentaire de l’audit précédent n’est intégrée.

Compilation du banc BBC Debug et de ses dépendances réussie : 0 erreur, 0 avertissement. Binaires conservés dans `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Reference/Debug/ExecutionCorrections/`.

Protocole Debug dynarec Elite : état et scénario de référence existants, 10 s de chauffe et 30 s de mesure, frames CRTC.

Résultat terminé : **10.759 FPS**, 323 frames CRTC en 30.0204456 s après 10 s de chauffe. Dynarec demandé et actif : vrai ; 17911 entrées natives pendant la fenêtre. Fermeture complète du processus : code de sortie 0, aucune exception.

| Debug dynarec — Elite | FPS | Écart observé |
|---|---:|---:|
| Référence `36107b1f9` | 6.905 | — |
| Raccordement RunWhile préexistant | 8.200 | — |
| RunWhile + document Execution.Corrections | 10.759 | +31.22 % vs RunWhile |

Les empreintes de l’état, de l’image initiale, de MOS, BASIC et du média sont identiques aux deux références. Cette comparaison contrôle le départ du scénario ; elle ne constitue pas une comparaison des états finaux, des images ou du PCM après un nombre fixe de frames.

Bindings : 4919 → 7162 ; kernels partagés : 4919 → 7162 ; retraits : 0. Le code continue à se compiler pendant la fenêtre ; il ne s’agit pas d’une mesure intrinsèque exclusivement à chaud. La charge hôte n’est pas maîtrisée : l’écart est observé sur un passage, pas isolé par A/B/B/A. Le dynarec reste très inférieur aux 48,994 FPS interpréteur Debug historiques.

Résultat brut : `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.ExecutionCorrections.Debug.Dynarec.json`. Chips Debug SHA-256 : `E42295AD2822CA24C2B85650CF88FF0F9BE48F9CB9799C8BB3F62D91DE0DC9A8`. Les builds sont conservés pour réutilisation. Aucun autre test ni compilation Release/DebugOptimized effectué dans cette passe ; aucune proposition supplémentaire de l’audit n’est intégrée.

## Ajout des corrections Common au document utilisateur

Compilation Debug et 18/18 tests Common réussis. Frontends CPU conservés : les options Common de PC paramétrable et de suivi fin des écritures des helpers ne sont pas activées par ce lot. Banc et binaires conservés dans `Reference/Debug/CommonCorrections/`. Mesure Elite en cours avec le protocole identique 10 s de chauffe / 30 s de mesure.

Premier passage Common Debug : **9,271 FPS**, contre 10,759 avec le document utilisateur seul (**−13,83 % observés**). 279 frames en 30,0927287 s ; 21 367 entrées natives, 399 retraits de bindings. Résultat terminé sans exception. L’écart doit être confirmé avant toute conclusion causale.

Contrôle à nombre fixe de frames : **32/32 identiques** à `Bbc.Micro.ModelA.Snapshot.Corrections.Before.json` : contexte machine complet, empreintes vidéo et PCM, frontière d’instruction ; 16 frames cassette RealTime et 16 Direct. Comparaison enregistrée dans `Bbc.Micro.ModelA.Common.Debug.Comparison.json`.

### Confirmation Debug avec les deux builds conservés

Ordre A/B/B/A ; A = document utilisateur + raccordement RunWhile préexistant, B = A + corrections Common. Même état Elite, 10 s de chauffe et 30 s de mesure par passage ; aucune compilation du projet entre les passages de confirmation. Les compilations dynarec continuent pendant les fenêtres : il ne s’agit pas d’un benchmark intrinsèque de kernels déjà tous compilés.

| Version | Passage 1 | Passage 2 | Minimum | Moyenne / médiane | Maximum |
|---|---:|---:|---:|---:|---:|
| A — document utilisateur | 10.759 | 10.473 | 10.473 | 10.616 | 10.759 |
| B — avec ajouts Common | 9.271 | 9.863 | 9.271 | 9.567 | 9.863 |

Valeurs en FPS. Écart observé : **-9.88 %**. Les deux passages B restent inférieurs aux deux A ; la charge hôte n’est pas maîtrisée et les premiers passages sont séparés par le travail de validation. Cela confirme une différence sur ces relevés sans isoler chaque correction. **Aucun gain de performance validé pour cette combinaison.**

Aucun retrait de binding dans les deux passages A ; 399 et 294 dans B. Les kernels de B plafonnent ici à 7047 avec pression native, contre 7162/7163 dans A sans retrait. L’allocateur de registres modifie le code émis et peut modifier sa taille ; ni sa responsabilité précise ni son surcoût ne sont démontrés par ces seuls chiffres. Le partage de kernels paramétrés par PC reste désactivé sur le frontend 6502 conservé ; ces résultats ne sont donc pas ceux des prototypes antérieurs avec ce raccordement.

Les ajouts demandés sont présents dans le worktree et fonctionnellement vérifiés sur les cas couverts, mais leur acceptation comme optimisation reste ouverte compte tenu de cette régression. Aucun autre composant modifié pour la compenser ; aucune augmentation de capacité de l’arène. Tous les processus de validation sont terminés, sans exception de fermeture. Les deux builds restent disponibles pour isoler la cause. Aucun commit.

Résumé : `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.Common.Debug.Performance.Comparison.json`.

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Code.cs`

Différence avec le code avant ce lot :

```diff
--- Avant/src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Code.cs
+++ Apres/src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Code.cs
@@ -0,0 +1,18 @@
+namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
+
+internal sealed partial class BbcMicroMachine
+{
+    public bool TryReadCode(ushort address, out byte value)
+    {
+        // The base BBC mapping below has side-effect-free RAM/ROM reads.
+        // Master/B+ overlays need a capture contract including their mapping context.
+        if (_masterMemory is not null || _plusMemory is not null ||
+            address is >= Io.IoWindowStart and < Io.IoWindowEnd)
+        {
+            value = 0;
+            return false;
+        }
+        value = ReadBus(address);
+        return true;
+    }
+}
```

Nouveau fichier proposé complet :

```csharp
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class BbcMicroMachine
{
    public bool TryReadCode(ushort address, out byte value)
    {
        // The base BBC mapping below has side-effect-free RAM/ROM reads.
        // Master/B+ overlays need a capture contract including their mapping context.
        if (_masterMemory is not null || _plusMemory is not null ||
            address is >= Io.IoWindowStart and < Io.IoWindowEnd)
        {
            value = 0;
            return false;
        }
        value = ReadBus(address);
        return true;
    }
    private readonly bool _deferredReadCycles;

    public bool SupportsDeferredReadCycles => _deferredReadCycles;

    public bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
    {
        bytes = default;
        physicalAddress = 0;
        if (!_deferredReadCycles || (address & (Io.DirectReadPageBytes - 1)) != 0)
            return false;
        if (address < Io.DirectRamEnd)
        {
            int offset = address & (_ram.Length - 1);
            bytes = _ram.AsMemory(offset, Io.DirectReadPageBytes);
            physicalAddress = checked((ushort)offset);
            return true;
        }
        if (address >= Io.MosStart && (address < Io.IoWindowStart || address >= Io.IoWindowEnd))
        {
            bytes = _mos.AsMemory(address & Io.MosMask, Io.DirectReadPageBytes);
            physicalAddress = address;
            return true;
        }
        return false;
    }

    public void CompleteDirectReadCycle() => CompleteViaBusCycle();
}
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Constants/BbcMicroIoConstants.cs`

Nouveau fichier proposé complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;

/// <summary>Décodage du VIA utilisateur et du convertisseur uPD7002 équipant le Model B.</summary>
internal static class BbcMicroIoConstants
{
    internal const int DirectReadPageBytes = 256;
    internal const int DirectRamEnd = 0x8000;
    internal const int MosStart = 0xc000;
    internal const int MosMask = 0x3fff;
    internal const ushort IoWindowStart = 0xfc00;
    internal const ushort IoWindowEnd = 0xff00;
    internal const byte SoundWriteEnableMask = 1;
    internal const int ViaPhaseMask = 1;
    internal const int ViaTrailingPhase = 0;
    internal const byte UnconnectedBus = 0xfe;
    internal const int UserViaRegisterMask = 15;
    internal const ushort UserViaStart = 0xfe60;
    internal const ushort UserViaEnd = 0xfe80;
    internal const ushort AdcStart = 0xfec0;
    internal const ushort AdcEnd = 0xfee0;
    internal const int RegisterMask = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.RegisterMask;
    internal const int StatusRegister = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.StatusRegister;
    internal const int HighRegister = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.HighRegister;
    internal const int LowRegister = 2;
    internal const byte CommandMask = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.CommandMask;
    internal const byte ChannelMask = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.ChannelMask;
    internal const byte TwelveBitMode = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.TwelveBitMode;
    internal const byte Busy = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.Busy;
    internal const byte Complete = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.Complete;
    internal const int EightBitCycles = (int)BbcMicroModelConstants.CpuFrequencyHz * 4 / 1000;
    internal const int TwelveBitCycles = (int)BbcMicroModelConstants.CpuFrequencyHz * 10 / 1000;
    internal const int ResultStatusMask = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.ResultStatusMask;
    internal const int ResultStatusShift = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.ResultStatusShift;
    internal const int HighShift = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.HighShift;
    internal const int LowMask = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.LowMask;
    internal const int AxesPerController = 2;
    internal const int ChannelCount = RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants.Adc7002Constants.ChannelCount;
    internal const int ControllerCount = 2;
    internal const byte FirstFireLine = 0x10;
    internal const byte OpenInputs = 0xff;
    internal const byte Cb1Interrupt = 0x10;
}
```

Validation Debug multi-instructions : **160/160 tests ciblés réussis**, incluant l’exécution native forcée, 24 échéances d’un bloc multi-instructions NMOS/CMOS, modification d’opcode et signaux. **32/32 frames BBC identiques** à la référence conservée : contextes complets, vidéo et PCM, modes RealTime et Direct. Compilation sans erreur ni avertissement. La mesure FPS suit avec le même état Elite.

La variante sans préparation redondante par cycle atteint **10,285 FPS Debug** (contre 8,814 avec frontières seules et 7,299 pour la première capture). Ce n’est pas encore un gain face au document utilisateur seul. Le build instrumenté sert uniquement au diagnostic : 45,7 % de recompilations et environ 78 % du temps moteur dans les corps gérés des callbacks.

Deux échanges sont ensuite supprimés dans le remplacement courant : FinishOpcodeHelper NMOS, dont le traitement utile est réservé au CMOS ; et ExportPortable6502 complet de PreparePhase lorsqu’il ne modifie que FlagsBefore et InstructionAddress. Les changements de phase et resets gardent la copie complète. Les **676 tests** restent réussis et les **32 comparaisons machine** (contextes, vidéo, PCM) restent identiques après ces modifications. La mesure finale sans instrumentation est en cours.


### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs`

Nouveau fichier proposé complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.Network.Motorola.M6800.Chip6854.Constants;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C12.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;
using Master = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using CompactNonvolatile = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.CompactNonvolatileMemoryConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Services;
using Plus = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Constants.ModelBPlusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;
using TapeConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;
using BbcTapeFunctions = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Functions.TapeFunctions;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Carte partagée BBC Micro : RAM, ROM, VIA système et périphériques communs aux profils A et B.</summary>
/// <remarks>Les composants ne connaissent pas les services de l'application. Cette carte possède leur câblage et leur horloge.
/// À 16 Kio, les adresses 4000–7FFF sont des alias de la RAM basse ; l'extension 32 Kio les rend indépendantes.
/// Le bus CPU et la vidéo partagent la même mémoire physique.</remarks>
internal sealed partial class BbcMicroMachine : ICpuBus, IAcornMachine
{
    private readonly byte[] _ram;
    private readonly ModelBPlusMemory? _plusMemory;
    private readonly MasterMemory? _masterMemory;
    private readonly MasterClock? _masterClock;
    private long _masterClockWakeTick = long.MaxValue;
    private readonly bool _compact;
    private readonly CompactEeprom? _compactEeprom;
    private readonly CompactJoystick? _compactJoystick;
    private readonly TubeUla? _tube;
    private readonly TurboBoard? _turbo;
    private readonly Master512Board? _master512;
    private readonly MemoryExtension _memoryExtension;
    private readonly byte[] _mos;
    private readonly SidewaysRoms _roms;
    private readonly Disks _disks;
    private readonly Winchester _winchester;
    private long _winchesterWakeTick = long.MaxValue;
    private readonly Econet _econet;
    private readonly Via6522 _via = new();
    private readonly Via6522? _userVia;
    private readonly UserPortPointer? _pointer;
    private long _pointerWakeTick = long.MaxValue;
    private readonly Adc7002? _adc;
    private long _adcWakeTick = long.MaxValue;
    private byte _fireInputs = Io.OpenInputs;
    private readonly Keyboard _keyboard = new();
    private readonly Audio _audio = new();
    private readonly Acia6850 _acia = new(TapeConstants.CpuClock, TapeConstants.ExternalAciaClock);
    private readonly Serial _serial;
    private readonly Tape _tape;
    private bool _tapeClockRequired;
    private byte _latch = 255;
    private byte _soundDataBus = byte.MaxValue;
    private int _keyboardColumn;
    private long _ticks, _nextFrame;
    private readonly int _cyclesPerFrame;
    private readonly Func<bool> _framePending;
    private bool _break;
    internal Cpu6502 Cpu { get; }
    // Ces lignes conservent les niveaux par défaut du bus BBC : RDY/DBE hauts,
    // SO/RESET inactifs ; SYNC n'a pas de récepteur sur cet assemblage.
    public CpuBusControlSignals ControlSignals =>
        CpuBusControlSignals.None;
    public long? ProcessorClockHz => BbcMicroModelConstants.CpuFrequencyHz;
    internal Video Video { get; }
    public int? VideoHeight => Video.OutputHeight;
    public EmulationVideoScanMode VideoScanMode => Video.ScanMode;
    public bool SupportsPointerCapture => _pointer is not null;
    public bool Irq => _interruptSources != BbcInterruptSources.None;
    public bool Nmi => _nmiSources != BbcNmiSources.None;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get => _econet.FrameTransmitted; set => _econet.FrameTransmitted = value; }
    public Action<int>? NetworkPoll { get; set; }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => _econet.Receive(frame, validFcs);
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) => _econet.SetLine(clockPresent, clearToSend, idle);
    public int FloppyDriveCount => StorageConstants.DriveCount;
    public int HardDiskDriveCount => StorageConstants.HardDiskCount;
    public void AttachFloppy(int index, IEmulationDiskImage? image) => _disks.Attach(index, image);
    public bool FloppyActive(int index) => _disks.Active(index);
    public bool FloppyMotor(int index) => _disks.Motor(index);
    public bool FloppyReading(int index) => _disks.Reading(index);
    public bool FloppyWriting(int index) => _disks.Writing(index);
    public long FloppySeekSteps(int index) => _disks.SeekSteps(index);
    public long FloppyReadBytes(int index) => _disks.ReadBytes(index);
    public long FloppyWrittenBytes(int index) => _disks.WrittenBytes(index);
    public void ConfigureFloppySpeed(int index, int percent) => _disks.SetSpeed(index, percent);
    public void AttachHardDisk(int unit, IEmulationDiskImage? image) => _winchester.Attach(unit, image);
    public bool HardDiskActive(int unit) => _winchester.Active(unit);
    public bool HardDiskMotor(int unit) => _winchester.Motor(unit);
    public bool HardDiskWriting(int unit) => _winchester.Writing(unit);
    public long HardDiskSeekCount(int unit) => _winchester.SeekCount(unit);
    public long HardDiskReadBlocks(int unit) => _winchester.ReadBlocks(unit);
    public long HardDiskWrittenBlocks(int unit) => _winchester.WrittenBlocks(unit);
    public void ConfigureHardDisk(int unit, int latencyMilliseconds, int speedPercent, int? writeLatencyMilliseconds = null) => _winchester.Configure(unit, latencyMilliseconds, speedPercent, writeLatencyMilliseconds);
    public IEmulatorTapeTransport TapeTransport => _tape;
    public void InsertTape(EmulationTapeSignal signal, bool writable = false) => _tape.Insert(signal, writable);
    public bool TapeHasChanges => _tape.HasChanges;
    public EmulationTapeSignal RecordedTape => _tape.RecordedSignal;
    public void MarkTapeSaved() => _tape.MarkSaved();
    public void RefreshTapeIndex(EmulationTapeSignal signal) => _tape.RefreshIndex(signal);
    public void ConfigureTape(EmulationTapeSettings settings) => _tape.Configure(settings);
    public void EjectTape() => _tape.Eject();

    internal BbcMicroMachine(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic, int memoryBytes = (int)BbcMicroModelConstants.SixteenKibibytes, ReadOnlySpan<byte> characters = default, bool diskInterface = false, IReadOnlyDictionary<int, byte[]>? optionRoms = null, bool wd1770 = false, bool winchesterInterface = false, bool econetInterface = false, int econetStation = 1, int econetCyclesPerByte = Mc6854Constants.DefaultCyclesPerByte, MemoryExtensionSettings? memoryExtension = null, SidewaysExpansionSettings? sidewaysExpansion = null, bool expandedIo = false, EmulationVideoStandard videoStandard = EmulationVideoStandard.Pal, int modelBPlusMemory = 0, bool master = false, bool compact = false, MasterCoprocessor coprocessor = MasterCoprocessor.None, ReadOnlySpan<byte> coprocessorRom = default, bool userPortPointer = false, bool? analogInterface = null)
    {
        if (mos.Length != BbcMicroFirmwareConstants.BankSize || basic.Length != BbcMicroFirmwareConstants.BankSize) throw new ArgumentException("MOS et BASIC doivent chacun contenir 16 384 octets.");
        if (memoryBytes != BbcMicroModelConstants.SixteenKibibytes && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        memoryExtension ??= new(MemoryExtensionConstants.None);
        if (memoryExtension.Enabled && memoryBytes != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentOutOfRangeException(nameof(memoryBytes));
        if (modelBPlusMemory is not (0 or Plus.BaseBytes or Plus.ExpandedBytes)) throw new ArgumentOutOfRangeException(nameof(modelBPlusMemory));
        _plusMemory = modelBPlusMemory == 0 ? null : new ModelBPlusMemory();
        _masterMemory = master ? new MasterMemory() : null;
        _masterClock = master && !compact ? new MasterClock((byte)econetStation, diskInterface ? (byte)9 : (byte)8, () => _ticks) : null;
        _compact = compact;
        _compactEeprom = compact ? new CompactEeprom() : null;
        if (_compactEeprom is not null)
        {
            var initial = _compactEeprom.Export();
            CompactNonvolatile.InitialConfiguration.CopyTo(initial);
            _compactEeprom.Import(initial);
        }
        _compactJoystick = compact ? new CompactJoystick() : null;
        if (coprocessor != MasterCoprocessor.None)
        {
            if (!master || compact) throw new ArgumentException(nameof(coprocessor));
            _tube = new TubeUla();
            if (coprocessor == MasterCoprocessor.Turbo) { _turbo = new TurboBoard(_tube, coprocessorRom); _tube.ResetParasite = _turbo.Reset; }
            else { _master512 = new Master512Board(_tube, coprocessorRom); _tube.ResetParasite = _master512.Reset; }
        }
        _ram = new byte[memoryBytes];
        _memoryExtension = new(memoryExtension);
        _deferredReadCycles = !master && modelBPlusMemory == 0 && !memoryExtension.Enabled
            && !econetInterface && coprocessor == MasterCoprocessor.None;
        _mos = mos.ToArray();
        _roms = new SidewaysRoms(basic, optionRoms, sidewaysExpansion, modelBPlusMemory, master, compact ? Master.CompactBasicBank : Master.BasicBank);
        _disks = new Disks(diskInterface, wd1770);
        _winchester = new Winchester(winchesterInterface, () => _ticks)
        {
            NextClockEventChanged = next => _winchesterWakeTick = next ?? long.MaxValue
        };
        _econet = new Econet(econetInterface, econetStation, econetCyclesPerByte);
        if (videoStandard is not (EmulationVideoStandard.Pal or EmulationVideoStandard.Ntsc)) throw new ArgumentOutOfRangeException(nameof(videoStandard));
        _cyclesPerFrame = videoStandard == EmulationVideoStandard.Ntsc ? BbcMicroModelConstants.NtscCyclesPerFrame : BbcMicroModelConstants.CyclesPerFrame;
        _nextFrame = _cyclesPerFrame;
        _framePending = () => _ticks < _nextFrame - 1;
        Video = new Video(_ram, characters, videoStandard == EmulationVideoStandard.Ntsc ? Constants.VideoConstants.NtscHeight : Constants.VideoConstants.Height, teletextHighBankOnly: _masterMemory is not null || _plusMemory is not null);
        Video.VSyncChanged = _via.SetCa1;
        if (_masterMemory is not null) Video.ReadMemory = address => _masterMemory.ReadVideo(address, _ram);
        else if (_plusMemory is not null) Video.ReadMemory = address => _plusMemory.ReadVideo(address, _ram);
        _serial = new Serial(_acia);
        _tape = new Tape(_serial)
        {
            ClockRequiredChanged = required => _tapeClockRequired = required
        };
        _via.ReadPortA = () => (_latch & 8) == 0 ? (byte)(_keyboard.Read(_via.OutputA) & (_masterClock?.ReadBus() ?? byte.MaxValue)) : _masterClock?.ReadBus() ?? byte.MaxValue;
        _userVia = expandedIo ? new Via6522() : null;
        _userVia?.SetPb6(true);
        if (userPortPointer)
        {
            if (_userVia is null) throw new ArgumentException(nameof(userPortPointer));
            // La souris Acorn du 512 et le connecteur Compact emploient PB3/PB4,
            // contrairement à l'AMX sur PB0/PB2. Le VIA reçoit les mêmes fronts physiques.
            _pointer = new UserPortPointer(compact || coprocessor == MasterCoprocessor.Master512, _userVia.SetCb1, _userVia.SetCb2)
            {
                NextSignalChanged = next => _pointerWakeTick = next ?? long.MaxValue
            };
            _userVia.ReadPortB = () => _pointer.PortB;
            _pointer.Pb6Changed = _userVia.SetPb6;
            _userVia.SetPb6((_pointer.PortB & 0x40) != 0);
        }
        else if (_compactJoystick is not null) _userVia!.ReadPortB = () => _compactJoystick.Port;
        _adc = (analogInterface ?? expandedIo) && !compact ? new Adc7002(_via.SetCb1) : null;
        if (_adc is not null) _adc.NextClockEventChanged = next => _adcWakeTick = next ?? long.MaxValue;
        if (_masterClock is not null)
        {
            _masterClock.NextClockEventChanged = next => _masterClockWakeTick = next ?? long.MaxValue;
            _masterClockWakeTick = _masterClock.NextClockEvent ?? long.MaxValue;
        }
        UpdateAnalogInputs(EmulationInputSnapshot.Empty.Controllers);
        _via.ReadPortB = () => _compactEeprom?.ReadPort ?? (_adc is null ? null : (byte?)_fireInputs) ?? Io.OpenInputs;
        // Les fournisseurs raccordés ci-dessus maintiennent PB6 haut : EEPROM sur PB4/5,
        // boutons analogiques sur PB4/5, sinon entrées ouvertes.
        _via.SetPb6(true);
        _via.WritePortB = WriteLatch;
        if (_compactEeprom is not null) _via.PortBPinsChanged = _compactEeprom.WritePort;
        _via.WritePortA = value => _masterClock?.Update(_latch, value);
        _via.PortAPinsChanged = value =>
        {
            _soundDataBus = value;
            _audio.SetBus(value, (_latch & Io.SoundWriteEnableMask) == 0);
        };
        Cpu = master ? new Cpu65C12(this, BbcMicroModelConstants.CpuFrequencyHz) : new Cpu6502(this);
        ConnectInterrupts();
        Reset(true);
    }
    public void Reset(bool cold)
    {
        CompleteViaBusCycle();
        if (cold)
        {
            Array.Clear(_ram);
            _via.Reset();
            _userVia?.Reset();
            _pointer?.SynchronizePins();
            _adc?.AdvanceTo(_ticks);
            _adc?.Reset();
            Video.Reset();
            _via.SetCa1(Video.VSync);
            _audio.Reset();
            _tape.ResetHardware();
            _roms.Reset();
            _latch = byte.MaxValue;
            _soundDataBus = byte.MaxValue;
            _audio.SetBus(_soundDataBus, writeEnabled: false);
        }
        _memoryExtension.Reset(cold);
        _plusMemory?.Reset(cold);
        _masterMemory?.Reset(cold);
        _tube?.Reset(); _turbo?.Reset(); _master512?.Reset();
        _disks.Reset();
        _winchester.Reset();
        _econet.Reset();
        Cpu.Reset();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot.Keys, snapshot.HostCharacters);
        UpdateAnalogInputs(snapshot.Controllers);
        _compactJoystick?.SetInput(snapshot.Controllers);
        _pointer?.SetInput(snapshot.Pointer, _ticks);
        if (_keyboard.BreakPressed && !_break) Reset(false);
        _break = _keyboard.BreakPressed;
    }
    /// <summary>Change le raccordement vidéo sans réinitialiser les registres, la RAM ou le programme exécuté.</summary>
    public void SetOption(string key, string value)
    {
        if (TryConfigure80186Execution(key, value)) return;
        if (TryConfigure6502Execution(key, value)) return;
        if (key != EmulatorConstants.VideoOutput
            || !EmulatorConstants.VideoOutputs.Contains(value, StringComparer.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(key));
        Video.Monochrome = value == EmulatorConstants.MonochromeOutput;
    }
    public byte[] RunFrame()
    {
        // Les commandes hôtes sont sérialisées entre les frames : le mode de chargement
        // ne change pas dans cette boucle. La lecture matérielle n'a aucun appel MOS à intercepter.
        if (_tape.Settings.Mode == EmulationTapePlaybackMode.Direct)
        {
            while (_ticks < _nextFrame) { if (!BbcTapeFunctions.TryDirectLoad(Cpu, this, _tape)) Cpu.Step(); }
        }
        else if (Cpu.UseDynarec)
        {
            Cpu.RunInstructionsWhile(_framePending);
            while (_ticks < _nextFrame) Cpu.Step();
        }
        else while (_ticks < _nextFrame) Cpu.Step();
        CompleteViaBusCycle();
        _nextFrame += _cyclesPerFrame;
        return Video.Render();
    }
    /// <summary>La carte remet ses échantillons au cœur ; le Common possède la sortie audio physique.</summary>
    public short[] DrainAudio() => _audio.DrainSamples();
    public void Tick()
    {
        CompleteViaBusCycle();
        _ticks++;
        _turbo?.RunHostCycle();
        _master512?.RunHostCycle();
        if ((_ticks & 127) == 0) NetworkPoll?.Invoke(128);
        _audio.Tick();
        if (_tapeClockRequired) _tape.Tick();
        else _serial.Tick();
        if (_ticks >= _adcWakeTick) _adc!.AdvanceTo(_ticks);
        if (_ticks >= _masterClockWakeTick) _masterClock!.AdvanceTo(_ticks);
        if (_ticks >= _pointerWakeTick) _pointer!.AdvanceTo(_ticks);
        _disks.Tick();
        if (_ticks >= _winchesterWakeTick) _winchesterWakeTick = _winchester.AdvanceTo(_ticks);
        _econet.Tick();
        Video.Tick();
        ClockVia();
        if ((_ticks & Io.ViaPhaseMask) == Io.ViaTrailingPhase)
        {
            if ((_latch & 8) != 0) _keyboardColumn = (_keyboardColumn + 1) & 15;
            else _keyboardColumn = _via.OutputA & 15;
            _via.SetKeyboardLine(_keyboard.ColumnPressed(_keyboardColumn));
        }
    }
    private byte ReadBus(ushort address)
    {
        if (_masterMemory is not null)
        {
            if (address < Master.RamEnd || _masterMemory.Private(address)) return _masterMemory.Read(address, Cpu.InstructionAddress, _ram);
            if (_masterMemory.TestRom(address)) return _mos[address & (Master.BankBytes - 1)];
            if (TryReadMasterBus(address, out var masterValue)) return masterValue;
        }
        if (address < MemoryExtensionConstants.RamEnd) return _plusMemory?.Read(address, Cpu.InstructionAddress, _ram) ?? _memoryExtension.Read(address, _ram);
        if (_plusMemory?.PrivateSelected(address) == true) return _plusMemory.ReadPrivate(address);
        if (address < 0xc000) return _roms.Read(address);
        if (address < 0xfc00 || address >= 0xff00) return _mos[address & 0x3fff];
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) return _winchester.Read(address);
        if (address < 0xfe00) return 255;
        if (address < 0xfe08) return (address & 1) != 0 ? Video.ReadRegister() : (byte)0;
        if (address < 0xfe10) return _acia.Read((address & 1) != 0);
        if (address < 0xfe18) return _tape.ReadUla();
        if (address < 0xfe20) return _econet.ReadStation();
        if (address < 0xfe28) { _econet.EnableNmi(); return 0xfe; }
        if (address is >= 0xfe40 and < 0xfe60) return _via.Read(address & 15);
        if (address is >= Io.UserViaStart and < Io.UserViaEnd) return _userVia?.Read(address & Io.UserViaRegisterMask) ?? Io.UnconnectedBus;
        if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            return _adc?.Read(address & Io.RegisterMask) ?? Io.UnconnectedBus;
        }
        if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) return _disks.Read(address);
        if (address is >= 0xfea0 and < 0xfec0) return _econet.Read(address);
        return 0xfe;
    }
    private void WriteBus(ushort address, byte value)
    {
        if (_masterMemory is not null)
        {
            if (address < Master.RamEnd || _masterMemory.Private(address)) { _masterMemory.Write(address, Cpu.InstructionAddress, value, _ram); return; }
            if (TryWriteMasterBus(address, value)) return;
        }
        if (address < MemoryExtensionConstants.RamEnd)
        {
            if (_plusMemory is not null) _plusMemory.Write(address, Cpu.InstructionAddress, value, _ram);
            else _memoryExtension.Write(address, value, _ram);
            return;
        }
        if (_plusMemory?.PrivateSelected(address) == true) { _plusMemory.WritePrivate(address, value); return; }
        if (address < MemoryExtensionConstants.RamEnd + BbcMicroFirmwareConstants.BankSize) { _roms.Write(address, value); return; }
        if (_memoryExtension.Control(address)) return;
        if (address is >= WinchesterDriveConstants.RegisterStart and < WinchesterDriveConstants.RegisterEnd) { _winchester.Write(address, value); return; }
        if (address is >= 0xfe00 and < 0xfe08)
        {
            if ((address & 1) == 0) Video.Select(value); else Video.WriteRegister(value);
        }
        else if (address is >= 0xfe08 and < 0xfe10) _acia.Write((address & 1) != 0, value);
        else if (address is >= 0xfe10 and < 0xfe18) _tape.WriteUla(value);
        else if (address is >= 0xfe18 and < 0xfe20) _econet.DisableNmi();
        else if (address is >= 0xfe20 and < 0xfe30) Video.WriteUla(address, value);
        else if (address is >= DiskConstants.RomSelectStart and < DiskConstants.RomSelectEnd)
        {
            if (_plusMemory is null || address < Plus.ControlEnd && (address & Plus.ShadowRegister) == Plus.RomRegister) _roms.Select(value);
            _plusMemory?.Select(address, value);
        }
        else if (address is >= 0xfe40 and < 0xfe60) _via.Write(address & 15, value);
        else if (address is >= Io.UserViaStart and < Io.UserViaEnd) _userVia?.Write(address & Io.UserViaRegisterMask, value);
        else if (address is >= Io.AdcStart and < Io.AdcEnd)
        {
            _adc?.AdvanceTo(_ticks);
            _adc?.Write(address & Io.RegisterMask, value);
        }
        else if (address is >= DiskConstants.ControllerStart and < DiskConstants.ControllerEnd) _disks.Write(address, value);
        else if (address is >= 0xfea0 and < 0xfec0) _econet.Write(address, value);
    }
    /// <summary>PB0–PB2 désignent la sortie du verrou ; PB3 fournit le niveau à mémoriser.</summary>
    private void WriteLatch(byte value)
    {
        _masterClock?.Address(value, _via.OutputA);
        var mask = 1 << (value & 7);
        _latch = (value & 8) != 0 ? (byte)(_latch | mask) : (byte)(_latch & ~mask);
        // IC32 sortie 0 : validation active basse du PSG sur le bus lent PA0–PA7.
        _audio.SetBus(_soundDataBus, (_latch & Io.SoundWriteEnableMask) == 0);
        _masterClock?.Update(_latch, _via.OutputA);
        Video.ScreenWrap = ((_latch >> 4) & 3) switch { 0 => 0x4000, 1 => 0x6000, 2 => 0x3000, _ => 0x5800 };
    }
    private void UpdateAnalogInputs(IReadOnlyList<EmulationControllerState> controllers)
    {
        _fireInputs = Io.OpenInputs;
        if (_adc is null) return;
        _adc.AdvanceTo(_ticks);
        var fireMask = 1u << EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        for (var index = 0; index < Io.ControllerCount; index++)
        {
            var controller = index < controllers.Count ? controllers[index] : EmulationControllerState.Empty;
            _adc.SetChannel(index * Io.AxesPerController, (ushort)(short.MaxValue - controller.LeftX));
            _adc.SetChannel(index * Io.AxesPerController + 1, (ushort)(short.MaxValue - controller.LeftY));
            if ((controller.Buttons & fireMask) != 0) _fireInputs &= (byte)~(Io.FirstFireLine << index);
        }
    }
}
```


## Raccordement des lectures natives

Le BBC de base fournit les pages RAM et MOS stables. La fenêtre d'E/S et les banques sideways restent sur les accès précis ; les cartes Master/B+, extensions RAM et configurations Econet/coprocesseur ne déclarent pas cette capacité.

Après chaque tick différé, `CompleteDirectReadCycle()` appelle `CompleteViaBusCycle()` : le front VIA reste après l'échantillonnage IRQ du CPU, dans le même ordre que `Read()`.

Le scheduler appelle `RunInstructionsWhile()` ; le traitement final termine l'instruction comme Step. Le contrat public RunWhile par cycle est conservé.

Validation : **32/32 états machine complets, vidéo et PCM identiques** à `Bbc.Micro.ModelA.Snapshot.Corrections.Before.json`. Les fichiers de scénario, ROM, état et capture existants sont réutilisés.


## Renouvellement de la référence — 19 décembre 2026

Ancienne référence `36107b1f9`, Elite, chauffe 10 s puis mesure 30 s : Debug interpréteur 48,994 FPS ; Debug dynarec 6,905 FPS ; DebugOptimized interpréteur 328,931 FPS ; DebugOptimized dynarec 44,351 FPS ; Release interpréteur 308,140 FPS ; Release dynarec 42,231 FPS.

La relance remplace les cellules du référentiel au fil des passages. Les défauts nouvellement rencontrés seront décrits ici avec des pistes, sans code de correction et sans modification de production.


### Référence renouvelée du worktree courant

| Configuration | Interpréteur (FPS) | Dynarec (FPS) |
|---|---:|---:|
| Debug | 53,299 | 16,206 |
| DebugOptimized | 318,795 | 73,374 |
| Release | 304,410 | 59,704 |

Même état Elite et même empreinte vidéo initiale que la référence précédente. Les mesures utilisent 10 secondes de chauffe et 30 secondes réelles, avec une charge hôte non maîtrisée. Aucun défaut fonctionnel nouveau constaté sur le premier passage.


Constat de performance Debug : le dynarec actif reste environ 3,29 fois plus lent que l'interpréteur sur cette scène. Pistes à examiner après la campagne : écritures RAM et pile encore traitées par phases, regroupement des instructions entre événements observables et synchronisations d'état restantes. Ce sont des pistes, pas des corrections validées. Aucun nouveau défaut fonctionnel n'est établi par ce seul écart de FPS.


Constat DebugOptimized : 318,795 FPS interpréteur contre 73,374 FPS dynarec actif, soit environ 4,34 fois moins. Le relevé compte 62 409 retraits de bindings en 30 secondes ; ce volume motive une piste sur la pression de l'arène et les recompilations, en plus des callbacks déjà identifiés. Le nombre de retraits ne prouve pas à lui seul leur coût ; aucun profilage supplémentaire ni correction n'est engagé pendant cette relance.


Constat Release : 59,704 FPS dynarec actif contre 304,410 FPS interpréteur ; 50 335 retraits de bindings. Release dynarec est aussi inférieur au passage DebugOptimized (73,374 FPS). Pistes : variation de charge hôte, placement/code généré ou différences de configuration ; cette série unique ne permet pas de trancher. Les résultats restent publiés tels que mesurés. Aucun plantage ni échec d'acquisition pendant les six passages.

Builds conservés : `Reference/{Debug,DebugOptimized,Release}/Current/` du dossier BBC Micro Model A. État de départ et empreinte vidéo initiale identiques dans les six JSON de référence. Les anciennes références chiffrées restent consignées ci-dessus.
