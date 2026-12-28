# BBC Master 128 — FPS et temps d’exécution

[Référentiel Acorn · BbcMaster128](../../Tests.Machines.FPS.Reference.md#bbcmaster128) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Acornsoft, 1986), édition locale [h5]**, BBC Master 128, 65C12 2 MHz, RAM 128 Kio, PAL, WD1770. `Acorn Master MOS 3.20 (128K).rom` et `saa5050` lus dans AppData. SSD — `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1986)(Acornsoft)[h5]/Elite (1986)(Acornsoft)[h5].ssd`. Chargement `*DISC`, `*EXEC !BOOT`, choix N, Espace, lancement F0, vue gauche F2. Cockpit et étoiles. État de départ — `States/Bbc.Master.128.Elite.json` du dossier machine, rechargé avant chaque passage, puis sélection du moteur mesuré. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Master%20128/ScreenShots/Bbc.Master.128.Elite.Scene.F2.bmp).

Sur les 300 trames de la série 6.3, les contrôles vidéo et PCM concordent. Les relevés du CPU diffèrent sur des champs transitoires.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 45.807 | 9.478 | 315.048 | 43.681 | 318.022 | 42.474 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 291.956 | 114.847 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](BBC.Master.128.Surcouts.md) · Chips `2F33E0FB9A62` · 1289 trames interprétées et 257 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | diagnostic · 300 trames | Release · ms/trame | 3,4252 | 8,7072 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 23,292 | 116,926 |
| Processus | Tous les threads | Debug · ms CPU/trame | 24,244 | 136,369 |
| 65C12 | `Cpu6502.Step` | Pile · ms/trame | ≈ 23,031 (98,88 %) | — |
| 65C12 | `Cpu6502.ExecuteCmosPhase` | Pile · ms/trame | ≈ 21,598 (92,73 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 16,607 (71,30 %) | — |
| Lecture du bus | `Cpu6502.ReadCmosCycle` | Pile · ms/trame | ≈ 18,226 (78,25 %) | — |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 11,660 (50,06 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 2,909 (12,49 %) | — |
| Lecteur | `Disks.Tick` | Pile · ms/trame | ≈ 1,630 (7,00 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 1,959 (8,41 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 112,003 (95,79 %) |
| Décision de compiler | `ExecutionEngine.ObserveForCompilation` | Pile · ms/trame | — | ≈ 3,683 (3,15 %) |
| File de compilation | `CompilationQueue.Pump` | Pile · ms/trame | — | ≈ 0,912 (0,78 %) |
| 65C12 | `Cpu6502.StepCmos` | Fonction seule · ms/trame | ≈ 1,071 (4,60 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,948 (4,07 %) | — |
| Vidéo | `Video.RefreshCrtcSignals` | Fonction seule · ms/trame | ≈ 0,717 (3,08 %) | — |
| WD1770 | `Wd1770Drive.Tick` | Fonction seule · ms/trame | ≈ 0,617 (2,65 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
