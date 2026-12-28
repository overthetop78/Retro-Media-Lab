# Master System II — FPS et temps d’exécution

[Référentiel Sega · MasterSystemII](../../Tests.Machines.FPS.Reference.md#mastersystemii) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Space Harrier (Europe)**, Master System II Z80, VDP 8 bits, PAL et manette au port 0. BIOS original `SMS BIOS + Alex Kidd in Miracle World.sms` lu dans AppData. Cartouche `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Europe).sms` en lecture seule. Configuration et contexte `References/Input.SmsII.AlexKidd.SpaceHarrier.Reference.json` et `.state` du dossier machine. Personnage et ennemis sur le terrain de la première zone. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../../../artifacts/Tests_Machines/Sega/MasterSystemII/ScreenShots/MasterSystemII.SpaceHarrier.Scene.bmp).

Sur deux passages de 24 000 trames par version, les retours locaux du Z80 donnent **−0,47 %** en dynarec. Aucun gain global mesurable sur cette scène.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Alex Kidd intégré | ae54dc7f9c | — | [307.491](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | — | — |
| Ancien · Space Harrier · Control Stick | ae54dc7f9c | — | — | — | — | [4268.579](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — |
| Ancien · Woody Pop · Paddle | ae54dc7f9c | — | — | — | — | — | [3659.733](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Ancien · Space Harrier · manette | ae54dc7f9c | [215.119](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [286.232](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [2490.145](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [2936.543](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 213.776 | 32.458 | 3658.398 | 242.885 | 3840.102 | 241.621 |
| Astra 6.3 · Registers · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 3176.73 | 1207.36 |
| Astra 6.3 · Regions · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 2779.629 | 1566.586 |
| Astra 6.3 · Fetch · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 3318.178 | 1846.920 |
| Astra 6.3 · PageRead · 1200 trames | 40bec9730f + worktree | — | — | — | — | 3470.878 | 1718.405 |
| Astra 6.3 · LongBefore · 24000 trames | 40bec9730f + worktree | — | — | — | — | — | 2457.876 |
| Astra 6.3 · LongPages · 24000 trames | 40bec9730f + worktree | — | — | — | — | 4068.384 | 2566.911 |
| Astra 6.3 · Branches · témoin · 24 000 trames (2 passages dynarec cumulés) | 40bec9730f + worktree | — | — | — | — | — | 2578.332 |
| Astra 6.3 · Branches · 24000 trames | 40bec9730f + worktree | — | — | — | — | 4073.672 | 2566.260 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](MasterSystemII.Surcouts.md) · Chips `A3E76E661DE9` · 5739 trames interprétées et 864 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | Branches · 24000 trames | Release · ms/trame | 0,2455 | 0,3897 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 5,228 | 34,728 |
| Processus | Tous les threads | Debug · ms CPU/trame | 5,306 | 35,464 |
| Carte → Z80 | `SegaBoard.z80_run` | Pile · ms/trame | ≈ 1,910 (36,54 %) | ≈ 34,579 (99,57 %) |
| Z80 | `CpuZ80.RunNative` | Pile · ms/trame | — | ≈ 34,579 (99,57 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 3,192 (61,05 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 2,730 (52,21 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 28,883 (83,17 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 4,983 (14,35 %) |
| Fenêtre du bus Z80 | `ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion` | Pile · ms/trame | — | ≈ 8,046 (23,17 %) |
| VDP | `Vdp.remap_line_32` | Fonction seule · ms/trame | ≈ 1,909 (36,52 %) | ≈ 0,024 (0,07 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,431 (8,24 %) | — |
| Service du bus | `CallbackBridge.Execute` | Fonction seule · ms/trame | — | ≈ 0,017 (0,05 %) |
| ExecutionClock | `ExecutionClock.AfterCallback` | Fonction seule · ms/trame | — | ≈ 0,007 (0,02 %) |
| PSG intégré | Temps individuel non isolé | — | — | — |
