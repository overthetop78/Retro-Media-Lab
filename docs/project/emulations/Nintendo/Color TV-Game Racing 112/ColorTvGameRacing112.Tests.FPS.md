# Color TV-Game Racing 112 — état de l’intégration et mesures

## Matériel et commandes

La CTG-CR112 est une machine à logique fixe Nintendo/Mitsubishi. [Nintendo décrit sa conception par circuits, sans programmation logicielle](https://iwataasks.nintendo.com/interviews/clubn/game-and-watch-ball-reward/0/2/). Le circuit identifié est le **Mitsubishi M58820P** : le [document constructeur de janvier 1979, page 69](https://www.giho.mitsubishielectric.co.jp/giho/pdf/1979/7901.pdf#page=71) décrit son jeu de course, ses commandes par potentiomètre et ses sorties sonores ; l’[inventaire Pong Chips](https://dylanmikaylaferrier.wixsite.com/dylanandmikayla/pong-chips) le relie à cette console.

Le [manuel et les photographies de Before Mario](https://blog.beforemario.com/2011/05/nintendo-color-tv-game-racing-112-112.html) établissent le volant et le levier à deux rapports pour le solo, les deux molettes pour le jeu à deux, les sélecteurs de parcours et vitesse, ainsi que les quatre interrupteurs : zigzag, collisions avec les glissières, mauvaise route et trafic dense. Sept modes comptabilisés × seize combinaisons donnent les 112 variantes annoncées. Le [compte rendu japonais](https://news.denfaminicogamer.jp/kikakuthetower/190418a) indique une durée de 64 secondes.

## Intégration

Les contrats et réglages du panneau, les associations GameInput et leurs ressources traduites sont dans `Emulators/NintendoEmu/Machines/ColorTvGameRacing112/`. Options associe Entrée au départ/réinitialisation, F1 au parcours, F2 à la vitesse, F3 au zigzag, F4 aux glissières, F5 à la mauvaise route et F6 au trafic. Pad 1 associe W/S à la direction et Espace au levier ; Pad 2 utilise Haut/Bas. Les axes analogiques utilisent les contrats existants du SDK.

L’image de machine est préparée dans `Assets/Machines/ColorTvGameRacing112.png`, celle du panneau/volant dans les assets de contrôleurs de l’App. Ce sont des détourages générés à partir d’une [photographie de Frédéric Bisson](https://commons.wikimedia.org/wiki/File:Nintendo_-_Color_TV_Racing_112.jpg), [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/), avec retrait du fond et des câbles.

La board CTG-CR112 est indépendante des TV-Game 6/15. Elle possède le M58820P et l’appelle par son API publique ; la puce ne connaît ni la board ni NintendoEmu. La machine est enregistrée après les TV-Game 6 et 15. CPU affiche le circuit fixe, sans fréquence CPU ou choix de dynarec fictifs. L’image et le PCM passent par les contrats NintendoEmu/SDK et la présentation habituelle de RML, y compris les shaders.

Le modèle fonctionnel gère les sept modes et les quatre interrupteurs, le levier, la course de 64 secondes, le compteur de dépassements, les collisions, le moteur et un signal de fin synthétisés. La géométrie 320 × 240, la représentation à 60 trames/s, les valeurs numériques des vitesses, la pause de collision, les sprites et les fréquences audio sont **approximatifs et non calibrés sur le silicium**. Les images historiques guident le rendu ; aucun résultat n’est présenté comme une validation sur matériel réel.

## Contrôles fonctionnels

Le banc DebugOptimized a terminé 125 vérifications, dont les 112 combinaisons parcourues pendant une course complète de 64 secondes chacune. Il contrôle aussi les entrées GameInput, les collisions, la fin de course, la production audio/vidéo et l’indépendance des instances. Les sept captures représentent les sept modes de base ; les vues solo et deux joueurs ont été inspectées. Ces contrôles valident le modèle logiciel, sans certifier sa fidélité au circuit réel.

Résultat : `artifacts/Tests_Machines/Nintendo/Color TV-Game Racing 112/Results/Racing112.Validation.DebugOptimized.json`. Images : `artifacts/Tests_Machines/Nintendo/Color TV-Game Racing 112/Captures/`. Empreinte des scènes : `62E9069D9902E5E011B536E1FF462814964BCF5DF4D0F84C07DDD673A370770B`.

## Build de l’application

Le 29 décembre 2026, `scripts/local-building.cmd --building=debugoptimized --modules=A` a terminé avec le code de sortie 0. L’exécutable `build/DebugOptimized/Retro Media Lab/retromedialab.exe` et les assemblies des 24 modules sont présents, dont Nintendo. Le build inclut les images et les profils de commandes Racing 112. La présentation dans l’interface RML reste à vérifier visuellement ; les contrôles ci-dessus portent sur le cœur et ses contrats.

## FPS

Mesures du 29 décembre 2026 sur les sources du worktree basé sur `ab24702a33` : sept modes, 600 trames par mode, graine 17, quatre interrupteurs activés, direction et levier rejoués. Chaque configuration reçoit 10 secondes de chauffe et 30 secondes de mesure. Le banc mesure la carte et la puce, hors interface RML, copies de présentation et shaders. Il n’existe pas de dynarec pour cette logique fixe.

| Tests | Debug | DebugOptimized | Release |
|---|---:|---:|---:|
| Carte Racing 112 et logique de jeu | 23 272,148 | 94 161,221 | 86 609,170 |

Debug : 698 167 trames mesurées ; 143 563 248 octets alloués sur le thread mesuré. Les résultats détaillés sont dans `Results/Racing112.Current.Debug.json` sous le dossier du banc.

DebugOptimized : 2 824 837 trames ; aucun octet alloué sur le thread mesuré. Résultat : `Results/Racing112.Current.DebugOptimized.json`. Les empreintes image/audio correspondent à Debug.

Release : 2 598 279 trames ; aucun octet alloué sur le thread mesuré. Résultat : `Results/Racing112.Current.Release.json`. Les trois configurations produisent la même empreinte des scènes image/audio : `6F0F8E9DBBDEE34AE29E6FB62C1C6923C366401F6EFDAEC895DFF24A6C578005`. Il s’agit d’un passage par configuration ; l’écart entre DebugOptimized et Release n’a pas été confirmé par une comparaison alternée.

## Temps par puce et circuit

| Puce ou circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Carte Racing 112 | Raccordements | ms/trame | — |
| Mitsubishi M58820P | Jeu, image et audio | ms/trame | — |

Le banc est dans `artifacts/Tests_Machines/Nintendo/Color TV-Game Racing 112/Benchmarks/`, ses builds dans `Current/{Debug,DebugOptimized,Release}/`, les résultats dans `Results/` et les images dans `Captures/`. Aucun profilage séparé des circuits n’a été réalisé pendant cette campagne FPS.
