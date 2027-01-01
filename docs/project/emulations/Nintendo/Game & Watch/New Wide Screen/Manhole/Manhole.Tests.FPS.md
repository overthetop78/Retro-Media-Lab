# Game & Watch — Manhole — New Wide Screen

NH-103 (1983), puce Sharp SM510. Appareil distinct du Manhole Gold MH-06 : identité RML `GameAndWatchManholeNewWideScreen`, board et programme fixe propres. Vidéo 800 × 515 à 60 Hz émulés, PCM mono 44 100 Hz ; aucun fichier ROM ou SVG à sélectionner.

## FPS

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 436.876 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 30721.723 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 31763.809 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 31047.014 | — | — | — |


## Temps par circuit

| Circuit / route | Opération | Unité | Initial |
|---|---|---|---:|
| SM510 | Exécution, RAM, diviseur et sorties LCD/R | ms/trame | — |
| Board → dalle | Composition des segments et du décor vectoriel | ms/trame | — |
| Board → audio | Échantillonnage de R1 | ms/trame | — |

## Commandes et état

Pad 1 : haut gauche (Q), haut droite (P), bas gauche (A), bas droite (L). Options : Game A (F1), Game B (F2), Time (T), Alarm (F3), ACL (Entrée). Toutes les commandes passent par GameInput et sont reconfigurables dans les mécanismes existants de RML. L'image de commande est propre au NH-103.

Savestate courant version 1 : état autonome du SM510, charge LCD, sorties, phases, entrées et PCM. La pile conserve l'heure réglée + temps écoulé depuis la fermeture, les records A/B et l'alarme. La capture de pile normalise les échanges temporaires des records en avançant temporairement jusqu'à une frontière firmware, puis restaure le contexte intégral ; aucune compatibilité ancienne ajoutée.

## Vérifications et limites

25 contrôles DebugOptimized terminés : 662 étapes de RAM complète A/B sans instruction illégale, huit routes physiques de commandes, rejeu image/PCM de 180 trames par mode, scène animée et son actif, refus atomique d'un état tronqué, horloge émulée 125 s, fermeture simulée 125 s, records A/B, alarme et cœur RML. Le test de pile pendant le maintien B rencontre un échange des records et vérifie que l'état courant reste identique.

Résultats et captures dans `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Manhole/`. Les 107 groupes LCD sont inclus dans la capture tout allumé. Le décor imprimé est vectorisé, sa texture simplifiée. Partie complète et bonus à 300 points non vérifiés séparément. L'affichage dans l'application entière sera contrôlé lors de la livraison du lot.

Références : notice Nintendo et données de contrôle recensées dans `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/Manhole/Sources.md`.
