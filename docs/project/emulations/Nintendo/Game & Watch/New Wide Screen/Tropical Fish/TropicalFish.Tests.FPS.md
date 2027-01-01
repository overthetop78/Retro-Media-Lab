# Game & Watch — Tropical Fish — New Wide Screen

TF-104 (1985), puce Sharp SM510. Board et programme fixe propres. Vidéo 800 × 515 à 60 Hz émulés, PCM mono 44 100 Hz ; aucun fichier ROM ou SVG à sélectionner.

## FPS

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 342.735 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 14434.408 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 14407.135 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 14287.055 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 13072.427 | — | — | — |


## Temps par circuit

| Circuit / route | Opération | Unité | Initial |
|---|---|---|---:|
| SM510 | Exécution, RAM, diviseur et sorties LCD/R | ms/trame | — |
| Board → dalle | Composition des segments et du décor vectoriel | ms/trame | — |
| Board → audio | Échantillonnage de R1 | ms/trame | — |

## Commandes et état

Pad 1 : gauche/droite (flèches). Options : Game A (F1), Game B (F2), Time (T), Alarm (F3), ACL (Entrée). Toutes les commandes passent par GameInput et sont reconfigurables dans les mécanismes existants de RML. Les bits physiques de Game A/B sont respectivement S2=2/4. Les ressources communes des directions viennent de l'application ; les libellés de modèle invariants sont en 00-Base.

Savestate courant version 1 : état autonome du SM510, charge LCD, sorties, phases, entrées et PCM. La pile conserve l'heure réglée + temps écoulé depuis la fermeture, les records A/B et l'alarme. La capture lit les données après l'échange transitoire heure/alarme, puis restaure le contexte intégral. Le chargement applique les données à une frontière firmware cohérente.

## Vérifications et limites

24 contrôles DebugOptimized terminés : 662 étapes de RAM complète A/B sans instruction illégale, six routes physiques, rejeu image/PCM de 180 trames par mode, animation et son, refus atomique d'un état tronqué, horloge émulée 125 s, fermeture simulée 125 s, records A/B, alarme et cœur RML. Le contrôle pendant Alarm rencontre l'échange heure/alarme et vérifie l'heure réelle ainsi que l'absence de mutation du savestate. Comparaisons ciblées supplémentaires ClockAlarm : 331 étapes et 248 étapes avec données injectées.

Résultats et captures dans `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Tropical Fish/`. Les 116 groupes LCD sont inclus dans la capture tout allumé. Le décor imprimé est vectorisé, sa texture simplifiée. Partie complète et bonus à 300 points non vérifiés séparément. L'affichage dans l'application entière sera contrôlé lors de la livraison du lot.

Références : notice Nintendo et données de contrôle recensées dans `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/TropicalFish/Sources.md`.
