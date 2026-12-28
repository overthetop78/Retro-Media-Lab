# Acorn Atom — FPS et temps d’exécution

[Référentiel Acorn · AcornAtom](../../Tests.Machines.FPS.Reference.md#acornatom) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Galaxians (Aardvark, 1982), 12 Kio**, partie un joueur avec aliens et vaisseau. Atom 6502 1 MHz, RAM CPU 1 Kio, texte 5 Kio et vidéo 6 Kio. Disc Pack existant avec 8271 et RAM 3 Kio. MC6847 de base, horloge 3 579 545 Hz, 228 périodes par ligne et 262 lignes par champ. `Acorn Atom BASIC OS.bin`, `MC6847.bin` et `Acorn Atom DOS.bin` lus dans AppData. DSK originale locale `G:/Retro/Ordinateurs/Acorn/Acorn Atom/Disquettes/Games [DSK]/Galaxians (1982)(Aardvark)[12K]/Galaxians (1982)(Aardvark)[12K].dsk`, ouverte en lecture seule par MediaEngine. Chargement `*DOS`, `*RUN GALAXI`, 600 champs, touche A, puis 600 champs. Même démarrage rejoué avant chaque passage. Compteur de champs MC6847. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20Atom/ScreenShots/Acorn.Atom.Galaxians.Scene.bmp).

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 81.351 | 10.691 | 890.793 | 74.253 | 874.716 | 73.645 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.Atom.Surcouts.md) · Chips `A3E76E661DE9` · 2078 trames interprétées et 284 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 14,439 | 105,662 |
| Processus | Tous les threads | Debug · ms CPU/trame | 14,670 | 106,679 |
| 6502 | `Cpu6502.Step` | Pile · ms/trame | ≈ 14,322 (99,19 %) | ≈ 105,588 (99,93 %) |
| 6502 | `Cpu6502.ExecuteNmosPhase` | Pile · ms/trame | ≈ 11,297 (78,24 %) | — |
| 6502 | `Cpu6502.Clock` | Pile · ms/trame | ≈ 13,978 (96,81 %) | ≈ 105,577 (99,92 %) |
| Famille 6502 | `Cpu6502.RunClockCycle` | Pile · ms/trame | ≈ 12,480 (86,43 %) | ≈ 105,567 (99,91 %) |
| Famille 6502 | `Cpu6502.RunPortableClockPhase` | Pile · ms/trame | — | ≈ 105,567 (99,91 %) |
| Lecture du bus | `Cpu6502.ReadNmosCycle` | Pile · ms/trame | ≈ 9,912 (68,65 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 94,155 (89,11 %) |
| Contexte natif | `NativeSession.GetFrame` | Pile · ms/trame | — | ≈ 22,358 (21,16 %) |
| Mc6847 | `Mc6847.TryAdvanceStableHalfClocks` | Fonction seule · ms/trame | ≈ 1,328 (9,20 %) | ≈ 0,032 (0,03 %) |
| 6502 | `Cpu6502.ClockNmos` | Fonction seule · ms/trame | ≈ 1,047 (7,25 %) | — |
| AtomVideo | `AtomVideo.AdvanceClocks` | Fonction seule · ms/trame | ≈ 0,898 (6,22 %) | — |
| Mc6847DataPath | `Mc6847DataPath.Load` | Fonction seule · ms/trame | ≈ 0,702 (4,86 %) | — |
| 8255 et VIA 6522 | Temps individuel non isolé | — | — | — |
