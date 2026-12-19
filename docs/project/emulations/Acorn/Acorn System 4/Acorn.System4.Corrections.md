# Acorn System 4 — constats et pistes

## Scénario et montage

Profil Standard6502 1 MHz, VDU40 SAA5050, RAM CPU 1 Kio et cartes RAM 2000–3FFF/C000–DFFF. Selon SystemFunctions et AcornSystemModel, ce profil réutilise le même DOS et la même carte CPU/VDU que le System 3 ; deux ports disquette sont proposés. Le banc reste propre au System 4.

Space Invaders est chargé depuis le disque Utilities original local : `ATBASIC`, `*USEx`, `LOAD "SPACEIN"`, `RUN`. Le qualificateur x est sélectionné par la commande DOS, sans modifier le disque. La capture montre les aliens et le canon. Aucune correction de production n'a été nécessaire. Le deuxième port n'est pas sollicité par cette scène.

Le contexte machine n'est pas exposé ; la même recette est rejouée avant chaque passage. Chauffe 10 s puis mesure 30 s, différence du compteur CRTC. Base Git 36107b1f9 + worktree, charge hôte non isolée ; empreintes ROM, disque, CPU et vidéo initiale dans chaque JSON.

## Mesures

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 82,816 | 14,227 |
| DebugOptimized | 745,195 | 90,015 |
| Release | 625,501 | 70,591 |

## Contrôle final et pistes

Les six passages partent avec les mêmes empreintes CPU et vidéo, disque et ROM. Zéro entrée native en interpréteur ; dynarec : 8536163 entrées Debug, 54008388 DebugOptimized, 42352419 Release. Les DLL correspondent aux empreintes publiées. Builds et captures conservés.

La lenteur du dynarec reste nette. Pistes : granularité de Step dans la boucle machine, retours natifs, synchronisations et callbacks du 6502, puis invalidation/recompilation. Aucun de ces coûts n'est isolé par les seuls compteurs. Aucune nouvelle optimisation appliquée. L'écart des FPS interprétés avec le System 3, dont ce scénario partage le montage effectif, ne prouve pas une différence architecturale entre modèles sous cette charge hôte. Le second lecteur et le PCM ne sont pas validés exhaustivement par cette scène.
