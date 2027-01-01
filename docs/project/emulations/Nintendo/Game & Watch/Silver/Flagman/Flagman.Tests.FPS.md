# Game & Watch — Flagman (Silver, FL-02) — tests

## Machine et commandes

Board propre à Flagman dans `NintendoEmu/Machines/GameAndWatch/Boards/Silver/Flagman/`. Le jeu est exécuté directement en C#, sans ROM ni SVG externe à sélectionner. Le matériel de référence possède un Sharp SM5A intégré ; aucun interpréteur ou dynarec fictif n'est proposé pour cette implémentation fonctionnelle.

Game A ajoute un élément à la séquence à chaque tour réussi et fait rejouer le même tour après une erreur. Game B demande le numéro affiché, avec une limite qui diminue selon le score. Trois erreurs terminent la partie. Les séquences longues réutilisent les positions selon la table de référence ; les compteurs reviennent à zéro après 99. Le maintien d'une touche ne répète pas la réponse et suspend la barre de délai pendant le maintien accepté.

Options contient Game A, Game B, Heure et ACL ; Pad 1 contient 1, 2, 3 et 4. Les associations passent par GameInput et sont modifiables. Clavier initial : F1/F2/T/Entrée et touches 1–4. Les mêmes images de console illustrent les commandes intégrées. Les libellés communs sont réutilisés ; nom du modèle et chiffres restent dans 00-Base.

L'horloge se règle avec 1 pour l'heure et 2 pour les minutes, avec répétition au maintien. Elle conserve l'heure choisie plus le temps écoulé à la fermeture de RML ; les meilleurs scores sont conservés avec elle. Le savestate version 1 restaure mode, séquence, essais, score, délais, commandes, horloge et phases audio ; l'image est recalculée.

## Intégration et séparation hôte/émulation

Game & Watch reste une seule racine de catalogue ; Silver contient Ball et Flagman. Le classement est déclaré dans `GameAndWatch.Catalog.cs`, les panneaux dans `Native.Panel.Catalog.cs`, et les visuels dans `Controller.Visual.Catalog.cs`. `Input.Functions.Visuals.cs` réalise seulement les consultations de catalogue.

Les définitions des commandes émulées appartiennent à `Emulation.Nintendo` et `Emulation.Sega`, dans leurs catalogues `Emulated.Peripheral.Catalog.cs`. Le SDK les transmet via `EmulationControllerChoice.EmulatedPeripherals`. Le catalogue et les mappings GameInput de `Infrastructure/Hardware` restent réservés aux périphériques hôtes. Les répliques USB physiques restent dans ce catalogue hôte.

## Validations

Résultats et captures du banc : `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Flagman/Results/` et `Captures/`. Les projets sont dans `Benchmarks/`, les binaires dans `Current/<configuration>/`. 24 contrôles réussis en DebugOptimized : catalogue Silver, absence de ROM, panneaux Options/Pad 1, quatre boutons, séparation des définitions hôtes/émulées, touches 1–4 via les contrats GameInput, lancement NintendoEmu, Game A jusqu’à quatre tours, Game B jusqu’à 65 points, maintien sans répétition, trois erreurs avant la fin de partie, horloge persistante et rejeu identique sur 240 trames (image, PCM, état final). Les captures Clock/GameA/GameB/GameOver sont conservées ; GameB a été inspectée visuellement. La compilation du banc termine sans erreur ni avertissement.

## FPS

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Référence | 476820ef3a + worktree | 10947.620 | — | 11814.326 | — | 12358.083 | — |
| 30/12/2026 | afa19f43f5 + worktree | — | — | 12863.297 | — | — | — |
| Fonctionnel C# · avant | afa19f43f5 + worktree | — | — | 12493.837 | — | — | — |
| Fonctionnel C# · après | afa19f43f5 + worktree | — | — | 12918.088 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 26946.133 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 28278.525 | — | — | — |

Mesure du 30/12/2026 : 10 s de chauffe et 30 s chronométrées, sans limite de vitesse. Rejeu Game A / Game B, 600 trames par scène, mêmes savestates et commandes entre configurations ; restauration incluse. Empreintes image/PCM vérifiées. Board, LCD et audio compris ; présentation RML et shaders exclus. Aucun dynarec disponible pour ces moteurs ; les colonnes Interpreter indiquent l’exécution C# actuelle. Résultats structurés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Flagman/Results/`.

