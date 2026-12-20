# Mega-CD II — corrections et pistes

## Scenario Final Fight CD

Banc propre MegaCdII, disque Europe original G:/Retro, BIOS M2 V2.00 original AppData FE608A2A07676A23AB5FD5EEE2F53C9E2526D69A28AA16CCD85C0EC42E6933CB. Configuration et contexte Input.McdII.FinalFight.Reference deja disponibles sous MegaCd/References, conserves sans duplication ; montage explicite de la carte BE2200G02A01 MCE2/LC89515 du catalogue, ajoute au banc par configuration.megaCdRevision. Ce choix du nouveau scenario ne pretend pas identifier une carte historique a partir du seul BIOS. Contexte 68DA44A386C22AF2EDE7D35B5B3CF2041C9EB32D3A54D985D64E83FD40434826 recapture integralement avant mesure. Guy face a Bred au debut de la rue. Les trois CPU sont selectionnes selon le mode et leurs entrees natives comptees separement. Chauffe 10 s puis 30 s, finally.

Aucune modification de production specifique a MegaCdII pour preparer le banc. La correction M68000 documentee dans MegaDrive.Corrections.md est incluse.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 36,123 | 7,494 |
| DebugOptimized | 598,812 | 49,223 |
| Release | 301,769 | 44,692 |

Six passages termines sans erreur : recapture, medias et empreintes initiales CPU/video communs ; empreintes des trois DLL conservees verifiees. Zero entree native en interpreteur et activite des trois CPU en dynarec. Video B97DE0B49061EFF0D07F14101A53D12CC6AFCC9472B9EDC4D29AA623C78AE5F4 ; CPU combines 12123CD0CC062F78EA91B255214197AC79F8E70105E7F531D9CC478A8AAEA9BE. Le hash MediaSha256 couvre le CUE, pas tous les BIN.

Pistes : granularite M68000 par corps, helpers de bus et synchronisations ; profilage cible avant toute optimisation. En Release, 24 629 914 entrees secondaires et 16 142 633 principales pour 1 341 trames. Ce ne sont pas des nombres de callbacks. Aucune erreur observee ne justifie de modifier le MCE, le CDC ou le lecteur.

Limites : charge hote non maitrisee ; durees reelles identiques produisant des progres invites differents. Ecart DebugOptimized/Release interpreteur non attribue causalement. L identite du point de depart ne valide pas toute la trajectoire native ni une charge identique pendant 30 s. Aucune optimisation appliquee et builds conserves.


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
