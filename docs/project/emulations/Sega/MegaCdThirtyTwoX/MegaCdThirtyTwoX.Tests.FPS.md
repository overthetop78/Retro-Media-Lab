# Mega-CD 32X — FPS et temps d’exécution

[Référentiel Sega · MegaCdThirtyTwoX](../../Tests.Machines.FPS.Reference.md#megacdthirtytwox) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Corpse Killer (Europe, Mega-CD 32X)**, montage Mega-CD I + 32X PAL, carte CD 837-8015 MCE1/LC8951, manette trois boutons. Scène Airstrip, ennemi devant le réticule et santé 99. Disque original `G:/Retro/Consoles/SEGA/Mega CD/Corpse Killer (Europe) (Mega-CD 32X)/Corpse Killer (Europe) (Mega-CD 32X).cue`, BIOS AppData `eu_mcd1_9210.bin` et trois BIOS 32X contrôlés selon le manifeste. Contexte `States/MegaCdThirtyTwoX.CorpseKiller.Reference.state` (37DB6122943317ACE893E80C202901B7A727FBC2AB6F3A36ED0C24685F7144DF), créé par démarrage et entrées manette normales. Deux M68000, Z80 et deux SH7095 sélectionnés selon le mode. [Capture](../../../../../artifacts/Tests_Machines/Sega/MegaCdThirtyTwoX/ScreenShots/MegaCdThirtyTwoX.CorpseKiller.Scene.bmp).

Les données du Mega-CD 32X proviennent des campagnes historiques. Les trois BIOS 32X manquaient lors de la campagne 6.3.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | aace0b6f89 | [30.770](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [33.500](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — | — | [224.240](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [127.550](../../Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Référence | 36107b1f9 + worktree | 9.736 | 1.159 | 97.810 | 6.953 | 89.554 | 6.989 |
| Astra 6.3 · BIOS 32X manquants | 40bec9730f + worktree | — | — | — | — | — | — |

## Temps par puce et par circuit

[Profil Debug historique](MegaCdThirtyTwoX.Surcouts.md) · Chips `BD588AA05903` · 269 trames interprétées et 30 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 111,636 | 1003,300 |
| Processus | Tous les threads | Debug · ms CPU/trame | 112,802 | 1008,333 |
| Synchronisation 32X | `Mega32X.Synchronize` | Pile · ms/trame | ≈ 82,856 (74,22 %) | ≈ 862,437 (85,96 %) |
| SH‑2 | `Sh7095.Execute` | Pile · ms/trame | ≈ 82,756 (74,13 %) | ≈ 862,236 (85,94 %) |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 876,082 (87,32 %) |
| VDP | `Vdp.merge` | Fonction seule · ms/trame | ≈ 3,941 (3,53 %) | ≈ 7,525 (0,75 %) |
| Carte Sega | `SegaBoard.Compose32XLine` | Fonction seule · ms/trame | ≈ 2,356 (2,11 %) | ≈ 2,809 (0,28 %) |
| Sh2 | `Sh2.ExecuteLoop` | Fonction seule · ms/trame | ≈ 0,614 (0,55 %) | — |
| Vdp32X | `Vdp32X.RenderLine` | Fonction seule · ms/trame | ≈ 0,391 (0,35 %) | ≈ 0,502 (0,05 %) |
| Z80, PWM du 315-5818 et RF5C164 | Temps individuel non isolé | — | — | — |
