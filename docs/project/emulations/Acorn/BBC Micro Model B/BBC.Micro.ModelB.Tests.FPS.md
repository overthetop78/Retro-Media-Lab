# BBC Micro Model B — FPS et temps d’exécution

[Référentiel Acorn · BbcMicroModelB](../../Tests.Machines.FPS.Reference.md#bbcmicromodelb) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Acornsoft, 1984)**, BBC Micro Model B 32 Kio, 6502 NMOS 2 MHz, PAL, VIA utilisateur et convertisseur analogique du Model B. MOS 1.20 `os12.rom`, BASIC II `basic2.rom`, DFS 0.9H `Acorn DFS v0.9H [variant 2].rom`, caractères `saa5050` lus dans AppData. Lecteur 0 — `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1984)(Acornsoft)/Elite (1984)(Acornsoft).ssd`. Chargement `*DISC`, `*EXEC !BOOT`, choix N, Espace, lancement F0 et vue F2. Vol en vue gauche avec cockpit et étoiles. État de départ — `States/Bbc.Micro.ModelB.Elite.json`. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20B/ScreenShots/Bbc.Micro.ModelB.Elite.Scene.F2.bmp).

La série 6.3 utilise ZDFS 0.90. Les deux moteurs concordent sur la vidéo et le PCM. Des champs transitoires de l’état CPU diffèrent.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae1840da98 | [59.380](../../../../chips/CPU/MOS/Mos6502/Mos6502.md) | — | — | — | [462.080](../../../../chips/CPU/MOS/Mos6502/Mos6502.md) | — |
| Référence | 36107b1f9 + worktree | 48.480 | 12.353 | 280.355 | 65.527 | 283.463 | 59.157 |
| MultiThread | 8c0115b814 | 54.109 | 52.343 | 307.110 | 110.073 | 308.538 | 104.140 |
| Astra 6.3 · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 281.450 | 229.350 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](BBC.Micro.ModelB.Surcouts.md) · Chips `9E391E8F8DDF` · 1422 trames interprétées et 431 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | ZDFS 0.90 · diagnostic · 300 trames | Release · ms/trame | 3,5530 | 4,3601 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 21,105 | 69,654 |
| Processus | Tous les threads | Debug · ms CPU/trame | 22,141 | 89,110 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 20,854 (98,81 %) | — |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 20,139 (95,42 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 15,109 (71,59 %) | — |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 16,338 (77,41 %) | — |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 8,520 (40,37 %) | — |
| Lecteur | `Disks.Tick` | Pile · ms/trame | ≈ 1,904 (9,02 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 1,760 (8,34 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 62,745 (90,08 %) |
| Décision de compiler | `ExecutionEngine.ObserveForCompilation` | Pile · ms/trame | — | ≈ 4,932 (7,08 %) |
| File de compilation | `CompilationQueue.Pump` | Pile · ms/trame | — | ≈ 1,073 (1,54 %) |
| Intel 8271 | `Intel8271Drive.TickCore` | Fonction seule · ms/trame | ≈ 1,260 (5,97 %) | — |
| ULA série | `BbcSerialUla.Tick` | Fonction seule · ms/trame | ≈ 0,528 (2,50 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,496 (2,35 %) | — |
| BbcMicroMachine | `BbcMicroMachine.Read` | Fonction seule · ms/trame | ≈ 0,441 (2,09 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
