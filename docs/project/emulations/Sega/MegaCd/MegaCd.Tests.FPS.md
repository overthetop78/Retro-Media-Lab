# Mega-CD — FPS et temps d’exécution

[Référentiel Sega · MegaCd](../../Tests.Machines.FPS.Reference.md#megacd) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Final Fight CD (Europe)**, Mega-CD I PAL, carte 837-8015 avec MCE1 / LC8951, manette trois boutons. Guy face à Bred dans la première rue. Disque `G:/Retro/Consoles/SEGA/Mega CD/Final Fight CD (Europe)/Final Fight CD (Europe).cue`, BIOS original AppData `eu_mcd1_9210.bin` (16735DF92FCC1D0FC6A1ECED244867E95281C5006340926082B74E363E073DC4). Contexte `References/Input.McdI.FinalFight.Reference.state` (1E00FB15614C01F9194B12E16C8384110ADAEF9ECECD22E5C363F4F947CB784A). M68000 principal, M68000 secondaire et Z80 sélectionnés selon le mode. [Capture](../../../../../artifacts/Tests_Machines/Sega/MegaCd/ScreenShots/MegaCd.FinalFight.Scene.bmp).

Final Fight CD tourne à **×1**. Le rejeu de `Advance` à `Banked` passe de 130,592 à 302,149 FPS en dynarec. Pour `Indices`, l’écart change de sens entre les deux comparaisons de 300 trames.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Batman Returns | aace0b6f89 | — | — | — | — | [681.120](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [678.280](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Ancien · Final Fight CD | ae54dc7f9c | [38.780](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [50.705](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [305.258](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [270.018](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 35.924 | 7.509 | 580.728 | 48.830 | 306.162 | 45.435 |
| Astra 6.3 · Bus · 300 trames | 40bec9730f + worktree | — | — | — | — | 299.846 | 126.014 |
| Astra 6.3 · Bus · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 463.654 | 119.914 |
| Astra 6.3 · Advance · 300 trames | 40bec9730f + worktree | — | — | — | — | 392.231 | 133.214 |
| Astra 6.3 · Advance · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 496.271 | 130.592 |
| Astra 6.3 · Banked · 300 trames | 40bec9730f + worktree | — | — | — | — | 313.542 | 265.076 |
| Astra 6.3 · Banked · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 465.041 | 302.149 |
| Astra 6.3 · Operands · 300 trames | 40bec9730f + worktree | — | — | — | — | 354.122 | 323.909 |
| Astra 6.3 · Operands · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 508.971 | 362.293 |
| Astra 6.3 · Clocks · 300 trames | 40bec9730f + worktree | — | — | — | — | 380.473 | 365.453 |
| Astra 6.3 · Clocks · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 473.253 | 390.008 |
| Astra 6.3 · Limits · 300 trames | 40bec9730f + worktree | — | — | — | — | 369.787 | 354.896 |
| Astra 6.3 · Limits · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 455.440 | 391.742 |
| Astra 6.3 · RegisterFile · 300 trames | 40bec9730f + worktree | — | — | — | — | 423.944 | 426.825 |
| Astra 6.3 · RegisterFile · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 511.551 | 425.450 |
| Astra 6.3 · Units · 300 trames | 40bec9730f + worktree | — | — | — | — | 526.689 | 437.103 |
| Astra 6.3 · Units · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 556.092 | 490.228 |
| Astra 6.3 · PageRead · 300 trames | 40bec9730f + worktree | — | — | — | — | 413.413 | 322.977 |
| Astra 6.3 · PageRead · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 524.174 | 525.283 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 396.028 | 414.269 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 469.945 | 457.101 |
| Astra 6.3 · Indices2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 431.579 |
| Astra 6.3 · Indices2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 442.757 |
| Astra 6.3 · PageRead2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 419.763 |
| Astra 6.3 · PageRead2 · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | — | 431.911 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

Pour `Units`, la colonne Interpréteur reprend le même témoin. La colonne Dynarec donne le temps de toute la machine avec la sélection indiquée. Elle ne permet pas de soustraire directement le coût d’une puce.

Les tranches de `Advance` incluent les appels de `Run` et la mise à jour des banques. Ces deux coûts sont déjà compris dans le total.

[Profil Debug historique](MegaCd.Surcouts.md) · Chips `8257D26FA855` · 971 trames interprétées et 193 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | Indices · 300 trames | Release · ms/trame | 2,5251 | 2,4139 |
| **Machine entière** | Indices · rejeu 300 trames | Release · ms/trame | 2,1279 | 2,1877 |
| Machine entière | 68000 principal seul en dynarec | Units · rejeu · ms/trame | 1,798 | 1,938 |
| Machine entière | 68000 secondaire seul en dynarec | Units · rejeu · ms/trame | 1,798 | 1,868 |
| Machine entière | Z80 seul en dynarec | Units · rejeu · ms/trame | 1,798 | 2,243 |
| Machine entière | Tous les processeurs en dynarec | Units · rejeu · ms/trame | 1,798 | 2,040 |
| 68000 principal | Tranches complètes | Advance · ms sur 300 trames | — | 573,79 |
| 68000 principal | Exécution dans `Run` | Advance · ms sur 300 trames | — | 311,07 |
| 68000 principal | Mise à jour des banques mémoire | Advance · ms sur 300 trames | — | 248,20 |
| 68000 secondaire | Tranches complètes | Advance · ms sur 300 trames | — | 1 416,66 |
| 68000 secondaire | Exécution dans `Run` | Advance · ms sur 300 trames | — | 340,50 |
| 68000 secondaire | Mise à jour des banques mémoire | Advance · ms sur 300 trames | — | 1 060,51 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 30,897 | 156,145 |
| Processus | Tous les threads | Debug · ms CPU/trame | 31,411 | 161,755 |
| Carte → 68000 | `SegaBoard.m68k_run` | Pile · ms/trame | ≈ 7,894 (25,55 %) | — |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 15,795 (51,12 %) | — |
| VDP · arrière-plan | `Vdp.render_bg_m5` | Pile · ms/trame | ≈ 9,810 (31,75 %) | — |
| Carte → Mega‑CD | `SegaBoard.scd_update` | Pile · ms/trame | ≈ 13,388 (43,33 %) | ≈ 109,629 (70,21 %) |
| 68000 secondaire | `Scd.s68k_run` | Pile · ms/trame | — | ≈ 63,504 (40,67 %) |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 121,575 (77,86 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 5,011 (16,22 %) | ≈ 3,248 (2,08 %) |
| Ym2612 | `Ym2612.YM2612Update` | Fonction seule · ms/trame | ≈ 0,241 (0,78 %) | ≈ 0,250 (0,16 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,226 (0,73 %) | — |
| NativeMemoryKernel | `NativeMemoryKernel.Unmap` | Fonction seule · ms/trame | — | ≈ 0,359 (0,23 %) |
| Contrôleur CD et RF5C164 | Temps individuel non isolé | — | — | — |
