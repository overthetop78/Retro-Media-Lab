# Game & Watch — Ball (Silver, AC-01) — tests FPS

## Machine testée

Version fonctionnelle C# de Ball dans NintendoEmu : logique Game A/Game B, LCD fixe et audio mono synthétisé, sans ROM ni SVG externe. Vidéo 1 671 × 1 080, 60 trames émulées/s, audio 44 100 Hz. Aucun interpréteur SM5A ni dynarec n'est exécuté dans ce moteur.

## Campagne FPS

Sources du worktree basé sur `0439fe2116`. Mesure sans limitation de vitesse, sur un parcours déterministe alternant 600 trames de Game A et 600 de Game B, avec commandes actives enregistrées avant chronométrage. Une restauration d'état ouvre chaque scène ; son coût est inclus. Dix secondes de chauffe, puis trente secondes de mesure par configuration, sans compilation concurrente. Le compteur FPS comprend les entrées, la logique, la production vidéo LCD et le PCM ; il exclut la fenêtre RML, sa présentation, les shaders et l'écriture des résultats.

Une empreinte des sorties vidéo/PCM est calculée avant chronométrage et comparée entre configurations. La production de son et l'absence de fin de partie sur les scènes rejouées sont vérifiées. Les allocations incluent les restaurations d'état au début de chaque scène. Un passage par configuration : aucune conclusion de gain entre configurations sans campagne supplémentaire.

| Tests | Debug | DebugOptimized | Release |
|---|---:|---:|---:|
| Ball fonctionnel · Game A + Game B | 19 296,025 | 21 163,797 | 21 032,866 |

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
