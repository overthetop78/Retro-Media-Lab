# BBC Micro Model B+ 128 — FPS et temps d’exécution

[Référentiel Acorn · BbcMicroModelBPlus128](../../Tests.Machines.FPS.Reference.md#bbcmicromodelbplus128) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

B+ 128 Kio, MOS 2.00, BASIC II, DFS 2.26, WD1770. Elite (1984)(Acornsoft)[!BOOT].ssd, lancement *RUN !BOOT et vol en vue gauche. Partie restaurée depuis States/Bbc.Micro.ModelBPlus128.Elite.json. Capture ScreenShots/Bbc.Micro.ModelBPlus128.Elite.Scene.F2.bmp.

Sur les 300 trames de la série 6.3, les contrôles vidéo et PCM concordent. Les relevés du CPU diffèrent sur des champs transitoires.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 50.830 | 10.028 | 317.215 | 51.143 | 342.228 | 47.211 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 291.024 | 180.407 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](BBC.Micro.ModelBPlus128.Surcouts.md) · Chips `2F33E0FB9A62` · 1500 trames interprétées et 289 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | diagnostic · 300 trames | Release · ms/trame | 3,4361 | 5,5430 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 20,006 | 103,893 |
| Processus | Tous les threads | Debug · ms CPU/trame | 20,729 | 113,862 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 19,742 (98,68 %) | — |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 19,262 (96,28 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 14,696 (73,46 %) | — |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 15,401 (76,98 %) | — |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 9,177 (45,87 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 1,687 (8,43 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 2,065 (10,32 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 101,202 (97,41 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 0,592 (0,57 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 0,551 (0,53 %) |
| Décision de compiler | `ExecutionEngine.ObserveForCompilation` | Pile · ms/trame | — | ≈ 1,995 (1,92 %) |
| WD1770 | `Wd1770Drive.Tick` | Fonction seule · ms/trame | ≈ 0,558 (2,79 %) | — |
| BbcMicroMachine | `BbcMicroMachine.ReadBus` | Fonction seule · ms/trame | ≈ 0,528 (2,64 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,500 (2,50 %) | — |
| ULA vidéo | `BbcVideoUla.ClockMasterPeriods` | Fonction seule · ms/trame | ≈ 0,490 (2,45 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
