# Acorn A3010 — FPS et temps d’exécution

[Référentiel Acorn · AcornA3010](../../Tests.Machines.FPS.Reference.md#acorna3010) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Hybrid Technology, 1991)**, A3010 ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC intégrés et Super I/O 82C711, lecteur 0. RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00. Lancement depuis le bureau, mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles, repris depuis `States/A3010.Elite.bin` du dossier machine. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20A3010/ScreenShots/A3010.Elite.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | dffe577568 | [7.490](../../../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — | — | — | [46.800](../../../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — |
| Référence | 36107b1f9 + worktree | 8.899 | 5.858 | 85.921 | 57.835 | 91.788 | 55.156 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.A3010.Surcouts.md) · Chips `A3E76E661DE9` · 230 trames interprétées et 162 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 130,461 | 185,352 |
| Processus | Tous les threads | Debug · ms CPU/trame | 132,541 | 192,419 |
| ARM | `CpuArm26.Step` | Pile · ms/trame | ≈ 129,913 (99,58 %) | — |
| ARM | `CpuArm26.RunWhile` | Pile · ms/trame | — | ≈ 185,259 (99,95 %) |
| Horloge de la carte | `Machine.AdvanceMasterTicks` | Pile · ms/trame | ≈ 113,631 (87,10 %) | ≈ 3,726 (2,01 %) |
| Bus mémoire | `Machine.AccessCycle` | Pile · ms/trame | ≈ 108,309 (83,02 %) | ≈ 3,355 (1,81 %) |
| VIDC | `ArchimedesVidc.AdvanceMasterClocks` | Pile · ms/trame | ≈ 53,685 (41,15 %) | ≈ 3,114 (1,68 %) |
| Audio du VIDC | `ArchimedesVidc.AdvanceSound` | Pile · ms/trame | ≈ 40,038 (30,69 %) | ≈ 2,929 (1,58 %) |
| ARM250 · vidéo | `Arm250.AdvanceVideo` | Pile · ms/trame | ≈ 55,198 (42,31 %) | ≈ 3,114 (1,68 %) |
| Lecteur | `Arm250FloppyDrive.Advance` | Pile · ms/trame | ≈ 41,956 (32,16 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 183,369 (98,93 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 3,540 (1,91 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 3,522 (1,90 %) |
| VIDC | `ArchimedesVidc.PixelClock` | Fonction seule · ms/trame | ≈ 4,123 (3,16 %) | ≈ 0,056 (0,03 %) |
| Upd765 | `Upd765.Advance` | Fonction seule · ms/trame | ≈ 3,288 (2,52 %) | ≈ 0,056 (0,03 %) |
| Arm250Board | `Arm250Board.Advance` | Fonction seule · ms/trame | ≈ 3,248 (2,49 %) | — |
| Arm250FloppyDrive | `Arm250FloppyDrive.PrepareEvent` | Fonction seule · ms/trame | ≈ 2,975 (2,28 %) | — |
| μPD82C711 | Temps individuel non isolé | — | — | — |
