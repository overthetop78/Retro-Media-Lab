# BBC Micro Model B — constats et pistes

## Campagne de référence du 19 décembre 2026

Base Git `36107b1f96a804a04350301fc8e2940cd5003b0f`, worktree courant. Banc propre au Model B, configuration assemblée selon `CreateModelB()` du catalogue AcornEmu : RAM 32 Kio et E/S étendues.

Scénario Elite chargé et vérifié visuellement : cockpit et étoiles en vol, vue gauche F2. État propre au Model B conservé dans States ; capture dans ScreenShots. Les défauts seront consignés ici avec des pistes, sans code et sans correction de production.


| Configuration | Interpréteur (FPS) | Dynarec (FPS) |
|---|---:|---:|
| Debug | 48,480 | 12,353 |
| DebugOptimized | 280,355 | 65,527 |
| Release | 283,463 | 59,157 |

Aucun défaut d'émulation établi pendant la préparation de la scène.


## Débit du dynarec en Debug

Mesure : 12,353 FPS dynarec actif contre 48,480 FPS interpréteur ; 24 273 retraits de bindings pendant le passage. Aucune exception pendant ces deux mesures.

Pistes : coût des callbacks et des accès précis restants, échanges d'état du CPU, pression de l'arène native. Les FPS seuls ne permettent pas d'attribuer le coût à une cause précise. Les écritures RAM, la pile et le regroupement des instructions restent à examiner lors du chantier d'optimisation, sans correction dans cette campagne.


## Bilan des six passages

Même état Elite et même empreinte vidéo initiale dans les six JSON. Moteur natif effectivement actif pour les trois passages dynarec. Aucun échec d'émulation ni exception pendant les mesures ; cette campagne FPS ne constitue pas un contrôle exhaustif de fidélité.

Débit Release dynarec inférieur au passage DebugOptimized : 59,157 contre 65,527 FPS. Pistes : variation de charge hôte et différences du code généré/configuration. La charge n'étant pas isolée, aucune régression causale n'est établie.

Builds, état et capture conservés dans le dossier machine pour les comparaisons futures.
