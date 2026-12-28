# BBC Micro Model A — FPS et temps d’exécution

[Référentiel Acorn · BbcMicroModelA](../../Tests.Machines.FPS.Reference.md#bbcmicromodela) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Acornsoft, 1984)**, BBC Micro Model A avec extension RAM 32 Kio, 6502 NMOS 2 MHz, PAL. MOS 1.20 `os12.rom`, BASIC II `basic2.rom`, DFS 0.9H `Acorn DFS v0.9H [variant 2].rom` et caractères `saa5050` lus dans AppData. Lecteur 0 — `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1984)(Acornsoft)/Elite (1984)(Acornsoft).ssd`. Chargement par le clavier émulé — `*DISC`, `*EXEC !BOOT`, choix N, Espace, lancement F0 puis vue F2. Vol face à la planète Lave avec cockpit et étoiles. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20A/ScreenShots/Bbc.Micro.ModelA.Elite.Scene.F2.bmp). Contexte de départ — `States/Bbc.Micro.ModelA.Elite.json` du dossier machine.

Sur Elite, `TimedDriveBase` → `TimedDrive` donne **+18,92 % en interpréteur et +12,08 % en dynarec**. Les essais `ReadRuns` (−1,50 %) et `Packed` (+0,38 % dans la dispersion) ont été retirés. Les essais 6.3 utilisent ZDFS 0.90. Quatre champs transitoires du CPU diffèrent encore entre moteurs malgré la concordance du son et de la vidéo.

**Wide, retour des services x64.** A représente le témoin Chips `1A93E712180D`, B la version `170B1A7423A4`. Même bibliothèque Acorn `C537DBD5C405`. Sur les deux passages cumulés, 265,754 → 261,224 FPS (−1,70 %) pour les 300 premières trames et 315,748 → 316,506 FPS (+0,24 %) pour les 599 suivantes. Aucun gain en jeu établi. Les 135 contrôles CPU, cycles, vidéo et son concordent par passage avec le témoin dynarec `DriveClock`. [Mesures du code généré](../../../chips/Common/Dynarec.Performances.md).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | 202e33ad6f | [59.630](../../../../machines/Acorn/BBC%20Micro/Model%20A/memory-extensions.md) | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 53.299 | 16.206 | 318.795 | 73.374 | 304.410 | 59.704 |
| MAJ 2 | 973acc91b | 54.324 | 21.653 | 313.658 | 138.495 | 324.398 | 132.031 |
| MultiThread | 8c0115b814 | 55.429 | 54.404 | 321.909 | 257.673 | 319.533 | 265.588 |
| Blocs 16 | 4d2393fa5 + worktree | 53.268 | 53.964 | 317.660 | 277.672 | 320.705 | 278.451 |
| Astra 6.3 · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 294.610 | 230.904 |
| Astra 6.3 · Baseline · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 310.851 | 261.419 |
| Astra 6.3 · Baseline · ZDFS 0.90 · diagnostic · suite 599 images CRTC | 40bec9730f + worktree | — | — | — | — | 314.913 | 283.090 |
| Astra 6.3 · Linear · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 319.116 | 257.694 |
| Astra 6.3 · Linear · ZDFS 0.90 · diagnostic · suite 599 images CRTC | 40bec9730f + worktree | — | — | — | — | 332.958 | 291.764 |
| Astra 6.3 · Status · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 329.393 | 279.476 |
| Astra 6.3 · Status · ZDFS 0.90 · diagnostic · suite 599 images CRTC | 40bec9730f + worktree | — | — | — | — | 325.321 | 319.620 |
| Astra 6.3 · TimedStatus · ZDFS 0.90 · 10 s + 30 s | 40bec9730f + worktree | — | — | — | — | 335.947 | 303.150 |
| Astra 6.3 · Pages · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 336.937 | 285.055 |
| Astra 6.3 · Pages · ZDFS 0.90 · diagnostic · suite 599 images CRTC | 40bec9730f + worktree | — | — | — | — | 335.623 | 313.869 |
| Astra 6.3 · Writeback · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 344.801 | 274.872 |
| Astra 6.3 · Writeback · ZDFS 0.90 · diagnostic · suite 599 images CRTC | 40bec9730f + worktree | — | — | — | — | 349.559 | 316.132 |
| Astra 6.3 · Exits · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 323.693 | 286.389 |
| Astra 6.3 · Exits · ZDFS 0.90 · diagnostic · suite 599 images CRTC | 40bec9730f + worktree | — | — | — | — | 342.053 | 316.185 |
| Astra 6.3 · TimedExits · ZDFS 0.90 · 10 s + 30 s | 40bec9730f + worktree | — | — | — | — | 328.318 | 303.551 |
| Astra 6.3 · ReadControl · ZDFS 0.90 · diagnostic · 599 images CRTC, D cumulé sur deux passages | 40bec9730f + worktree | — | — | — | — | 320.283 | 281.451 |
| Astra 6.3 · ReadRuns (retiré) · ZDFS 0.90 · diagnostic · 599 images CRTC, D cumulé sur deux passages | 40bec9730f + worktree | — | — | — | — | 317.757 | 277.230 |
| Astra 6.3 · Packed témoin · 300 trames · D cumulé sur deux passages | 40bec9730f + worktree | — | — | — | — | 293.949 | 236.422 |
| Astra 6.3 · Packed témoin · suite 599 trames · D cumulé sur deux passages | 40bec9730f + worktree | — | — | — | — | 272.404 | 264.196 |
| Astra 6.3 · Packed (retiré) · 300 trames · D cumulé sur deux passages | 40bec9730f + worktree | — | — | — | — | 286.506 | 242.821 |
| Astra 6.3 · Packed (retiré) · suite 599 trames · D cumulé sur deux passages | 40bec9730f + worktree | — | — | — | — | 294.038 | 265.209 |
| Astra 6.3 · DriveClock · 300 trames | 40bec9730f + worktree | — | — | — | — | 345.261 | 257.478 |
| Astra 6.3 · DriveClock · suite 599 trames | 40bec9730f + worktree | — | — | — | — | 352.054 | 306.944 |
| Astra 6.3 · TimedDriveBase · ZDFS 0.90 · 10 s + 30 s | 40bec9730f + worktree | — | — | — | — | 301.911 | 287.648 |
| Astra 6.3 · TimedDrive · ZDFS 0.90 · 10 s + 30 s | 40bec9730f + worktree | — | — | — | — | 359.023 | 322.387 |
| Astra 6.3 · Wide A1 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 273.983 |
| Astra 6.3 · Wide A1 · suite 599 trames | 40bec9730f + worktree | — | — | — | — | — | 315.976 |
| Astra 6.3 · Wide B1 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 253.673 |
| Astra 6.3 · Wide B1 · suite 599 trames | 40bec9730f + worktree | — | — | — | — | — | 308.991 |
| Astra 6.3 · Wide B2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 269.238 |
| Astra 6.3 · Wide B2 · suite 599 trames | 40bec9730f + worktree | — | — | — | — | — | 324.396 |
| Astra 6.3 · Wide A2 · 300 trames | 40bec9730f + worktree | — | — | — | — | — | 258.005 |
| Astra 6.3 · Wide A2 · suite 599 trames | 40bec9730f + worktree | — | — | — | — | — | 315.519 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

Le [rejeu du matériel](BBC.Micro.ModelA.Profilage.md) donne 17,090 ms CPU/image sur 256 images en Debug sans exécuter les instructions du CPU. Les temps de `TimedExits` couvrent les 24 dernières secondes du profil Release. Les appels imbriqués se recouvrent.

Sur le banc isolé de l’Intel 8271, la médiane Release passe de 8,24 à 1,66 ns/cycle au repos et de 23,35 à 23,15 ns/cycle en lecture. Seul le gain au repos se distingue de la dispersion.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | TimedDrive · ZDFS 0.90 · 10 s + 30 s | Release · ms/trame | 2,7853 | 3,1019 |
| Carte | `Tick` | TimedExits · cumul sur 24 s | 16 649,6 ms (73,1 %) | — |
| Vidéo | `Tick` | TimedExits · cumul sur 24 s | 7 545,6 ms (33,1 %) | — |
| Lecteur | `Intel8271Drive.TickCore` | TimedExits · cumul sur 24 s | 1 280,2 ms (5,6 %) | — |
| Son | `FlushPendingClock` | TimedExits · cumul sur 24 s | 707,2 ms (3,1 %) | — |
| 6502 → dynarec | `NativeRuntime.Invoke` | TimedExits · cumul sur 24 s | — | 22 939,8 ms (95,6 %) |
| Vidéo | `Video.RenderCachedScanout` | TimedExits · cumul sur 24 s | — | 763,8 ms (3,2 %) |
| Compilation x64 | `CompileX64Region` | TimedExits · cumul sur 24 s | — | 153,8 ms (0,6 %) |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
