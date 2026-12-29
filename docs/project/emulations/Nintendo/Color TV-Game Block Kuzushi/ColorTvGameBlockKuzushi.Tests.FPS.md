# Color TV-Game Block Kuzushi — CTG-BK6

## Matériel et intégration

La board dédiée possède le Mitsubishi M58821P : [identification du circuit](https://commons.wikimedia.org/wiki/File:M58821P.jpg). Le circuit ne connaît pas NintendoEmu ; seule son API publique reçoit les commandes. Les sorties image et audio passent par NintendoEmu, le SDK et les présentations de RML, avec leurs réglages et shaders habituels. Le circuit fixe est indiqué dans CPU ; aucun interpréteur ou dynarec fictif n’est proposé.

Les [scans du manuel](https://blog.beforemario.com/2011/05/nintendo-color-tv-game-block-kuzushi.html) décrivent les six jeux et les sélecteurs. Options contient la remise à zéro (Entrée), le jeu suivant (F1) et le nombre de balles 3/5/7 (F2). Pad 1 contient Gauche/Droite et Service (Espace). Ces associations sont modifiables par GameInput, avec axes analogiques, boutons et touches. La molette et le bouton étant intégrés, la même console illustre les deux onglets. [Photographie de départ](https://commons.wikimedia.org/wiki/File:Nintendo-Color-TV-Game-Blockbreaker-FL.jpg), Evan-Amos, domaine public ; détourage généré.

Le modèle couvre Block Out, Easy, Save, Through, Lighter et Killer : rangée retirée, protection destructible, traversée, quatre cibles, gardes, réserve de balles, deux tableaux pour les modes classiques, score précédent et compteur temporel. Les [captures matérielles](https://nicole.express/2024/ping-pong-all-night-long.html) et le manuel guident ces règles. Le [prototype ouvert](https://github.com/d-cglt/color-tv-game-simulator) a été consulté ; il ne valide pas les six variantes.

La représentation 320 × 240 à 60 trames/s, les trajectoires, la feinte, les fréquences et durées des bips, les couleurs et la chute finale sont des approximations fonctionnelles non calibrées sur le circuit réel. La modulation RF analogique n’est pas reproduite. Aucun résultat n’est présenté comme une certification de fidélité matérielle.

## Validation

Le 29 décembre 2026, le banc DebugOptimized a réussi 72 contrôles sur les 18 combinaisons (six jeux × trois sélections de balles) : dispositions, quatre cibles, production audio, destruction de briques, réserve illimitée des modes chronométrés, front du bouton de service, indépendance des instances et raccordement SDK. Les captures initiales et après 1 000 trames donnent 12 images ; les vues Block Out et Block Killer ont été inspectées. Ces contrôles ne prouvent pas encore chaque fin de partie ni la fidélité au silicium.

Résultat : `artifacts/Tests_Machines/Nintendo/Color TV-Game Block Kuzushi/Results/BlockKuzushi.Validation.DebugOptimized.json`. Empreinte des scènes : `AE96A70E00E58ED5C6CD11F26CB80243522E612299228375C882870325047E0E`. Les images sont dans `Captures/`, les builds dans `Current/<configuration>/`, les sources du banc dans `Benchmarks/`.

## Correction du compteur chronométré

Après le signalement utilisateur, le compteur Through/Killer a été recalé de 100 à 8 unités par seconde émulée, conformément au relevé des images horodatées de la [démonstration matérielle](https://www.youtube.com/watch?v=0FVHG6KmFV4). Ce nombre n’affiche pas des secondes. Le compteur commence au premier service et continue durant l’attente d’un service suivant. Le champ central conserve le résultat précédent.

Quatre contrôles supplémentaires vérifient l’arrêt avant service, 8 unités après 60 trames, 80 après 600 trames malgré la perte de balle, et le transfert du résultat au reset. Le banc DebugOptimized a été reconstruit et les 72 contrôles réussissent. Le rebuild RML décrit ci-dessous inclut cette correction, ainsi que le banc Current/DebugOptimized.

## Build RML

Le rebuild du 29 décembre 2026, après correction du compteur, par `scripts/local-building.cmd --building=debugoptimized --modules=A` a terminé avec le code 0. L’exécutable `build/DebugOptimized/Retro Media Lab/retromedialab.exe` et les assemblies des 24 modules sont présents. Les commandes et images sont compilées dans l’App. L’utilisateur a constaté l’affichage en jeu et le fonctionnement du résultat précédent ; la nouvelle cadence reste à essayer dans ce rebuild. Le seul avertissement C# relevé concerne une référence nullable préexistante dans `Saturn.Scsp.Host.cs`.

## FPS

Mesures du 29 décembre 2026 sur les sources du worktree basé sur `ab24702a33`, après correction du compteur. Six modes, 600 trames par mode, trois balles, service automatique à l’attente et déplacement déterministe de la molette suivant la balle. Chaque configuration reçoit 10 secondes de chauffe et 30 secondes de mesure. Le banc mesure la carte et la puce, hors interface RML, copies de présentation et shaders. Aucun dynarec ne s’applique à cette logique fixe.

| Tests | Debug | DebugOptimized | Release |
|---|---:|---:|---:|
| Carte Block Kuzushi et M58821P | 38 520,216 | 173 549,155 | 164 855,871 |

Debug : 1 155 610 trames mesurées ; 570 709 656 octets alloués sur le thread mesuré. Résultat détaillé : `artifacts/Tests_Machines/Nintendo/Color TV-Game Block Kuzushi/Results/BlockKuzushi.Current.Debug.json`.

DebugOptimized : 5 206 475 trames ; aucun octet alloué sur le thread mesuré. Résultat : `Results/BlockKuzushi.Current.DebugOptimized.json` sous le dossier du banc. L’empreinte image/audio correspond à Debug.

Release : 4 945 677 trames ; aucun octet alloué sur le thread mesuré. Résultat : `Results/BlockKuzushi.Current.Release.json`. Les trois configurations produisent la même empreinte des scènes image/audio : `E1D06BBE1AA5908ADA3D81861A3A82FC8029C5FABAA61CBEC9F6A3ACDAB6D033`. Il s’agit d’un passage par configuration ; l’écart DebugOptimized/Release n’a pas été confirmé par une comparaison alternée.

## Temps par puce et circuit

| Puce ou circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Carte CTG-BK6 | Raccordements | ms/trame | — |
| Mitsubishi M58821P | Jeu, vidéo et audio | ms/trame | — |

Aucun profilage séparé des circuits réalisé pendant cette campagne FPS.
