# Mega-CD I — corrections et pistes

## Scenario Final Fight CD

Contexte existant Input.McdI.FinalFight.Reference, scene de combat Guy face a Bred au debut de la rue. BIOS original eu_mcd1_9210.bin controle par SHA du manifeste et lu directement via FirmwarePaths ; CD CUE original G:/Retro en lecture seule. Montage et options du manifeste catalogue MegaCd. Recapture integrale obligatoire avant une trame initiale commune. Selection native M68000 principal, M68000 secondaire et Z80 par API, compteurs distincts. Chauffe 10 s puis mesure 30 s ; finally ferme le coeur, le lecteur et les frontends possedes.

La declaration flottante du frontend M68000 corrigee pour MegaDrive est incluse ; aucun changement de timing ou de transfert CD dans ce banc.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 35,924 | 7,509 |
| DebugOptimized | 580,728 | 48,830 |
| Release | 306,162 | 45,435 |

## Configuration historique sans revision

Prepare echoue avant toute execution : configuration.megaCdRevision est absente du manifeste ancien. Le catalogue courant exige une reference de carte explicite ; ce rejet ne justifie aucune migration ni valeur generique dans le produit. Pour ce nouveau scenario de mesure, choix explicite de la carte 837-8015, MCE1 / LC8951 deja definie au catalogue. Ce choix du banc ne pretend pas identifier la carte historique ayant produit l ancien contexte ni deduire une carte du seul BIOS.

Fichier `artifacts/Tests_Machines/Sega/MegaCd/Benchmarks/MegaCd.Fps.Reference.cs`.
Avant :
```csharp
var options = new Dictionary<string, string>(settings.Options ?? new Dictionary<string, string>()) { ["segaemu_frameskip"] = "disabled" };
```
Apres :
```csharp
var options = new Dictionary<string, string>(settings.Options ?? new Dictionary<string, string>())
{
    ["segaemu_frameskip"] = "disabled",
    ["configuration.megaCdRevision"] = "mega-cd-837-8015-mce1"
};
```
Le contexte doit toujours etre recapture integralement a l identique. Aucune modification du manifeste original ni du coeur.

Six passages termines sans erreur : recapture, medias et empreintes initiales CPU/video communs ; empreintes des trois DLL conservees verifiees. Zero entree native en interpreteur et activite des trois CPU en dynarec. Video initiale 71FFC323A6B56830DE2B3146B33B34BC9988C08E2A4585F796C0C6B02BFAF553, CPU combines 35AD4CCA89253790F24E98B29CDAAE2A43DA46A02EA112E7033BDC90DA42AA58. Le hash MediaSha256 couvre le descripteur CUE, pas le contenu complet des BIN.

Pistes : les deux frontends M68000 traduisent un corps par entree ; helpers de bus, synchronisations et retours au moteur commun a profiler avant toute optimisation. En Release, 25 082 748 entrees secondaires et 16 416 218 principales pour 1 364 trames. Ce ne sont pas des nombres de callbacks. Le Z80 est egalement actif. Aucune correction de transfert CD ni de MCE justifiee par ces mesures.

Limites : charge hote non maitrisee, chauffe et mesure en secondes reelles ; progres invites differents et scene susceptible de changer. L ecart DebugOptimized/Release interpreteur reste un constat non explique, pas une preuve de cout causal ni de regression materielle. Pas de validation exhaustive de la trajectoire native a partir des seules empreintes initiales. Builds et contexte conserves.


## Correction faite : pourquoi SubCycles se référence-t-il lui-même ?

Les deux déclarations ci-dessous sont présentes dans les sources de HEAD avant cette correction. Elles appartiennent à la même classe partielle Scd : l'une se référence elle-même et l'autre est le port réel du CPU secondaire. La correction conserve une seule propriété publique, reliée à ce CPU. Aucune compilation ou exécution effectuée pour cette correction source.

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs`.

Code supprimé :

```csharp
public int SubCycles { get => SubCycles; set => SubCycles = value; }
```

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cpu.Ports.cs`.

Avant :

```csharp
private int SubCycles { get => _cpu.Cycles; set => _cpu.Cycles = value; }
```

Après :

```csharp
public int SubCycles { get => _cpu.Cycles; set => _cpu.Cycles = value; }
```
