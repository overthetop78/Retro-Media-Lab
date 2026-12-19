# Application des corrections des surcoûts

Référence : `757c535b0`. Proposition : `Tests.Machines.Surcouts.Corrections.md` fourni le 19 décembre 2026. Les pistes C ne sont pas des remplacements autorisés. Chaque intervention est isolée avant la suivante.

- [ ] A1 — VIDC
  - [x] Créer `artifacts/Tests_Chips/Video/Acorn/VIDC/Benchmarks/Vidc.Tables.Benchmark.csproj` et `Vidc.Tables.Benchmark.cs` : appeler les vrais getters et `SampleSound`, vérifier les 256 codes × 8 positions ; conserver les résultats JSON avant suppression du nouvel instrument temporaire.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/VIDC/Common/Constants/Vidc.Constants.cs` : matérialiser une fois les quatre tables, conserver les getters publics.
  - [x] Créer `artifacts/Tests_Chips/Video/Acorn/VIDC/Benchmarks/Vidc.Targeted.Tests.csproj` : compiler uniquement les tests VIDC existants et `Shared/Arm26.Test.Circuits.cs`, car les tests SH-2 obsolètes empêchent la compilation du projet complet ; supprimer ce projet après validation.
  - [x] Renommer le fichier initial `ArchimedesVidcConstants.cs` selon la convention à points ; son nom final après identification matérielle est `Vidc.Constants.cs`.
  - [x] Déplacer `src/RetroMediaLab.Chips/Video/Acorn/Archimedes/VIDC/` vers `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/VIDC/Common/`, renommer ses fichiers et types `ArchimedesVidc*` en `Vidc*`, les interfaces et l’énumération avec des noms de fichiers à points ; actualiser les namespaces et consommateurs `src/` et `tests/`.
  - [x] Déplacer les tests VIDC vers `tests/RetroMediaLab.Chips.Tests/CPU/ARM/ARM250/Modules/VLSI/VIDC/VL86C310/Vidc.Tests.cs` et le banc vers `artifacts/Tests_Chips/Video/VLSI/VIDC/VL86C310/` ; actualiser les liens de documentation courants et les projets ciblés.
  - [ ] Complément utilisateur — conserver les blocs physiquement intégrés dans l’ARM250
    - [ ] Créer `docs/chips/CPU/ARM/ARM250/Arm250.Integration.md` avec les responsabilités et le code avant/après du câblage intégré.
    - [ ] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Common/ARM26/Services/Arm26.Machine.cs` : câbler MEMC/IOC/VIDC dans la machine seulement pour les composants discrets ; conserver le câblage interne de `Arm250` pour A3010/A3020/A4000.
    - [ ] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Arm250.Integration.Tests.cs` et le projet ciblé temporaire `artifacts/Tests_Machines/Acorn/Acorn A3010/Benchmarks/Arm250.Integration.Tests.csproj` : vérifier les instances internes et les propriétaires des signaux sur les trois cartes, en Debug/Release ; supprimer le projet temporaire après consolidation.
    - [ ] Compléter `docs/chips/CPU/ARM/ARM250/Arm250.Integration.md` et les fiches A3010/A3020/A4000 avec les validations effectives.
    - [ ] Modifier le projet ciblé `artifacts/Tests_Machines/Acorn/Acorn A3010/Benchmarks/Arm250.Integration.Tests.csproj` pour réutiliser les bibliothèques de test gérées sans copier les runtimes natifs transitifs ; supprimer uniquement les copies natives créées par cet essai.
    - [ ] Déplacer la logique partagée VIDC vers `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/VIDC/Common/`, MEMC vers `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/MEMC/Common/` et IOC vers `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/IOC/Common/` ; renommer les moteurs en `VidcCore`, `MemcCore` et `IocCore`, avec constructeurs protégés et fichiers à points.
    - [ ] Créer les composants externes `Video/VLSI/VIDC/VL86C310/Services/Vl86C310.cs`, `Memory/VLSI/MEMC/VL86C110/Services/Vl86C110.cs`, `IO/VLSI/IOC/VL86C410/Services/Vl86C410.cs` ; créer les blocs internes `CPU/ARM/ARM250/Services/Video/Arm250.Vidc.cs`, `Services/Memory/Arm250.Memc.cs` et `Services/IO/Arm250.Ioc.cs`, tous dérivés de leur moteur commun sans duplication d’algorithme.
    - [ ] Modifier les types, imports, constructeurs et références dans `src/`, `tests/` et les bancs Acorn courants pour utiliser les composants externes ou les blocs intégrés selon leur montage réel ; compléter la documentation d’intégration et ses tests d’identité.
    - [ ] Déplacer les fichiers de tests MEMC, IOC et VIDC et le banc VIDC dans leurs familles VLSI respectives ; renommer `MemcTests.cs`, `IocTests.cs` et `VidcTests.cs` en noms à points et actualiser les projets ciblés, sans toucher les binaires de référence.
    - [ ] Supprimer les trois façades dérivées `CPU/ARM/ARM250/Services/{Memory/Arm250.Memc.cs,IO/Arm250.Ioc.cs,Video/Arm250.Vidc.cs}` créées pendant cette intervention ; mettre les implémentations complètes dans des classes privées imbriquées de `Arm250`, dans ces mêmes responsabilités et leurs partials contexte/vidéo/son/FIFO. Copier les constantes et énumérations nécessaires sous `ARM250`, sans référence aux services des puces externes.
    - [ ] Compléter les contrats matériels `IMemc`, `IIoc`, `IVidc` avec capture/restauration, puis modifier les accès de la carte et les bancs pour emprunter ces contrats sans convertir les blocs intégrés en puces externes ; adapter les assertions du test d’intégration pour vérifier le propriétaire `Arm250` et l’absence d’héritage des composants externes.
    - [ ] Créer `CPU/ARM/ARM250/Enums/Arm250.IoExtension.Register.cs`, `Constants/IO/Arm250.IoExtension.Constants.cs` et `Services/IO/Arm250.IoExtension.cs` : regrouper les réponses d’identification et l’acquittement imprimante de l’IOEB intégré ; modifier `Arm250.Board.Bus.cs` pour conserver seulement le décodage de carte et la fourniture des entrées externes. Conserver les valeurs et adresses actuelles.
    - [ ] Modifier les références courantes de `docs/`, les imports des tests reclassés, les projets ciblés et les sources directes des bancs Acorn ; mettre les noms et chemins en accord avec le montage réel. Identifier explicitement les correspondances de noms dans les relevés historiques, sans changer leurs chiffres.
    - [ ] Modifier `ARM250/Services/Arm250.cs` pour retirer les getters de modules et faire porter les contrats CPU/MEMC/IOC/VIDC par ARM250 lui-même ; créer les partials `Services/Ports/Arm250.{Cpu,Memory,IO,Video}.cs` pour acheminer chaque accès à ses champs privés. Compléter `Arm26.Cpu.Interface.cs` avec les opérations déjà utilisées par la machine, puis actualiser la carte, les tests et les bancs pour appeler la puce propriétaire.
    - [ ] Déplacer les trois contrats de module vers `CPU/ARM/ARM250/Interfaces/Arm250.{Memory,IO,Video}.Interface.cs`, les nommer `IArm250Memory`, `IArm250Io`, `IArm250Video` et actualiser toutes leurs références. Retirer les dépendances des blocs privés vers les services, constantes, énumérations et contrats des contrôleurs externes.
    - [ ] Modifier les constantes MEMC et VIDC et les blocs correspondants pour retirer toute référence à `Custom/Acorn/Archimedes/Hardware/Constants/ArchimedesHardwareConstants.cs`, en conservant exactement les valeurs utilisées.
    - [ ] Supprimer, individuellement et après vérification, les anciens dossiers devenus vides sous les chemins déplacés de `src`, `tests`, `docs` et du banc VIDC ; consigner les chemins dans ce suivi avant chaque suppression.
  - [ ] Créer `docs/chips/Video/VLSI/VIDC/VL86C310/Vidc.Validation.md` avec l’identification fabricant, les tests ciblés Debug/Release, les mesures avant/après et la décision de conservation ; créer les résultats intrinsèques sous `artifacts/Tests_Chips/Video/VLSI/VIDC/VL86C310/Results/`.
- [x] A2 — Mapping Z80 Sega
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Buses/Sega.Board.Chip.Wiring.cs` : cache d’égalité des quatre delegates par identité, sans changement des fenêtres mémoire.
  - [x] Compléter la documentation Sega concernée avec les tests du mapping et mesures avant/après isolées.