Campagne du 29 décembre 2026, sur `476820ef3a` avec les modifications Flagman non commitées. Deux scènes Game A / Game B de 600 trames chacune, préparées puis rejouées depuis leurs savestates ; restauration toutes les 600 trames incluse dans le temps mesuré. Chauffe de 10 s puis mesure de 30 s par configuration, sans autre compilation simultanée. Board, commandes, horloge, rendu LCD et PCM inclus ; présentation RML et shaders exclus. Sortie 1 510 × 1 080, audio mono 44 100 Hz. Il s’agit du débit maximal du banc ; la vitesse normale du jeu reste 60 trames émulées/s. Aucun interpréteur/dynarec distinct pour cette implémentation fonctionnelle.

Trames mesurées (Debug / DebugOptimized / Release) : 328438 / 354435 / 370753. Allocations gérées du thread mesuré : 1950880 octets / 2051952 octets / 2145696 octets, comprenant les restaurations.

Les deux scènes restent actives, sans perte de vie, avec score non nul et production sonore. Empreinte SHA-256 commune des images et PCM échantillonnés aux trames 200 et 600 de chaque scène : `0FBA71ED5F8E867D7A25A5D8240B4038856CDBA187553CBDF25A7B68BDEA9376`. Ce contrôle porte sur ces points du rejeu, pas sur une certification matérielle. Une mesure par configuration, sans estimation de dispersion. Résultats bruts et empreintes des modules dans `Results/Flagman.Current.<configuration>.json`.

## Temps par circuit

| Circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Board Flagman | Jeu, commandes et horloge | ms/trame | — |
| LCD Flagman | Rendu fixe | ms/trame | — |
| Buzzer Flagman | Synthèse PCM | ms/trame | — |

## Références et limites

[Manuel original](https://datassette.s3.us-west-004.backblazeb2.com/manuais/flagman_silver_series.pdf), [description des règles Nintendo](https://www.nintendo.com/en-gb/Games/Nintendo-DSiWare/Game-Watch-Flagman-263313.html) et [référence fonctionnelle](https://github.com/gamesexplained/gamesexplained/tree/main/games/gnw/flagman). La sortie est de 1 510 × 1 080 à 60 trames émulées/s, audio mono 44 100 Hz. La précision temporelle est d'une trame ; les formes d'onde d'erreur/célébration et le test usine ne sont pas certifiés identiques au matériel. Le tableau FPS ne constitue pas un relevé de fidélité.

## Rendu LCD commun — 30 décembre 2026

Les tables graphiques, les chiffres et la sélection des segments restent propres à Flagman. Le tracé est maintenant assuré par `GameAndWatchLcdDisplay`, partagé avec les autres jeux. Le premier passage avant/après utilise les mêmes états et commandes Game A/B : 600 trames par scène, 10 s de chauffe et 30 s de mesure. Les empreintes image/PCM échantillonnées sont identiques. Les deux lignes ajoutées consignent les moyennes des deux passages avant et des deux passages après. La comparaison alternée est terminée. Résultats détaillés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Flagman/Results/Flagman.Renderer.*.DebugOptimized.json`.

Empreinte commune du rejeu contrôlé avant/après : `0FBA71ED5F8E867D7A25A5D8240B4038856CDBA187553CBDF25A7B68BDEA9376`. Images et PCM sont contrôlés aux trames 199 et 599 de chacune des deux scènes ; ce contrôle est échantillonné, pas une comparaison de chaque trame. Assembly Nintendo avant : `4EA4F4C6FB9E8EF8530BDF5C25A09881FB4C7C2E045E6BC21EE688C6998C87F8` ; après : `DC921C8F13BA91E8C6D0BCEF2803941D30FD442C6A190DC71A011DA3FAF0FBE8`. Mesure hors présentation RML et shaders, avec restauration toutes les 600 trames. Ces informations et les FPS restent consignés ici indépendamment des fichiers temporaires.

Passages avant / après / après / avant : **12147.670 / 13094.191 / 12741.986 / 12840.005 FPS**. Moyennes : **12493.837 → 12918.088 FPS (+3.40 %)**. Allocations normalisées : 5.794 octets/trame avant et 5.792 après. Les quatre empreintes image/PCM échantillonnées sont identiques. Le raccordement commun est conservé après acceptation de cette comparaison par l’utilisateur ; aucun gain global uniforme n’est revendiqué. Aucun temps par circuit mesuré lors de cette comparaison.
