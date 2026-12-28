# Acorn A3020 — FPS et temps d’exécution

[Référentiel Acorn · AcornA3020](../../Tests.Machines.FPS.Reference.md#acorna3020) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Hybrid Technology, 1991)**, A3020 ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC intégrés, Super I/O 82C711 et lecteur 0. RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00. Lancement depuis le bureau, mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles, repris depuis `States/A3020.Elite.bin` du dossier machine. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20A3020/ScreenShots/A3020.Elite.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | dffe577568 | [7.360](../../../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — | — | — | [43.950](../../../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — |
| Référence | 36107b1f9 + worktree | 8.328 | 5.574 | 81.333 | 54.815 | 75.818 | 52.627 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.A3020.Surcouts.md) · Chips `A3E76E661DE9` · 233 trames interprétées et 160 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 129,146 | 188,537 |
| Processus | Tous les threads | Debug · ms CPU/trame | 131,102 | 194,824 |
| ARM | `CpuArm26.Step` | Pile · ms/trame | ≈ 128,668 (99,63 %) | — |
| ARM | `CpuArm26.RunWhile` | Pile · ms/trame | — | ≈ 188,443 (99,95 %) |
| Horloge de la carte | `Machine.AdvanceMasterTicks` | Pile · ms/trame | ≈ 112,447 (87,07 %) | ≈ 3,620 (1,92 %) |
| Bus mémoire | `Machine.AccessCycle` | Pile · ms/trame | ≈ 107,178 (82,99 %) | ≈ 3,337 (1,77 %) |
| VIDC | `ArchimedesVidc.AdvanceMasterClocks` | Pile · ms/trame | ≈ 51,697 (40,03 %) | ≈ 3,017 (1,60 %) |
| Audio du VIDC | `ArchimedesVidc.AdvanceSound` | Pile · ms/trame | ≈ 38,602 (29,89 %) | ≈ 2,903 (1,54 %) |
| ARM250 · vidéo | `Arm250.AdvanceVideo` | Pile · ms/trame | ≈ 53,118 (41,13 %) | ≈ 3,054 (1,62 %) |
| Lecteur | `Arm250FloppyDrive.Advance` | Pile · ms/trame | ≈ 40,513 (31,37 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 186,614 (98,98 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 3,205 (1,70 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 3,205 (1,70 %) |
| Upd765 | `Upd765.Advance` | Fonction seule · ms/trame | ≈ 3,797 (2,94 %) | ≈ 0,057 (0,03 %) |
| VIDC | `ArchimedesVidc.PixelClock` | Fonction seule · ms/trame | ≈ 3,655 (2,83 %) | — |
| Arm250FloppyDrive | `Arm250FloppyDrive.PrepareEvent` | Fonction seule · ms/trame | ≈ 3,345 (2,59 %) | — |
| Arm250Board | `Arm250Board.Advance` | Fonction seule · ms/trame | ≈ 3,280 (2,54 %) | ≈ 0,057 (0,03 %) |
| μPD82C711 | Temps individuel non isolé | — | — | — |
