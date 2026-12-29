# Color TV-Game 6 — FPS et temps d’exécution

## Machine et protocole

Émulateur **NintendoEmu**. Une seule machine, avec deux révisions sélectionnables : **CTG-6S / Mitsubishi M58815P** et **CTG-6V / Mitsubishi M58816P**.

Ces circuits à logique fixe n’exécutent pas de jeu d’instructions : il n’y a ni interpréteur CPU ni dynarec. Les trois colonnes mesurent l’exécution fonctionnelle de la carte et de sa puce.

Le relevé initial utilise une sortie de **320 × 240 pixels**, une cadence émulée de **60 images/s** et un son mono à **44 100 Hz**. Six scénarios couvrent volleyball, tennis et hockey, en simple et en double, avec entrées actives et changement de scénario toutes les **600 trames**. Graine aléatoire **17**, chauffe de **10 s**, puis mesure de **30 s**, sans limitation à la cadence réelle.

Banc : `artifacts/Tests_Machines/Nintendo/Color TV-Game 6/` ; sources dans `Benchmarks/`, builds dans `Current/{Debug,DebugOptimized,Release}/`, relevés dans `Results/` et images dans `Captures/`.

## FPS

Un tiret indique une mesure absente. Les valeurs sont des FPS hôte, pas la cadence vidéo de la console.

| Tests | Révision | Commit | Debug | DebugOptimized | Release |
|---|---|---|---:|---:|---:|
| Portage fonctionnel initial · logique fixe | CTG-6S · M58815P | ab24702a33 + worktree | 35981.927 | — | — |
| Courant · logique fixe | CTG-6S · M58815P | ab24702a33 + worktree | 35395.099 | 140409.973 | 133635.712 |
| Courant · logique fixe | CTG-6V · M58816P | ab24702a33 + worktree | 35836.129 | 134400.266 | 135833.087 |

Le relevé historique CTG-6S compte **1 079 458 trames en 30,0000056 s**. Il précède les changements d’intégration et la génération des bips.

**Campagne courante du 29 décembre 2026.** Les trois bancs et leurs dépendances sont reconstruits avec `-t:Rebuild` dans `Current/{Debug,DebugOptimized,Release}`. Un passage par case : **10 s de chauffe et 30 s de mesure**, avec le même protocole de six scénarios et les mêmes entrées. Les mesures sont exécutées successivement, sans compilation concurrente. Elles portent sur la carte et sa puce, **hors interface RML, présentation par shaders et modulation RF** ; elles ne mesurent pas les copies de trames et la présentation de l'application.

Chaque passage contrôle les six scénarios hors chronomètre. L'empreinte vidéo/PCM des sorties aux trames 200 et 600 est identique sur les six passages : `E1AC7ED37D10720889F274A4332ACC7E0448660B891982516B73A0B7E1DCC8CC`. Les passages Debug comptent **40 octets alloués au total**, correspondant au chronomètre du banc, et non à une allocation par trame ; DebugOptimized et Release comptent **0 octet alloué pendant la mesure**. Les résultats actuels et les empreintes des assemblies sont conservés dans `Results/ColorTvGame6.Current.<configuration>.<révision>.json`. Les captures communes restent dans `Captures/`.

Ces passages uniques donnent les cadences observées ; ils ne suffisent pas à établir une différence de performance reproductible entre DebugOptimized et Release. Le relevé initial utilise un autre traitement audio : aucun gain isolé n'est déduit de sa comparaison avec la campagne courante.

Résultat brut : [ColorTvGame6.Reference.Debug.Ctg6S.json](../../../../../artifacts/Tests_Machines/Nintendo/Color%20TV-Game%206/Results/ColorTvGame6.Reference.Debug.Ctg6S.json).

Assemblies du relevé :

- Chips SHA-256 : `0700B460E4FE06211A02D40347CBEF66CA95DB660DAA2EF7222EEC64A6B16227`.
- Emulation.Nintendo SHA-256 : `C8A8E45213FF307142D088B3F8F77E788CFC2D8DA3CAFC708B94269F6F7068EE`.

[Captures des scénarios](../../../../../artifacts/Tests_Machines/Nintendo/Color%20TV-Game%206/Captures/).

## Intégration RML

Le choix CTG-6S / M58815P ou CTG-6V / M58816P se fait dans **CPU**. La section **Manettes** comporte trois groupes : **Options**, **Pad 1** et **Pad 2**. Options associe des touches ou boutons aux commandes de jeu, simple/double, taille des deux raquettes, vitesse et réinitialisation. Pad 1 et Pad 2 associent chacun une molette à un axe analogique hôte ou à la paire Gauche/Droite. Le traitement des sources physiques réutilise GameInput et le SDK Emulation. Il n'y a pas d'adversaire automatique : deux joueurs contrôlent les deux côtés ; le mode double donne deux raquettes à chacun.

Une même illustration représente les commandes intégrées, avec des zones distinctes pour le panneau et les deux molettes. Fichiers : `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/ColorTvGame6.png` (512 × 246) et `src/RetroMediaLab.App/Assets/Controllers/nintendo-color-tv-game-6.png` (1024 × 492). Détourage d'une [photographie de Chapuisat, recadrée par MagentaGreen](https://commons.wikimedia.org/wiki/File:Nintendo_Color_TV_game_6_(Cut_out).jpg), [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/).

Les bips sont maintenant générés, sans fichier PCM embarqué. Leurs paramètres restent des estimations fonctionnelles tirées des effets de la référence logicielle, pas des mesures du silicium. Le relevé FPS initial ci-dessus précède ce changement.

Le contrôle `--check-integration` du banc existant vérifie la découverte NintendoEmu, le choix de puce, l'ordre et les libellés des trois groupes, la séparation des commandes, une bascule par pression avec relâchement, les sorties SDK audio/vidéo, les associations indépendantes, l'axe analogique avec retour au neutre, un nouvel allumage après arrêt et le raccordement M58816P : **14 contrôles réussis en Debug**. Il ne valide pas visuellement les écrans de l'application. La compilation du projet global de tests reste bloquée par des erreurs de contrats Acorn et Sega ; ces fichiers ne sont pas modifiés par cette intégration.

## Temps par puce et par circuit

Aucune mesure individuelle disponible. Les temps de carte, de logique de jeu, de vidéo et d’audio n’ont pas été isolés ; une absence de mesure ne signifie pas un coût nul.

| Puce ou circuit | Opération | Unité | Relevé initial |
|---|---|---|---:|
| Carte Color TV-Game 6 | Raccordement et exécution de la trame | ms/trame | — |
| Mitsubishi M5881x · modèle sélectionné | Logique de jeu | ms/trame | — |
| Mitsubishi M5881x · vidéo | Production de l’image | ms/trame | — |
| Mitsubishi M5881x · audio | Production du son | ms/trame | — |
