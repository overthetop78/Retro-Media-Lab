# BBC Master 512 — FPS et temps d’exécution

[Référentiel Acorn · BbcMaster512](../../Tests.Machines.FPS.Reference.md#bbcmaster512) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

Master 128 PAL, MOS 3.20/BASIC IV, carte 80186 10 MHz et 512 Kio, client Tube 1.01, WD1770 et souris Acorn. DOS Plus 2.1 (Gem Disc 1 v21.640, ADFS 640) puis GEM Paint depuis BBCMaster512-Disc2-GemApplications.img (DOS Plus 800). Tracé souris cyclique avec bouton gauche. Démarrage rejoué et calendrier initial 19/12/2026 00:00:00. Captures Paint.Stroke et Paint.Persist sous ScreenShots du banc.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 22.667 | 2.312 | 124.552 | 7.661 | 149.145 | 6.650 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](BBC.Master.512.Surcouts.md) · Chips `A3E76E661DE9` · 656 trames interprétées et 65 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 45,796 | 463,892 |
| Processus | Tous les threads | Debug · ms CPU/trame | 46,589 | 705,529 |
| 65C12 | `Cpu6502.Step` | Pile · ms/trame | ≈ 45,516 (99,39 %) | — |
| 65C12 | `Cpu6502.ExecuteCmosPhase` | Pile · ms/trame | ≈ 44,193 (96,50 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 38,963 (85,08 %) | ≈ 266,877 (57,53 %) |
| Lecture du bus | `Cpu6502.ReadCmosCycle` | Pile · ms/trame | ≈ 42,379 (92,54 %) | ≈ 264,048 (56,92 %) |
| 80186 | `Cpu80186.Step` | Pile · ms/trame | ≈ 20,260 (44,24 %) | ≈ 266,784 (57,51 %) |
| Tube · carte 512 | `Master512Board.RunHostCycle` | Pile · ms/trame | ≈ 20,778 (45,37 %) | ≈ 266,784 (57,51 %) |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 13,084 (28,57 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 353,532 (76,21 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 187,598 (40,44 %) |
| Cpu80186 | `Cpu80186.AdvanceTimers` | Fonction seule · ms/trame | ≈ 2,757 (6,02 %) | — |
| Unwind | `Unwind.Unregister` | Fonction seule · ms/trame | — | ≈ 25,097 (5,41 %) |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 1,072 (2,34 %) | — |
| 65C12 | `Cpu6502.StepCmos` | Fonction seule · ms/trame | ≈ 1,017 (2,22 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
