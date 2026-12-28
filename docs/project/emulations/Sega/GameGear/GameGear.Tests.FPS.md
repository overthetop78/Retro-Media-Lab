# Game Gear — FPS et temps d’exécution

[Référentiel Sega · GameGear](../../Tests.Machines.FPS.Reference.md#gamegear) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Lemmings (World), Just Dig**, Game Gear Z80, VDP portable à 59,922743 Hz, profil ntsc-u et commandes intégrées. BIOS original `GameGear BIOS (E-U).rom` lu dans AppData. Cartouche `G:/Retro/Consoles/SEGA/Game Gear/Lemmings (World).gg` en lecture seule. Configuration `References/Input.GameGear.Lemmings.Reference.json`, avec profil ntsc-u et contexte nominal `States/GameGear.Lemmings.Nominal.state` du dossier machine. Creuseur attribué et terrain effectivement creusé. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../../../artifacts/Tests_Machines/Sega/GameGear/ScreenShots/GameGear.Lemmings.Scene.bmp).

Sur Lemmings, comparer les modes sur la même ligne. Le résultat historique de Sonic porte sur un autre jeu.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Sonic | aace0b6f89 | — | — | — | — | [4114.490](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — |
| Ancien · Lemmings · état A8A66F767FD6 | ae54dc7f9c | [286.614](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [463.915](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [3039.772](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3259.203](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 310.643 | 37.518 | 4973.338 | 251.905 | 5004.113 | 251.724 |
| Astra 6.3 · Registers · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 4205.22 | 1565.43 |
| Astra 6.3 · Regions · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 4378.907 | 1741.035 |
| Astra 6.3 · Fetch · 1 200 trames | 40bec9730f + worktree | — | — | — | — | 4641.624 | 1803.486 |
| Astra 6.3 · PageRead · 1200 trames | 40bec9730f + worktree | — | — | — | — | 4844.650 | 2387.998 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

[Profil Debug historique](GameGear.Surcouts.md) · Chips `A3E76E661DE9` · 7678 trames interprétées et 976 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | PageRead · 1200 trames | Release · ms/trame | 0,2064 | 0,4188 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 3,908 | 30,757 |
| Processus | Tous les threads | Debug · ms CPU/trame | 3,958 | 31,298 |
| Carte → Z80 | `SegaBoard.z80_run` | Pile · ms/trame | ≈ 1,565 (40,04 %) | ≈ 30,656 (99,67 %) |
| Z80 | `CpuZ80.RunNative` | Pile · ms/trame | — | ≈ 30,656 (99,67 %) |
| Carte → vidéo | `SegaBoard.render_line` | Pile · ms/trame | ≈ 2,254 (57,68 %) | — |
| VDP · couleurs | `Vdp.RemapLineCore` | Pile · ms/trame | ≈ 1,855 (47,48 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 26,371 (85,74 %) |
| Service du bus | `CallbackBridge.Dispatch` | Pile · ms/trame | — | ≈ 4,887 (15,89 %) |
| Fenêtre du bus Z80 | `ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion` | Pile · ms/trame | — | ≈ 6,619 (21,52 %) |
| VDP | `Vdp.remap_line_32` | Fonction seule · ms/trame | ≈ 1,094 (28,01 %) | ≈ 0,009 (0,03 %) |
| Z80 | `CpuZ80.Execute_op` | Fonction seule · ms/trame | ≈ 0,384 (9,82 %) | — |
| Service du bus | `CallbackBridge.Execute` | Fonction seule · ms/trame | — | ≈ 0,009 (0,03 %) |
| PSG intégré | Temps individuel non isolé | — | — | — |
