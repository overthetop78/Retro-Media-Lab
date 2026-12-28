# 32X — FPS et temps d’exécution

[Référentiel Sega · ThirtyTwoX](../../Tests.Machines.FPS.Reference.md#thirtytwox) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Space Harrier 32X (Europe)**, montage ThirtyTwoX PAL et manette trois boutons. Stage 1, score 1210, personnage en vol. Cartouche originale `G:/Retro/Consoles/SEGA/32X/Space Harrier (32X) (E) [!].32x`, trois BIOS AppData `32X_G_BIOS.BIN`, `32X_M_BIOS.BIN`, `32X_S_BIOS.BIN` contrôlés selon le manifeste. Contexte `References/Input.32X.SpaceHarrier.Reference.state` (2606F9603EF7842D04D867F0BA08E1D7EF65B97F8B0399B1F1704AA9842C3257). M68000, Z80 et deux SH7095 sélectionnés selon le mode. [Capture](../../../../../artifacts/Tests_Machines/Sega/32X/ScreenShots/ThirtyTwoX.SpaceHarrier.Scene.bmp).

Les données de la 32X proviennent des campagnes historiques. Les trois BIOS manquaient lors de la campagne 6.3.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | aace0b6f89 | [21.880](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [17.820](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — | — | [191.250](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [98.470](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Référence | 36107b1f9 + worktree | 9.260 | 1.255 | 97.735 | 7.497 | 88.472 | 7.238 |
| Astra 6.3 · BIOS 32X manquants | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](ThirtyTwoX.Surcouts.md) · Chips `BD588AA05903` · 250 trames interprétées et 33 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 120,364 | 910,242 |
| Processus | Tous les threads | Debug · ms CPU/trame | 120,562 | 901,515 |
| Carte → 68000 | `SegaBoard.m68k_run` | Pile · ms/trame | ≈ 100,263 (83,30 %) | ≈ 825,499 (90,69 %) |
| Synchronisation 32X | `Mega32X.Synchronize` | Pile · ms/trame | ≈ 96,941 (80,54 %) | ≈ 801,013 (88,00 %) |
| SH‑2 | `Sh7095.Execute` | Pile · ms/trame | ≈ 96,881 (80,49 %) | ≈ 800,922 (87,99 %) |
| Dynarec commun | `ExecutionEngine.RunNative` | Fonction seule · ms/trame | — | ≈ 397,139 (43,63 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 4,417 (3,67 %) | ≈ 4,369 (0,48 %) |
| Carte Sega | `SegaBoard.Compose32XLine` | Fonction seule · ms/trame | ≈ 2,287 (1,90 %) | ≈ 2,458 (0,27 %) |
| Vdp32X | `Vdp32X.RenderLine` | Fonction seule · ms/trame | ≈ 0,313 (0,26 %) | ≈ 0,364 (0,04 %) |
| Z80 et PWM du 315-5818 | Temps individuel non isolé | — | — | — |
