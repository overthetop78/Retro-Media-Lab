# Game & Watch — Ball (Silver, AC-01) — tests FPS

## Machine testée

Version fonctionnelle C# de Ball dans NintendoEmu : logique Game A/Game B, LCD fixe et audio mono synthétisé, sans ROM ni SVG externe. Vidéo 1 671 × 1 080, 60 trames émulées/s, audio 44 100 Hz. Aucun interpréteur SM5A ni dynarec n'est exécuté dans ce moteur.

## Campagne FPS

Sources du worktree basé sur `0439fe2116`. Mesure sans limitation de vitesse, sur un parcours déterministe alternant 600 trames de Game A et 600 de Game B, avec commandes actives enregistrées avant chronométrage. Une restauration d'état ouvre chaque scène ; son coût est inclus. Dix secondes de chauffe, puis trente secondes de mesure par configuration, sans compilation concurrente. Le compteur FPS comprend les entrées, la logique, la production vidéo LCD et le PCM ; il exclut la fenêtre RML, sa présentation, les shaders et l'écriture des résultats.

Une empreinte des sorties vidéo/PCM est calculée avant chronométrage et comparée entre configurations. La production de son et l'absence de fin de partie sur les scènes rejouées sont vérifiées. Les allocations incluent les restaurations d'état au début de chaque scène. Un passage par configuration : aucune conclusion de gain entre configurations sans campagne supplémentaire.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Référence | 0439fe2116 + worktree | 19296.025 | — | 21163.797 | — | 21032.866 | — |
| 30/12/2026 | afa19f43f5 + worktree | — | — | 21700.429 | — | — | — |
| Fonctionnel C# · avant | afa19f43f5 + worktree | — | — | 21721.101 | — | — | — |
| Fonctionnel C# · après | afa19f43f5 + worktree | — | — | 21085.295 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 54177.248 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 54602.920 | — | — | — |

Mesure du 30/12/2026 : 10 s de chauffe et 30 s chronométrées, sans limite de vitesse. Rejeu Game A / Game B, 600 trames par scène, mêmes savestates et commandes entre configurations ; restauration incluse. Empreintes image/PCM vérifiées. Board, LCD et audio compris ; présentation RML et shaders exclus. Aucun dynarec disponible pour ces moteurs ; les colonnes Interpreter indiquent l’exécution C# actuelle. Résultats structurés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Results/`.

## Temps par circuit

| Circuit | Opération | Unité | Initial |
|---|---|---|---:|
| Board Ball | Règles, commandes et horloge | ms/trame | — |
| LCD Ball | Composition vidéo | ms/trame | — |
| Buzzer Ball | Synthèse PCM | ms/trame | — |

Aucun profilage séparé des circuits demandé pour cette campagne FPS ; ces cases ne contiennent pas de valeurs déduites des FPS globaux.

## Fichiers

Banc : `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Benchmarks/` ; builds : `Current/<configuration>/` ; résultats : `Results/Ball.Current.<configuration>.json` ; images : `Captures/`. Le dossier Reference reste inchangé. Les essais ne créent pas de fenêtre ni de cœur en arrière-plan ; chaque board est libérée en sortie de son bloc `using`.

## Résultats du 29 décembre 2026

- **Debug** : 578 895 trames en 30.000738 s ; 3 288 720 octets alloués sur le thread mesuré. Résultat : `Results/Ball.Current.Debug.json`.
- **DebugOptimized** : 634 918 trames en 30.000194 s ; 3 609 072 octets alloués sur le thread mesuré. Résultat : `Results/Ball.Current.DebugOptimized.json`.
- **Release** : 631 002 trames en 30.000761 s ; 3 585 216 octets alloués sur le thread mesuré. Résultat : `Results/Ball.Current.Release.json`.

Les trois contrôles produisent la même empreinte des scènes image/PCM :

`56C296696DACD041E07E7861B4B78A4964FF98C31DFB1483241019339DC1CB04`

Les trois compilations réussissent sans erreur ni avertissement. Les scènes sont rejouées en jeu actif avec commandes et son ; aucun fichier ROM ou SVG externe n'est utilisé. Les allocations comprennent les restaurations du savestate toutes les 600 trames et ne décrivent donc pas uniquement une boucle continue sans restauration. Les empreintes des assemblies testées figurent dans les résultats JSON.

Il s'agit de FPS de calcul hors présentation RML, pas de la cadence affichée de l'appareil, qui reste de 60 trames émulées par seconde. La petite différence DebugOptimized/Release provient de passages distincts ; elle ne constitue pas un gain ou une régression démontrée. Aucun build Reference ni binaire de l'application n'a été remplacé par cette campagne.

## Rendu LCD commun — 30 décembre 2026

Les tables graphiques, les chiffres et la sélection des segments restent propres à Ball. Le tracé est maintenant assuré par `GameAndWatchLcdDisplay`, partagé avec les autres jeux. Le premier passage avant/après utilise les mêmes états et commandes Game A/B : 600 trames par scène, 10 s de chauffe et 30 s de mesure. Les empreintes image/PCM échantillonnées sont identiques. Les deux lignes ajoutées consignent les moyennes des deux passages avant et des deux passages après. La comparaison alternée est terminée. Résultats détaillés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Results/Ball.Renderer.*.DebugOptimized.json`.

Empreinte commune du rejeu contrôlé avant/après : `56C296696DACD041E07E7861B4B78A4964FF98C31DFB1483241019339DC1CB04`. Images et PCM sont contrôlés aux trames 199 et 599 de chacune des deux scènes ; ce contrôle est échantillonné, pas une comparaison de chaque trame. Assembly Nintendo avant : `4EA4F4C6FB9E8EF8530BDF5C25A09881FB4C7C2E045E6BC21EE688C6998C87F8` ; après : `DC921C8F13BA91E8C6D0BCEF2803941D30FD442C6A190DC71A011DA3FAF0FBE8`. Mesure hors présentation RML et shaders, avec restauration toutes les 600 trames. Ces informations et les FPS restent consignés ici indépendamment des fichiers temporaires.

Passages avant / après / après / avant : **21587.631 / 20778.550 / 21392.039 / 21854.572 FPS**. Moyennes : **21721.101 → 21085.295 FPS (-2.93 %)**. Allocations normalisées : 5.682 octets/trame avant et 5.681 après. Les quatre empreintes image/PCM échantillonnées sont identiques. Le raccordement commun est conservé après acceptation de cette comparaison par l’utilisateur ; aucun gain global uniforme n’est revendiqué. Aucun temps par circuit mesuré lors de cette comparaison.
