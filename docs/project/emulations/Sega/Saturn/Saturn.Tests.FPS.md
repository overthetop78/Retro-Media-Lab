# Saturn — FPS et temps d’exécution

[Référentiel Sega · Saturn](../../Tests.Machines.FPS.Reference.md#saturn) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**NiGHTS Into Dreams PAL v1.001**, Saturn PAL, deux SH-2, RAM système 2 Mio, SCSP Legacy, bloc CD HLE, manette 3D. Spring Valley, Claris face à la structure centrale. BIOS original AppData `Sega Saturn BIOS (EUR).bin` (96E106F740AB448CF89F0DD49DFBAC7FE5391CB6BD6E14AD5E3061C13330266F), disque original `G:/Retro/Consoles/SEGA/Saturn/Nights Into Dreams... V1.001 (1995)(Sega)(PAL)[!]/Nights Into Dreams... V1.001 (1995)(Sega)(PAL)[!].cue`. Rejeu calibré `References/Saturn.Nights.Fps.Reference.Commands.json` — 2731 trames, backup initial d'origine et pause de 305 trames liée à CKCHG352. Point de départ courant EAEC753A1A42C75C7D0EFB27682AB97DC815C850280D1F374267F68CE51E1AB3. Chauffe neutre. Mouvements analogiques X à ±40 % sur les phases 40–51 et 70–81 d'un cycle de 120 trames pendant la mesure. [Capture](../../../../../artifacts/Tests_Machines/Sega/Saturn/ScreenShots/Saturn.Nights.Scene.png).

Les lignes 6.3 partent du même rejeu de 2 731 trames, avec 10 s de chauffe. `ArrayReads` et `ArrayReturn` testent la variante retirée. La moyenne des deux passages baisse de 12,88 % face aux témoins. L’image de départ diffère de l’ancienne référence.

**Dispatch, Release x64.** Chips `35F8E10CF657`, Sega `3C34CC53C275`. Les neuf champs de chacune des 120 trames contrôlées concordent avec `Latency` en interpréteur et `BoundRun` en dynarec. Après l’allumage et les 2 731 trames de commandes, l’image `BE16C0087997` diffère de la référence historique. Le banc classe donc ce résultat comme diagnostic. Le dynarec produit 2581 trames en 30,0022 s, soit −7,32 % face à `BoundRun`. Les bibliothèques ont changé entre les deux séries. Cet écart ne mesure pas à lui seul l’effet des [sauts calculés](../../../chips/Common/Dynarec.Performances.md).

L’interpréteur produit 4312 trames en 30,0031 s sur le même binaire. Les deux moteurs partent du même état processeur `94E420AEB745`. La chauffe de 10 s couvre 1006 trames en interpréteur et 694 en dynarec. Sur ces fenêtres temporelles, l’écart de débit du dynarec est de −40,14 %. Les séquences mesurées n’ont donc pas exactement les mêmes bornes.

**Comparaison des sauts x64.** L’ordre des passages est B/A/A/B pour le dynarec. A (`DispatchBase1` et `DispatchBase2`) utilise Chips `7F7F35ED750C`, B (`Dispatch` et `Dispatch2`) Chips `35F8E10CF657`. Parmi les 83 fichiers du banc, seule cette DLL diffère. Ces deux empreintes correspondent au banc synthétique. Chaque mesure repart de l’allumage et des mêmes commandes.

La première paire donne +8,56 % et la seconde +2,85 % en dynarec. Sur leurs deux fenêtres de 30 s, A produit 4 762 trames et B en produit 5 033. Le débit cumulé (trames totales divisées par le temps total) passe de **79,356 à 83,878 FPS (+5,70 %)**. Le temps par trame passe de 12,6014 à 11,9221 ms (−5,39 %). Les deux passages B restent en dessous de l’ancien `BoundRun`, qui utilisait d’autres versions de Chips et SegaEmu. Sa différence avec la série actuelle reste inexpliquée. Le relevé interprété de `Dispatch` donne 143,719 FPS sur 30 s. Face à lui, le débit cumulé B reste inférieur de 41,64 %.

**ReadRam, comparaison B/A/A/B.** Même Chips `9B0BAA9F06C4`, seule la DLL Sega change le fournisseur de fenêtre. A donne 76,853 puis 93,215 FPS ; B donne 89,085 puis 114,984 FPS. Les débits cumulés sont 85,034 et 102,034 FPS, soit +19,99 %. Les deux paires sont favorables, avec une forte variation entre passages. La largeur de la dernière image B diffère de l’ancien relevé : les fenêtres temporelles couvrent des nombres de trames distincts. Les 120 trames à instants identiques retrouvent leurs neuf contrôles. Les deux séries locales Release et Debug favorisent également la fenêtre RAM. Le résultat reste propre au scénario mesuré et ne démontre pas la parité avec l’interpréteur.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [33.465](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | — | [150.190](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — |
| Référence | 36107b1f9 + worktree | 16.513 | 1.512 | 134.087 | 7.131 | 132.018 | 7.459 |
| Refonte chip | 2b2cb4b93e + worktree | 3.998 | 0.123 | 40.455 | 0.334 | 43.322 | 0.336 |
| Astra 6.3 · FullSpeed · 30 s | 40bec9730f + worktree | — | — | — | — | 141.384 | 64.921 |
| Astra 6.3 · BranchClock · 30 s | 40bec9730f + worktree | — | — | — | — | — | 65.28 |
| Astra 6.3 · WordWrites · 30 s | 40bec9730f + worktree | — | — | — | — | — | 78.782 |
| Astra 6.3 · ArrayReads (retiré) · 30 s | 40bec9730f + worktree | — | — | — | — | — | 65.764 |
| Astra 6.3 · ArrayReturn (retiré) · 30 s | 40bec9730f + worktree | — | — | — | — | — | 60.539 |
| Astra 6.3 · WordReturn · 30 s | 40bec9730f + worktree | — | — | — | — | — | 66.185 |
| Astra 6.3 · Indices · 30 s | 40bec9730f + worktree | — | — | — | — | — | 86.586 |
| Astra 6.3 · BoundRun · 30 s | 40bec9730f + worktree | — | — | — | — | — | 92.819 |
| Astra 6.3 · Dispatch · 30 s | 40bec9730f + worktree | — | — | — | — | 143.719 | 86.027 |
| Astra 6.3 · DispatchBase1 · 30 s | 40bec9730f + worktree | — | — | — | — | — | 79.247 |
| Astra 6.3 · DispatchBase2 · 30 s | 40bec9730f + worktree | — | — | — | — | — | 79.465 |
| Astra 6.3 · Dispatch2 · 30 s | 40bec9730f + worktree | — | — | — | — | — | 81.729 |
| Astra 6.3 · Dispatch · I 30 s · D 2 × 30 s | 40bec9730f + worktree | — | — | — | — | 143.719 | 83.878 |
| Astra 6.3 · ReadRam · 30 s · provisoire | 40bec9730f + worktree | — | — | — | — | — | 89.085 |
| Astra 6.3 · ReadRamBase1 · 30 s | 40bec9730f + worktree | — | — | — | — | — | 76.853 |
| Astra 6.3 · ReadRamBase2 · 30 s | 40bec9730f + worktree | — | — | — | — | — | 93.215 |
| Astra 6.3 · ReadRam2 · 30 s | 40bec9730f + worktree | — | — | — | — | — | 114.984 |
| Astra 6.3 · ReadRamFinal · 30 s | 40bec9730f + worktree | — | — | — | — | — | 111.548 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

`Routes` chronomètre les appels sur 600 trames après 600 de chauffe. Le temps du 68000 sonore a été déduit du SCSP. Ces mesures précèdent `BoundRun`.

[Profil Debug historique](Saturn.Surcouts.md) · Chips `B986F6066E11` · 446 trames interprétées et 41 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | FullSpeed · 30 s | Release · ms/trame | 7,0729 | 15,4033 |
| **Machine entière** | BoundRun · 30 s | Release · ms/trame | — | 10,7737 |
| **Machine entière** | Dispatch · 30 s | Release · ms/trame | 6,9580 | 11,6243 |
| **Machine entière** | DispatchBase1 · 30 s | Release · ms/trame | — | 12,6187 |
| **Machine entière** | DispatchBase2 · 30 s | Release · ms/trame | — | 12,5842 |
| **Machine entière** | Dispatch2 · 30 s | Release · ms/trame | — | 12,2356 |
| **Machine entière** | Dispatch · I 30 s · D 2 × 30 s | Release · ms/trame | 6,9580 | 11,9221 |
| **Machine entière** | ReadRam · 30 s · provisoire | Release · ms/trame | — | 11,2252 |
| **Machine entière** | ReadRamBase1 · 30 s | Release · ms/trame | — | 13,0119 |
| **Machine entière** | ReadRamBase2 · 30 s | Release · ms/trame | — | 10,7279 |
| **Machine entière** | ReadRam2 · 30 s | Release · ms/trame | — | 8,6969 |
| **Machine entière** | ReadRamFinal · 30 s | Release · ms/trame | — | 8,9647 |
| SH‑2 maître et ses signaux | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 3,9197 | 5,8129 |
| SH‑2 esclave et ses signaux | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 2,9318 | 4,7852 |
| 68000 sonore | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 0,6245 | 2,0642 |
| Autres appels SCSP et synchronisation | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 0,4445 | 0,4377 |
| VDP2, passages HBlank et VBlank | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 2,2206 | 1,6873 |
| SCU | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 0,0735 | 0,0733 |
| SMPC | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 0,0971 | 0,1009 |
| Bloc CD | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 0,0864 | 0,0872 |
| Reste de la trame et du banc | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 0,6385 | 0,6448 |
| **Total par trame** | NiGHTS · 600 trames mesurées | Routes · Release · ms/trame | 11,0364 | 15,6935 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 67,363 | 736,537 |
| Processus | Tous les threads | Debug · ms CPU/trame | 169,177 | 880,335 |
| SH‑2 | `Sh2Core.Execute` | Pile · ms/trame | ≈ 21,246 (31,54 %) | ≈ 682,917 (92,72 %) |
| SCSP → 68000 | `Scsp.ExecuteSoundCpu` | Pile · ms/trame | ≈ 37,818 (56,14 %) | — |
| Composition vidéo | `SaturnTitan.Render` | Pile · ms/trame | ≈ 4,695 (6,97 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 521,468 (70,80 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 247,697 (33,63 %) |
| SaturnTitan | `SaturnTitan.DigPixel` | Fonction seule · ms/trame | ≈ 2,728 (4,05 %) | ≈ 2,799 (0,38 %) |
| ManagedCore | `ManagedCore.PublishSaturnVideo` | Fonction seule · ms/trame | ≈ 1,098 (1,63 %) | ≈ 0,957 (0,13 %) |
| Unwind | `Unwind.Unregister` | Fonction seule · ms/trame | — | ≈ 8,765 (1,19 %) |
| Scsp | `Scsp.MixLegacySlot8BitLR` | Fonction seule · ms/trame | ≈ 0,303 (0,45 %) | — |
| SH‑1 du bloc CD et VDP1 | Temps individuel non isolé | — | — | — |
