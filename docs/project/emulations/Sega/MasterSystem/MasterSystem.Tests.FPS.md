# Master System — FPS et temps d’exécution

[Référentiel Sega · MasterSystem](../../Tests.Machines.FPS.Reference.md#mastersystem) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Space Harrier (Europe)**, Master System I Z80, VDP 8 bits, PAL et manette au port 0. BIOS original `SMS BIOS V2.4 + Hang On & Safari Hunt.sms` lu dans AppData. Cartouche `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Europe).sms` en lecture seule. Configuration et contexte `References/Input.SmsI.HangOnSafari.SpaceHarrier.Reference.json` et `.state` du dossier machine. Personnage et ennemis sur le terrain de la première zone. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../../../artifacts/Tests_Machines/Sega/MasterSystem/ScreenShots/MasterSystem.SpaceHarrier.Scene.bmp).

Sur deux passages de 24 000 trames par version, les retours locaux du Z80 donnent **+4,26 %** en dynarec. Les deux passages dépassent les deux témoins.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Sonic | aace0b6f89 | — | — | — | — | [4155.920](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — |
| Ancien · Sega Graphic Board | ae54dc7f9c | [216.416](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [294.175](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | — | [3691.924](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Ancien · Space Harrier · manette | ae54dc7f9c | [211.122](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [285.663](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [3874.700](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3146.504](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 184.061 | 31.167 | 3599.404 | 231.565 | 3644.591 | 229.752 |
| MAJ 2 | 973acc91b | 354.106 | 31.152 | 3865.884 | 213.988 | 4006.319 | 187.378 |
| MultiThread | 8c0115b814 | 429.441 | 53.689 | 4349.786 | 264.490 | 4163.117 | 264.162 |
| Sans blocs | 4d2393fa5 + worktree | 424.016 | 377.955 | 4203.490 | 1335.327 | 4206.172 | 1331.126 |
| Blocs 1 | 4d2393fa5 + worktree | 424.016 | 368.558 | 4203.490 | 1310.824 | 4206.172 | 1328.286 |
| Blocs 4 | 4d2393fa5 + worktree | 424.016 | 542.117 | 4203.490 | 1863.691 | 4206.172 | 1899.313 |
| Blocs 8 | 4d2393fa5 + worktree | 424.016 | 531.683 | 4203.490 | 1785.283 | 4206.172 | 1915.765 |
| Blocs 16 | 4d2393fa5 + worktree | 424.016 | 575.961 | 4203.490 | 1905.113 | 4206.172 | 1917.259 |
| Blocs 32 | 4d2393fa5 + worktree | 424.016 | 548.350 | 4203.490 | 1918.040 | 4206.172 | 1953.800 |
| Astra 6.3 · Registers · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 2647.87 | 1152.02 |
| Astra 6.3 · Regions · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 2479.267 | 1375.559 |
| Astra 6.3 · Fetch · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 2646.468 | 1673.226 |
| Astra 6.3 · PageRead · 1200 trames | 40bec9730f + worktree | — | — | — | — | 2651.647 | 1580.589 |
| Astra 6.3 · LongBefore · 24000 trames | 40bec9730f + worktree | — | — | — | — | — | 2324.188 |
| Astra 6.3 · LongPages · 24000 trames | 40bec9730f + worktree | — | — | — | — | 3718.811 | 2518.825 |
| Astra 6.3 · Branches · témoin · 24 000 trames (2 passages dynarec cumulés) | 40bec9730f + worktree | — | — | — | — | — | 2379.981 |
| Astra 6.3 · Branches · 24000 trames | 40bec9730f + worktree | — | — | — | — | 3672.644 | 2481.257 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](MasterSystem.Surcouts.md) · Chips `A3E76E661DE9` · 5624 trames interprétées et 837 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | Branches · 24000 trames | Release · ms/trame | 0,2723 | 0,4030 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 5,335 | 35,879 |
| Processus | Tous les threads | Debug · ms CPU/trame | 5,443 | 37,149 |
| Carte → Z80 | `SegaBoard.z80_run` | Pile · ms/trame | ≈ 1,952 (36,58 %) | ≈ 35,682 (99,45 %) |
| Z80 | `CpuZ80.RunNative` | Pile · ms/trame | — | ≈ 35,678 (99,44 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 3,260 (61,10 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 2,775 (52,02 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 29,654 (82,65 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 5,167 (14,40 %) |
| Fenêtre du bus Z80 | `ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion` | Pile · ms/trame | — | ≈ 8,363 (23,31 %) |
| VDP | `Vdp.remap_line_32` | Fonction seule · ms/trame | ≈ 1,911 (35,82 %) | ≈ 0,054 (0,15 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,449 (8,42 %) | — |
| PSG intégré | Temps individuel non isolé | — | — | — |
