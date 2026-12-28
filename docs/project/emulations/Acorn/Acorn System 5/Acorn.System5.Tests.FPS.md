# Acorn System 5 — FPS et temps d’exécution

[Référentiel Acorn · AcornSystem5](../../Tests.Machines.FPS.Reference.md#acornsystem5) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**ZOMBY**, plateau initial avec joueur, zombies et trous, invite de déplacement. Profil Fast6502A 2 MHz, RAM CPU 1 Kio et 48 Kio en 2000–DFFF, VDU80 monochrome et Intel 8271. `Acorn System 5 NOS80.bin` et `Acorn System VDU80.bin` lus dans AppData. Disque `System 3 Utilities (198x)(Acorn)(GB).ssd` local sous `G:/Retro/Ordinateurs/Acorn/Acorn System/Disquettes/Utilities [SSD]/`, ouvert en lecture seule par MediaEngine. Chargement `ATBASIC`, `*USEx`, `LOAD "ZOMBY"`, graine BASIC `!8=1;?12=0`, `RUN`, puis 1500 champs. Même démarrage rejoué avant chaque passage. Compteur de champs CRTC. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20System%205/ScreenShots/Acorn.System5.Zomby.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 36.892 | 4.726 | 292.978 | 37.751 | 287.505 | 39.451 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.System5.Surcouts.md) · Chips `A3E76E661DE9` · 1050 trames interprétées et 136 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 28,584 | 220,971 |
| Processus | Tous les threads | Debug · ms CPU/trame | 29,196 | 220,703 |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 5,468 (19,13 %) | — |
| Famille 6502 | `Cpu6502.RunClockCycle` | Pile · ms/trame | ≈ 8,149 (28,51 %) | ≈ 211,182 (95,57 %) |
| Famille 6502 | `Cpu6502.RunPortableClockPhase` | Pile · ms/trame | — | ≈ 211,182 (95,57 %) |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 3,830 (13,40 %) | — |
| Horloge de la carte | `AcornSystemMachine.TryRunPrivateClockPrefix` | Pile · ms/trame | ≈ 28,535 (99,83 %) | ≈ 220,860 (99,95 %) |
| Affichage | `SystemVideo.AdvanceIndependentCharacterPeriods` | Pile · ms/trame | ≈ 13,666 (47,81 %) | — |
| VDU 80 | `Vdu80CharacterGenerator.SetDotClock` | Pile · ms/trame | ≈ 4,699 (16,44 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 187,759 (84,97 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 55,154 (24,96 %) |
| 6502 | `Cpu6502.ClockNmos` | Fonction seule · ms/trame | ≈ 2,370 (8,29 %) | — |
| Sn74Ls165 | `Sn74Ls165.ResolveGatedClock` | Fonction seule · ms/trame | ≈ 0,760 (2,66 %) | ≈ 0,530 (0,24 %) |
| AcornSystemMachine | `AcornSystemMachine.Read` | Fonction seule · ms/trame | ≈ 0,749 (2,62 %) | — |
| CRTC 6845 | `Crtc6845.AdvanceLinearCharacters` | Fonction seule · ms/trame | ≈ 0,663 (2,32 %) | ≈ 0,464 (0,21 %) |
| Intel 8271 et VIA 6522 | Temps individuel non isolé | — | — | — |
