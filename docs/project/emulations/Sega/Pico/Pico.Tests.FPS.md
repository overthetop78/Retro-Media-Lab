# Pico — FPS et temps d’exécution

[Référentiel Sega · Pico](../../Tests.Machines.FPS.Reference.md#pico) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Sonic The Hedgehog's Gameworld (Japan)**, Pico NTSC-J, M68000. Page 2, mini-jeu Eggman actif avec décompte et consigne de lever le bras. Cartouche originale `G:/Retro/Consoles/SEGA/PICO/Sonic The Hedgehog's Gameworld (Japan).md`, contexte `References/Input.Pico.Sonic.Stylus.Reference.state` (7B9C618B13F710E7122E847662A3D28A6EFAE48BFE29DE5B34FC09F4760AEF98). [Capture](../../../../../artifacts/Tests_Machines/Sega/Pico/ScreenShots/Pico.SonicGameworld.Scene.bmp).

Sur 6 000 trames, le dynarec passe devant l’interpréteur au premier passage de `LongIndices`. Il reste 1,19 % derrière au rejeu.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · 101-piki Wan-chan | aace0b6f89 | — | — | — | — | [818.830](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [944.200](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Ancien · Sonic Gameworld · stylet | ae54dc7f9c | [56.204](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [65.586](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [482.376](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [497.643](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 62.895 | 24.224 | 484.673 | 176.156 | 460.716 | 177.679 |
| Astra 6.3 · Bus · 300 trames | 40bec9730f + worktree | — | — | — | — | 419.401 | 808.402 |
| Astra 6.3 · Bus · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 775.091 | 933.921 |
| Astra 6.3 · Advance · 300 trames | 40bec9730f + worktree | — | — | — | — | 715.514 | 927.493 |
| Astra 6.3 · Advance · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 1221.716 | 1243.798 |
| Astra 6.3 · Banked · 300 trames | 40bec9730f + worktree | — | — | — | — | 401.471 | 948.826 |
| Astra 6.3 · Banked · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 1041.837 | 1269.688 |
| Astra 6.3 · PageRead · 300 trames | 40bec9730f + worktree | — | — | — | — | 368.234 | 617.381 |
| Astra 6.3 · PageRead · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 966.675 | 1091.315 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 502.352 | 1055.875 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 1221.275 | 1482.850 |
| Astra 6.3 · LongBefore · 6000 trames | 40bec9730f + worktree | — | — | — | — | — | 1497.240 |
| Astra 6.3 · LongBefore · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | — | 1665.752 |
| Astra 6.3 · LongPages · 6000 trames | 40bec9730f + worktree | — | — | — | — | 1341.071 | 1519.694 |
| Astra 6.3 · LongPages · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 1768.616 | 1574.848 |
| Astra 6.3 · LongIndices · 6000 trames | 40bec9730f + worktree | — | — | — | — | 1371.772 | 1564.623 |
| Astra 6.3 · LongIndices · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 1674.815 | 1654.968 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](Pico.Surcouts.md) · Chips `8257D26FA855` · 1705 trames interprétées et 643 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | LongIndices · 6000 trames | Release · ms/trame | 0,7290 | 0,6391 |
| **Machine entière** | LongIndices · rejeu 6000 trames | Release · ms/trame | 0,5971 | 0,6042 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 17,599 | 46,709 |
| Processus | Tous les threads | Debug · ms CPU/trame | 17,916 | 47,434 |
| Carte → 68000 | `SegaBoard.m68k_run` | Pile · ms/trame | ≈ 5,885 (33,44 %) | ≈ 39,521 (84,61 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 10,009 (56,87 %) | — |
| VDP · arrière-plan | `Vdp.render_bg_m5` | Pile · ms/trame | ≈ 4,729 (26,87 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 3,800 (21,59 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 30,183 (64,62 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 14,952 (32,01 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 2,841 (16,14 %) | ≈ 1,387 (2,97 %) |
| Ym2612 | `Ym2612.YM2612Update` | Fonction seule · ms/trame | ≈ 0,194 (1,10 %) | ≈ 0,187 (0,40 %) |
| 315-5641 | Temps individuel non isolé | — | — | — |
