# BBC Master Turbo — FPS et temps d’exécution

[Référentiel Acorn · BbcMasterTurbo](../../Tests.Machines.FPS.Reference.md#bbcmasterturbo) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

Master 128 MOS 3.20 / BASIC IV, WD1770 et carte Turbo ADC06 (65C102 4 MHz, 64 Kio), ROM Acorn Master Turbo 65C102.rom. Elite 1986 [h5], chargeur TubeElt, vol en vue gauche. Démarrage *DISC puis *EXEC !BOOT, reprise de la partie complète States/Bbc.Master.Turbo.Elite.json pour chaque passage. Capture ScreenShots/Bbc.Master.Turbo.Elite.Scene.F2.bmp.

Sur les 300 trames de la série 6.3, les contrôles vidéo et PCM concordent. Les relevés du CPU diffèrent sur des champs transitoires.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 32.158 | 2.966 | 208.977 | 14.643 | 203.860 | 14.745 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 174.446 | 30.080 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](BBC.Master.Turbo.Surcouts.md) · Chips `A3E76E661DE9` · 847 trames interprétées et 78 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | diagnostic · 300 trames | Release · ms/trame | 5,7324 | 33,2447 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 35,431 | 387,218 |
| Processus | Tous les threads | Debug · ms CPU/trame | 36,637 | 438,301 |
| 65C12 / 65C102 | `Cpu6502.Step` | Pile · ms/trame | ≈ 35,169 (99,26 %) | — |
| 6502 | `Cpu6502.Clock` | Pile · ms/trame | ≈ 9,446 (26,66 %) | ≈ 279,997 (72,31 %) |
| 65C12 | `Cpu6502.ExecuteCmosPhase` | Pile · ms/trame | ≈ 33,808 (95,42 %) | — |
| Famille 6502 | `Cpu6502.RunClockCycle` | Pile · ms/trame | ≈ 8,053 (22,73 %) | ≈ 279,997 (72,31 %) |
| Famille 6502 | `Cpu6502.RunPortableClockPhase` | Pile · ms/trame | — | ≈ 279,959 (72,30 %) |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 28,688 (80,97 %) | ≈ 280,075 (72,33 %) |
| Lecture du bus | `Cpu6502.ReadCmosCycle` | Pile · ms/trame | ≈ 31,037 (87,60 %) | — |
| Tube · carte Turbo | `TurboBoard.RunHostCycle` | Pile · ms/trame | ≈ 10,300 (29,07 %) | ≈ 279,920 (72,29 %) |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 12,851 (36,27 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 3,256 (9,19 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 384,856 (99,39 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 278,991 (72,05 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 278,952 (72,04 %) |
| 65C12 / 65C102 | `Cpu6502.ClockCmos` | Fonction seule · ms/trame | ≈ 2,381 (6,72 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 1,077 (3,04 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Fonction seule · ms/trame | ≈ 0,903 (2,55 %) | — |
| Vidéo | `Video.PrepareTeletext` | Fonction seule · ms/trame | ≈ 0,765 (2,16 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