- [x] A3.1 — Combinaison VDP
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Rendering.cs` : spans de ligne dans `merge`, constante LUT dans le fichier de constantes existant.
  - [x] Compléter la fiche VDP avec les comparaisons LUT/alias, tests et mesures avant/après.
- [x] A3.2 — Sortie VDP 32 bits
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Rendering.cs` et ses constantes existantes : spans de ligne, calcul LCD inchangé.
  - [x] Compléter la fiche VDP avec la validation pixels/LCD/entrelacement et mesures isolées.
- [x] A4 — Télétexte System 3/4
  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Services/SystemVideo.Teletext.cs` : curseur par cellule visible et clipping, progression inchangée.
  - [x] Compléter les fiches System 3/4 avec validation du clipping et mesures isolées.
- [x] A5 — MC6847
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Motorola/M6847/6847/Services/Mc6847.StableClocks.cs` : sorties anticipées avant calcul des couleurs.
  - [x] Compléter la fiche MC6847/Atom avec tests et mesures isolées.
- [ ] B1 — Capacité du cache commun
  - [ ] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs`, `Jit.Binding.Registry.cs` et `Jit.Execution.Engine.cs` : retrait des seules entrées idle nécessaires, conserver `TrimIdle`.
  - [ ] Compléter les tests permanents du cache pour capacité, leases et fragmentation ; consigner les résultats et mesures isolées dans la fiche dynarec commune.
- [ ] B2 — Pointeur frame
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs` et `Jit.Execution.Run.cs` : acquisition et pointeur sous le même verrou, ancien contrat conservé.
  - [ ] Compléter les tests permanents de frame pour durée de vie, identité et capacité ; consigner les résultats et mesures isolées dans la fiche dynarec commune.
