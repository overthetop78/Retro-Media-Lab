# BBC Master ET — constats et pistes

## Configuration et scénario

Assemblage du profil ET de MasterFunctions : MOS 4.00, BASIC IV, Terminal banque 15, ANFS banque 8, GameROM Rocket Raid banque 0, Econet, 65C12 2 MHz et mémoire Master. Firmware original et GameROM locale lus directement dans AppData. La ROM du jeu est une conversion non officielle ; son identification est conservée explicitement.

La capture montre le vaisseau, les ennemis et le terrain en jeu après `*ROCKET` et Espace. Le contexte complet est enregistré via la capacité de sauvegarde existante. Aucune correction de production n'a été nécessaire pour ce démarrage. Les trois builds sont conservés dans Current.

## Mesures

Chauffe 10 s puis mesure 30 s, frames CRTC, même sauvegarde. Charge hôte non isolée. Base Git 36107b1f9 + worktree ; empreintes ROM, état, CPU, vidéo et DLL dans chaque JSON.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 47,277 | 10,343 |
| DebugOptimized | 279,330 | 72,796 |
| Release | 278,940 | 70,234 |

## Contrôle final et pistes

Les six passages partent du même état, avec les mêmes empreintes CPU et vidéo. Natif mesuré : Debug 7976 entrées, DebugOptimized 29495, Release 31228 ; zéro dans les trois modes interprétés. Les DLL correspondent aux empreintes publiées. Builds, état et captures conservés.

Le dynarec reste nettement plus lent dans les trois configurations. Pistes, sans nouvelle correction : coût des callbacks et synchronisations 6502, granularité des blocs, retraits/recompilations et interaction avec les échéances de la machine. Ces six mesures seules n'isolent pas leur contribution ni la charge hôte. Aucune régression fonctionnelle n'est constatée au chargement/restauration de la scène ; ceci n'est pas une validation exhaustive du jeu ou du PCM.
