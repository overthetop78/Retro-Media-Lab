# BBC Master Compact — FPS et temps d’exécution

[Référentiel Acorn · BbcMasterCompact](../../Tests.Machines.FPS.Reference.md#bbcmastercompact) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Aqua Attack**, BBC Master Compact, 65C12 2 MHz, RAM 128 Kio, PAL, WD1770 et lecteur 3,5 pouces. ROM originales `Acorn Master Compact 5.10 mos.rom`, `basic4.rom`, `utils.rom`, `adfs.rom` et `saa5050` lues dans AppData. Disque `artifacts/References/Machines/Acorn/BBC Micro/b2/etc/discs/CompactWelcome.adl`, ADFS 640 Kio. Initialisation EEPROM puis reset demandé par le firmware. `*ADFS`, `*DIR $.WELCOME.GAMES.ARCADE`, `CHAIN "ATTACK"`, Espace et 60 frames. Scène sous-marine avec sprites. Même démarrage rejoué avant chaque passage. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/BBC%20Master%20Compact/ScreenShots/Bbc.Master.Compact.AquaAttack.Scene.bmp).

Sur les 300 trames de la série 6.3, les contrôles vidéo et PCM concordent. Les relevés du CPU diffèrent sur des champs transitoires.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 46.704 | 10.094 | 291.528 | 79.756 | 296.008 | 80.129 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 282.850 | 105.151 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](BBC.Master.Compact.Surcouts.md) · Chips `A3E76E661DE9` · 1318 trames interprétées et 280 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | diagnostic · 300 trames | Release · ms/trame | 3,5354 | 9,5101 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 22,769 | 107,286 |
| Processus | Tous les threads | Debug · ms CPU/trame | 23,556 | 110,547 |
| 65C12 | `Cpu6502.Step` | Pile · ms/trame | ≈ 22,503 (98,83 %) | — |
| 65C12 | `Cpu6502.ExecuteCmosPhase` | Pile · ms/trame | ≈ 21,037 (92,39 %) | — |
| Carte BBC | `BbcMicroMachine.Tick` | Pile · ms/trame | ≈ 16,057 (70,52 %) | — |
| Lecture du bus | `Cpu6502.ReadCmosCycle` | Pile · ms/trame | ≈ 19,138 (84,05 %) | ≈ 0,225 (0,21 %) |
| Circuit vidéo | `Video.Tick` | Pile · ms/trame | ≈ 11,651 (51,17 %) | — |
| CRTC 6845 | `Crtc6845.Tick` | Pile · ms/trame | ≈ 2,935 (12,89 %) | — |
| Lecteur | `Disks.Tick` | Pile · ms/trame | ≈ 1,585 (6,96 %) | — |
| SAA5050 | `TeletextSaa5050.ClockHalfDots` | Pile · ms/trame | ≈ 2,159 (9,48 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 106,245 (99,03 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 0,676 (0,63 %) |
| Service du bus | `CallbackBridge.Execute` | Pile · ms/trame | — | ≈ 0,601 (0,56 %) |
| Décision de compiler | `ExecutionEngine.ObserveForCompilation` | Pile · ms/trame | — | ≈ 0,665 (0,62 %) |
| 65C12 | `Cpu6502.StepCmos` | Fonction seule · ms/trame | ≈ 1,084 (4,76 %) | — |
| CRTC 6845 | `Crtc6845.PublishOutputs` | Fonction seule · ms/trame | ≈ 0,968 (4,25 %) | — |
| Vidéo | `Video.RefreshCrtcSignals` | Fonction seule · ms/trame | ≈ 0,669 (2,94 %) | — |
| BbcMicroMachine | `BbcMicroMachine.ReadBus` | Fonction seule · ms/trame | ≈ 0,608 (2,67 %) | — |
| VIA 6522 et SN76489A | Temps individuel non isolé | — | — | — |
