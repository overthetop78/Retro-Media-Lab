# BBC Micro Model B+ — FPS et temps d’exécution

[Référentiel Acorn · BbcMicroModelBPlus](../../Tests.Machines.FPS.Reference.md#bbcmicromodelbplus) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Acornsoft, 1984)**, BBC Micro Model B+ 64 Kio, 6502 NMOS 2 MHz, PAL, WD1770 et VIA utilisateur. Firmware `BBC B+ Acorn MOS v2.00 + BASIC II.rom`, `Acorn DFS v2.26 [variant 1] [1770].rom` et `saa5050` lus dans AppData. Lecteur 0 — `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1984)(Acornsoft)[!BOOT]/Elite (1984)(Acornsoft)[!BOOT].ssd`. Chargement `*DISC`, `*RUN !BOOT`, choix N, Espace, lancement F0 et vue F2. Vol en vue gauche avec cockpit et étoiles. État de départ — `States/Bbc.Micro.ModelBPlus.Elite.json`. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20B+/ScreenShots/Bbc.Micro.ModelBPlus.Elite.Scene.F2.bmp).

Sur les 300 trames de la série 6.3, les contrôles vidéo et PCM concordent. Les relevés du CPU diffèrent sur des champs transitoires.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 49.744 | 11.005 | 317.595 | 58.228 | 343.505 | 56.749 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 311.292 | 184.566 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](BBC.Micro.ModelBPlus.Surcouts.md) · Chips `9E391E8F8DDF` · 1379 trames interprétées et 291 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | diagnostic · 300 trames | Release · ms/trame | 3,2124 | 5,4181 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 21,766 | 103,168 |
| Processus | Tous les threads | Debug · ms CPU/trame | 22,582 | 114,207 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 21,511 (98,83 %) | — |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 20,815 (95,63 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 15,286 (70,23 %) | — |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 16,623 (76,37 %) | — |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 9,033 (41,50 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 1,650 (7,58 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 1,926 (8,85 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 99,970 (96,90 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 1,310 (1,27 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 1,217 (1,18 %) |
| Décision de compiler | `ExecutionEngine.ObserveForCompilation` | Pile · ms/trame | — | ≈ 2,373 (2,30 %) |
| WD1770 | `Wd1770Drive.Tick` | Fonction seule · ms/trame | ≈ 0,612 (2,81 %) | — |
| 6502 | `Cpu6502.Tick` | Fonction seule · ms/trame | ≈ 0,603 (2,77 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,566 (2,60 %) | — |
| BbcMicroMachine | `BbcMicroMachine.ReadBus` | Fonction seule · ms/trame | ≈ 0,557 (2,56 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
