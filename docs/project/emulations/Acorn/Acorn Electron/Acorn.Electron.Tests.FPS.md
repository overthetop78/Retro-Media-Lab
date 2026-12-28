# Acorn Electron — FPS et temps d’exécution

[Référentiel Acorn · AcornElectron](../../Tests.Machines.FPS.Reference.md#acornelectron) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Acornsoft, 1984)**, vol en vue avant avec station et cockpit. Electron 6502A 2 MHz, RAM 32 Kio partagée avec l'ULA vidéo, PAL. BASIC et MOS du fichier original `Acorn Electron BASIC MOS.bin` lu dans AppData. UEF originale locale `G:/Retro/Ordinateurs/Acorn/Acorn Electron/Cassettes/Games [UEF]/Elite (1984)(Acornsoft)/Elite (1984)(Acornsoft).uef`. Signal préparé par MediaEngine, cassette à vitesse 100 %, mode RealTime. `CHAIN ""`, lecture, N, Espace puis FUNC-1 (Tab+1), 300 champs après lancement. Même démarrage rejoué avant chaque passage. Compteur de champs de la vidéo Electron. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20Electron/ScreenShots/Acorn.Electron.Elite.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 42.049 | 11.287 | 285.620 | 63.489 | 303.096 | 60.822 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.Electron.Surcouts.md) · Chips `A3E76E661DE9` · 1200 trames interprétées et 322 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 25,007 | 93,202 |
| Processus | Tous les threads | Debug · ms CPU/trame | 25,495 | 96,322 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 24,897 (99,56 %) | ≈ 93,155 (99,95 %) |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 24,494 (97,95 %) | — |
| 6502 | `Cpu6502.Clock` | Pile · ms/trame | — | ≈ 93,155 (99,95 %) |
| Famille 6502 | `Cpu6502.RunClockCycle` | Pile · ms/trame | — | ≈ 93,146 (99,94 %) |
| Famille 6502 | `Cpu6502.RunPortableClockPhase` | Pile · ms/trame | — | ≈ 93,146 (99,94 %) |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 20,768 (83,05 %) | — |
| Bus Electron | `ElectronMachine.SynchronizeBus` | Pile · ms/trame | ≈ 10,098 (40,38 %) | — |
| ULA | `ElectronUla.Tick` | Pile · ms/trame | ≈ 20,135 (80,52 %) | — |
| Vidéo | `ElectronVideo.Tick` | Pile · ms/trame | ≈ 17,110 (68,42 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 85,802 (92,06 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 12,126 (13,01 %) |
| ElectronRamSequencer | `ElectronRamSequencer.Drive` | Fonction seule · ms/trame | ≈ 2,253 (9,01 %) | ≈ 0,019 (0,02 %) |
| ElectronVideo | `ElectronVideo.RenderPoint` | Fonction seule · ms/trame | ≈ 1,798 (7,19 %) | ≈ 0,028 (0,03 %) |
| IElectronRamPins | `IElectronRamPins.Drive` | Fonction seule · ms/trame | ≈ 1,240 (4,96 %) | ≈ 0,028 (0,03 %) |
| ElectronVideoTiming | `ElectronVideoTiming.Advance` | Fonction seule · ms/trame | ≈ 0,785 (3,14 %) | — |
