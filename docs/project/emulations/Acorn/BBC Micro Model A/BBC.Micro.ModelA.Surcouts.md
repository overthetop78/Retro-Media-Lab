# Détection des surcoûts — BBC Micro Model A

Commit source : `4d582fea6`. Lecture statique uniquement. Les FPS appartiennent au référentiel et aux résultats du banc ; ce document ne contient pas de mesures de performance.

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


## Constructions IR et empreinte du cache

Dans RegionBuilder.Finish et RegionOptimizer, des List.ToArray() créent des tableaux temporaires avant les constructeurs IrBlock et IrRegion, qui effectuent eux-mêmes une copie privée. Ce sont des copies supplémentaires identifiables statiquement ; transmettre les listes sous forme de spans pendant l’appel permet de conserver la copie privée sans le tableau intermédiaire.

FingerprintWriter.Number appelle IncrementalHash.AppendData pour chaque entier de huit octets. Regrouper ces octets est une piste distincte, sous réserve de préserver leur ordre et l’empreinte finale.

La récupération de capacité du commit 4d582fea6 retire des bindings seulement sur un échec Capacity. Aucun compteur dédié ne permet de déduire sa fréquence à partir du nombre de captures. Les mesures se trouvent dans [le document de profilage](BBC.Micro.ModelA.Profilage.md), pas dans ce document de détection statique.

## Détection dans le raccordement temporel du dynarec

- Les instructions natives rapides appellent encore un service d’avancement pour chaque instruction ; ce service appelle le bus pour chaque cycle invité.
- `BbcMicro.ModelA.Board.Tick()` avance à chaque appel l’audio, la vidéo, les interfaces et les contrôleurs raccordés. Ce travail est effectué dans les callbacks du CPU et fait partie du temps inclusif observé sous le dynarec.
- Le contrat `ICpuBus.SupportsDeferredReadCycles` autorise le report de lectures pures ; il ne fournit pas une échéance matérielle permettant de regrouper plusieurs instructions avant synchronisation.
- Piste structurelle : un horizon matériel fourni par la carte, puis un avancement par lots jusqu’à cet horizon et une synchronisation avant les E/S et les interruptions observables. Ne pas supprimer arbitrairement des ticks ni retarder les interruptions pour augmenter les FPS.
- Les copies d’état restantes des helpers d’écriture et de lecture-modification-écriture sont un poste distinct de cet avancement matériel.

Les relevés chiffrés et les limites d’instrumentation figurent dans `BBC.Micro.ModelA.Profilage.md` et `docs/chips/CPU/MOS/Mos6502/Mos6502.Profilage.md`.

## Fragmentation des traductions aux reprises — traitement ajouté

Le frontend 6502 distinguait les recettes génériques de phase par leur PC physique, et les retours arbitraires de RTI pouvaient provoquer des compilations de suffixes de blocs déjà couverts. Les recettes non Opcode utilisent désormais une clé canonique, en gardant le PC physique dans leur état. Le raccordement aux entrées existantes après RTI suit le mécanisme de référence beebjit, avec une borne sur les étapes exceptionnelles et sans suppression des cycles matériels. Ces corrections sont décrites avec leur code dans le document MOS6502.

Le relevé du coût cycle par cycle précède ces corrections. Sa contribution actuelle devra être mesurée de nouveau avant de lui attribuer le ralentissement restant ; les nouveaux contrôles FPS sont distincts des anciens profils.

### Chemin natif : détections après les sauts et dépilages directs

Les sauts et dépilages usuels n'ont plus besoin de traverser le séquenceur géré cycle par cycle lorsqu'ils utilisent les pages directes. Les écritures répétées de A/X/Y/S/P dans l'état natif restent présentes malgré le cache SSA : elles sont traitées dans le lot en cours, avec snapshots avant/après service distincts. Les ticks du bus restent exécutés pour chaque cycle ; le regroupement des appels sans regroupement de ce travail n'a pas suffi à démontrer un bénéfice.

### Appels temporels du frontend au bus

Le coût dominant restant est situé dans les ticks de bus exécutés depuis les services directs. Le moteur Common ne décide pas du travail matériel de la machine. La piste structurelle est un horizon temporel et un avancement par segments fourni par le propriétaire du bus, avec arrêt aux événements observables et maintien du chemin canonique pour les accès matériels. Le contrat de pages directes existant ne fournit pas cet horizon. Les tentatives qui groupaient seulement les callbacks ou les copies de registres ont été retirées faute de gain démontré.

## Pourquoi le parcours natif reste-t-il lié au coût du bus ?

Le frontend traduit les opérations du CPU, mais demande encore au bus d'exécuter chaque cycle matériel. Le regroupement de plusieurs instructions ne supprime pas ce travail. La carte ne fournit pas encore d'horizon d'événement permettant de qualifier et d'avancer un segment stable en une seule opération. La vidéo, les fronts VIA, les entrées clavier et les sources d'interruption sont raccordés dans ce parcours ; les regrouper exige de conserver leur ordre observable, et non de sauter des ticks. Les mesures et contrôles de rejeu sont dans le document de profilage de cette machine.
