# BBC Master ET — FPS et temps d’exécution

[Référentiel Acorn · BbcMasterET](../../Tests.Machines.FPS.Reference.md#bbcmasteret) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Rocket Raid (Acornsoft), conversion locale GameROM 1.10**, BBC Master ET, 65C12 2 MHz, RAM 128 Kio, PAL, Econet. ROM originales `Acorn Master ET MOS400.rom`, `Acorn Master ET BASIC4.rom`, `Acorn Master ET Terminal.rom`, `Acorn Master ET ANFS425.rom`, `saa5050` et `RocketRaid [unofficial] [GameROM v1.10].rom` lues directement dans AppData. GameROM en banque 0. Chargement `*ROCKET`, Espace puis vol au-dessus du terrain. Reprise commune — `States/Bbc.Master.ET.RocketRaid.json`. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Master%20ET/ScreenShots/Bbc.Master.ET.RocketRaid.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 47.277 | 10.343 | 279.330 | 72.796 | 278.940 | 70.234 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](BBC.Master.ET.Surcouts.md) · Chips `A3E76E661DE9` · 1346 trames interprétées et 291 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 22,299 | 103,299 |
| Processus | Tous les threads | Debug · ms CPU/trame | 23,043 | 103,361 |
| 65C12 | `Cpu6502.Step` | Pile · ms/trame | ≈ 21,951 (98,44 %) | — |
| 65C12 | `Cpu6502.ExecuteCmosPhase` | Pile · ms/trame | ≈ 20,925 (93,84 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 16,084 (72,13 %) | — |
| Lecture du bus | `Cpu6502.ReadCmosCycle` | Pile · ms/trame | ≈ 18,008 (80,76 %) | ≈ 0,289 (0,28 %) |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 11,265 (50,52 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 2,558 (11,47 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 2,451 (10,99 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 102,731 (99,45 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 1,095 (1,06 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 1,033 (1,00 %) |
| ULA série | `BbcSerialUla.ClockInputs` | Fonction seule · ms/trame | ≈ 0,894 (4,01 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,789 (3,54 %) | ≈ 0,021 (0,02 %) |
| BbcMicroMachine | `BbcMicroMachine.ReadBus` | Fonction seule · ms/trame | ≈ 0,731 (3,28 %) | — |
| 65C12 | `Cpu6502.StepCmos` | Fonction seule · ms/trame | ≈ 0,689 (3,09 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