- [ ] B3 — Publication asynchrone
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs` : reporter la tête non terminée sans attente et préserver FIFO/erreurs/dispose.
  - [ ] Compléter les tests permanents de queue pour publication avant fin de Task ; consigner validation et limite du gain dans la fiche dynarec commune.
- [ ] Bilan
  - [ ] Compléter les fiches machines existantes avec les FPS avant/après des scénarios retenus, sans écraser les références historiques.
  - [ ] Modifier ce suivi avec les décisions finales ; supprimer uniquement les nouveaux instruments temporaires et leurs artefacts après consolidation, conserver les bancs et builds préexistants.

    - [x] Supprimer le dossier vide : src/RetroMediaLab.Chips/Video/Acorn/Archimedes

    - [x] Supprimer le dossier vide : src/RetroMediaLab.Chips/Memory/Acorn/Archimedes

    - [x] Supprimer le dossier vide : tests/RetroMediaLab.Chips.Tests/Video/Acorn/Archimedes

    - [x] Supprimer le dossier vide : tests/RetroMediaLab.Chips.Tests/Memory/Acorn/Archimedes

    - [x] Supprimer le dossier vide : artifacts/Tests_Chips/Video/Acorn

    - [x] Supprimer le dossier vide : src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/MEMC/Common/Interfaces

    - [x] Supprimer le dossier vide : src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/IOC/Common/Interfaces

- [x] Cartes propres à chaque machine — complément demandé
  - [x] Modifier `Machines/{A3010,A3020,A4000}/Board/Hardware/Arm250/Services/Arm250.Board*.cs`, leurs constantes et leurs constructeurs : supprimer le sélecteur multimodèle, conserver l'identifiant binaire de contexte de chaque carte et ses périphériques actuels ; supprimer leurs fichiers `Arm250.Board.Model.cs`.
  - [x] Modifier les cartes et constructeurs `Machines/{Archimedes,A3000,A3010,A3020,A4000}` pour ne construire que leur propre assemblage matériel ; retirer les fichiers d'assemblage ARM250 inutilisés d'Archimedes et A3000.
  - [x] Modifier les références des tests et bancs concernés pour les signatures des cartes propres à chaque machine, sans exécuter de campagne de tests.
- [x] Modifier `Functions/StorageFunctions.cs`, `Services/EmulatorCore.Disks.cs` et `tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmuDiskControllerTests.cs` : transmettre explicitement le modèle à la validation du média, au lieu de la variable `configuration` inexistante introduite pendant la séparation.

- [x] Finaliser le rangement et sa documentation
  - [x] Supprimer le dossier vide `src/RetroMediaLab.Chips/Memory/VLSI` après contrôle de son contenu.
  - [x] Supprimer le dossier vide `src/RetroMediaLab.Chips/IO/VLSI` après contrôle de son contenu.
  - [x] Supprimer le dossier vide `src/RetroMediaLab.Chips/Video/VLSI` après contrôle de son contenu.
  - [x] Supprimer le dossier vide `src/RetroMediaLab.Chips/Custom/Acorn/Archimedes/Hardware/Constants` après contrôle de son contenu.
  - [x] Supprimer le dossier vide `tests/RetroMediaLab.Chips.Tests/Memory/VLSI` après contrôle de son contenu.
  - [x] Supprimer le dossier vide `tests/RetroMediaLab.Chips.Tests/IO/VLSI` après contrôle de son contenu.
  - [x] Supprimer le dossier vide `tests/RetroMediaLab.Chips.Tests/Video/VLSI` après contrôle de son contenu.
  - [x] Modifier `docs/chips/CPU/ARM/ARM250/Arm250.Integration.md` pour décrire les accès via ARM250, les cinq cartes indépendantes, les contextes et les validations réellement exécutées.
  - [x] Supprimer le parent vide `src/RetroMediaLab.Chips/Custom/Acorn/Archimedes/Hardware`.
  - [x] Supprimer le parent vide `src/RetroMediaLab.Chips/Custom/Acorn/Archimedes`.
  - [x] Supprimer le parent vide `src/RetroMediaLab.Chips/Memory/Acorn`.
  - [x] Supprimer le parent vide `tests/RetroMediaLab.Chips.Tests/Memory/Acorn`.

- [x] A2 — Validation ciblée du cache de mapping
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Sega.Machine.Integration.Tests.cs` : vérifier sur Master System, Game Gear et Mega Drive les delegates distincts mais égaux, le changement de lecture/écriture et le retour au mapping RAM, avec libération de la carte dans `finally`.
  - [x] Compléter `docs/project/emulations/Sega/MasterSystem/MasterSystem.Surcouts.md` avec le remplacement effectivement appliqué, les contrôles exécutés et les mesures disponibles, sans annoncer de gain non mesuré.

