# Game & Watch — Judge (Silver, IP-05) — tests

## Machine et commandes

Board propre à `Judge`, rangée dans `NintendoEmu/Machines/GameAndWatch/Boards/Silver/Judge/`. Exécution fonctionnelle directe en C#, sans ROM externe ni SVG interchangeable. Référence matérielle : Sharp SM5A intégré. Pas de mode interpréteur/dynarec artificiel pour cette implémentation.

Game A : joueur à droite contre adversaire automatique à gauche. Game B : deux joueurs. Réagir aux nombres en frappant si le sien est supérieur ou égal, sinon esquiver. Frappe réussie : 3 points ; esquive : 2 ; égalité avec frappes simultanées : 1 chacun ; mouvement erroné : 2 à l’adversaire, avec contre possible après une frappe erronée. Fin à 99 points.

Pad 1 (droite) : frapper/esquiver, ↑/↓. Pad 2 (gauche, Game B) : W/S. Deux panneaux de commandes distincts et une image commune de l’appareil. Options : Game A (F1), Game B (F2), Heure (T), ACL (Entrée). Les affectations sont modifiables dans RML et passent par GameInput et les contrats SDK. Les noms de machine sont invariants dans 00-Base ; les commandes communes réutilisent les traductions existantes. Frapper/esquiver ont été ajoutés via Argos puis corrigés dans les 28 langues pour éviter les contresens sur ces mots isolés.

## Vidéo, audio, horloge et états

Vidéo : 1 647 × 1 080, 60 trames émulées/s, écran fixe et éléments LCD composés dans le même tampon envoyé à RML et aux shaders. Le fond est une couleur LCD unie. Segments et traits fixes sont tracés à partir de contours vectoriels compilés dans le code ; les chemins sont préparés une seule fois à l’initialisation. Aucun PNG de segment ni archive graphique n’est embarqué. Le rendu commun est indépendant des règles de chaque board. Audio mono 44 100 Hz, 735 échantillons par trame, bips synthétisés sans fichier audio enregistré.

Réglage manuel de l’heure par les deux boutons en mode réglage ; conservation du réglage plus le temps écoulé hors de RML. Savestate version 1 : logique du jeu, commandes, compteurs, générateur de choix, horloge, phases audio et PCM courant ; le rendu est recalculé. Stockage fourni par RML, sans chemin AppData codé en dur.

## Validation

Banc : `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Judge/Benchmarks/`. Binaires dans `Current/DebugOptimized/`, résultats JSON dans `Results/`, PNG dans `Captures/`. 11 contrôles réussis en DebugOptimized le 29 décembre 2026. Horloge persistante vérifiée après fermeture ; le dossier temporaire utilisé est supprimé dans un bloc finally. Les contrôles portent sur l’intégration NintendoEmu, l’absence de sélecteur ROM, les panneaux de commande, l’horloge, les règles, les conditions de fin et un rejeu identique sur 600 trames après savestate (images et PCM échantillonnés chaque seconde, état final complet). Les captures Game A/B ont été inspectées visuellement.

Empreinte du rejeu contrôlé : `DFE91DBCC821F07F9E6215AEEF28BAEA268E2826B1840FB77524243B583B1720`.

## FPS

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 29021.255 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 72557.511 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 61164.516 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 54136.224 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 62032.627 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 63167.819 | — | — | — |

Mesure du 30/12/2026 : 10 s de chauffe et 30 s chronométrées, sans limite de vitesse. Rejeu Game A / Game B, 120 trames par scène, mêmes savestates et commandes entre configurations ; restauration incluse. Empreintes image/PCM vérifiées. Board, LCD et audio compris ; présentation RML et shaders exclus. Aucun dynarec disponible pour ces moteurs ; les colonnes Interpreter indiquent l’exécution C# actuelle. Résultats structurés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Judge/Results/`.


## Temps par circuit

| Circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Board Judge | Jeu et commandes | ms/trame | — |
| LCD | Composition vidéo | ms/trame | — |
| Buzzer | Synthèse PCM | ms/trame | — |

## Références et limites

Manuel, code de la simulation Flyzy (Joeri Thys) et positions graphiques conservés dans `artifacts/References/Machines/Nintendo/GameAndWatch/Silver/Judge/Sources.md`. Dessins crédités à Lee Robson (hydef), Nintendo et aux scans de Sean Riddle selon la référence. Règles exécutées directement, temporisations converties en trames à 60 Hz. Les effets sonores et les détails inférieurs à une trame ne sont pas certifiés identiques au circuit matériel. Les captures du banc valident la sortie vidéo ; elles ne constituent pas une capture de l’interface RML.

Références directes : [simulation de référence](https://flyzy67.itch.io/game-watch-judge), [manuel](https://github.com/joerithys/Game_and_Watch_html/blob/Game_and_Watch_html/judge_silver_manual.pdf).

Les illustrations de console utilisées dans le catalogue et les panneaux de commande restent des PNG ; elles ne servent pas à produire la vidéo du jeu.

Build complet DebugOptimized du 29 décembre 2026 réussi avec les 24 modules. Exécutable : `build/DebugOptimized/Retro Media Lab/retromedialab.exe`. Présence des trois modèles, des illustrations et des assemblies des 24 modules vérifiée. Les contrôles fonctionnels préexistants de Ball et Flagman passent aussi avec les catalogues actuels.
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 53291.727 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 57669.570 | — | — | — |
