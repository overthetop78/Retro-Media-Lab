# Color TV-Game 15 — FPS et temps d’exécution

## Machine et commandes

NintendoEmu possède une board Color TV-Game 15 distincte de celle de la Color TV-Game 6. Le choix **CTG-15S / Mitsubishi M58815P** ou **CTG-15V / Mitsubishi M58816P** se trouve dans CPU. Ces circuits à logique fixe ne disposent pas d’un interpréteur CPU ou d’un dynarec.

Le sélecteur parcourt Tennis A, Tennis B, Hockey A, Hockey B, Volleyball A, Volleyball B, Ping-Pong et Tir. Les sept jeux de balle disposent du simple et du double ; le tir constitue le quinzième jeu annoncé. Aucun adversaire automatique n’est ajouté. Les deux molettes commandent les deux côtés ; le tir utilise la commande de tir de la console.

Manettes comporte **Options**, **Pad 1** et **Pad 2**. Les sept associations d’Options commandent le jeu suivant (F1), simple/double (F2), les tailles des raquettes (F3/F4), la vitesse (F5), la réinitialisation (Entrée) et le tir (Espace). Chaque pression ne bascule un interrupteur qu’une fois. Les deux pads proposent des axes analogiques ou une paire Gauche/Droite via les contrats GameInput/Emulation existants. Les associations sont modifiables dans la configuration RML.

L’image de console est `Assets/Machines/ColorTvGame15.png` dans Emulation.Nintendo. Les profils Options et molettes utilisent respectivement `nintendo-color-tv-game-15.png` et `nintendo-color-tv-game-15-paddle.png` dans les images de contrôleurs de l’App. La console vient d’une [photographie de Greg Dunlap, détourée par TKsdik8900](https://commons.wikimedia.org/wiki/File:Color_TV-Game_15_(background_removed).png), sous [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/). L’illustration de molette est un détourage généré à partir de cette référence.

## FPS

Les valeurs sont des FPS hôte sans limitation, hors présentation de l’application. Un tiret indique une mesure non effectuée.

| Tests | Révision | Debug | DebugOptimized | Release |
|---|---|---:|---:|---:|
| Logique fixe | CTG-15S · M58815P | 35420.547 | 133276.830 | 133408.075 |
| Logique fixe | CTG-15V · M58816P | 35622.082 | 133516.978 | 133769.388 |

**Campagne FPS du 29 décembre 2026 — `ab24702a33 + worktree`.** Les trois configurations du banc et leurs dépendances sont reconstruites avec `-t:Rebuild` dans `Current/`. Les six mesures sont exécutées successivement, sans compilation concurrente : **10 s de chauffe, puis 30 s de mesure** sur une nouvelle instance, graine **17**. Les quinze variantes se succèdent dans l’ordre du sélecteur (simple puis double, tir seul en dernier), avec réinitialisation toutes les **600 trames**, déplacement actif des molettes et pression de tir toutes les 90 trames. Les autres interrupteurs restent dans leur position normale.

La mesure comprend l’alimentation des entrées, la carte, la logique de jeu, la production de chaque image et du PCM ; elle exclut l’interface RML, les copies et shaders de présentation, ainsi que l’écriture des résultats. Il s’agit d’un passage par case, sans conclusion de gain entre configurations.

Avant chaque mesure, un parcours déterministe de 9 000 trames vérifie l’activité audio des quinze scènes et calcule une empreinte sur les images et le PCM aux trames 200 et 600 de chaque scène. Ces empreintes concordent entre Debug, DebugOptimized et Release pour chaque révision :

- CTG-15S : `500E35A990AAE5FBBEA0208CD56F812BE5EF05481DB39B406EF09C7D66E8C88D`.
- CTG-15V : `C3D2DE4A172F4FD547A26219B603825D387D645690AA91AB258BCDADF2D2B085`.

**0 octet alloué pendant chacun des six passages chronométrés.** Les six résultats bruts, durées et empreintes des assemblies sont conservés dans `Results/ColorTvGame15.Current.<configuration>.<révision>.json`. Le banc accepte les arguments `<configuration> <Ctg15S|Ctg15V> <référence Git>` ; sans argument, il effectue les contrôles d’intégration et les captures.

## Temps par puce et circuit

| Puce ou circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Board Color TV-Game 15 | Commandes et exécution | ms/trame | — |
| Mitsubishi M5881x | Logique de jeu | ms/trame | — |
| Mitsubishi M5881x | Image | ms/trame | — |
| Mitsubishi M5881x | Audio | ms/trame | — |

## Validation et limites

L’exécution sans arguments de `Benchmarks/ColorTvGame15.Validation.csproj` couvre les deux révisions, les quinze combinaisons officielles, la production audio, les captures de sortie, les huit positions du sélecteur, l’absence de bascule répétée lorsque la touche reste enfoncée, les onglets de commandes et les sorties SDK. Il ne constitue pas une comparaison avec une console réelle ni une validation visuelle des écrans de configuration RML.

Le moteur conserve une image fonctionnelle de 320 × 240, 60 trames/s et un son mono à 44 100 Hz. La géométrie, les rebonds particuliers et les temporisations du tir restent des approximations fonctionnelles ; ils ne sont pas certifiés conformes au silicium. Les bips sont synthétisés, sans fichier audio lu par la puce. Les références et les limites sont consignées dans `artifacts/References/Machines/Nintendo/ColorTvGame15/Sources.md`.

Les captures de validation se trouvent dans `artifacts/Tests_Machines/Nintendo/Color TV-Game 15/Captures/`. Les sorties de compilation du banc restent dans `artifacts/Tests_Machines/Nintendo/Color TV-Game 15/Current/{Debug,DebugOptimized,Release}/` ; aucun build de référence n’est modifié.

Validation du 29 décembre 2026 en DebugOptimized : **30 scènes de 600 trames réussies**, avec 30 captures PNG ; choix de puce, groupes de commandes, sélecteur, audio/vidéo SDK et nouvel allumage contrôlés. Les sorties vidéo/PCM de Color TV-Game 6 restent identiques pour les deux révisions à l’empreinte antérieure `E1AC7ED37D10720889F274A4332ACC7E0448660B891982516B73A0B7E1DCC8CC`. Aucun gain de FPS n’est déduit de ces contrôles fonctionnels.

Application DebugOptimized assemblée avec les **24 modules**, dont NintendoEmu, et présence de chaque assembly vérifiée. Exécutable : `build/DebugOptimized/Retro Media Lab/retromedialab.exe`. Les 14 contrôles d’intégration de Color TV-Game 6 passent également.