- [x] A2 — Exécution isolée nécessaire après l’échec de compilation du projet global
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Arm250.Integration.Tests.cs` : libérer dans `finally` les instances via `IDisposable`, contrat réellement porté par les cinq cartes.
  - [x] Créer `artifacts/Tests_Emulation/Sega/SegaEmu/Benchmarks/Sega.Z80.Mapping.Tests.csproj` : compiler le fichier permanent de tests Sega existant avec les seules dépendances nécessaires, sans copier les runtimes natifs transitifs.
  - [x] Compléter la fiche Master System avec les résultats isolés Debug/Release et les erreurs hors périmètre du projet global.
  - [x] Supprimer `artifacts/Tests_Emulation/Sega/SegaEmu/Benchmarks/Sega.Z80.Mapping.Tests.csproj` et ses seuls fichiers temporaires `bin`/`obj` après consolidation.

- [x] A2 — Mesure intrinsèque avant/après
  - [x] Créer `artifacts/Tests_Emulation/Sega/SegaEmu/Benchmarks/Sega.Z80.Mapping.Benchmark.cs` et modifier le projet ciblé pour mesurer les consultations réelles de `TryGetNativeMemoryVersion`, après chauffe, sans réflexion dans la boucle ; consigner ns/appel et allocations.
  - [x] Modifier temporairement le seul bloc `NativeZ80RamMapped` de `Sega.Board.Chip.Wiring.cs` pour compiler la référence exacte sans cache en Debug/Release ; restaurer le code courant dans `finally`, conserver les deux DLL de travail sous `Tests_Emulation/Sega/SegaEmu/Baseline` jusqu’à consolidation.
  - [x] Compléter la fiche Master System avec les mesures A/B/B/A Debug/Release et les SHA-256 des DLL réellement exécutées.
  - [x] Supprimer le nouveau fichier de benchmark, les DLL de travail et les résultats bruts après consolidation ; conserver les tests permanents et les références préexistantes des machines.

- [x] A3.1 — Combinaison des plans VDP
  - [x] Créer `artifacts/Tests_Chips/Video/Sega/VDP/Temporary/Vdp.Merge.Before.{Debug,Release}.dll` à partir des deux DLL Chips courantes, pour comparer le seul changement de combinaison des plans.
  - [x] Créer `src/RetroMediaLab.Chips/Video/Sega/VDP/Constants/Vdp.Rendering.Constants.cs` avec `MergeLutEntries = 0x10000` : aucun fichier de constantes VDP équivalent n’existe actuellement.
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Rendering.cs` : appliquer la méthode `merge` à spans fournie au point A3.1, sans modifier les tables ni leurs priorités.
  - [x] Modifier les tests permanents VDP pour vérifier tous les couples LUT, les plages aliasées et les largeurs de ligne ; compléter la fiche du composant avec les résultats Debug/Release et les mesures isolées.
  - [x] Supprimer les seules copies DLL et instruments temporaires créés pour A3.1 après consolidation.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/VdpOutputTests.cs` : ajouter la comparaison exhaustive des six tables avec les 65 536 couples d’indices, les largeurs 256/320/336, l’alias sortie/second plan et les sentinelles ; vérifier les largeurs non positives du remplacement fourni.
  - [x] Créer `artifacts/Tests_Chips/Video/Sega/VDP/Benchmarks/Vdp.Rendering.Tests.csproj` pour compiler ce fichier permanent isolément, les autres tests Chips étant bloqués par leurs références SH-2 ; supprimer ce projet et ses sorties temporaires après consolidation.
  - [x] Créer `artifacts/Tests_Chips/Video/Sega/VDP/Benchmarks/Vdp.Merge.Benchmark.cs`, l’ajouter au projet ciblé et comparer les vrais appels `merge` A/B/B/A en Debug/Release, après chauffe ; reporter ns/ligne, allocations et empreintes de sortie dans la fiche VDP.
  - [x] Créer ou compléter la fiche VDP de validation avec les tests et mesures intrinsèques ; supprimer le fichier de benchmark et les sorties temporaires après consolidation.
  - [x] Créer `docs/chips/Video/Sega/VDP/Vdp.Rendering.Validation.md` avec le remplacement A3.1, son oracle LUT indépendant de la boucle, les résultats des 20 tests et le protocole de mesure avant/après.

- [x] A3.2 — Conversion de sortie VDP 32 bits
  - [x] Renommer les deux copies `Temporary/Vdp.Merge.After.{Debug,Release}.dll` en `Temporary/Vdp.Remap.Before.{Debug,Release}.dll` pour réutiliser les binaires A3.1 comme référence isolée du remappage.
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Constants/Vdp.Rendering.Constants.cs` : ajouter les six constantes `Remap*` du remplacement fourni, sans changer leurs valeurs.
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Rendering.cs` : remplacer uniquement `remap_line_32` par le code fourni ; préserver le calcul LCD et la sélection des lignes.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/VdpOutputTests.cs` : compléter la comparaison des 256 couleurs, pixels précédents, LCD, lignes négatives et deux parités entrelacées, avec pitch non minimal ; réutiliser le projet ciblé VDP existant.
  - [x] Créer `artifacts/Tests_Chips/Video/Sega/VDP/Benchmarks/Vdp.Remap.Benchmark.cs`, puis compléter `docs/chips/Video/Sega/VDP/Vdp.Rendering.Validation.md` avec les résultats isolés Debug/Release et les mesures A/B/B/A.
  - [x] Supprimer les seuls instruments et copies DLL temporaires A3.1/A3.2 après consolidation, en conservant les tests permanents et les références de machines préexistantes.

