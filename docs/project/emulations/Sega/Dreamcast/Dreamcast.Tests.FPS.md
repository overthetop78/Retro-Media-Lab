# Dreamcast — FPS et temps d’exécution

[Référentiel Sega · Dreamcast](../../Tests.Machines.FPS.Reference.md#dreamcast) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

Dreamcast PAL, SH-4 200 MHz, RAM 16 Mio. Mortal Kombat Gold Europe v1.006, mode Practice, Cyrax contre Baraka dans Church. Contexte V65 obtenu par rejeu des menus, BIOS dc_boot.bin et dc_flash.bin originaux, manette Dreamcast au port 1, bouton A maintenu, rendu Direct3D11 synchrone 640 × 480. Reprise commune de trois appels interprétés, chauffe de 10 s puis mesure de 30 s. SH-4, ARM7DI et DSP AICA sélectionnés selon le mode. État et capture — artifacts/Tests_Machines/Sega/Dreamcast/States/ et ScreenShots/.

**Diagnostic uniquement.** Les séries `KeyBase` et `KeySync` incluent les compteurs. Comparer les moteurs à ratio identique. Les contrôles détectent des différences sur certaines images intermédiaires.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [14.243](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [94.884](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [136.230](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [156.732](../../../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 6.310 | 1.248 | 34.074 | 7.716 | 34.239 | 5.829 |
| Blocs 16 | 7192486ef + worktree | 9.732 | 20.292 | 84.706 | 58.869 | 87.378 | 57.022 |
| Optimisation 1 | af521cc5b + worktree | 10.683 | 30.671 | 85.509 | 84.398 | 90.802 | 90.864 |
| Refonte ×1 | 7bded0dc77 + worktree | 2.373 | 30.123 | 25.652 | 94.977 | 24.615 | 99.356 |
| Refonte ×8 | 7bded0dc77 + worktree | 10.763 | 104.586 | 96.871 | 348.631 | 96.838 | 353.188 |
| Refonte chip | 2b2cb4b93e + worktree | 10.164 | 91.862 | 87.524 | 272.720 | 87.605 | 288.721 |
| Refonte chip ×1 | 2b2cb4b93e + worktree | 1.986 | 24.982 | 20.759 | 80.048 | 20.993 | 81.566 |
| Astra 6.3 · KeyBase ×1 · diagnostic 600 trames | 40bec9730f + worktree | — | — | — | — | 19.642 | 51.657 |
| Astra 6.3 · KeySync ×1 · diagnostic 600 trames | 40bec9730f + worktree | — | — | — | — | 20.676 | 55.012 |
| Astra 6.3 · KeyBase ×8 · diagnostic 600 trames | 40bec9730f + worktree | — | — | — | — | 81.285 | 72.693 |
| Astra 6.3 · KeySync ×8 · diagnostic 600 trames | 40bec9730f + worktree | — | — | — | — | 82.633 | 88.560 |

## Temps par puce et par circuit

Pour la machine entière en Release, la durée moyenne en ms par trame vaut 1 000 / FPS.

Le [profil des boucles SH‑4](Dreamcast.Corrections.md#inspection-des-boucles-réelles-du-sh-4-debug-dynarec) porte sur 57 010 553 instructions invitées. Les appels sont inclus dans la durée d’exécution.

[Profil Debug historique](Dreamcast.Surcouts.md) · Chips `FD4DB29B6311` · 179 trames interprétées et 37 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| **Machine entière** | KeySync ×1 · diagnostic 600 trames | Release · ms/trame | 48,3653 | 18,1779 |
| **Machine entière** | KeySync ×8 · diagnostic 600 trames | Release · ms/trame | 12,1017 | 11,2918 |
| SH‑4 | Exécution dans `Run` | Debug · ms cumulées | — | 8 402,704 |
| SH‑4 | Traduction des instructions | Debug · ms cumulées | — | 475,057 |
| SH‑4 | Écriture 32 bits | Debug · ms cumulées | — | 824,723 |
| SH‑4 | Transformation flottante | Debug · ms cumulées | — | 414,053 |
| SH‑4 | Prélecture | Debug · ms cumulées | — | 147,294 |
| SH‑4 | Produit scalaire | Debug · ms cumulées | — | 103,581 |
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 168,218 | 833,676 |
| Processus | Tous les threads | Debug · ms CPU/trame | 171,089 | 1264,358 |
| SH‑4 | `Sh4Execution.Run` | Pile · ms/trame | ≈ 166,065 (98,72 %) | ≈ 831,008 (99,68 %) |
| Horloge du SH‑4 | `Sh4Scheduler.Tick` | Pile · ms/trame | ≈ 80,021 (47,57 %) | — |
| ARM7DI | `Arm7Di.RunSelected` | Pile · ms/trame | ≈ 79,264 (47,12 %) | — |
| Dynarec commun | `ExecutionEngine.RunNative` | Pile · ms/trame | — | ≈ 679,279 (81,48 %) |
| Décision de compiler | `ExecutionEngine.ObserveForCompilation` | Pile · ms/trame | — | ≈ 92,288 (11,07 %) |
| Arm7Di | `Arm7Di.ExecuteInstruction` | Fonction seule · ms/trame | ≈ 49,809 (29,61 %) | — |
| Sh4Interpreter | `Sh4Interpreter.Run` | Fonction seule · ms/trame | ≈ 17,999 (10,70 %) | — |
| Sh4AddressSpace | `Sh4AddressSpace.Read16` | Fonction seule · ms/trame | ≈ 5,652 (3,36 %) | — |
| Sh4Context | `Sh4Context.GeneralRegister` | Fonction seule · ms/trame | ≈ 3,869 (2,30 %) | — |
| Holly, PowerVR2 et DSP AICA | Temps individuel non isolé | — | — | — |
