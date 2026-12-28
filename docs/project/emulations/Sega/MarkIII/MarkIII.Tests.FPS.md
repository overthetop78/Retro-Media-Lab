# Mark III — FPS et temps d’exécution

[Référentiel Sega · MarkIII](../../Tests.Machines.FPS.Reference.md#markiii) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Space Harrier**, Mark III Z80, VDP 8 bits, NTSC-J et manette au port 0. Cartouche originale `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Japan, USA).sms` en lecture seule. Configuration et contexte `References/Input.MarkIII.SpaceHarrier.Reference.json` et `.state` du dossier machine. Personnage et ennemis sur le terrain de la première zone. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../../../artifacts/Tests_Machines/Sega/MarkIII/ScreenShots/MarkIII.SpaceHarrier.Scene.bmp).

Le rejeu recharge le même état en conservant le cache. Sur `PageRead`, le dynarec passe de 1 411,969 à 2 769,675 FPS entre les deux passages.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [220.645](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [300.110](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [4106.523](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3937.566](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 218.207 | 36.219 | 3711.657 | 278.188 | 3634.817 | 265.441 |
| Astra 6.3 · Registers · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 2900.01 | 1259.33 |
| Astra 6.3 · Sorties distinctes · 1 200 trames | 40bec9730f + worktree | 379.10 | 424.15 | — | — | 2213.79 | 1243.80 |
| Astra 6.3 · Sorties distinctes · rejeu 1 200 trames | 40bec9730f + worktree | 385.87 | 544.67 | — | — | 3380.28 | 1996.07 |
| Astra 6.3 · Exits · 1 200 trames | 40bec9730f + worktree | 379.23 | 446.33 | — | — | 2699.02 | 1329.94 |
| Astra 6.3 · Exits · rejeu 1 200 trames | 40bec9730f + worktree | 379.12 | 534.31 | — | — | 3556.09 | 2136.93 |
| Astra 6.3 · Regions · 1 200 trames | 40bec9730f + worktree | 359.724 | 462.796 | — | — | 2609.670 | 1687.479 |
| Astra 6.3 · Regions · rejeu 1 200 trames | 40bec9730f + worktree | 391.069 | 567.683 | — | — | 3316.965 | 2296.695 |
| Astra 6.3 · Fetch · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 3085.293 | 1486.099 |
| Astra 6.3 · Fetch · rejeu 1 200 trames | 40bec9730f + worktree | — | — | — | — | 3689.449 | 2628.782 |
| Astra 6.3 · Fetch · répétition · 1 200 trames | 40bec9730f + worktree | — | — | — | — | — | 2006.103 |
| Astra 6.3 · Fetch · répétition · rejeu 1 200 trames | 40bec9730f + worktree | — | — | — | — | — | 2637.430 |
| Astra 6.3 · PageRead · 1200 trames | 40bec9730f + worktree | — | — | — | — | 2836.361 | 1411.969 |
| Astra 6.3 · PageRead · rejeu 1200 trames | 40bec9730f + worktree | — | — | — | — | 3828.725 | 2769.675 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](MarkIII.Surcouts.md) · Chips `A3E76E661DE9` · 6125 trames interprétées et 973 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | PageRead · 1200 trames | Release · ms/trame | 0,3526 | 0,7082 |
| **Machine entière** | PageRead · rejeu 1200 trames | Release · ms/trame | 0,2612 | 0,3611 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 4,899 | 30,858 |
| Processus | Tous les threads | Debug · ms CPU/trame | 4,992 | 31,651 |
| Carte → Z80 | `SegaBoard.z80_run` | Pile · ms/trame | ≈ 1,665 (33,98 %) | ≈ 30,553 (99,01 %) |
| Z80 | `CpuZ80.RunNative` | Pile · ms/trame | — | ≈ 30,553 (99,01 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 3,124 (63,77 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 2,712 (55,37 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 25,486 (82,59 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 5,258 (17,04 %) |
| Fenêtre du bus Z80 | `ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion` | Pile · ms/trame | — | ≈ 7,502 (24,31 %) |
| VDP | `Vdp.remap_line_32` | Fonction seule · ms/trame | ≈ 1,855 (37,87 %) | ≈ 0,065 (0,21 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,341 (6,97 %) | — |
| SmsCartridge | `SmsCartridge.read_mapper_default` | Fonction seule · ms/trame | ≈ 0,048 (0,99 %) | — |
| Service du bus | `CallbackBridge.Execute` | Fonction seule · ms/trame | — | ≈ 0,049 (0,16 %) |
| PSG intégré | Temps individuel non isolé | — | — | — |