- [x] A4 — Télétexte System 3/4
  - [x] Créer `artifacts/Tests_Emulation/Acorn/SystemVideo/Temporary/System.Video.Before.{Debug,Release}.dll` depuis AcornEmu recompilé avant le changement A4, sans modifier les références de machines existantes.
  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Services/SystemVideo.Teletext.cs` : appliquer le remplacement `ClockTeletext` fourni, en conservant la progression du pipeline hors cadre.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmuSystemTests.cs` : comparer le framebuffer, le compteur de demi-points et tout l’état SAA5050 à l’ancienne boucle pour le clipping et les deux cellules de curseur.
  - [x] Créer `artifacts/Tests_Emulation/Acorn/SystemVideo/Benchmarks/System.Video.Tests.csproj` pour compiler le fichier permanent System existant isolément ; créer `artifacts/Tests_Emulation/Acorn/SystemVideo/Benchmarks/System.Video.Benchmark.cs` pour le vrai appel `ClockTeletext` et comparer les versions A/B/B/A en Debug/Release.
  - [x] Compléter `docs/project/emulations/Acorn/Acorn System 3/Acorn.System3.Surcouts.md` et `docs/project/emulations/Acorn/Acorn System 4/Acorn.System4.Surcouts.md` avec les résultats fonctionnels et intrinsèques, sans annoncer de gain FPS non mesuré.
  - [x] Supprimer le projet, le benchmark, les copies DLL et les sorties temporaires créés pour A4 après consolidation ; conserver les tests permanents et les références préexistantes.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Emulation/Acorn/SystemVideo`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Emulation/Acorn`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Emulation/Sega/SegaEmu`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Emulation/Sega`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Chips/Video/Sega/VDP`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Chips/Video/Sega`.

