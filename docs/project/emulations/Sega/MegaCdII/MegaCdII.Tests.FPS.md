# Mega-CD II — FPS et temps d’exécution

[Référentiel Sega · MegaCdII](../../Tests.Machines.FPS.Reference.md#megacdii) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Final Fight CD (Europe)**, Mega-CD II PAL, carte BE2200G02A01 avec MCE2 / LC89515, manette trois boutons. Guy face à Bred dans la première rue. Disque original `G:/Retro/Consoles/SEGA/Mega CD/Final Fight CD (Europe)/Final Fight CD (Europe).cue`, BIOS AppData `Mega CD - M2 V2.00.bin` (FE608A2A07676A23AB5FD5EEE2F53C9E2526D69A28AA16CCD85C0EC42E6933CB). Contexte existant `artifacts/Tests_Machines/Sega/MegaCd/References/Input.McdII.FinalFight.Reference.state` (68DA44A386C22AF2EDE7D35B5B3CF2041C9EB32D3A54D985D64E83FD40434826). M68000 principal, secondaire et Z80 sélectionnés selon le mode. [Capture](../../../../../artifacts/Tests_Machines/Sega/MegaCdII/ScreenShots/MegaCdII.FinalFight.Scene.bmp).

Final Fight CD tourne à **×1**. Sur 6 000 trames rejouées, `LongPages` → `LongIndices` donne **+3,28 %** en dynarec. Il reste derrière l’interpréteur sur ce rejeu.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Final Fight CD | ae54dc7f9c | [39.132](../../../../../artifacts/Tests_Machines/Sega/MegaCd/Results/Input.McdII.FinalFight.Current.Debug.Interpreter.json) | [49.618](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [308.329](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [267.760](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 36.123 | 7.494 | 598.812 | 49.223 | 301.769 | 44.692 |
| Astra 6.3 · Bus · 300 trames | 40bec9730f + worktree | — | — | — | — | 361.508 | 120.256 |
| Astra 6.3 · Bus · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 485.596 | 121.382 |
| Astra 6.3 · Advance · 300 trames | 40bec9730f + worktree | — | — | — | — | 469.854 | 135.233 |
| Astra 6.3 · Advance · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 516.509 | 133.311 |
| Astra 6.3 · Banked · 300 trames | 40bec9730f + worktree | — | — | — | — | 357.109 | 262.808 |
| Astra 6.3 · Banked · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 496.398 | 296.330 |
| Astra 6.3 · Limits · 300 trames | 40bec9730f + worktree | — | — | — | — | 383.074 | 369.321 |
| Astra 6.3 · Limits · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 447.410 | 381.246 |
| Astra 6.3 · PageRead · 300 trames | 40bec9730f + worktree | — | — | — | — | 362.223 | 413.821 |
| Astra 6.3 · PageRead · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 444.087 | 496.294 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 349.109 | 418.132 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 514.031 | 475.704 |
| Astra 6.3 · Indices2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 361.703 |
| Astra 6.3 · Indices2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 444.266 |
| Astra 6.3 · PageRead2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 387.550 |
| Astra 6.3 · PageRead2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 449.934 |
| Astra 6.3 · LongPages · 6000 trames | 40bec9730f + worktree | — | — | — | — | — | 487.820 |
| Astra 6.3 · LongPages · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | — | 524.877 |
| Astra 6.3 · LongIndices · 6000 trames | 40bec9730f + worktree | — | — | — | — | 538.024 | 521.709 |
| Astra 6.3 · LongIndices · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 596.938 | 542.088 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](MegaCdII.Surcouts.md) · Chips `8257D26FA855` · 951 trames interprétées et 198 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | LongIndices · 6000 trames | Release · ms/trame | 1,8587 | 1,9168 |
| **Machine entière** | LongIndices · rejeu 6000 trames | Release · ms/trame | 1,6752 | 1,8447 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 31,573 | 151,520 |
| Processus | Tous les threads | Debug · ms CPU/trame | 32,137 | 156,408 |
| Carte → 68000 | `SegaBoard.m68k_run` | Pile · ms/trame | ≈ 7,549 (23,91 %) | — |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 16,607 (52,60 %) | — |
| VDP · arrière-plan | `Vdp.render_bg_m5` | Pile · ms/trame | ≈ 10,416 (32,99 %) | — |
| Carte → Mega‑CD | `SegaBoard.scd_update` | Pile · ms/trame | ≈ 13,210 (41,84 %) | ≈ 107,564 (70,99 %) |
| 68000 secondaire | `Scd.s68k_run` | Pile · ms/trame | — | ≈ 63,426 (41,86 %) |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 119,246 (78,70 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 5,023 (15,91 %) | ≈ 2,985 (1,97 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,234 (0,74 %) | — |
| Ym2612 | `Ym2612.YM2612Update` | Fonction seule · ms/trame | ≈ 0,224 (0,71 %) | ≈ 0,273 (0,18 %) |
| NativeMemoryKernel | `NativeMemoryKernel.Unmap` | Fonction seule · ms/trame | — | ≈ 0,364 (0,24 %) |
| Contrôleur CD et RF5C164 | Temps individuel non isolé | — | — | — |
