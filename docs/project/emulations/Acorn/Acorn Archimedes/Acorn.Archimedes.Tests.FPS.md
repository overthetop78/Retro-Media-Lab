# Acorn Archimedes — FPS et temps d’exécution

[Référentiel Acorn · AcornArchimedes](../../Tests.Machines.FPS.Reference.md#acornarchimedes) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Hybrid Technology, 1991)**, ARM2 8 MHz, RAM 4 Mio, MEMC1, VIDC, IOC et lecteur 0 WD177x. RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00. F12, Filer_Boot !System, Filer_Run !*lite, retour au bureau et clic Select sur le vaisseau Jameson. Saisie du mot du manuel, Espace et F1. Vol face à la planète, cockpit et étoiles. Même démarrage et mêmes entrées rejoués. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20Archimedes/ScreenShots/Archimedes.Elite.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 19.235 | 10.736 | 180.375 | 103.138 | 178.761 | 95.695 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.Archimedes.Surcouts.md) · Chips `A3E76E661DE9` · 515 trames interprétées et 294 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 58,285 | 102,095 |
| Processus | Tous les threads | Debug · ms CPU/trame | 58,829 | 102,785 |
| ARM | `CpuArm26.Step` | Pile · ms/trame | ≈ 58,099 (99,68 %) | — |
| ARM | `CpuArm26.RunWhile` | Pile · ms/trame | — | ≈ 102,044 (99,95 %) |
| Horloge de la carte | `Machine.AdvanceMasterTicks` | Pile · ms/trame | ≈ 51,734 (88,76 %) | ≈ 5,391 (5,28 %) |
| Bus mémoire | `Machine.AccessCycle` | Pile · ms/trame | ≈ 50,120 (85,99 %) | ≈ 5,360 (5,25 %) |
| VIDC | `ArchimedesVidc.AdvanceMasterClocks` | Pile · ms/trame | ≈ 43,452 (74,55 %) | ≈ 4,288 (4,20 %) |
| Audio du VIDC | `ArchimedesVidc.AdvanceSound` | Pile · ms/trame | ≈ 36,388 (62,43 %) | ≈ 3,441 (3,37 %) |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 101,370 (99,29 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 7,575 (7,42 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 7,381 (7,23 %) |
| VIDC | `ArchimedesVidc.PixelClock` | Fonction seule · ms/trame | ≈ 2,075 (3,56 %) | ≈ 0,255 (0,25 %) |
| Carte | `Machine.RefreshControlInputs` | Fonction seule · ms/trame | ≈ 0,927 (1,59 %) | ≈ 0,092 (0,09 %) |
| WD1770 | `Wd1770Drive.Tick` | Fonction seule · ms/trame | ≈ 0,915 (1,57 %) | ≈ 0,143 (0,14 %) |
| ArchimedesIoc | `ArchimedesIoc.Advance` | Fonction seule · ms/trame | ≈ 0,565 (0,97 %) | — |
| MEMC et IOC | Temps individuel non isolé | — | — | — |