- [x] Traçabilité du code A2/A3/A4 appliqué
  - [x] Compléter `docs/project/emulations/Sega/MasterSystem/MasterSystem.Surcouts.md` avec le getter avant et le nouveau bloc de cache A2.
  - [x] Compléter `docs/chips/Video/Sega/VDP/Vdp.Rendering.Validation.md` avec les méthodes avant/après A3.1/A3.2 et les constantes ajoutées.
  - [x] Compléter les fiches `docs/project/emulations/Acorn/Acorn System 3/Acorn.System3.Surcouts.md` et `docs/project/emulations/Acorn/Acorn System 4/Acorn.System4.Surcouts.md` avec la méthode `ClockTeletext` avant/après A4.

- [x] A5 — Sorties anticipées MC6847
  - [x] Créer `artifacts/Tests_Chips/Video/Motorola/M6847/6847/Temporary/Mc6847.Before.{Debug,Release}.dll` depuis les deux DLL Chips courantes, pour comparer le seul changement A5.
  - [x] Modifier `src/RetroMediaLab.Chips/Video/Motorola/M6847/6847/Services/Mc6847.StableClocks.cs` : ajouter les trois sorties anticipées du remplacement fourni, sans changer les frontières, les couleurs ou les avances positives.
  - [x] Créer `artifacts/Tests_Chips/Video/Motorola/M6847/6847/Benchmarks/Mc6847.Targeted.Tests.csproj` pour exécuter les sept fichiers de tests permanents MC6847 existants en Debug/Release, sans ajouter de tests redondants.
  - [x] Créer `artifacts/Tests_Chips/Video/Motorola/M6847/6847/Benchmarks/Mc6847.Stable.Benchmark.cs` : mesurer les vrais appels à avance nulle et positive en Debug/Release A/B/B/A, avec état canonique rétabli hors de la logique émulée.
  - [x] Compléter `docs/chips/Video/Motorola/Mc6847/Mc6847.md` et `docs/project/emulations/Acorn/Acorn Atom/Acorn.Atom.Surcouts.md` avec code avant/après, tests, mesures et réserves.
  - [x] Supprimer les seules copies DLL, le projet et les instruments temporaires A5 après consolidation ; conserver les tests permanents et les références préexistantes.
  - [x] Modifier `artifacts/Tests_Chips/Video/Motorola/M6847/6847/Benchmarks/Mc6847.Stable.Benchmark.cs` pour inclure aussi le récepteur `AtomVideo.AdvanceClocks` sur des champs complets synthétiques : vérifier que les nouveaux branchements ne pénalisent pas la charge réelle de ce composant, sans lancer un nouveau banc de machine.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Chips/Video/Motorola/M6847/6847`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Chips/Video/Motorola/M6847`.
  - [x] Supprimer le dossier temporaire devenu vide `artifacts/Tests_Chips/Video/Motorola`.

