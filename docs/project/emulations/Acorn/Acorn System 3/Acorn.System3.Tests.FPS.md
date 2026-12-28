# Acorn System 3 — FPS et temps d’exécution

[Référentiel Acorn · AcornSystem3](../../Tests.Machines.FPS.Reference.md#acornsystem3) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Space Invaders (SPACEIN)** du disque `System 3 Utilities (198x)(Acorn)(GB).ssd` local sous `G:/Retro/Ordinateurs/Acorn/Acorn System/Disquettes/Utilities [SSD]/`. Carte Standard6502 1 MHz, RAM CPU 1 Kio et deux cartes 8 Kio en 2000–3FFF/C000–DFFF, VDU40 SAA5050 et Intel 8271. `Acorn System 3 DOS.bin` et `saa5050` lus dans AppData. Lecteur 0 ouvert en lecture seule par MediaEngine. Chargement `ATBASIC`, `*USEx`, `LOAD "SPACEIN"`, `RUN`, puis 60 champs. Même démarrage rejoué avant chaque passage. Compteur de champs CRTC. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20System%203/ScreenShots/Acorn.System3.SpaceInvaders.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 82.738 | 12.873 | 697.430 | 76.290 | 704.117 | 70.538 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.System3.Surcouts.md) · Chips `A3E76E661DE9` · 2513 trames interprétées et 412 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 11,939 | 72,835 |
| Processus | Tous les threads | Debug · ms CPU/trame | 12,230 | 73,422 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 11,772 (98,60 %) | ≈ 72,820 (99,98 %) |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 11,417 (95,63 %) | — |
| 6502 | `Cpu6502.Clock` | Pile · ms/trame | — | ≈ 72,820 (99,98 %) |
| Famille 6502 | `Cpu6502.RunClockCycle` | Pile · ms/trame | — | ≈ 72,820 (99,98 %) |
| Famille 6502 | `Cpu6502.RunPortableClockPhase` | Pile · ms/trame | — | ≈ 72,820 (99,98 %) |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 9,877 (82,73 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 1,375 (11,52 %) | — |
| Carte System | `AcornSystemMachine.Tick` | Pile · ms/trame | ≈ 9,247 (77,45 %) | — |
| Télétexte | `SystemVideo.ClockTeletext` | Pile · ms/trame | ≈ 5,902 (49,43 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 1,731 (14,50 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 66,637 (91,49 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 11,027 (15,14 %) |
| Intel 8271 | `Intel8271Drive.TickCore` | Fonction seule · ms/trame | ≈ 0,601 (5,03 %) | — |
| SystemVideo | `SystemVideo.TickCharacter` | Fonction seule · ms/trame | ≈ 0,598 (5,01 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,529 (4,43 %) | ≈ 0,007 (0,01 %) |
| AcornSystemMachine | `AcornSystemMachine.Read` | Fonction seule · ms/trame | ≈ 0,398 (3,33 %) | — |
| Intel 8271 et INS8154 | Temps individuel non isolé | — | — | — |
