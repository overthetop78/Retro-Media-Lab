# Acorn A4000 — FPS et temps d’exécution

[Référentiel Acorn · AcornA4000](../../Tests.Machines.FPS.Reference.md#acorna4000) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Hybrid Technology, 1991)**, A4000 ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC intégrés, Super I/O 82C711 et lecteur 0. RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00. Lancement depuis le bureau, mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles, repris depuis `States/A4000.Elite.bin` du dossier machine. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20A4000/ScreenShots/A4000.Elite.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | dffe577568 | [7.330](../../../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — | — | — | [44.500](../../../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — |
| Référence | 36107b1f9 + worktree | 8.359 | 5.588 | 85.027 | 55.033 | 88.258 | 55.897 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.A4000.Surcouts.md) · Chips `A3E76E661DE9` · 225 trames interprétées et 158 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 133,764 | 191,076 |
| Processus | Tous les threads | Debug · ms CPU/trame | 135,972 | 197,191 |
| ARM | `CpuArm26.Step` | Pile · ms/trame | ≈ 133,122 (99,52 %) | — |
| ARM | `CpuArm26.RunWhile` | Pile · ms/trame | — | ≈ 190,961 (99,94 %) |
| Horloge de la carte | `Machine.AdvanceMasterTicks` | Pile · ms/trame | ≈ 116,121 (86,81 %) | ≈ 4,146 (2,17 %) |
| Bus mémoire | `Machine.AccessCycle` | Pile · ms/trame | ≈ 110,877 (82,89 %) | ≈ 3,822 (2,00 %) |
| VIDC | `ArchimedesVidc.AdvanceMasterClocks` | Pile · ms/trame | ≈ 53,680 (40,13 %) | ≈ 3,363 (1,76 %) |
| Audio du VIDC | `ArchimedesVidc.AdvanceSound` | Pile · ms/trame | ≈ 40,718 (30,44 %) | — |
| ARM250 · vidéo | `Arm250.AdvanceVideo` | Pile · ms/trame | ≈ 55,258 (41,31 %) | ≈ 3,382 (1,77 %) |
| Lecteur | `Arm250FloppyDrive.Advance` | Pile · ms/trame | ≈ 41,360 (30,92 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 188,936 (98,88 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 4,108 (2,15 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 4,089 (2,14 %) |
| VIDC | `ArchimedesVidc.PixelClock` | Fonction seule · ms/trame | ≈ 3,879 (2,90 %) | ≈ 0,057 (0,03 %) |
| Upd765 | `Upd765.Advance` | Fonction seule · ms/trame | ≈ 3,518 (2,63 %) | — |
| Arm250Board | `Arm250Board.Advance` | Fonction seule · ms/trame | ≈ 3,398 (2,54 %) | — |
| Arm250FloppyDrive | `Arm250FloppyDrive.PrepareEvent` | Fonction seule · ms/trame | ≈ 3,130 (2,34 %) | — |
| μPD82C711 | Temps individuel non isolé | — | — | — |
