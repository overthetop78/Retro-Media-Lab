# Game & Watch — Fire (Silver, RC-04) — tests

## Machine et commandes

Board propre à `Fire`, rangée dans `NintendoEmu/Machines/GameAndWatch/Boards/Silver/Fire/`. Exécution fonctionnelle directe en C#, sans ROM externe ni SVG interchangeable. Référence matérielle : Sharp SM5A intégré. Pas de mode interpréteur/dynarec artificiel pour cette implémentation.

Déplacer les pompiers sur trois positions pour assurer les trois rebonds et conduire les personnages à l’ambulance. Game A/B suivent leurs progressions distinctes. Un point par sauvetage et fin après trois chutes.

Pad 1 : gauche/droite, touches initiales ←/→. Options : Game A (F1), Game B (F2), Heure (T), ACL (Entrée). Les affectations sont modifiables dans RML et passent par GameInput et les contrats SDK. Les noms de machine sont invariants dans 00-Base ; les commandes communes réutilisent les traductions existantes. Frapper/esquiver ont été ajoutés via Argos puis corrigés dans les 28 langues pour éviter les contresens sur ces mots isolés.

## Vidéo, audio, horloge et états

Vidéo : 1 646 × 1 080, 60 trames émulées/s, écran fixe et éléments LCD composés dans le même tampon envoyé à RML et aux shaders. Le fond est une couleur LCD unie. Segments et traits fixes sont tracés à partir de contours vectoriels compilés dans le code ; les chemins sont préparés une seule fois à l’initialisation. Aucun PNG de segment ni archive graphique n’est embarqué. Le rendu commun est indépendant des règles de chaque board. Audio mono 44 100 Hz, 735 échantillons par trame, bips synthétisés sans fichier audio enregistré.

Réglage manuel de l’heure par les deux boutons en mode réglage ; conservation du réglage plus le temps écoulé hors de RML. Savestate version 1 : logique du jeu, commandes, compteurs, générateur de choix, horloge, phases audio et PCM courant ; le rendu est recalculé. Stockage fourni par RML, sans chemin AppData codé en dur.

## Validation

Banc : `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Fire/Benchmarks/`. Binaires dans `Current/DebugOptimized/`, résultats JSON dans `Results/`, PNG dans `Captures/`. 11 contrôles réussis en DebugOptimized le 29 décembre 2026. Horloge persistante vérifiée après fermeture ; le dossier temporaire utilisé est supprimé dans un bloc finally. Les contrôles portent sur l’intégration NintendoEmu, l’absence de sélecteur ROM, les panneaux de commande, l’horloge, les règles, les conditions de fin et un rejeu identique sur 600 trames après savestate (images et PCM échantillonnés chaque seconde, état final complet). Les captures Game A/B ont été inspectées visuellement.

Empreinte du rejeu contrôlé : `7ABAA07081CB9EF5344375D5AC2634F442F67CE7C2E6231201AE235754296336`.

## FPS

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 7630.030 | — | — | — |
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 14534.402 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 33868.723 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 41326.877 | — | — | — |

Mesure du 30/12/2026 : 10 s de chauffe et 30 s chronométrées, sans limite de vitesse. Rejeu Game A / Game B, 120 trames par scène, mêmes savestates et commandes entre configurations ; restauration incluse. Empreintes image/PCM vérifiées. Board, LCD et audio compris ; présentation RML et shaders exclus. Aucun dynarec disponible pour ces moteurs ; les colonnes Interpreter indiquent l’exécution C# actuelle. Résultats structurés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Fire/Results/`.


## Comparaison avec les autres Silver — 30 décembre 2026

Fire atteint 7 630,030 FPS contre 29 021,255 pour Judge en DebugOptimized, sur la même assembly Nintendo et avec 10 secondes de chauffe puis 30 secondes de mesure. Ce rapport de 3,80 ne mesure pas une différence de vitesse du même travail : les scènes des deux jeux sont différentes.

Après substitution du nom du modèle, `RunFrame()` est identique dans Flagman, Vermin, Fire et Judge. Ball avance le jeu dans sa boucle d'échantillons audio. Les fichiers audio de Vermin, Fire et Judge sont identiques après substitution du nom du modèle et normalisation des espaces.

