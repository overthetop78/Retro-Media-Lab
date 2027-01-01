# Game & Watch — Helmet

Série **Gold**, Nintendo, **CN-07 / CN-17**, 21 février 1981. Board propre à cet appareil, dans `NintendoEmu/Machines/GameAndWatch/Boards/Gold/Helmet/`.

## Émulation et commandes

Éviter les outils et rejoindre la porte lorsqu’elle est ouverte. Une traversée donne cinq points ; trois outils évités donnent un point. Trois collisions terminent la partie.

Flèches gauche / droite. Toutes les commandes passent par GameInput et sont réaffectables dans RML. Le panneau **Options** contient Game A (F1), Game B (F2), Time (T), Réveil (F3) et ACL (Entrée). Les touches de jeu règlent aussi les heures et minutes dans le mode de réglage.

Le code C# reproduit directement le jeu ; aucune ROM ni aucun SVG n’est à sélectionner. Le fond LCD, le décor fixe vectoriel couleur et les segments actifs sont composés dans la même image vidéo, puis transmis au rendu et aux shaders de RML. Le buzzer produit du PCM mono synthétisé, sans fichier sonore lu pendant le jeu.

L’horloge conserve l’heure réglée et ajoute le temps réel écoulé à la réouverture. Le réglage et l’activation du réveil persistent aussi. Le réveil dure une minute ; Time l’arrête. Pendant une partie, son animation est conservée sans interrompre le son du jeu.

Les états versionnés contiennent le jeu, ses événements en cours, les entrées, la suite pseudo-aléatoire, l’horloge/réveil et l’audio courant. La restauration vérifie les valeurs avant de modifier la board.

## FPS

Le moteur fonctionnel C# n’expose pas de choix interpréteur/dynarec.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 7736.758 | — | — | — |
| Fonctionnel C# · avant | afa19f43f5 + worktree | — | — | 7660.597 | — | — | — |
| Fonctionnel C# · après | afa19f43f5 + worktree | — | — | 11980.317 | — | — | — |
| Fonctionnel C# | 41733ba7c2 + worktree | — | — | 10867.851 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 36932.011 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 36565.639 | — | — | — |

## Validation fonctionnelle

**15 contrôles réussis en DebugOptimized** : sélection RML sans ROM, panneaux de commandes, touche F3 réservée au réveil, passage par le cœur NintendoEmu, réglage manuel de l’heure et du réveil, déclenchement à la minute réglée, arrêt par Time, score en Game A/B, fin de partie après trois erreurs, contrat vidéo/PCM et reprise identique de 600 trames (image, son et état final).

L’actualisation après fermeture est contrôlée avec un décalage UTC de **125 secondes** : l’heure réglée à 01:00 revient à 01:02:05, sans changer l’alarme réglée à 00:01.

Captures : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Helmet/Captures/` ; résultats structurés dans `Results/`. Ces validations portent sur la board et le cœur RML, pas sur une manipulation manuelle de toutes les fenêtres de l’application.

## Références et limites

- [Simulation fonctionnelle de référence, Itizso](https://itizso.itch.io/nintendo-helmet) : règles, transitions et positions des éléments.
- [Description du matériel et des segments LCD](https://github.com/mamedev/mame/blob/master/src/mame/handheld/hh_sm510.cpp).
- [Tracés LCD de référence](https://mdk.cab/game/gnw_helmet).

Les contours du décor et les segments LCD sont recalés ensemble depuis les coordonnées de la référence. La teinte du fond et les couleurs du décor sont relevées sur celle-ci. Les vitesses aux niveaux extrêmes et les bips n’ont pas été étalonnés sur un appareil physique ; les contrôles ci-dessus ne constituent pas une preuve d’identité matérielle.

Capture de contrôle avec tous les LCD allumés : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Helmet/Captures/Helmet.AllLcd.png`.