- [ ] B1 — Récupération ciblée de capacité native
  - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Capacity.Before.{Debug,Release}.dll` depuis les deux DLL Chips courantes pour isoler B1.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs` : ajouter `TrimIdleForCapacity`, conserver `TrimIdle` et libérer chaque propriétaire hors du verrou du dictionnaire.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` : conserver le callback historique, ajouter le callback de capacité et appliquer le nouveau `ReclaimCapacity` fourni.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs` : raccorder `releaseIdleForCapacity: _code.TrimIdleForCapacity`.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` : compléter la récupération minimale, les régions fragmentées, les leases actives et les callbacks historique/nouveau ; conserver les tests de l’ancien constructeur.
  - [x] Créer les sorties isolées `artifacts/Tests_Chips/Common/Dynarec/Temporary/Validation/{bin,obj}/` depuis le projet existant `Jit.Corrections.Tests.csproj`, avec `ProposalLibraries` pointant sur les DLL courantes ; préserver ses builds préexistants.
  - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Jit.Capacity.Benchmark.cs` et `Capacity.Benchmark.targets` pour mesurer les demandes réelles de capacité et la réutilisation des entrées conservées A/B/B/A, sans modifier le projet existant.
  - [x] Compléter `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` avec code avant/après, tests, mesures et limites de B1.
  - [x] Supprimer les seules copies DLL, sources de benchmark et sorties isolées créées pour B1 après consolidation ; conserver le projet et les builds préexistants.

- [x] Autonomie complète des cinq machines ARM : supprimer leur configuration et leur création partagées.
  - [x] Créer dans src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Functions les trois fichiers Archimedes.Machine.{Functions,Firmware.Functions,Storage.Functions}.cs et dans Constants/Archimedes.Model.Constants.cs : reprendre les traitements existants pour cette seule machine, avec ses propres board, CMOS et lecteurs ; raccorder ses catalogues et ImageCreator directement à ces fonctions.
  - [x] Créer dans src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3000/Functions les trois fichiers A3000.Machine.{Functions,Firmware.Functions,Storage.Functions}.cs et dans Constants/A3000.Model.Constants.cs : reprendre les traitements existants pour cette seule machine, avec ses propres board, CMOS et lecteurs ; raccorder ses catalogues et ImageCreator directement à ces fonctions.
  - [x] Créer dans src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3010/Functions les trois fichiers A3010.Machine.{Functions,Firmware.Functions,Storage.Functions}.cs et dans Constants/A3010.Model.Constants.cs : reprendre les traitements existants pour cette seule machine, avec ses propres board, CMOS et lecteurs ; raccorder ses catalogues et ImageCreator directement à ces fonctions.
  - [x] Créer dans src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3020/Functions les trois fichiers A3020.Machine.{Functions,Firmware.Functions,Storage.Functions}.cs et dans Constants/A3020.Model.Constants.cs : reprendre les traitements existants pour cette seule machine, avec ses propres board, CMOS et lecteurs ; raccorder ses catalogues et ImageCreator directement à ces fonctions.
  - [x] Créer dans src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A4000/Functions les trois fichiers A4000.Machine.{Functions,Firmware.Functions,Storage.Functions}.cs et dans Constants/A4000.Model.Constants.cs : reprendre les traitements existants pour cette seule machine, avec ses propres board, CMOS et lecteurs ; raccorder ses catalogues et ImageCreator directement à ces fonctions.
  - [x] Modifier src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Functions/Arm26.Machine*.cs : conserver uniquement le dispatch vers la machine sélectionnée et les entrées génériques existantes ; aucune construction de board partagée.
  - [x] Compléter docs/chips/CPU/ARM/ARM250/Arm250.Integration.md avec les emplacements effectifs ; vérifier les références et compiler AcornEmu une fois en Debug.

