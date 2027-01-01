# Game & Watch — Donkey Kong Jr. — New Wide Screen

DJ-101 (1982), puce Sharp SM510. Une board propre à cet appareil, distinct des versions Table Top et Panorama. Programme fixe ; aucun fichier ROM ou SVG à sélectionner dans RML. Vidéo 800 × 515 à 60 Hz émulés, PCM mono 44 100 Hz.

## FPS

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 209.699 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 14528.820 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 14939.532 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 14052.327 | — | — | — |


## Temps par circuit

| Circuit / route | Opération | Unité | Initial |
|---|---|---|---:|
| SM510 | Exécution, RAM, diviseur et sorties LCD/R | ms/trame | — |
| Board → dalle | Composition des segments et du décor vectoriel | ms/trame | — |
| Board → audio | Échantillonnage de R1 | ms/trame | — |

## Commandes et état

Pad 1 : gauche/droite/haut/bas et saut, par GameInput ; touches par défaut : flèches et Espace. Options : Game A (F1), Game B (F2), Time (T), Alarm (F3), ACL (Entrée). Toutes sont reconfigurables par les mécanismes existants de RML. CPU expose la référence SM510 ; les libellés communs réutilisent leurs traductions existantes.

Savestate courant version 1 : état autonome du SM510, charge LCD, sorties, phases, entrées et PCM. La pile conserve l'heure réglée, son décalage, le temps écoulé depuis la fermeture, les records A/B et l'alarme.

## Vérifications et limites

Banc ciblé DebugOptimized : 331 étapes de RAM complète en Game A et 331 en Game B, aucune instruction illégale ; rejeu image/PCM de 180 trames par mode ; état tronqué refusé sans mutation ; horloge sur 125 secondes ; pile, records, alarme et raccordement vidéo/audio/savestate du cœur RML. Résultats et captures dans `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Donkey Kong Jr/`.

Les 94 groupes LCD sont inclus dans la capture tout allumé. Le décor imprimé est vectorisé ; la texture est simplifiée. Les parties complètes, le bonus à 300 points et les fins de toutes les cages ne sont pas couverts par ce parcours court. L'affichage dans l'application entière sera vérifié lors de la livraison complète du lot.

Références : notice Nintendo et données de contrôle recensées dans `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/DonkeyKongJr/Sources.md`.
