# Lecteurs optiques SegaEmu et AcornEmu

Périmètre : tous les conteneurs optiques compatibles, sans modification des moteurs tiers. Aucun commit.

- [x] 1. Inventorier et établir les références avant changement
  - [x] Modifier `docs/architecture/Optical.Readers.Sega.Acorn.md` : machines, lecteurs, accès fichiers, formats et chemins SDK effectivement présents ; préciser les validations et mesures réalisables.
  - [x] Créer sous `artifacts/optical-readers` les seuls bancs temporaires nécessaires et conserver les références avant modification sous `artifacts/optical-readers-results` : données, CDDA, TOC, sessions, sous-canaux, changements et restauration ; Debug/Release et moteurs disponibles.
- [x] 2. Raccorder Saturn au SDK
  - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Disc.Drive.cs` : adapter le contrat matériel Saturn aux pistes et secteurs du SDK, sans parseur de conteneur.
  - [x] Modifier puis renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnMachine.cs` en `Saturn.Machine.cs` : sélectionner l'adaptateur SDK et préserver les opérations du contrôleur.
- [x] 3. Harmoniser les autres consommateurs identifiés
  - [x] Modifier `docs/architecture/Optical.Readers.Sega.Acorn.md` : inscrire les actions concrètes sur les contrats, filtres et lecteurs Dreamcast/Mega-CD/Acorn identifiés avant de les réaliser, sans créer de lecteur matériel absent.
