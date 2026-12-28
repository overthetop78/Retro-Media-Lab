# Acorn System 4 — FPS et temps d’exécution

[Référentiel Acorn · AcornSystem4](../../Tests.Machines.FPS.Reference.md#acornsystem4) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Space Invaders (SPACEIN)** du disque `System 3 Utilities (198x)(Acorn)(GB).ssd` local sous `G:/Retro/Ordinateurs/Acorn/Acorn System/Disquettes/Utilities [SSD]/`. Profil System 4 Standard6502 1 MHz, RAM CPU 1 Kio et cartes 8 Kio en 2000–3FFF/C000–DFFF, VDU40 SAA5050 et Intel 8271 avec deux ports lecteurs. DOS System 3 compatible avec ce profil et `saa5050` lus dans AppData. Lecteur 0 ouvert en lecture seule par MediaEngine. Chargement `ATBASIC`, `*USEx`, `LOAD "SPACEIN"`, `RUN`, puis 60 champs. Même démarrage rejoué avant chaque passage. Compteur de champs CRTC. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20System%204/ScreenShots/Acorn.System4.SpaceInvaders.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 82.816 | 14.227 | 745.195 | 90.015 | 625.501 | 70.591 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.System4.Surcouts.md) · Chips `A3E76E661DE9` · 2554 trames interprétées et 408 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 11,748 | 73,657 |
| Processus | Tous les threads | Debug · ms CPU/trame | 11,960 | 73,606 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 11,587 (98,63 %) | ≈ 73,620 (99,95 %) |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 11,260 (95,84 %) | — |
| 6502 | `Cpu6502.Clock` | Pile · ms/trame | — | ≈ 73,613 (99,94 %) |
| Famille 6502 | `Cpu6502.RunClockCycle` | Pile · ms/trame | — | ≈ 73,613 (99,94 %) |
| Famille 6502 | `Cpu6502.RunPortableClockPhase` | Pile · ms/trame | — | ≈ 73,613 (99,94 %) |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 9,621 (81,89 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 1,274 (10,84 %) | — |
| Carte System | `AcornSystemMachine.Tick` | Pile · ms/trame | ≈ 8,976 (76,40 %) | — |
| Télétexte | `SystemVideo.ClockTeletext` | Pile · ms/trame | ≈ 5,754 (48,98 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 1,653 (14,07 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 67,853 (92,12 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 11,321 (15,37 %) |
| Intel 8271 | `Intel8271Drive.TickCore` | Fonction seule · ms/trame | ≈ 0,616 (5,24 %) | ≈ 0,007 (0,01 %) |
| SystemVideo | `SystemVideo.TickCharacter` | Fonction seule · ms/trame | ≈ 0,520 (4,43 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,464 (3,95 %) | — |
| AcornSystemMachine | `AcornSystemMachine.Read` | Fonction seule · ms/trame | ≈ 0,415 (3,53 %) | — |
| Intel 8271 et INS8154 | Temps individuel non isolé | — | — | — |
