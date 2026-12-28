# Mega Drive — FPS et temps d’exécution

[Référentiel Sega · MegaDrive](../../Tests.Machines.FPS.Reference.md#megadrive) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Sonic The Hedgehog (USA, Europe)**, Mega Drive I VA4 PAL, M68000 et Z80, manette trois boutons au port 0. Cartouche originale `G:/Retro/Consoles/SEGA/Mega Drive - Genesis/Sonic The Hedgehog (USA, Europe).md` en lecture seule. Contexte `References/Input.MdI.Sonic.Pad3.Reference.state` du dossier machine. Green Hill Zone Act 1, TIME 0:02. Reprise exacte du contexte, puis une trame commune en interpréteur pour publier l’image initiale avant la sélection des moteurs M68000/Z80. [Capture de la scène](../../../../../artifacts/Tests_Machines/Sega/MegaDrive/ScreenShots/MegaDrive.Sonic.Scene.bmp).

Le relevé historique à plus de 2 700 FPS concerne Woody Pop avec le convertisseur 8 bits. Les essais 6.3 portent sur Sonic. Le rejeu conserve le code déjà compilé.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Woody Pop · Converter I · Paddle | ae54dc7f9c | [218.883](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [308.396](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [2710.530](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [2316.622](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Ancien · Sonic · manette 3 boutons | ae54dc7f9c | [48.510](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [60.216](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [397.239](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [387.003](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 42.624 | 12.048 | 350.051 | 87.132 | 361.396 | 79.956 |
| Astra 6.3 · BusR7 · 300 trames | 40bec9730f + worktree | — | — | — | — | 445.186 | 475.542 |
| Astra 6.3 · BusR7 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 723.869 | 503.395 |
| Astra 6.3 · Advance · 300 trames | 40bec9730f + worktree | — | — | — | — | 504.999 | 553.858 |
| Astra 6.3 · Advance · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 723.226 | 578.002 |
| Astra 6.3 · Banked · 300 trames | 40bec9730f + worktree | — | — | — | — | 430.797 | 530.479 |
| Astra 6.3 · Banked · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 775.718 | 576.663 |
| Astra 6.3 · Units · 300 trames | 40bec9730f + worktree | — | — | — | — | 485.035 | 530.216 |
| Astra 6.3 · Units · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 838.853 | 709.403 |
| Astra 6.3 · PageRead · 300 trames | 40bec9730f + worktree | — | — | — | — | 422.521 | 577.042 |
| Astra 6.3 · PageRead · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 806.799 | 894.087 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 634.339 | 798.248 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 630.557 | 862.469 |
| Astra 6.3 · Indices2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 724.657 |
| Astra 6.3 · Indices2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 826.445 |
| Astra 6.3 · PageRead2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 710.649 |
| Astra 6.3 · PageRead2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 757.150 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

Pour `Units`, la colonne Interpréteur reprend le même témoin. La colonne Dynarec donne le temps de toute la machine avec la sélection indiquée. Elle ne permet pas de soustraire directement le coût d’une puce.

[Profil Debug historique](MegaDrive.Surcouts.md) · Chips `8257D26FA855` · 1243 trames interprétées et 331 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | Indices · 300 trames | Release · ms/trame | 1,5764 | 1,2527 |
| **Machine entière** | Indices · rejeu 300 trames | Release · ms/trame | 1,5859 | 1,1595 |
| Machine entière | 68000 principal seul en dynarec | Units · rejeu · ms/trame | 1,192 | 1,207 |
| Machine entière | Z80 seul en dynarec | Units · rejeu · ms/trame | 1,192 | 1,166 |
| Machine entière | Tous les processeurs en dynarec | Units · rejeu · ms/trame | 1,192 | 1,410 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 24,147 | 90,888 |
| Processus | Tous les threads | Debug · ms CPU/trame | 24,437 | 92,051 |
| Carte → Z80 | `SegaBoard.z80_run` | Pile · ms/trame | — | ≈ 34,110 (37,53 %) |
| Carte → 68000 | `SegaBoard.m68k_run` | Pile · ms/trame | ≈ 7,705 (31,91 %) | ≈ 46,162 (50,79 %) |
| Z80 | `CpuZ80.RunNative` | Pile · ms/trame | — | ≈ 34,110 (37,53 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 14,558 (60,29 %) | — |
| VDP · arrière-plan | `Vdp.render_bg_m5` | Pile · ms/trame | ≈ 9,326 (38,62 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 4,303 (17,82 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 67,621 (74,40 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 4,994 (20,68 %) | ≈ 3,336 (3,67 %) |
| Ym2612 | `Ym2612.chan_calc` | Fonction seule · ms/trame | ≈ 0,254 (1,05 %) | ≈ 0,164 (0,18 %) |
| PSG intégré | Temps individuel non isolé | — | — | — |