- [x] 4. Valider et retirer les doublons
  - [x] Modifier les bancs temporaires `artifacts/optical-readers` : comparer avant/après les chemins affectés et les formats compatibles ; conserver les résultats et les limites dans `artifacts/optical-readers-results`.
  - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Sega/CD/SaturnCdImageDrive.cs` seulement après migration vérifiée de tous ses consommateurs ; réutiliser les contrôles permanents pertinents.
  - [x] Modifier `docs/architecture/Optical.Readers.Sega.Acorn.md` : bilan des fonctionnalités, mesures et réserves effectivement constatées.
  - [x] Supprimer `artifacts/optical-readers` et ses instruments temporaires après conservation des preuves.

## Inventaire vérifié

- SegaEmu Mega-CD (et combinaison Mega-CD/32X) : `MediaEngineDisc` via SDK, filtres incomplets ; aucun parseur propre.
- SegaEmu Saturn : `SaturnCdImageDrive` dans Chips, parseurs ISO/BIN-CUE/MDS/CCD et traitement de sous-canaux ; partagé entre CD Block HLE et lecteur SH-1 LLE via SaturnCdInterface. Seul consommateur de création : SaturnMachine. Le checksum Q est aussi utilisé par SaturnCdBlock.
- SegaEmu Dreamcast : `Dreamcast.Disc.Drive.cs` via OpenGdRomDiscAsync du SDK ; filtres restreints à GDI/CUE/CHD/CDI malgré l'accès commun.
- AcornEmu : fabriques et stockage BBC/Atom/System/Archimedes ne déclarent actuellement que cassette, disquette, disque dur et cartouche ; SCSI Winchester est un disque dur, pas un lecteur CD. Aucun contrôleur CD/ATAPI/lecteur optique n'a été trouvé. Aucun nouveau périphérique ne sera inventé dans ce lot.
- Références intrinsèques avant changement conservées Debug/Release, ISO et CUE, cinq passages de 1000 secteurs après chauffe. Elles incluent reconstruction brute et accès fichier ; aucune confusion avec les FPS.

### Actions complémentaires nécessaires (après les références acquises, avant raccordement Saturn)

- [x] Modifier `src/RetroMediaLab.MediaEngine/Contracts/Optical/OpticalDiscTrack.cs` puis renommer `Optical.Disc.Track.cs` : exposer contrôle et indices déjà décodés, sans parser à nouveau le conteneur.
- [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.cs` : profil physique et projection des propriétés existantes.
- [x] Renommer `src/RetroMediaLab.Emulation/Interfaces/IEmulationOpticalDisc.cs` en `IEmulation.Optical.Disc.cs` et modifier `Emulation.Media.Processing.Service.Optical.cs` : relayer profil, contrôle et indices par les contrats SDK.
- [x] Déplacer `src/RetroMediaLab.Chips/Controllers/Sega/CD/SaturnCdSectorEncoder.cs` vers `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Sector.Encoder.cs` : conserver les calculs existants de reconstruction brute, désormais propriété du traitement des médias.
- [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.Raw.cs` : lecture brute commune et synthèse des sous-canaux absents à partir des pistes/indices ; données enregistrées préservées.
- [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/CD/SaturnCdBlock.cs`, renommer `Saturn.Cd.Block.cs` : conserver localement le checksum Q nécessaire au contrôleur, sans référence au lecteur d'images supprimable.
- [x] Modifier puis renommer `Media/MediaEngineDisc.cs` en `Media/Media.Engine.Disc.cs` dans SegaEmu : refuser les profils physiques DVD/GD pour le lecteur Mega-CD.
- [x] Modifier `Services/Managed.Core.cs`, `Media/Sega.Board.Media.cs`, `Common/Machines/Common/Constants/Storage.Constants.cs` et `Constants/Core.Constants.cs` dans Sega : harmoniser les extensions proposées sans les prendre pour une validation physique ; préserver l'identification des cartouches BIN.
- [x] Modifier puis renommer `Services/ManagedCore.Dreamcast.Lifecycle.cs` en `Managed.Core.Dreamcast.Lifecycle.cs` : utiliser les formats exposés par le circuit commun, sans modification de l'émulation du lecteur.

Les sessions physiques restent distinctes ; le contrat matériel Saturn n'expose que les entrées TOC/TOC10 prévues par son contrôleur. Vérifier ses consommateurs avant de modifier leur sémantique.

### Complément identifié par la mesure avant/après

- [x] Renommer `src/RetroMediaLab.MediaEngine/Images/Reading/Sources/FileRandomAccessData.cs` en `File.Random.Access.Data.cs` et ajouter une location de handle possédée par la session optique : éviter réouverture et allocation à chaque secteur, préserver les appels non loués existants.
- [x] Modifier `Optical.Disc.Session.cs` : acquérir une location pour chaque source fichier distincte, libérer toutes les locations dans finally au Dispose et en cas d'échec de construction.
- [x] Modifier `Media/Cd.Drive.cs` dans SegaEmu : accepter MDS/CCD dans le même filtre que le raccordement Mega-CD, sans parser ces formats.

### Raccordement du même accès rapide à l'exploration

- [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Read.Session.cs` : location réentrante des sources fichier d'un document optique emprunté, libérée en finally sans détruire le document.
- [x] Modifier puis renommer `src/RetroMediaLab.MediaEngine/Images/Reading/MediaExplorer.cs` en `Media.Explorer.cs` : garder les handles ouverts pendant l'exploration complète.
- [x] Modifier `src/RetroMediaLab.App/Services/DiskImages/Visualization/Media.Visualization.Controller.cs` et `.Optical.cs` : posséder une location pendant la présentation optique, fermer lors du changement de média et du déchargement ; réacquérir après rechargement.

### Préservation des dispositions déjà gérées par Saturn

- [x] Modifier puis renommer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/BinCue/BinCueReader.cs` en `Bin.Cue.Reader.cs` : exposer les adresses physiques et exclure le pregap stocké de la piste précédente ; supprimer les compensations CUE des adaptateurs Mega-CD/Saturn après comparaison à l'ancien lecteur.
- [x] Modifier puis renommer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/Alcohol/AlcoholMdsReader.cs` en `Alcohol.Mds.Reader.cs` : conserver les bits de contrôle MDS et normaliser ses sous-canaux entrelacés avec le calcul déjà utilisé par l'ancien lecteur.
- [x] Créer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/Alcohol/Alcohol.Mds.Subchannel.Data.cs` : projection générique des sous-canaux MDS, sans altération des secteurs stockés.

### Compléments issus de la comparaison des secteurs

- [x] Modifier `File.Random.Access.Data.cs` : tampon de lecture réutilisé de 64 Kio durant la location, accès RandomAccess sans position partagée et libération à la dernière location ; mesurer dans le même processus que l'ancien lecteur.
- [x] Créer `Images/Reading/Optical/Optical.Subchannel.Data.cs` dans MediaEngine et modifier puis renommer `Images/Formats/Optical/CloneCd/CloneCdReader.cs` en `CloneCd.Reader.cs` : normaliser les huit canaux séparés du SUB CloneCD comme l'ancien lecteur Saturn, sans changer les octets du fichier.
- [x] Modifier `Optical.Disc.Session.Raw.cs`, `Optical.Sector.Encoder.cs` et `Optical.Read.Session.cs` : reconstruire aussi les secteurs utiles CHD et les formes XA explicites ; utiliser la destination des sous-canaux plutôt qu'allouer 96 octets par secteur ; louer les sources sous-canaux enveloppées.

### Conservation des images simples Saturn sans descripteur

- [x] Modifier puis renommer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/Iso/IsoReader.cs` en `Iso.Reader.cs` : reconnaître les secteurs bruts Mode 1/2 par leur en-tête physique, et les BIN/IMG cuits par leur volume ISO ; ne pas assimiler une cartouche BIN à un CD sur la seule extension.
- [x] Modifier `Storage.Constants.cs` pour exposer BIN aux montages Dreamcast explicitement optiques, sans changer les moteurs tiers.

### Réduction du travail redondant constaté en intégration

- [x] Modifier `Optical.Disc.Session.Raw.cs`, `IEmulation.Optical.Disc.cs` et `Emulation.Media.Processing.Service.Optical.cs` : lecture des seuls sous-canaux dans un tampon fourni, sans relire ni reconstruire le secteur principal ; raw 2352 ou 2448 selon le besoin.
- [x] Modifier `Saturn.Disc.Drive.cs` : raccorder séparément ReadSubchannelFad à ce service et réutiliser son tampon.
- [x] Modifier `GdRom.Disc.cs` : utiliser la reconstruction brute commune pour ISO/CHD cuits et le CDDA normalisé, tout en préservant les octets raw existants.
- [x] Modifier puis renommer `Images/Reading/Sources/MediaDriveRandomAccessData.cs` en `Media.Drive.Random.Access.Data.cs` : exposer sa source empruntée en interne ; modifier `Optical.Read.Session.cs` pour louer aussi les fichiers enveloppés par la mécanique de l'explorateur.

### Modes MDS explicitement documentés

- [x] Modifier `Alcohol.Mds.Reader.cs` : distinguer les codes MODE2/FORM1/FORM2 (AB/AC/AD) lorsqu'ils déterminent le contenu utile ; conserver les secteurs raw enregistrés. Référence : https://psx-spx.consoledev.net/cdromdrive/#cdrom-disk-images-mdsmdf-alcohol-120 .

### Sélection initiale et filtres de l'interface

- [x] Modifier `Services/Managed.Core.cs` dans SegaEmu : traiter un média explicitement monté dans le lecteur optique comme un disque, même pour BIN, sans détourner les cartouches BIN du slot cartouche.
- [x] Modifier puis renommer `Common/Machines/Common/Functions/StorageFunctions.cs` en `Storage.Functions.cs` dans Sega : proposer BIN seulement dans les slots optiques SegaEmu ; ne modifier aucun ensemble de formats des moteurs tiers.

### Extraction logique XA dans le raccordement Mega-CD

- [x] Modifier `IEmulation.Optical.Disc.cs` et `Emulation.Media.Processing.Service.Optical.cs` : exposer la lecture utile déjà implémentée dans MediaEngine, sans seconde extraction XA.
- [x] Modifier `Media.Engine.Disc.cs` : lire le bootstrap XA par cette méthode commune et reconstruire uniquement les sous-en-têtes absents pour le contrôleur, dans un tampon réutilisé ; conserver les raw fournis.
- [x] Modifier `Saturn.Disc.Drive.cs` : accepter aussi le stockage XA Form 2 de 2324 octets pris en charge par la reconstruction commune.

### Allocations Debug mesurées sur le chemin synchrone

- [x] Modifier `File.Random.Access.Data.cs` : retourner directement ValueTask.CompletedTask pour une lecture louée ; isoler le flux asynchrone historique dans sa méthode propre.
- [x] Modifier `Optical.Disc.Session.Raw.cs` : terminer directement les lectures déjà synchrones et ne créer une continuation asynchrone que pour une opération réellement en attente ; conserver l'ordre de reconstruction et le retour des buffers en finally.
- [x] Modifier `Optical.Subchannel.Data.cs` et `Alcohol.Mds.Subchannel.Data.cs` : même séparation pour les lectures de fichiers loués, sans allocation par secteur en Debug.

## Reprise stricte du protocole Taxi 2 (demande utilisateur)

Les valeurs à ~21 FPS sont exclues de la comparaison avec la référence BBA : ARM7 interprété, DSP désactivé, tiering forcé, absence de rejeu des entrées et fenêtres différentes. Les résultats Mega-CD sont acquis et ne seront pas relancés. Aucun changement de production ne sert à corriger ce protocole.

- [x] Créer `artifacts/optical-readers/taxi/Taxi.Protocol.csproj` et `Taxi.Protocol.cs` en réutilisant le banc Cadence existant : même média/sauvegarde/entrées, ARM7/DSP dynarec, D3D11 WPF sans OIT, rendu synchrone, BBA désactivé après restauration, tiering .NET par défaut, 50 appels de chauffe puis 200 mesurés ; relever DLL/configuration/JIT/moteurs effectifs avant mesure, fermer fenêtre/cœur/surface/dispatcher en finally.
- [x] Créer `artifacts/optical-readers-results/taxi-protocol-*.log` pour les quatre configurations Debug/Release × SH-4 interpréteur/dynarec : références avant (source historique sans location) et après, cycles et empreintes vidéo/PCM ; ne pas relancer Mega-CD.
- [x] Modifier `docs/architecture/Optical.Readers.Sega.Acorn.md` : comparaison des protocoles et résultats retenus ; conserver explicitement les réserves d'identité des images, sans tolérance ajoutée.

## Dernier complément — coûts intrinsèques de reconstruction

- [x] Modifier `artifacts/optical-readers/Optical.Readers.cs` et créer `Reconstruction.Costs.cs` dans le même banc temporaire : mesurer séparément EDC, ECC P/Q, copies 2048/2352 et reconstruction complète, Debug/Release, ns/secteur et allocations ; comparer les octets à l'encodeur antérieur conservé dans le banc.
- [x] Modifier `Optical.Sector.Encoder.cs` uniquement sur le coût identifié par ces mesures, en conservant exactement l'algorithme et les secteurs générés ; inscrire le changement précis ici avant son application.
- [x] Modifier `docs/architecture/Optical.Readers.Sega.Acorn.md` : tableaux avant/après, copies/EDC/ECC, allocations et vérifications directes ; ne relancer aucun benchmark machine.

### Candidat ECC mesuré indépendamment

- [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Sector.Encoder.cs` : remplacer seulement la matrice de coefficients ushort[43,256] par un tableau contigu de mêmes valeurs, calculer une fois par itération l'offset de ligne pour P et Q ; comparer les 11 008 coefficients et les secteurs générés à l'ancien encodeur. EDC et copies inchangés à cette étape.

Les premières mesures décomposées Release montrent une montée en régime JIT (somme des méthodes isolées supérieure au traitement complet). Elles servent à localiser les postes, pas à annoncer un gain. Pour les mesures intrinsèques appariées suivantes uniquement, tiering désactivé de façon identique pour les deux versions ; aucun changement du protocole Taxi 2.

## Résultats intrinsèques retenus — reconstruction et allocations

- [x] Modifier le banc temporaire `artifacts/optical-readers/Reconstruction.Costs.cs` : comparaison indépendante des phases, coefficients et secteurs complets.
- [x] Modifier `Images/Reading/Optical/Optical.Sector.Encoder.cs` : coefficients ECC contigus, sans modification de leur valeur ni de l'algorithme.
- [x] Modifier les chemins synchrones de `File.Random.Access.Data.cs`, `Optical.Disc.Session.Raw.cs`, `Optical.Subchannel.Data.cs` et `Alcohol.Mds.Subchannel.Data.cs` : éviter les continuations asynchrones lorsque la lecture est déjà terminée ; conserver les continuations et finally pour les lectures réellement en attente.
- [x] Modifier ce document : conserver les mesures décomposées et les limites de leur portée.

Médianes appariées, mêmes données et même configuration JIT pour les deux versions. Temps en ns/secteur ; gain positif = réduction du coût. Les phases isolées ne doivent pas être additionnées pour estimer le coût complet.

| Traitement | Debug avant → après | Gain | Release avant → après | Gain |
| --- | ---: | ---: | ---: | ---: |
| EDC 2064 octets | 9 499,87 → 8 934,47 | non attribué | 3 602,93 → 3 576,60 | non attribué |
| ECC P | 10 599,00 → 7 320,60 | 30,93 % | 1 323,40 → 819,37 | 38,09 % |
| ECC Q | 12 413,20 → 8 492,40 | 31,59 % | 1 835,17 → 1 247,53 | 32,02 % |
| Copie 2048 octets | 45,73 → 48,51 | non attribué | 28,56 → 28,49 | non attribué |
| Copie 2352 octets | 41,23 → 43,04 | non attribué | 26,06 → 26,16 | non attribué |
| Reconstruction Mode 1 complète | 32 612,73 → 24 760,63 | **24,08 %** | 6 904,00 → 5 657,43 | **18,06 %** |

EDC et copies restent identiques dans le code : leurs variations ne constituent pas une optimisation démontrée. Toutes ces phases allouent **0 octet par secteur** après chauffe. Les 11 008 coefficients et 64 secteurs Mode 1 générés à partir de vecteurs déterministes sont strictement identiques à l'ancien encodeur, octet par octet.

Lecture complète par l'ancien lecteur Saturn puis par le SDK/MediaEngine final, avec reconstruction et sous-canaux :

| Source | Debug avant → après (ns/secteur) | Gain | Release avant → après (ns/secteur) | Gain | Allocations avant → après |
| --- | ---: | ---: | ---: | ---: | ---: |
| ISO 2048 | 36 777,65 → 29 300,95 | 20,33 % | 8 216,75 → 6 349,85 | 22,72 % | 0 → 0 o/secteur |
| CUE 2048 | 36 300,25 → 29 432,15 | 18,92 % | 8 609,50 → 6 981,05 | 18,91 % | 0 → 0 o/secteur |
| CUE brut 2352 | 2 980,95 → 1 568,80 | 47,37 % | 2 290,00 → 623,15 | 72,79 % | 0 → 0 o/secteur |

L'ancien lecteur était déjà sans allocation sur ces scénarios. Le résultat final confirme que le remplacement n'en introduit plus ; il ne signifie pas une réduction de 100 % par rapport à l'ancien lecteur. Les allocations des décompresseurs et enveloppes CHD ne sont pas couvertes par ce tableau et ne sont pas déclarées nulles.

Validation ciblée finale : les 31 lignes de contrôle du banc passent dans chaque build, dont comparaisons TOC/TOC10, secteurs bruts enregistrés, XA, CDDA et sous-canaux sur les fixtures concernées. Aucun benchmark de machine relancé pour cette optimisation. La réserve vidéo Debug interpréteur de Taxi 2 reste ouverte ; les gains intrinsèques ne la résolvent pas.

Preuves conservées dans `artifacts/optical-readers-results/` : `reconstruction-ecc-flat-Debug.json`, `reconstruction-ecc-flat-Release.json`, `validation-final-Debug.json`, `validation-final-Release.json` et leurs journaux. Les JSON contiennent aussi les minima/maxima. Les premières mesures instables `reconstruction-baseline-*` sont conservées comme historique, mais exclues des conclusions de gain.

## Actions de clôture restantes

- [x] Validation des chemins de sous-canaux modifiés
  - [x] Créer `artifacts/optical-readers/Subchannel.Raw.Checks.cs` et modifier `Optical.Readers.csproj` / `Optical.Readers.cs` : vérifier directement les 96 octets de sortie Q16 et P–W, lecture directe puis précachée, y compris les allocations après chauffe ; conserver les résultats Debug/Release dans `artifacts/optical-readers-results/subchannel-raw-*.json`.
- [x] Retrait des anciens lecteurs après les comparaisons acquises
  - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Sega/CD/SaturnCdImageDrive.cs` et `SaturnCdSectorEncoder.cs` : aucun consommateur de production restant, checksum Q matériel déjà localisé dans `Saturn.Cd.Block.cs` ; conserver les résultats d'équivalence précédents.
  - [x] Créer `artifacts/optical-readers-results/optical-existing-*.log` : exécuter uniquement les tests existants BinCueWaveMediaFormatTests et Iso9660FileSystemBoundaryTests, en Debug/Release ; compiler les consommateurs affectés par ce retrait, sans nouveau benchmark machine.
- [x] Bilan et nettoyage
  - [x] Modifier `docs/architecture/Optical.Readers.Sega.Acorn.md` et `DiscJuggler.Cdi.md` : tableau des formats par machine, lecteurs retirés, performances acquises et limites explicites ; remettre les cases réalisées en cohérence avec les preuves.
  - [x] Modifier `artifacts/optical-readers-results/taxi-protocol-summary.json` : intégrer les quatre paires déjà mesurées, sans relancer de mesure.
  - [x] Supprimer `artifacts/optical-readers` après conservation des journaux, données chiffrées et captures utiles ; conserver tous les dossiers de résultats et les bancs préexistants.

## Bilan du raccordement des machines

### Formats et lecteurs

Les listes « avant » décrivent le raccordement SegaEmu au début de ce lot, après le précédent travail CDI. Un conteneur accepté ne rend pas compatible un profil physique incompatible avec le lecteur. Les sidecars BIN/IMG/MDF/SUB sont résolus par leur descripteur ; ils ne sont pas interprétés par les machines.

| Machine | Formats exposés avant | Formats exposés après | Lecteur redondant retiré |
| --- | --- | --- | --- |
| Mega-CD, y compris Mega-CD/32X | ISO, BIN/CUE, CHD, CDI | ISO, BIN/CUE, CCD/IMG/SUB, MDS/MDF, CHD, CDI, sous profil CD | Aucun : SDK déjà présent ; filtres et extraction logique harmonisés |
| Saturn | ISO, BIN/CUE, CCD/IMG/SUB, MDS/MDF internes | ISO, BIN/CUE, CCD/IMG/SUB, MDS/MDF, CHD, CDI, sous profil CD | SaturnCdImageDrive ; SaturnCdSectorEncoder transféré à MediaEngine |
| Dreamcast | GDI, BIN/CUE, CHD, CDI | ISO, BIN/CUE, CCD/IMG/SUB, MDS/MDF, CHD, CDI ; GDI pour GD-ROM | Aucun : SDK déjà présent ; reconstruction brute commune |
| AcornEmu | Aucun lecteur optique implémenté | Identique | Aucun ; aucune machine ou carte optique ajoutée |

Saturn et Mega-CD refusent explicitement les profils DVD et GD-ROM. La reconnaissance physique appartient à MediaEngine ; aucune disposition de pistes n'est ajoutée comme heuristique dans ces adaptateurs. Les limites des lecteurs de conteneurs restent applicables, notamment MDS version 1/CD et géométries prises en charge ; ce lot ne promet pas toutes les extensions possibles des formats.

Le moteur Saturn ne conserve aucun parseur de format dans Chips. Le contrôleur matériel garde son contrat SaturnCdInterface et son checksum Q, tandis que Saturn.Disc.Drive projette uniquement le résultat du SDK. Les moteurs tiers portés ne sont pas modifiés.

### Vérifications fonctionnelles et limites

- Comparaisons avant/après TOC et TOC10, secteurs raw et sous-canaux : CUE mixte avec indices/pregaps/postgaps, MDS, MDS avec sous-canaux, Sega Rally réel et Boot CD CloneCD réel. Les raw enregistrés sont conservés sans réparation des EDC/ECC.
- Fixtures communes ISO/CUE/CDI/MDS/CCD/CHD raccordées aux trois adaptateurs. CDDA connu : 588 trames PCM exactes ; ordre des octets CHD vérifié aussi sur les trois adaptateurs. XA Form 1/2 : données et intégrité des champs reconstruits contrôlées.
- Éjection/remplacement et libération des sources vérifiés ; les fichiers peuvent être rouverts exclusivement après fermeture. Le banc Mega-CD restaure son checkpoint entre passages et compare PCM/images.
- Q16 et P–W : 96 octets de sortie vérifiés directement, puis après précache, dans les deux builds ; 0 octet/secteur sur le chemin synchrone mesuré. Les octets de secteurs enregistrés restent exacts. L'allocation de 128 octets observée lors d'un premier passage avec tiering par défaut disparaît avec le même protocole intrinsèque à tiering désactivé ; aucune assertion affaiblie ni modification de production utilisée pour la masquer.
- Les quatre tests existants BinCueWaveMediaFormatTests / Iso9660FileSystemBoundaryTests passent en Debug et Release après retrait des anciens fichiers. Ils contrôlent le CDDA WAVE/CUE, la lecture logique ISO et les extents GD-ROM absolus/relatifs, pas les performances.
- Saturn Sega Rally HLE démarre et produit un PCM et des images strictement identiques aux anciens callbacks. Aucun démarrage réel SH-1 LLE n'est revendiqué : ses callbacks TOC10/secteurs sont comparés, mais son firmware n'a pas été exécuté dans ce banc. Saturn n'offre pas de savestates avant/après ce lot ; aucun test de restauration Saturn ne peut donc être annoncé.
- Dreamcast : mêmes cycles et PCM dans les quatre paires Taxi 2 ; images identiques dans trois paires. L'empreinte vidéo Debug interpréteur diffère et reste une réserve ouverte. Une variabilité du rendu interprété est déjà documentée dans Bba.Lot2.9c55dac94.md, mais l'identité de sa cause avec cette divergence n'est pas établie. Aucun moteur graphique ou CPU n'a été modifié pour la faire disparaître.

### Mesures machine acquises, sans nouvelle exécution

| Machine / configuration | FPS avant → après | Écart |
| --- | ---: | ---: |
| Mega-CD Batman Returns PAL, Debug interpréteur | 37,82 → 37,77 | −0,13 % |
| Mega-CD Batman Returns PAL, Debug natif | 48,02 → 48,14 | +0,23 % |
| Mega-CD Batman Returns PAL, Release interpréteur | 515,23 → 546,27 | +6,02 % |
| Mega-CD Batman Returns PAL, Release natif | 519,13 → 544,34 | +4,86 % |
| Saturn Sega Rally, Debug interpréteur | 16,46 → 15,49 | −5,88 % |
| Saturn Sega Rally, Release interpréteur | 85,86 → 86,16 | +0,34 % |
| Dreamcast Taxi 2 PAL, Debug interpréteur | 4,18 → 4,18 | 0,00 % arrondi |
| Dreamcast Taxi 2 PAL, Debug dynarec | 22,76 → 23,90 | +5,01 % |
| Dreamcast Taxi 2 PAL, Release interpréteur | 36,57 → 36,09 | −1,31 % |
| Dreamcast Taxi 2 PAL, Release dynarec | 66,56 → 64,05 | −3,77 % |

Mega-CD : médianes de cinq passages appariés, 30 images mesurées, même checkpoint et moteur CPU. La référence locale désactive les locations de fichiers dans le même assemblage pour exercer l'accès historique ; ce n'est pas un binaire issu d'un autre commit. PCM et images exacts dans les dix passages de chaque mode. Ces résultats acquis n'ont pas été relancés.

Saturn : quatre passages A/B/B/A, 60 images de chauffe et 60 mesurées ; médianes de deux passages par version. Debug avant 16,15–16,76, après 15,35–15,63 ; Release avant 79,76–91,96, après 85,65–86,67. L'écart Debug est conservé comme mesure défavorable, sans attribution causale démontrée. Ces mesures précèdent la dernière optimisation ECC et ne sont pas présentées comme les FPS finaux après cette optimisation. Aucun dynarec Saturn n'est disponible dans ce moteur ; aucune valeur n'en est inventée.

Taxi 2 : même média PAL, état et entrées, SH-4 selon la ligne, ARM7/DSP dynarec, D3D11 WPF sans OIT, rendu synchrone, tiering par défaut, BBA désactivé après restauration, 50 images de chauffe et 200 mesurées. Chaque paire conserve 799 999 872 cycles, 200 VBlank et 176 640 trames PCM. Les journaux consignent les DLL réellement chargées, leurs configurations et les moteurs effectifs. Les deux côtés des paires commencent sans cache de shaders ; l'ancienne référence BBA à 70,58 FPS utilisait un cache déjà présent et ne constitue pas le côté « avant » de ce tableau. Une paire par configuration ne démontre pas à elle seule une régression ou un gain attribuable au lecteur, compte tenu de la dispersion intra-passage. Les anciennes mesures à ~21 FPS avec un autre protocole sont exclues.

Les gains intrinsèques ECC mesurés ensuite n'ont déclenché aucune nouvelle campagne FPS. Les rapports complets, empreintes et plages sont conservés dans `artifacts/optical-readers-results/`. Aucun commit effectué.

Clôture des instruments : `artifacts/optical-readers` supprimé après conservation des preuves ; aucun processus de ce banc ni testhost restant au contrôle final. Sources et résultats préexistants, médias G: et dossiers de résultats conservés. Compilations finales SegaEmu Debug/Release réussies, avec avertissements consignés dans `sega-final-*.log`. Aucun test ni build relancé après ce nettoyage.