Les cinq jeux évitent le rendu lorsque `_dirty` est faux. Ils utilisent désormais le même `GameAndWatchLcdDisplay` : Ball et Flagman y transmettent leurs segments indexés, Vermin, Fire et Judge leurs groupes nommés. Les tables et le décodage restent propres à chaque jeu. Une recomposition efface, dessine puis copie l’image complète ; Fire évite désormais aussi les recompositions de segments inchangés.

Dans Judge, `FinishRound()` maintient le résultat pendant 132 trames ; durant cette phase, le jeu décrémente son compteur sans invalider systématiquement l'image. Fire déplace ses sauteurs, anime les pompiers et les effets, ce qui demande davantage de mises à jour. Son rendu redessine aussi les éléments fixes Back, Inlay et Ambu. Chaque copie complète de Fire représente 7 110 720 octets (1 646 × 1 080 × 4).

### Correction du rendu — 30 décembre 2026

Les appuis en butée ne demandent plus de rendu lorsque la pose reste identique ; les contacts et les sons continuent d'être traités. Une description compacte des segments visibles évite aussi de recomposer une image inchangée. Ce cache est dérivé, sans modification du format de savestate ni des temporisations du jeu.

Comparaison alternée avant / après / après / avant : **7994.608 / 14311.323 / 14757.481 / 8075.145 FPS**, en DebugOptimized. Moyenne avant **8034.876 FPS**, après **14534.402 FPS**, soit **+80.89 %**. Chaque passage conserve 10 s de chauffe, 30 s de mesure et les mêmes deux scènes enregistrées de 120 trames. La nouvelle ligne FPS contient la moyenne des deux passages après correction ; la ligne historique reste conservée.

Images et PCM des deux scènes identiques sur les quatre passages. Allocations normalisées : 62.769 octets/trame avant, 47.470 après. Ces allocations comprennent les restaurations du banc ; elles ne mesurent pas uniquement le rendu. Le bénéfice concerne cette correction combinée des invalidations et de la recomposition, sans attribution chiffrée à chacun des deux changements.

Assembly Nintendo avant : `A49620ED99C996883D2E180D4EEAD285169013EBEF4F19E35081F2396BD399E3` ; après : `4EA4F4C6FB9E8EF8530BDF5C25A09881FB4C7C2E045E6BC21EE688C6998C87F8`. Les résultats `Fire.BeforeA`, `Fire.AfterA`, `Fire.AfterB` et `Fire.BeforeB.DebugOptimized.json` sont conservés dans le dossier Results de la machine. Aucun temps par circuit n'est déduit artificiellement de ces FPS.

## Temps par circuit

| Circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Board Fire | Jeu et commandes | ms/trame | — |
| LCD | Composition vidéo | ms/trame | — |
| Buzzer | Synthèse PCM | ms/trame | — |

## Références et limites

Manuel, code de la simulation Flyzy (Joeri Thys) et positions graphiques conservés dans `artifacts/References/Machines/Nintendo/GameAndWatch/Silver/Fire/Sources.md`. Dessins crédités à Lee Robson (hydef), Nintendo et aux scans de Sean Riddle selon la référence. Règles exécutées directement, temporisations converties en trames à 60 Hz. Les effets sonores et les détails inférieurs à une trame ne sont pas certifiés identiques au circuit matériel. Les captures du banc valident la sortie vidéo ; elles ne constituent pas une capture de l’interface RML.

Références directes : [simulation de référence](https://games.rgg.land/itch/fire/), [manuel](https://games.rgg.land/itch/fire/manual/fire_silver_manual.pdf).

Les illustrations de console utilisées dans le catalogue et les panneaux de commande restent des PNG ; elles ne servent pas à produire la vidéo du jeu.

Build complet DebugOptimized du 29 décembre 2026 réussi avec les 24 modules. Exécutable : `build/DebugOptimized/Retro Media Lab/retromedialab.exe`. Présence des trois modèles, des illustrations et des assemblies des 24 modules vérifiée. Les contrôles fonctionnels préexistants de Ball et Flagman passent aussi avec les catalogues actuels.
