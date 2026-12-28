# Mega Drive II — FPS et temps d’exécution

[Référentiel Sega · MegaDriveII](../../Tests.Machines.FPS.Reference.md#megadriveii) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Comix Zone (Europe)**, Mega Drive II PAL, manette six boutons. Combat de la première page contre Strigil, trois objets en inventaire. Cartouche `G:/Retro/Consoles/SEGA/Mega Drive - Genesis/Comix Zone (Europe) (En,Fr,De,Es).md`, BIOS TMSS `bios_MD.bin` original AppData (SHA-256 C2CBF9C5194FF2EB13EBFF8687222E28F16747DC6F08DB1B60134CF3EAE7957D). Contexte `References/Input.MdII.Comix.Pad6.Reference.state` (C2424359D88439E2F8AAE4B2D6DE4E7A1BE962623EC25EFEE92DEF1527284C65). [Capture](../../../../../artifacts/Tests_Machines/Sega/MegaDriveII/ScreenShots/MegaDriveII.ComixZone.Scene.bmp).

Sur 6 000 trames rejouées, `LongPages` → `LongIndices` donne **+2,71 %** en dynarec. Les passages courts présentent une dispersion plus forte.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Comix Zone · manette 6 boutons | ae54dc7f9c | [39.814](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [44.836](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [338.983](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [310.449](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 39.977 | 11.717 | 692.326 | 82.253 | 321.592 | 75.110 |
| Astra 6.3 · Bus · 300 trames | 40bec9730f + worktree | — | — | — | — | 689.365 | 380.745 |
| Astra 6.3 · Bus · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 699.060 | 477.185 |
| Astra 6.3 · Advance · 300 trames | 40bec9730f + worktree | — | — | — | — | 590.821 | 344.893 |
| Astra 6.3 · Advance · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 633.265 | 501.529 |
| Astra 6.3 · Banked · 300 trames | 40bec9730f + worktree | — | — | — | — | 597.911 | 446.665 |
| Astra 6.3 · Banked · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 691.545 | 491.666 |
| Astra 6.3 · PageRead · 300 trames | 40bec9730f + worktree | — | — | — | — | 668.577 | 592.848 |
| Astra 6.3 · PageRead · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 632.166 | 710.184 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 404.114 | 481.789 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 611.943 | 616.538 |
| Astra 6.3 · Indices2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 491.065 |
| Astra 6.3 · Indices2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 647.545 |
| Astra 6.3 · PageRead2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 515.714 |
| Astra 6.3 · PageRead2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 626.519 |
| Astra 6.3 · LongPages · 6000 trames | 40bec9730f + worktree | — | — | — | — | — | 696.837 |
| Astra 6.3 · LongPages · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | — | 739.580 |
| Astra 6.3 · LongIndices · 6000 trames | 40bec9730f + worktree | — | — | — | — | 843.900 | 714.866 |
| Astra 6.3 · LongIndices · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 882.092 | 759.646 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](MegaDriveII.Surcouts.md) · Chips `8257D26FA855` · 1100 trames interprétées et 308 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | LongIndices · 6000 trames | Release · ms/trame | 1,1850 | 1,3989 |
| **Machine entière** | LongIndices · rejeu 6000 trames | Release · ms/trame | 1,1337 | 1,3164 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 27,281 | 97,474 |
| Processus | Tous les threads | Debug · ms CPU/trame | 27,997 | 100,446 |
| Carte → 68000 | `SegaBoard.m68k_run` | Pile · ms/trame | ≈ 7,980 (29,25 %) | ≈ 46,173 (47,37 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 17,072 (62,58 %) | — |
| VDP · arrière-plan | `Vdp.render_bg_m5` | Pile · ms/trame | ≈ 10,432 (38,24 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 3,986 (14,61 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 69,928 (71,74 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 5,353 (19,62 %) | ≈ 3,353 (3,44 %) |
| Ym2612 | `Ym2612.chan_calc` | Fonction seule · ms/trame | ≈ 0,303 (1,11 %) | ≈ 0,244 (0,25 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,213 (0,78 %) | — |
| PSG intégré | Temps individuel non isolé | — | — | — |
