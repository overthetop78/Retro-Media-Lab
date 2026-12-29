# Computer TV-Game — CTG-HC10

## Matériel et raccordement

La board dédiée de NintendoEmu possède un CPU Mitsubishi M58710S compatible 8080A, une interface vidéo Mitsubishi M58741P, 256 octets de RAM et 512 octets de mémoire vidéo. Les deux puces sont autonomes : chacune reçoit un contrat de bus ou de mémoire implémenté par la board ; elles ne s’appellent jamais directement et ne connaissent pas l’émulateur.

Le programme de référence est celui de **Computer Othello arcade**, utilisé à la demande de l’utilisateur. Ses trois ROM de 1 024 octets ne sont pas présentées comme un dump domestique officiel. Les empreintes SHA-1 et la cartographie proviennent du [pilote MAME cothello](https://github.com/mamedev/mame/blob/master/src/mame/nintendo/cothello.cpp). Les fichiers sont dans `%APPDATA%/Retro Media Lab/Emulation/Machines/nintendo/ComputerTvGame/Firmware/` : `13.ic13`, `12.ic12`, `11.ic11`.

La cadence effective de 750 kHz reprend le calibrage approximatif de MAME ; elle ne représente pas une mesure de l’oscillateur matériel. L’attente HOLD du CPU n’est pas reproduite. La sortie vidéo est un bitmap monochrome teinté en vert, 64 × 192 pixels, affiché au rapport 4/3. Le bip est produit par un oscillateur logiciel, sans fichier audio ; sa fréquence de base et sa durée reprennent les approximations du pilote de référence. Aucun dynarec n’est actuellement implémenté pour ce CPU.

## Configuration et commandes

Le catalogue Nintendo de RML expose la machine, ses trois emplacements ROM, le CPU, la mémoire, la vidéo, l’audio et les commandes. Les sorties suivent NintendoEmu → SDK Emulation → présentation RML ; les réglages d’affichage et les shaders appartiennent à cette présentation.

Les [photographies et le manuel Before Mario](https://blog.beforemario.com/2011/02/computer-tv-game-tv-1980.html) montrent deux panneaux intégrés et les boutons centraux. Une image de la console est utilisée pour la machine et pour ses commandes, avec des zones propres à chacun des trois onglets.

| Onglet | Commandes par défaut |
|---|---|
| Options | A : F1 ; B : F2 ; C : F3 ; D : F4 ; reset : F5 ; comptage : F6 |
| Pad 1 — panneau gauche | Bas : flèche bas ; droite : flèche droite ; pose : Entrée ; passe : Maj droite |
| Pad 2 — panneau droit | Bas : S ; droite : D ; pose : Espace ; passe : Maj gauche |

Les associations sont modifiables par les contrats d’entrée du SDK et GameInput. A/B sont les modes à deux joueurs : le panneau gauche commence en A, le droit en B. C/D utilisent l’ordinateur à gauche ; l’humain commande le panneau droit. Les boutons SET gauche et droit sont raccordés aux bits 3 et 4 du programme. La validation attend la fin de la boucle logicielle de lecture des commandes ; une impulsion très courte peut ne pas être lue.

## Ressources

Les ressources sont classées dans `Model.resx`, `Hardware.resx`, `Controllers.resx`, `Emulators.resx`, `Help.resx`, `Error.resx` et `Emulation.resx`. `00-Base` contient toutes les clés et valeurs de référence ; `en-US` contient seulement les textes à traduire. Les 28 autres cultures ont exactement les clés d’`en-US`, sans recopier les invariants. Reset, Options, les directions et les autres commandes communes réutilisent leurs clés partagées.

## Validation fonctionnelle

Le 29 décembre 2026, le banc Debug a réussi **24 contrôles** : configuration des trois panneaux et des trois ROM, démarrage des quatre modes, image et audio via le SDK, déplacement du curseur, pose effective d’un cinquième pion depuis chacun des deux panneaux, reset à chaud et nouvel allumage après arrêt.

Trois contrôles permanents du M58710S sont également exécutés dans ce banc : arithmétique et drapeaux sur 1 048 576 combinaisons d’opérations/opérandes/retenue, addition décimale sur les 10 000 paires 00–99, et interruption différée après EI réveillant HALT avec vérification de la pile. Le projet général `RetroMediaLab.Chips.Tests` est actuellement bloqué à la compilation par des références SH-2/dynarec hors de ce périmètre ; les trois méthodes M58710S sont donc compilées et exécutées explicitement dans le banc ciblé, sans désactiver d’assertion.

Sept captures sont enregistrées dans `artifacts/Tests_Machines/Nintendo/Computer TV-Game/Captures/` : quatre modes, curseur déplacé et deux poses de pion. Les images initiales A/C et les images de recherche de placement ont été inspectées. Ces contrôles ne valident pas encore une partie complète ni l’affichage interactif dans l’App reconstruite.

Sources du banc : `artifacts/Tests_Machines/Nintendo/Computer TV-Game/Benchmarks/`. Builds : `Current/<configuration>/`. Résultats : `Results/ComputerTvGame.Validation.json` et `Results/ComputerTvGame.Current.<configuration>.json`. Aucune référence existante n’est modifiée.

## FPS

Mesures du 29 décembre 2026, worktree basé sur `ab24702a33`. Même scène : démarrage pendant 180 trames, sélection A pendant trois trames, puis 300 trames sans entrée. Chaque configuration reçoit 10 secondes de chauffe et 30 secondes de mesure. La carte entière, CPU, vidéo et bip sont exécutés ensemble ; l’interface RML, ses copies de présentation et ses shaders ne sont pas inclus. La cadence est débridée pour la mesure, sans modifier la fréquence émulée.

| Test | Debug | DebugOptimized | Release |
|---|---:|---:|---:|
| Board complète — interpréteur M58710S | 7 550,853 | 50 739,196 | 48 674,600 |

| Circuit mesuré | Debug, ms/trame | DebugOptimized, ms/trame | Release, ms/trame |
|---|---:|---:|---:|
| RunFrame complet de la board | 0,132435 | 0,019709 | 0,020545 |

Les temps par puce ne sont pas isolés dans cette campagne. L’empreinte vidéo initiale commune aux trois mesures est `0E66E674CF4EF7B07957CC8DB24241829FBE4BAD14009FE53B2943D3BE33097C`. Debug relève 40 octets d’allocation de banc, DebugOptimized et Release zéro, sur les 30 secondes. Ces valeurs ne constituent pas une comparaison avant/après optimisation.

## Build RML

Le 29 décembre 2026, `scripts/local-building.cmd --building=debugoptimized --modules=A` a terminé avec le code 0. La présence de l’exécutable `build/DebugOptimized/Retro Media Lab/retromedialab.exe`, des 24 modules, des deux images Computer TV-Game et du module Nintendo correspondant à la dernière assembly compilée a été vérifiée.

L’avertissement nullable Saturn signalé par ce build a ensuite été corrigé dans les sources à la demande de l’utilisateur, sans nouvelle compilation. Cette dernière correction ne fait donc pas partie du binaire Sega de ce build.
