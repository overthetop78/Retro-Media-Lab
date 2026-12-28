# Acorn A3000 — FPS et temps d’exécution

[Référentiel Acorn · AcornA3000](../../Tests.Machines.FPS.Reference.md#acorna3000) · [Inventaire des puces](Chips.Inventaire.md) · [Protocoles et contrôles](../../../../Asrta6.3-correction.md#references)

## FPS

**Elite (Hybrid Technology, 1991)**, A3000 ARM2 8 MHz, RAM 4 Mio, MEMC1A, VIDC, IOC et lecteur 0 WD177x. RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00. F12, Filer_Boot !System, Filer_Run !*lite, retour au bureau et clic Select sur le vaisseau Jameson. Mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles. Même démarrage et mêmes entrées rejoués. [Capture de la scène](../../../../../artifacts/Tests_Machines/Acorn/Acorn%20A3000/ScreenShots/A3000.Elite.Scene.bmp).

**Test courant du 28 décembre 2026.** Les trois builds sont produits dans `artifacts/Tests_Machines/Acorn/Acorn A3000/Current/{Debug,DebugOptimized,Release}`. Chaque passage rejoue le démarrage de RISC OS 3.11 et le lancement d’Elite en interpréteur, puis applique le moteur demandé avant 10 s de chauffe et 30 s de mesure. Les six passages retrouvent l’image initiale `8EE6B9E5EF4E` et le contexte CPU `63AB6A5052D7`, identiques à la référence historique. Le compteur natif est nul en interpréteur et positif en dynarec. Aucun échec du banc. Les captures finales Release des deux moteurs montrent l’introduction du jeu, alors que le départ montre le cockpit en vol : la séquence évolue pendant la mesure. Ces relevés ne valident donc pas une scène de vol fixe ni l’ensemble des comportements du jeu. Le son n’a pas été comparé. Les résultats bruts sont conservés dans `Results/A3000.Current.<configuration>.<moteur>.json`.

**Corrections ARM26 et lecteur.** La nouvelle ligne conserve le même firmware, média, fréquence, image initiale et contexte CPU que la référence. Le chemin de fetch natif publie uniquement les champs modifiés lors d'un fetch réussi ; les exports doublés sont retirés des méthodes internes. Les régions peuvent dépasser les deux mots du pipeline grâce à une lecture de code sans effet de bord, jusqu'à 32 instructions, chacune vérifiée avant exécution. Le lecteur arrêté avance par lots en conservant ses fractions d'horloge. Les 103 contrôles ciblés passent en Debug et Release. Les FPS mesurent l'ensemble des modifications ; ils n'isolent pas le gain de chaque point.

**Scène sauvegardée et RML.** Le dernier passage Release dynarec ajoute les API de sauvegarde, sans modifier la fréquence ni le chemin d'émulation mesuré. Il crée le cache natif `States/A3000.Elite.Scene.context` et vérifie une reprise identique après 12 trames. Le chargement ultérieur depuis ce fichier retrouve la même capture initiale. Les prochains passages utilisent ce cache au lieu du démarrage complet ; un cache incompatible est rejeté. Les cinq premiers passages de cette ligne ont rejoué le démarrage. [Raccordement des sauvegardes à RML et inventaire des autres Acorn](../Acorn.Sauvegardes.Etat.md). Les limites concernant la scène évolutive et l'absence de comparaison du son du jeu restent applicables.

**Firmwares installés.** RISC OS 2.00, 3.10 et 3.11 viennent des [archives 4corn](https://www.4corn.co.uk/aview.php?sPath=/roms) et se trouvent dans `%APPDATA%/Retro Media Lab/Emulation/Machines/acorn/Firmware`. Leurs SHA-1 sont respectivement `b82a78830dac386f9b649b6d32a34f9c6910546d`, `68533e0a93657a879c1697c04f32d517345b1a61` et `3487729e87bebc9cb51665838c27beff22f7b3bd`. Ces trois identités figurent déjà dans [AcornFirmware.OperatingSystem.cs](../../../../../src/RetroMediaLab.Emulation.Acorn/Common/Machines/Common/Dictionaries/AcornFirmware.OperatingSystem.cs) et [AcornArchimedesModel.cs](../../../../../src/RetroMediaLab.Emulation.Acorn/Common/Machines/Archimedes/Dictionaries/AcornArchimedesModel.cs), qui les classe comme officielles et compatibles pour cette famille. Seule la version 3.11 est utilisée pour ces six mesures. Son SHA-256 `E916A0B84A2C8D96D43731EC9A02C9DFF31312C95BCA725B2B60E7EB3BFE7384` correspond à la référence antérieure.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 18.962 | 10.545 | 185.326 | 97.030 | 178.322 | 97.629 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |
| Test courant A3000 | worktree courant | 17.480 | 14.546 | 149.278 | 124.175 | 150.813 | 127.612 |
| Corrections ARM26 et lecteur | 40ef7c0cc7 + worktree | 17.128 | 15.581 | 165.352 | 141.725 | 159.691 | 131.619 |

## Temps par puce et par circuit

[Profil Debug historique](Acorn.A3000.Surcouts.md) · Chips `A3E76E661DE9` · 443 trames interprétées et 294 en dynarec. `≈` indique une estimation du temps de présence sur le thread, obtenue en multipliant sa part des échantillons par la durée écoulée par trame. Les lignes « Pile » incluent les appels imbriqués. Ne pas additionner ces durées. Un tiret indique une mesure absente.

| Puce ou circuit | Opération ou série | Mesure | Interpréteur | Dynarec |
|---|---|---|---:|---:|
| Machine entière | Durée écoulée sous profilage | Debug · ms/trame | 67,722 | 102,255 |
| Processus | Tous les threads | Debug · ms CPU/trame | 68,813 | 105,230 |
| Dynarec commun | `ExecutionEngine.RunNative` | Fonction seule · ms/trame | — | ≈ 98,134 (95,97 %) |
| VIDC | `ArchimedesVidc.PixelClock` | Fonction seule · ms/trame | ≈ 2,540 (3,75 %) | ≈ 0,092 (0,09 %) |
| Horloge de la carte | `Machine.AdvanceMasterTicks` | Fonction seule · ms/trame | ≈ 2,255 (3,33 %) | ≈ 0,143 (0,14 %) |
| WD1770 | `Wd1770Drive.Tick` | Fonction seule · ms/trame | ≈ 1,097 (1,62 %) | — |
| MEMC | Temps individuel non isolé | — | — | — |