- [x] Raccordement du clavier au modèle sélectionné
  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Functions/Arm26.Machine.Functions.cs` et `Factories/AcornEmuMachineFactory.cs` : transmettre la configuration à `KeyboardDefinitions` et sélectionner les définitions de la machine demandée, sans modifier les touches.

- [ ] B2 — Acquisition atomique du pointeur frame
  - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Frame.Before.{Debug,Release}.dll` depuis les DLL B1 validées.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs` et `Jit.Execution.Run.cs` : ajouter l’overload fourni `Acquire(..., out ExecutionFrame*)` et l’utiliser dans `NativeSession.GetFrame`, sans modifier les protections de durée de vie.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` : vérifier pointeur identique, extension, double acquisition, fermeture différée et exception avant acquisition ; compiler les tests ciblés en Debug/Release.
  - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Jit.Frame.Benchmark.cs` et `Frame.Benchmark.targets` : mesurer acquisition/pointeur/fin avant-après avec le projet existant, puis compléter `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` avec code, tests, mesures et limites.
  - [x] Supprimer les seuls instruments et copies temporaires B2 après consolidation, en conservant les projets et builds préexistants.

- [ ] B3 — Publication asynchrone sans attente dans Pump
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs` : appliquer le `Pump` fourni, laisser une tête non terminée dans la file et conserver FIFO, exceptions et fermeture.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` : forcer la publication avant achèvement, puis vérifier conservation, publication unique, FIFO, exception et annulation ; compiler et exécuter les tests ciblés Debug/Release.
  - [x] Compléter `docs/chips/Common/Dynarec.Common.Problemes.Corrections.md` avec code avant/après, comportements réellement vérifiés et limites des conclusions de performances.

- [x] Validation du raccordement ARM250 après séparation des machines
  - [x] Réutiliser `artifacts/Tests_Machines/Acorn/Acorn A3010/Benchmarks/Arm250.Integration.Tests.csproj` et écrire ses sorties isolées dans `Temporary/Integration.Validation` de la même machine ; exécuter les six tests permanents en Debug/Release, puis compléter `docs/chips/CPU/ARM/ARM250/Arm250.Integration.md` avec leurs résultats.
  - [x] Créer `artifacts/Tests_Machines/Acorn/Acorn A3010/Temporary/Integration.Validation.targets` : pour le seul projet ciblé, remplacer les ProjectReference de validation par les DLL Acorn déjà compilées, afin d’isoler son répertoire obj sans le transmettre aux projets dépendants ; supprimer ce fichier et ses sorties après consolidation.

- [x] Consolidation des dernières validations ciblées
  - [x] Supprimer `artifacts/Tests_Chips/Common/Dynarec/Temporary/Validation` créé pour B3, et les sorties isolées `artifacts/Tests_Machines/Acorn/Acorn A3010/Temporary/Integration.Validation` avec `Integration.Validation.targets`, après consolidation ; préserver les bancs et builds préexistants.
