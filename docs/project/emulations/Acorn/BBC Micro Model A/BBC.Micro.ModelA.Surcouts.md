# Détection des surcoûts — BBC Micro Model A

Commit source : `3f5bed545`. Lecture statique uniquement. Les FPS appartiennent au référentiel et aux résultats du banc ; ce document ne contient pas de mesures de performance.

## Synchronisations autour des appels natifs

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs`, méthode `Execute()`.

Chaque appel à `NativeRuntime.Run` exporte le contexte 6502 et le réimporte dans son `finally`. Ce travail peut être répété lorsque les sorties natives sont rapprochées. Le coût effectif et la fréquence de ces sorties ne sont pas établis par cette lecture. La synchronisation peut être nécessaire : aucune suppression systématique n'est proposée.

## Copie audio effectuée puis jetée par le banc

Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/Audio.cs`, méthode `DrainSamples()`.

```csharp
FlushPendingClock();
var samples = _samples.ToArray(); _samples.Clear(); return samples;
```

Le banc appelle `DrainAudio()` à chaque image et ne conserve pas le tableau retourné. Quand le tampon contient des échantillons, `ToArray()` effectue une copie et crée un tableau. Ce travail appartient au parcours du banc ; dans l'application, les données audio ont un consommateur. Il reste inclus dans le protocole actuel, identique sur ce point aux passages précédents. Aucun changement de production n'est appliqué.


## Pression du cache de code natif

Dans Mos.6502.Dynarec.Frontend.cs, Track limite le nombre de clés conservées, sans tenir compte de la taille des images natives. Dans Dynarec.Execution.cs, Install ne récupère aucun binding après un échec Capacity. La taille des blocs varie : la limite de clés ne garantit pas de rester dans la capacité de l’arène. Ce défaut peut interrompre l’exécution au lieu de libérer du code recompilable.

La récupération proposée est décrite dans le document de corrections Common. Sa fréquence, son coût et les causes exactes de l’occupation de l’arène ne sont pas mesurés ici.
