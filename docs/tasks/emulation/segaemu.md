# Reconstruction indépendante de SegaEmu

- [x] Construire SegaEmu pour toutes les machines de GenesisPlusGXCS, avec composants réutilisables dans Chips et intégration Emulation/MediaEngine
  - [x] Préserver les implémentations existantes et extraire les processeurs indépendants
    - [x] Créer `artifacts/SegaEmu/baseline.json` : enregistrer les empreintes initiales de tous les fichiers de `src/RetroMediaLab.Emulation.Sega/Emulators/GenesisPlusGXCS/` et des fichiers existants de `src/RetroMediaLab.Chips/`, hors bin/obj, pour vérifier leur conservation à la fin.
    - [x] Créer `artifacts/SegaEmu/tools/extract-cpus.ps1` et les nouveaux fichiers `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/{Contracts,Enums,Interfaces,Services}/*.cs` et `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/{Contracts,Interfaces,Services}/*.cs` : copier les processeurs à instructions, exposer leurs contrats de bus et états indépendants, sans référence à un émulateur et sans modifier les processeurs existants.
    - [x] Modifier `artifacts/SegaEmu/tools/extract-cpus.ps1` et `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/*.cs` : préserver le segment de namespace Z80 lors du renommage des types, afin de résoudre les nouveaux contrats de bus et états.
    - [x] Créer `artifacts/SegaEmu/component-tests/SegaEmu.ComponentTests.csproj` : compiler uniquement les nouveaux tests publics des composants, le projet global de tests ayant un import `CPU.Common.Z80` absent et inchangé dans HEAD ; ne pas modifier les tests existants.
    - [x] Créer `tests/RetroMediaLab.Chips.Tests/SegaEmu/InstructionCpuTests.cs` : exécuter des programmes autonomes en mémoire sur les deux nouvelles API publiques, vérifier calculs, écritures mémoire, interruptions et reprise depuis un état, et créer le journal de leur exécution ciblée sous `artifacts/SegaEmu/`.
    - [x] Supprimer `artifacts/SegaEmu/component-tests/` après utilisation, avec ses binaires et fichiers intermédiaires ; conserver `InstructionCpuTests.cs` et le journal utile.
  - [x] Extraire les autres composants matériels et leurs outils communs
    - [x] Créer `artifacts/SegaEmu/tools/extract-audio.ps1`, `src/RetroMediaLab.Chips/Common/Memory/ArrayPointer.cs`, `src/RetroMediaLab.Chips/Audio/Common/Resampling/*.cs`, `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN76489/Instruction/*.cs` et `src/RetroMediaLab.Chips/Audio/Yamaha/{YM2413,YM2612,YM3438}/Instruction/*.cs` : copier et adapter les composants audio, états et filtres communs sans dépendance vers SegaEmu ou GenesisPlusGXCS.
    - [x] Créer `artifacts/SegaEmu/tools/extract-video-input.ps1`, `src/RetroMediaLab.Chips/Video/Sega/VDP/*.cs` et `src/RetroMediaLab.Chips/Controllers/Sega/Input/*.cs` : copier les composants vidéo et contrôleurs d'entrée, leurs états et contrats de bus ; utiliser les outils mémoire communs de Chips sans dépendance vers un émulateur.
    - [x] Créer et corriger `artifacts/SegaEmu/tools/extract-cd-chips.ps1`, `src/RetroMediaLab.Chips/Controllers/Sega/CD/*.cs`, `src/RetroMediaLab.Chips/Audio/Ricoh/RF5C164/*.cs` et les structures communes nécessaires sous `src/RetroMediaLab.Chips/Common/Memory/` : extraire CDC, accélérateur graphique et PCM avec bus publics ; supprimer `src/RetroMediaLab.Chips/Controllers/Sega/CD/CdCartridge.cs` et `CdCartridge.Operations.cs` copiés par un filtre insensible à la casse, cette carte appartenant à SegaEmu.
    - [x] Créer `artifacts/SegaEmu/tools/extract-ssp1601.ps1` et `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/*.cs` : extraire le coprocesseur SSP1601 derrière ses bus de programme et registres externes ; conserver le contrôleur de mémoire programmable, les attentes SVP et la cartouche dans SegaEmu.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Sega/CD/{ICdDriveMedia,CdTrack,Cdd,Cdd.Audio,Cdd.Context,Cdd.Control,Cdd.State,Cdd.Tables}.cs` : séparer le protocole du lecteur CD et son mixage des décodeurs de médias ; utiliser des pistes, lectures de secteurs, audio PCM et sous-canaux fournis par un contrat emprunté, sans ouvrir de fichiers dans Chips.
    - [x] Créer `artifacts/SegaEmu/tools/extract-eeprom.ps1` et `src/RetroMediaLab.Chips/Memory/Serial/{Microwire,Spi,I2c}/*.cs` : extraire les protocoles EEPROM derrière des mémoires empruntées et des lignes série, sans bases de ROM, adresses de cartouche ni mappers.
    - [x] Créer `artifacts/SegaEmu/tools/extract-flash-audio-controller.ps1`, `src/RetroMediaLab.Chips/Memory/Flash/Cfi/*.cs` et `src/RetroMediaLab.Chips/Controllers/Audio/YX5200/*.cs` : séparer commandes et état matériel de leur câblage de cartouche et de la sélection des médias, avec bus/mémoires empruntés ; conserver bases de ROM et mappers dans SegaEmu.
    - [x] Créer `tests/RetroMediaLab.Chips.Tests/SegaEmu/PeripheralChipTests.cs` et `artifacts/SegaEmu/peripheral-tests/SegaEmu.PeripheralTests.csproj` : vérifier SSP1601, flash, lignes série et lecteur CD sur mémoires et médias synthétiques, notamment reprise d'état et propriété des médias empruntés ; créer le journal sous `artifacts/SegaEmu/`.
    - [x] Supprimer `artifacts/SegaEmu/peripheral-tests/` et ses binaires/intermédiaires après usage ; conserver les tests autonomes et leur journal.
  - [x] Construire les machines et les médias de SegaEmu
    - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/OpticalSectorReader.cs` : ajouter une lecture dans un tampon fourni et des secteurs de pregap stockés, sans changer les méthodes existantes ; créer `src/RetroMediaLab.MediaEngine/Contracts/Optical/OpticalDiscTrack.cs`, `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/OpticalDiscSession.cs` et `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/MediaEngineDisc.cs`, ajouter la référence MediaEngine dans `src/RetroMediaLab.Emulation.Sega/RetroMediaLab.Emulation.Sega.csproj` : fournir secteurs, pistes, CD-DA et sous-canaux au contrat Chips, encapsuler les interfaces MediaFileSystems qui ne sont pas accessibles au module, sans référence directe à ce projet ni lecteur de conteneur dupliqué.
    - [x] Créer `artifacts/SegaEmu/tools/adapt-cartridges.ps1`, `artifacts/SegaEmu/tools/adapt-svp-board.ps1` et `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/{Cartridge,Common/Audio}/*.cs`, `Common/SystemHardware.cs` : copier et adapter cartouches, mappers, sauvegardes et mixage en utilisant les nouveaux composants Chips, sans appel ou donnée provenant d'un autre émulateur.
    - [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Audio/PcmPlaybackSession.cs` et `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/MediaPcmPlayback.cs` : adapter les PCM déjà décodés par MediaEngine au contrôleur YX5200 et à ses états, sans copier le décodeur MP3 de GenesisPlusGXCS.
    - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/CdDrive.cs` : composer le contrôleur CDD de Chips et la session de disque MediaEngine ; raccorder chargement, détachement, secteurs, audio, états et libération des médias avant la composition de la carte Mega-CD.
    - [x] Créer `artifacts/SegaEmu/tools/adapt-cd-board.ps1` et `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/*.cs` : adapter la carte Mega-CD et ses banques mémoire autour des processeurs, CDC, CDD, PCM et accélérateur graphique Chips, en utilisant le lecteur MediaEngine composé.
    - [x] Créer `artifacts/SegaEmu/tools/adapt-machine-common.ps1` et `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/{Memory,State,Common}/*.cs` : adapter les bus, mémoires, chargements et états communs à une base abstraite avec composants optionnels instanciés à la demande, appels d'initialisation et trames délégués aux cartes ; remplacer l'en-tête d'état par un format SegaEmu distinct et vérifier le matériel lors du chargement.
    - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/{Sg1000,Sc3000,MarkIII,MasterSystem,GameGear,MegaDrive,MegaCd,Pico}/*.cs` : fournir pour chaque machine sa composition matérielle, son câblage, sa configuration et sa boucle d'exécution ; partager les composants et fonctions communes sans réunir les machines dans un cœur sélectionné par un commutateur global.
    - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/*.cs` et modifier `src/RetroMediaLab.Emulation.Sega/RetroMediaLab.Emulation.Sega.csproj` si nécessaire : ouvrir les images et pistes via les contrats existants MediaEngine, raccorder secteurs, index, CD-DA, changement/éjection de disque et annulation, avec libération garantie des ressources ; ne pas recopier les décodeurs de conteneurs et audio de GenesisPlusGXCS.
  - [x] Intégrer les services et options de l'émulateur
    - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/{Factories,Services,Constants,Functions}/*.cs` ; modifier `src/RetroMediaLab.Emulation.Sega/Emulators/Common/Interop/{Dictionaries/CoreCatalog.cs,Factories/CoreMachineFactory.cs}` et les points d'enregistrement Common nécessaires : enregistrer SegaEmu indépendamment et raccorder session, vidéo, audio, clavier, manettes, pointeurs, firmware, options par machine, états et sauvegardes persistantes aux contrats existants Emulation.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/{Services,Constants,Common,Media,Machines/MegaCd/Hardware}/*.cs`, les nouveaux composants audio/vidéo sous `src/RetroMediaLab.Chips/` et les nouvelles sessions MediaEngine si nécessaire : raccorder réellement les options exposées (sprites, volumes par canal, curseur, RAM CD et précache), maintenir les composants optionnels non instanciés sur les machines 8 bits et vérifier les réglages par machine.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/MachineOptionConstants.cs` : retirer les variantes des réglages forcés, car le service commun masque ces clés et empêche leur modification ; conserver les valeurs initiales dans les définitions propres des options.
    - [x] Créer `artifacts/SegaEmu/tools/localize-segaemu.py` et modifier la base commune et toutes les langues de `src/RetroMediaLab.Emulation.Sega/Resources/` : ajouter uniquement les textes propres à SegaEmu et ses options, traduire avec Argos, conserver les valeurs invariantes dans la base et préserver les clés de GenesisPlusGXCS.
  - [x] Vérifier composants, intégration, fonctionnement et performances
    - [x] Valider les nouvelles API et leurs adaptations
      - [x] Créer `artifacts/SegaEmu/integration-tests/SegaEmu.IntegrationTests.csproj`, `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/MachineIntegrationTests.cs` et `tests/RetroMediaLab.Chips.Tests/SegaEmu/AudioMixingTests.cs` : exécuter les programmes synthétiques, vérifier variantes, manettes, mixage par canal et reprise des états ; conserver le journal `artifacts/SegaEmu/integration-tests.log`, qui révèle les corrections nécessaires.
      - [x] Modifier les nouveaux fichiers `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.cs`, `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/{State/SegaBoard.State.cs,Common/SegaBoard.Buses.cs,Machines/MegaDrive/MegaDriveMachine.cs}` et les tests ciblés : sérialiser le contexte processeur complet, éviter sa création pour un arrêt sur machine 8 bits et raccorder le Mega-CD optionnel sur Mega Drive ; écrire les résultats des vérifications dans le journal ciblé.
      - [x] Valider les médias synthétiques et les erreurs de chargement
        - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/MediaFileTests.cs` : produire puis supprimer en finally les médias synthétiques CUE/BIN/WAV et vérifier secteurs, pregaps, audio, précache et annulation ; écrire `artifacts/SegaEmu/media-tests.log`.
        - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/MediaEngineDisc.cs`, `State/SegaBoard.State.cs`, le projet temporaire `artifacts/SegaEmu/integration-tests/SegaEmu.IntegrationTests.csproj` et les tests en mémoire si nécessaire : borner les données Mode 1 à 2048 octets, fournir NAudio au projet de vérification comme le fait App, refuser les états tronqués avant mutation et conserver les journaux des vérifications.
        - [x] Supprimer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/MediaFileTests.cs` après validation, ses médias étant déjà supprimés par les tests ; conserver les tests en mémoire et les journaux.
    - [x] Construire les deux configurations de toute la distribution
      - [x] Créer `build/Debug/` et `artifacts/SegaEmu/build-debug.log` avec `scripts/local-building.cmd --building=debug --modules=A` : vérifier la réussite, la présence de retromedialab.exe et des 24 DLL de modules.
      - [x] Modifier `artifacts/SegaEmu/tools/localize-segaemu.py`, les fichiers `src/RetroMediaLab.Emulation.Sega/Resources/*/Emulators.resx` et `Emulators/SegaEmu/Constants/OptionConstants.cs` : garder noms de machines, formats, modèles audio et tailles mémoire uniquement dans la base commune, traduire « par BIOS », corriger le libellé Auto et présenter le réglage du complément CD sur Mega Drive.
      - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Context.cs` et `tests/RetroMediaLab.Chips.Tests/SegaEmu/InstructionCpuTests.cs` : utiliser le même contexte complet pour le 68000 secondaire et vérifier la reprise déterministe des deux modes CPU ; écrire le résultat ciblé dans `artifacts/SegaEmu/integration-tests.log`.
      - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/RuntimeCampaignTests.cs` et modifier `artifacts/SegaEmu/integration-tests/SegaEmu.IntegrationTests.csproj` : préparer les scénarios Debug/Release, métriques, captures et comparaisons aux images existantes, sans les exécuter avant les constructions complètes.
      - [x] Créer `build/Debug/` actualisé et `artifacts/SegaEmu/build-debug-updated.log` : reconstruire avec `scripts/local-building.cmd --building=debug --modules=A` et vérifier la présence de toute la distribution après les corrections de ressources et du contexte secondaire.
      - [x] Conserver les CHD compressés dans la lecture MediaEngine
        - [x] Créer `artifacts/SegaEmu/tools/adapt-chd-mediaengine.ps1`, `src/RetroMediaLab.MediaEngine/Images/Formats/Common/Chd/*.cs`, `Images/Reading/Sources/ChdRandomAccessData.cs` et modifier `Images/Formats/Optical/Chd/ChdOpticalReader.cs` : copier et adapter les décodeurs CHD indépendants depuis les sources locales protégées, raccorder les hunks compressés et les métadonnées au lecteur optique existant sans changer son chemin v5 non compressé ; ne créer aucun lecteur de conteneur dans SegaEmu.
        - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/CompressedChdTests.cs` et `artifacts/SegaEmu/chd-tests.log` : vérifier les CHD synthétiques compressés et non compressés, secteurs et audio via la session optique ; supprimer les médias dans les finally et corriger les nouveaux fichiers si une vérification échoue.
        - [x] Supprimer les répertoires temporaires `C:/Users/overt/AppData/Local/Temp/SegaEmu.ChdTests.*/` laissés par les essais qui avaient échoué à fermer le fichier : vérifier chaque chemin absolu et son préfixe avant suppression.
        - [x] Supprimer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/CompressedChdTests.cs` après utilisation ; conserver le journal et les outils utiles.
      - [x] Conserver les pistes audio et leurs métadonnées dans MediaEngine
        - [x] Créer `artifacts/SegaEmu/tools/adapt-vorbis-mediaengine.ps1`, `src/RetroMediaLab.MediaEngine/Images/Formats/Common/Audio/Vorbis/*.cs`, `Images/Reading/Sources/{ScopedFileRandomAccessStream,VorbisPcmRandomAccessData}.cs` ; modifier `Images/Reading/Sources/ChdRandomAccessData.cs` et `Images/Formats/Tape/Audio/AudioTapeReader.cs`, `Constants/DiskImageFileExtensions.cs` : transférer le décodeur Vorbis indépendant et fournir les PCM par les contrats existants, en partageant les accès fichiers bornés et fermés en finally.
        - [x] Modifier `src/RetroMediaLab.MediaEngine/{Enums/CueFileKind.cs,Constants/CueSheetConstants.cs,Contracts/Optical/*.cs,Functions/MediaDriveBindingFunctions.cs,Images/Formats/Optical/BinCue/*.cs,Images/Reading/Optical/OpticalDiscSession.cs}` et les nouveaux fichiers `src/RetroMediaLab.Chips/Controllers/Sega/CD/{CdTrack,Cdd}.cs`, `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/{MediaEngineDisc,CdDrive}.cs` : accepter les pistes Ogg via MediaEngine, transporter les métadonnées de pistes et préserver LOOP, NOLOOP et leurs positions sans lecture de format dans SegaEmu.
        - [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/OpticalCompanionAudio.cs` et modifier `OpticalDiscSession.cs`, `Images/Formats/Optical/BinCue/BinCueReader.cs` ainsi que `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/MediaEngineDisc.cs` : reprendre la sélection et le placement des pistes WAV/Ogg associées aux images ISO/BIN, derrière une option de session optique activée par SegaEmu, sans changer les autres lecteurs ; conserver les paramètres de source et laisser le contrôleur émulé piloter les accès du lecteur runtime.
        - [x] Créer le test autonome `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OpticalMetadataTests.cs` et les tests temporaires sous `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OpticalAudioTests.cs`, leurs médias synthétiques et `artifacts/SegaEmu/optical-audio-tests.log` : vérifier boucles, audio, index et fichiers associés, puis supprimer les médias dans les finally ; vérifier aussi les pistes Ogg disponibles localement sans modifier les médias fournis.
        - [x] Supprimer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OpticalAudioTests.cs` après validation et conserver les journaux.
      - [x] Créer la distribution Debug des formats optiques et `artifacts/SegaEmu/build-debug-final.log` : vérifier application et 24 modules après les adaptations CHD, Ogg et CUE.
      - [x] Modifier `src/RetroMediaLab.MediaEngine/Contracts/Optical/OpticalTrackDescriptor.cs`, `Functions/MediaDriveBindingFunctions.cs`, `Images/Formats/Optical/BinCue/BinCueReader.cs` et `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OpticalMetadataTests.cs` : préserver le constructeur public préexistant à 22 paramètres, ajouter les métadonnées par initialisation immuable et vérifier un appel à cette ancienne signature pour les modules déjà compilés.
      - [x] Créer les sorties Debug et Release définitives sous `build/` et leurs journaux sous `artifacts/SegaEmu/` avec `scripts/local-building.cmd --building=debug --modules=A` puis `scripts/local-building.cmd --building=release --modules=A` ; vérifier les deux applications et les 24 DLL de modules dans chaque distribution.
    - [x] Exécuter les campagnes complètes et corriger les écarts observés
      - [x] Créer `artifacts/SegaEmu/results/Debug/` et `artifacts/SegaEmu/runtime-debug-tests.log` : exécuter les 29 scénarios, conserver les métriques et les 87 captures comparées identiques ; relever le défaut de reprise binaire commun aux trois disques Mega-CD.
      - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/RuntimeCampaignTests.cs` : permettre un diagnostic ciblé et enregistrer les octets différents ainsi que les états temporaires sous `artifacts/SegaEmu/results/Release-diagnostic/` ; corriger les nouveaux fichiers de contexte SegaEmu/Chips concernés après identification de la cause et écrire le journal ciblé sous `artifacts/SegaEmu/`.
      - [x] Créer les résultats Release complets et les contrôles Debug ciblés des états Mega-CD sous `artifacts/SegaEmu/results/`, après correction ; actualiser les distributions et journaux Debug/Release avec tous les modules si le code de production change, sans répéter les mesures déjà valides lorsque seule la sérialisation est concernée.
    - [x] Créer `docs/projects/emulations/Sega/SegaEmu.md` et `artifacts/SegaEmu/preservation-check.json` : décrire l'architecture finale, les résultats et limites observées, vérifier les empreintes des fichiers protégés, l'absence de dépendances aux autres émulateurs et la couverture de chaque exigence.
    - [x] Supprimer les nouveaux tests temporaires dépendant de ROM, BIOS, fichiers ou applications externes et leurs assemblages/artefacts temporaires après exploitation, notamment `artifacts/SegaEmu/integration-tests/` ; conserver les tests autonomes, captures, résultats, journaux et outils de fabrication utiles.

- [x] Mesurer la différence de performances entre SegaEmu et GenesisPlusGXCS
  - [x] Préparer une comparaison temporaire à conditions identiques
    - [x] Créer `artifacts/SegaEmu/ab-tests/Comparison.csproj` et `Program.cs` : exécuter les deux implémentations Release sur les mêmes 29 scénarios, chauffer leurs chemins, alterner l'ordre de trois passages, mesurer temps moteur et allocations et comparer les images et l'audio hors chronométrage ; libérer chaque cœur en finally.
  - [x] Produire les mesures comparables
    - [x] Créer `artifacts/SegaEmu/ab-release/results.json`, `runtime.json` et `comparison.log` : conserver chaque passage, les médianes par ROM, la variation de FPS, l'intégrité des médias et la correspondance image/audio ; ne modifier aucun code de production.
  - [x] Quantifier l'écart audio observé sur Final Fight CD
    - [x] Modifier `artifacts/SegaEmu/ab-tests/Program.cs` : ajouter un diagnostic ciblé comparant les PCM des deux cœurs trame par trame, avec première différence, amplitude et proportion des échantillons différents, sans modifier la production.
    - [x] Créer `artifacts/SegaEmu/ab-release/audio-diagnostic.json` : mesurer l'écart reproductible de Final Fight CD hors de la campagne chronométrée.
  - [x] Étendre la comparaison à Debug
    - [x] Modifier `artifacts/SegaEmu/ab-tests/Program.cs` : accepter les configurations Debug et Release vérifiées, conserver les résultats séparés et mesurer les mêmes 29 ROM en Debug sur des séquences courtes de 180 trames après 60 trames de chauffe, avec trois passages alternés et contrôles image/audio.
    - [x] Créer `artifacts/SegaEmu/ab-debug/{runtime,results,integrity}.json` et `comparison.log` : exécuter la comparaison Debug après la fin des mesures Release, conserver les passages et leur protocole exact, puis vérifier aussi les 1 800 trames du diagnostic audio Final Fight CD en Debug.
  - [x] Contrôler les deux configurations sur des séquences identiques
    - [x] Modifier `artifacts/SegaEmu/ab-tests/Program.cs` : ajouter `--short-traces` pour reprendre exactement les 180 trames mesurées de Debug en Release, dans une sortie distincte sans remplacer la campagne Release longue.
    - [x] Créer `artifacts/SegaEmu/ab-release-short/{runtime,results,integrity}.json` et `comparison.log` : comparer à nouveau les 29 ROM avec trois passages alternés Release de 180 trames, après la fin du contrôle Debug.
  - [x] Expliquer le résultat et nettoyer
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu.md` : ajouter les résultats A/B contemporains, leur protocole et les pertes ou gains mesurés par machine et par ROM.
    - [x] Supprimer `artifacts/SegaEmu/ab-tests/` et ses fichiers/binaires temporaires après exploitation ; conserver résultats, journal et bilan.

- [x] Vérifier et corriger les options, traductions et changements vidéo de tous les émulateurs
  - [x] Établir le raccordement réel des options
    - [x] Créer `artifacts/Emulation/options-audit-tools/audit-options.py` et `artifacts/Emulation/options-audit.json` : inventorier les options, clés de traduction, valeurs, portée par machine, politique de redémarrage, consommateurs runtime et traductions de toutes les cultures ; relever les raccordements incomplets et le chemin de modification vidéo.
  - [x] Corriger les défauts établis
    - [x] Modifier `src/RetroMediaLab.App/Functions/Emulation/Machine/EmulationRuntimeOptionFunctions.cs` : transmettre uniquement les options à chaud dont la valeur diffère de la valeur courante.
    - [x] Modifier `src/RetroMediaLab.Emulation.{Amstrad,Apple,Commodore,Microsoft,Nec,Nintendo,Sega}/Common/Services/Machine.cs` et tout autre fichier signalé par l'audit : préserver `option.RequiresRestart` en ajoutant les exigences de la politique du backend au lieu de remplacer l'indicateur.
    - [x] Créer un contrôle ciblé temporaire sous `artifacts/Emulation/options-tests/` et des tests autonomes sous `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OptionIntegrationTests.cs` : vérifier localisation réelle, application de toutes les valeurs, état conservé après changement vidéo et politique de redémarrage pour SegaEmu et GenesisPlusGXCS.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/{SegaEmu,GenesisPlusGXCS}/{Constants/OptionConstants.cs,Services/ManagedCore.Options.cs,Services/ManagedCore.Output.cs}` et leurs points d'application identifiés : supprimer les reconstructions pour valeurs inchangées, aligner la politique sur les contraintes de création matérielle et appliquer réellement les rapports d'image.
    - [x] Créer `artifacts/Emulation/options-audit-tools/fix-option-resources.py` et modifier `src/RetroMediaLab.Emulation.Sega/Resources/*/Emulators.resx` et les autres ressources identifiées : créer les clés propres manquantes de GenesisPlusGXCS, réutiliser statiquement les traductions existantes et Argos pour les nouveaux textes dans toutes les langues, garder les valeurs invariantes en base commune.
    - [x] Compléter les options annoncées de GenesisPlusGXCS
      - [x] Créer `artifacts/Emulation/options-audit-tools/connect-genesis-options.py` et modifier `src/RetroMediaLab.Emulation.Sega/Emulators/GenesisPlusGXCS/Sound/{Psg,Ym2413,Ym2612,Ym3438,Opll,SoundUnit}*.cs`, `Video/{Vdp.cs,Vdp.Rendering.cs}`, `Services/ManagedCore.Options.cs` et `SystemCore.Runtime.cs` : recopier localement les gains par canal et le contrôle de limite de sprites déjà disponibles, les raccorder aux options et préserver le comportement par défaut.
      - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/GenesisPlusGXCS/{SystemConfiguration.cs,SystemCore.cs,Cd/CdCartridge.cs,Cd/CdCartridge.Operations.cs,Cd/Cdd.Load.cs,Services/ManagedCore.Options.cs,Services/ManagedCore.Output.cs}` : raccorder taille de RAM CD, précache des flux possédés avec annulation et fermeture en finally, et dessin du curseur de pistolet.
      - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/Common/Interop/Functions/CoreSettingsFunctions.cs` : rendre effectif le sélecteur audio avancé déjà déclaré par GenesisPlusGX, GenesisPlusGXWide et GenesisPlusGXCS, avec les champs et le rafraîchissement du SDK existants, sans réinitialiser la machine.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/{SegaEmu,GenesisPlusGXCS}/{Constants/OptionConstants.cs,Common/SegaBoard.Runtime.cs,SystemCore.Runtime.cs}` et `GenesisPlusGXCS/Cd/Cdd.Load.cs` selon les fichiers existants : appliquer la politique de précache au prochain montage sans recréer le cœur et fermer le flux source avant de transférer son cache, même en cas d'échec de fermeture.
    - [x] Créer `src/RetroMediaLab.Emulation.Example/Resources/*/Emulation.resx` pour le libellé de famille manquant et finaliser les ressources et leur audit sous `artifacts/Emulation/options-audit-tools/` et dans les catalogues concernés : adapter les aides de volume/précache et du sélecteur avancé au fonctionnement raccordé, distinguer les préfixes de ressources des clés réellement affichées et vérifier la couverture globale.
  - [x] Vérifier les corrections et conserver le bilan
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/GenesisPlusGXCS/Video/Vdp.Rendering.cs` et `artifacts/Emulation/options-audit-tools/connect-genesis-options.py` : conserver la classe partielle interne lors de la copie locale du contrôle des sprites.
    - [x] Créer `artifacts/Emulation/options-tests/MetadataAuditTests.cs` et `artifacts/Emulation/option-defaults.json` : inspecter les listes d'options déclarées dans les 24 modules construits, relever les valeurs par défaut hors des choix et les erreurs de chargement, sans démarrer de cœur natif ; supprimer ce test avec le projet temporaire.
    - [x] Modifier les `Constants/OptionConstants.cs` effectivement signalés par cet audit : corriger seulement les valeurs par défaut dont la représentation native est établie, puis vérifier les listes d'options.
    - [x] Créer les contrôles ciblés utiles et leurs résultats sous `artifacts/Emulation/` : vérifier les options en mémoire et les catalogues construits, puis supprimer `artifacts/Emulation/options-tests/` avec ses tests dépendant de fichiers et ses binaires ; conserver les tests autonomes utiles et les journaux.
    - [x] Actualiser `build/Debug/Retro Media Lab/` et le journal `artifacts/Emulation/options-build-debug.log` avec `scripts/local-building.cmd --building=debug --modules=A` ; vérifier application et chaque module.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu.md` : consigner les options vérifiées, corrections et limites réellement constatées.

- [x] Identifier les firmwares Sega et les ROM intégrées dans leurs champs dédiés
  - [x] Établir les identités et contraintes existantes
    - [x] Créer `artifacts/Emulation/sega-firmware/audit.py` et `inventory.json` : inventorier les emplacements de tous les émulateurs Sega, les BIOS et ROM système présents dans `G:\Retro`, les empreintes officielles vérifiées et les contraintes de chargement SG-1000/SMS/MD/CD ; conserver les médias en lecture seule.
  - [x] Raccorder l'identification aux sélecteurs existants
    - [x] Créer `artifacts/Emulation/sega-firmware/update-catalog.py`, `src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Dictionaries/FirmwareCatalog.Known.cs` et modifier `src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/{Dictionaries/FirmwareCatalog.cs,Functions/FirmwareConfigurationFunctions.cs}` : reconnaître le contenu, afficher l'identité officielle ou compatible, affecter uniquement les emplacements réellement compatibles et conserver distincts BIOS, cartouches et jeux intégrés.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/{GenesisPlusGX,GenesisPlusGXWide,GenesisPlusGXCS}/Constants/FirmwareConstants.cs` : exposer les quatre emplacements lock-on déjà consommés par ces cœurs ; conserver la ROM Othello SG-1000 comme cartouche, et valider le chargement des BIOS SMS intégrés avec le mapper existant.
    - [x] Modifier les ressources concernées de toutes les langues avec Argos si de nouveaux textes sont nécessaires ; conserver les noms et empreintes invariants dans la base commune.
  - [x] Permettre le démarrage sans jeu demandé pendant le travail
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Common/LoadRom.cs` et `Emulators/GenesisPlusGXCS/LoadRom.cs` : représenter le port cartouche vide par une taille nulle et un bus ouvert, initialiser le matériel et exécuter le BIOS disponible sans créer de faux fichier de jeu.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/{SegaEmu,GenesisPlusGXCS}/Services/{ManagedCore.cs,ManagedCore.Options.cs,ManagedCore.Output.cs}` et leurs `Factories/MachineFactory.cs` : retirer le refus de média absent, choisir le BIOS régional configuré sans cartouche, conserver insertion/éjection et sauvegardes cohérentes et annoncer la capacité réellement prise en charge ; conserver les limites explicites des API natives externes.
  - [x] Valider et livrer
    - [x] Vérifier les sélecteurs et le démarrage matériel
      - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/FirmwareIntegrationTests.cs`, `artifacts/Emulation/sega-firmware/tests/` et les résultats sous `artifacts/Emulation/sega-firmware/` : contrôler les identités, les affectations et le démarrage réel sans média ; préserver les médias locaux en lecture seule.
      - [x] Modifier `artifacts/Emulation/sega-firmware/update-catalog.py`, `src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Dictionaries/FirmwareCatalog.Known.cs`, les fichiers d'inspection et `GenesisPlusGXCS/LoadRom.cs` déjà concernés : préciser les identités coréenne et asiatique, retirer la compatibilité SG-1000 non établie du BIOS Multivision et finaliser les nouveaux imports et l'indentation.
      - [x] Modifier les tests temporaires `artifacts/Emulation/sega-firmware/tests/LocalFirmwareTests.cs` et leurs résultats : distinguer l'écran noir Multivision de la compatibilité réelle, vérifier insertion puis éjection de cartouche et conserver les limites natives vérifiées.
      - [x] Supprimer `artifacts/Emulation/sega-firmware/tests/` après validation, avec les tests dépendant de fichiers et leurs binaires ; conserver les contrôles autonomes, captures et journaux.
    - [x] Actualiser `build/Debug/Retro Media Lab/` avec `scripts/local-building.cmd --building=debug --modules=A` et conserver `artifacts/Emulation/sega-firmware/build-debug.log` ; vérifier application et les 24 modules.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu.md` : consigner les BIOS reconnus, les ROM intégrées utilisables, les contraintes par machine et les résultats vérifiés.

- [x] Restaurer le démarrage SEGA avec cartouche sauf désactivation explicite
  - [x] Reproduire le profil SMS actuel
    - [x] Créer `artifacts/Emulation/sega-boot-logo/tests/BootLogo.Tests.csproj`, `BootLogoTests.cs` et les résultats sous `artifacts/Emulation/sega-boot-logo/` : utiliser le BIOS Hang-On du champ Europe et Forgotten Worlds Europe pour vérifier région, BIOS chargé et images au démarrage, en conservant les médias source et en libérant les cœurs et sessions dans finally.
  - [x] Corriger la préparation et le réglage initial
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/Common/Interop/Functions/FirmwareFunctions.cs` : rendre les BIOS SMS reconnus disponibles sous leurs autres noms régionaux compatibles dans la session, préserver les sélections régionales explicites et refuser toute déduction depuis le seul nom de fichier.
    - [x] Modifier les `Constants/OptionConstants.cs` de `SegaEmu`, `GenesisPlusGXCS`, `GenesisPlusGX`, `GenesisPlusGXWide`, `Gearsystem` et `SmsPlusGX` : activer le BIOS par défaut avec leurs valeurs natives existantes, conserver une désactivation enregistrée et ne modifier aucun profil utilisateur.
  - [x] Vérifier et livrer
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/FirmwareIntegrationTests.cs` et le banc temporaire : vérifier la valeur par défaut et la désactivation explicite ; vérifier les images de démarrage avec BIOS activé/désactivé ainsi que la priorité des sélections régionales ; conserver les résultats et supprimer le banc temporaire, ses sessions et binaires après usage.
    - [x] Actualiser `build/Debug/Retro Media Lab/` avec `scripts/local-building.cmd --building=debug --modules=A`, conserver `artifacts/Emulation/sega-boot-logo/build-debug.log` et vérifier l'application et les 24 modules.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu.md` : expliquer la cause observée, les alias régionaux vérifiés, les réglages conservés et les résultats.

- [x] Consigner l'audit SegaEmu et les solutions proposées
  - [x] Rédiger le bilan demandé sans modifier l'émulation
    - [x] Créer `docs/projects/emulations/Sega/SegaEmu-audit.md` : reprendre chaque constat, les références au code, les actions correctives par fichier, les gains attendus, les risques de ralentissement et le protocole de validation sans perte reproductible, en distinguant vitesse courante, démarrage, mémoire et sauvegardes ; conserver toutes les corrections proposées comme non réalisées.

- [ ] Expérimenter les routes de l'audit SegaEmu, sans commit ni remplacement de l'original
  - [x] Sélecteur 1 — politique d'exécution du 68000 (arrêt obligatoire après son bilan)
    - [x] Préparer la référence et le banc
      - [x] Créer `scripts/emulation/segaemu-cpu-routes.ps1`, `artifacts/Emulation/segaemu-routes/cpu/manifest.json` et le banc temporaire généré : construire une référence Debug/Release avant modification, conserver ses empreintes, préparer des scénarios 16 bits/CD et des témoins 8 bits à médias identiques ; libérer les cœurs et sessions dans finally.
    - [x] Fabriquer les routes du premier sélecteur uniquement
      - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Contracts/Cpu68000ExecutionProfile.cs` et `Services/Cpu68000.Profile.cs`, modifier `Services/Cpu68000.cs`, `Services/Cpu68000.Instructions.cs` et `Interfaces/ICpu68000Bus.cs` : conserver le chemin original, ajouter une politique générique configurable et une boucle spécialisée, avec horloges, rafraîchissement et TAS définis par le profil.
      - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Contracts/CpuRoute.cs` et `Functions/CpuRouteFunctions.cs`, modifier `Common/SystemConfiguration.cs`, `Common/SegaBoard.cs`, `Services/ManagedCore.Options.cs` et `Machines/MegaCd/Hardware/Scd.cs` : sélectionner la route par instance depuis le banc de tests, appliquer les profils Sega aux deux processeurs et laisser les autres solutions sur l'original.
    - [x] Vérifier puis mesurer chaque route
      - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/InstructionCpuTests.cs` et créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/CpuRouteTests.cs` ainsi que le projet temporaire `.tests/Routes.Tests.csproj` : ajouter les contrôles de programmes, états, route réellement instanciée et témoins 8 bits ; consigner le premier résultat (34 réussites, 2 défauts de raccordement détectés).
      - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Common/SegaBoard.Buses.cs` : faire respecter le sélecteur par la réinitialisation du 68000 principal qui recréait encore l'original ; créer les journaux de revalidation Debug/Release sous `artifacts/Emulation/segaemu-routes/cpu/`.
      - [x] Modifier `scripts/emulation/segaemu-cpu-routes.ps1` : fermer et attendre les processus possédés dans finally, conserver leurs journaux et inclure le projet temporaire `.tests` dans le nettoyage.
      - [x] Créer les résultats Debug/Release sous `artifacts/Emulation/segaemu-routes/cpu/` : exécuter d'abord l'original, puis les candidats isolés avec tous les autres sélecteurs inchangés ; conserver passages, sorties, allocations, temps et incertitudes, sans promouvoir une route en production.
      - [x] Actualiser les distributions Debug et Release et les journaux sous `artifacts/Emulation/segaemu-routes/cpu/` avec les scripts de construction de tous les modules ; vérifier applications et 24 modules.
      - [x] Supprimer les projets, tests dépendant des médias, copies de référence binaires et sessions temporaires créés par le banc après exploitation ; conserver le générateur, les tests autonomes, empreintes, mesures et captures utiles.
      - [x] Créer `docs/projects/emulations/Sega/SegaEmu-routes-tests.md` et modifier `SegaEmu-audit.md` : consigner les routes du premier sélecteur, résultats, gains/pertes et la procédure progressive demandée ; laisser les sélecteurs suivants en attente de l'utilisateur, puis arrêter le travail pour présenter ce bilan.

- [x] Refaire le premier sélecteur 68000 selon le périmètre corrigé, sans commit
  - [x] Retirer le bilan précédent
    - [x] Supprimer docs/projects/emulations/Sega/SegaEmu-routes-tests.md et modifier SegaEmu-audit.md pour retirer ses conclusions et son lien.
  - [x] Préparer les routes et le banc ciblé
    - [x] Modifier les fichiers Execution/Contracts/Cpu68000ExecutionProfile.cs et Execution/Services/Cpu68000.Profile.cs de src/RetroMediaLab.Chips/CPU/Motorola/M68000, ainsi que SegaEmu/Contracts/CpuRoute.cs et Functions/CpuRouteFunctions.cs : conserver original/profile/specialized et ajouter une route spécialisée générique et une route à accès au contexte optimisé.
    - [x] Remplacer scripts/emulation/segaemu-cpu-routes.ps1 et créer ses sources temporaires sous artifacts/Emulation/segaemu-routes/cpu-targeted/.work : compiler uniquement les sources CPU/SegaEmu nécessaires avec les dépendances communes existantes ; mesurer le CPU isolé et les machines complètes sur les seuls jeux MD/MCD retenus, avec temps, cycles, appels, allocations, GC et états.
  - [x] Corriger le chargement des dépendances du banc
    - [x] Renommer artifacts/Emulation/segaemu-routes/cpu-targeted/results-Release.json et run-Release.log en fichiers invalid-release-mixed-dependencies pour conserver le passage interrompu sans le mélanger aux résultats valides.
    - [x] Modifier scripts/emulation/segaemu-cpu-routes.ps1 : recopier explicitement les DLL de la configuration demandée après compilation et vérifier leurs SHA-256 avant de lancer le banc ; créer dependencies-Debug.json ou dependencies-Release.json.
  - [x] Exécuter les comparaisons ciblées
    - [x] Créer artifacts/Emulation/segaemu-routes/cpu-targeted/initial-debug-before-dependency-check.json : archiver le premier relevé Debug avant de le remplacer par une exécution avec empreintes des dépendances vérifiées.
    - [x] Créer artifacts/Emulation/segaemu-routes/cpu-targeted/selection.json et les mesures Debug/Release : choisir les scénarios les plus lents de la référence, exécuter original puis les candidates, avec répétitions appariées et vérification du travail réellement exécuté.
    - [x] Modifier scripts/emulation/segaemu-cpu-routes.ps1 : nettoyer dans finally les répertoires .session-GUID possédés par le banc, y compris après interruption du processus de test.
    - [x] Supprimer artifacts/Emulation/segaemu-routes/cpu-targeted/.work et ses sessions, projets, sources de tests et binaires temporaires après exploitation ; conserver seulement les résultats et le générateur.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu-audit.md : noter les routes fabriquées et les nouveaux résultats ciblés avec leurs limites, puis arrêter après le premier sélecteur.

- [x] Préparer la refonte complète sur refactor-sega-emu
  - [x] Annuler les prototypes et conserver les documents
    - [x] Restaurer src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Interfaces/ICpu68000Bus.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Instructions.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Common/SegaBoard.Buses.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Common/SegaBoard.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Common/SystemConfiguration.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Options.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Restaurer tests/RetroMediaLab.Chips.Tests/SegaEmu/InstructionCpuTests.cs depuis HEAD : supprimer les changements expérimentaux.
    - [x] Supprimer scripts/emulation/segaemu-cpu-routes.ps1 : retirer le fichier expérimental non suivi.
    - [x] Supprimer src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Contracts/Cpu68000ExecutionProfile.cs : retirer le fichier expérimental non suivi.
    - [x] Supprimer src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Profile.cs : retirer le fichier expérimental non suivi.
    - [x] Supprimer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Contracts/CpuRoute.cs : retirer le fichier expérimental non suivi.
    - [x] Supprimer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Functions/CpuRouteFunctions.cs : retirer le fichier expérimental non suivi.
    - [x] Supprimer tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/CpuRouteTests.cs : retirer le fichier expérimental non suivi.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu-audit.md : distinguer les résultats historiques des prototypes retirés et le nouveau chantier de refonte.
  - [x] Publier les documents avant de démarrer la branche
    - [x] Modifier docs/tasks/emulation/segaemu.md : consigner le nettoyage ; indexer et committer uniquement docs/tasks/emulation/segaemu.md et docs/projects/emulations/Sega/SegaEmu-audit.md, puis pousser main sur origin.
    - [x] Créer la référence Git refs/heads/refactor-sega-emu depuis le commit documentaire poussé et la sélectionner ; détailler ensuite les actions de refonte dans docs/tasks/emulation/segaemu.md avant toute modification du code.

- [x] Refondre SegaEmu et les puces utilisées, sur refactor-sega-emu
  - [x] Conserver une référence fonctionnelle avant réécriture
    - [x] Créer artifacts/Emulation/segaemu-refactor/.work et son banc temporaire : compiler les seules sources SegaEmu et puces concernées, réutiliser les dépendances communes, capturer images/audio et états bruts de référence en Debug et Release, avec libération des cœurs et sessions dans finally.
  - [x] Rendre le 68000 indépendant des règles de carte
    - [x] Créer src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Contracts/Cpu68000Configuration.cs et Services/Cpu68000.Timing.cs ; modifier Cpu68000.cs, Cpu68000.Instructions.cs, Cpu68000.Tables.cs et ICpu68000Bus.cs : une configuration neutre, une table canonique de cycles, une boucle commune, aucune sélection implicite MD/CD ni agrégation d'IRQ de carte.
    - [x] Créer SegaEmu/Functions/CpuConfigurationFunctions.cs et SegaEmu/Buses/{MappedCpuBus,MegaDriveCpuBus,MegaCdCpuBus}.cs ; modifier Common/SegaBoard*.cs, State/SegaBoard.State.cs et Machines/MegaCd/Hardware/Scd*.cs : appliquer explicitement les politiques Sega, isoler les bus, garder les accès directs et déplacer les masques d'IRQ dans la carte.
  - [x] Séparer le VDP et le PCM du câblage de la console
    - [x] Créer src/RetroMediaLab.Chips/Video/Sega/VDP/Contracts/VdpResetPreset.cs ; modifier IVdpBus.cs, Vdp.cs, Vdp.Controller.cs et le contrat de configuration vidéo : remplacer BIOS/cartouche/SVP/WorkRam par des signaux et fenêtres DMA, avec registres initiaux fournis par la carte.
    - [x] Modifier SegaEmu/Common/SegaBoard.Buses.cs, Common/SegaBoard.cs et Common/SystemConfiguration.cs : porter les décisions de firmware, lunettes 3D et premier mot DMA sur la carte, avec accès par bloc à la mémoire DMA.
    - [x] Modifier src/RetroMediaLab.Chips/Audio/Ricoh/RF5C164/Rf5c164.cs et SegaEmu/Machines/MegaCd/Hardware/Scd.cs : fournir une primitive de chargement de RAM PCM, déplacer les registres, masques et rebouclages du transfert CD vers son contrôleur.
  - [x] Retirer les multiplicateurs de carte des autres puces
    - [x] Modifier Chips/CPU/Zilog/Z80/Instruction/Services/CpuZ80.cs et CpuZ80.Tables.cs : exprimer les tables en T-states et recevoir explicitement le multiplicateur d'horloge, neutre par défaut.
    - [x] Modifier Chips/Audio/TexasInstruments/SN76489/Instruction/Sn76489.cs et Chips/Audio/Ricoh/RF5C164/Rf5c164.cs : fournir les unités d'horloge au constructeur, sans facteur Sega implicite.
    - [x] Créer SegaEmu/Constants/MachineClockRatios.cs ; modifier Functions/CpuConfigurationFunctions.cs, Common/SegaBoard*.cs, Common/Audio/Sound.Unit.cs et Machines/MegaCd/Hardware/Scd.cs : fournir les facteurs Sega aux puces, et ajouter leurs sources aux contrôles ciblés dans artifacts/Emulation/segaemu-refactor/.work/run.ps1.
  - [x] Fiabiliser les contextes des périphériques et le chargement d'état
    - [x] Créer Chips/Controllers/Sega/Input/Contracts/InputDeviceConfiguration.cs et SegaEmu/Functions/InputConfigurationFunctions.cs ; modifier InputHardware.cs, InputHardware.Input.cs, InputHardware.Io.cs et IoController.cs : sortir les métadonnées ROM et le gain PSG du contrôleur, séparer la liaison des callbacks de la remise à zéro.
    - [x] Créer src/RetroMediaLab.Chips/Controllers/Sega/Input/InputHardware.Context.cs et modifier ses contrats nécessaires : capturer les phases, compteurs et temporisations des périphériques, sans conserver de callbacks dans l'état.
    - [x] Modifier SegaEmu/State/SegaBoard.State.cs et Machines/MegaCd/Hardware/Scd.Context.cs : contrôler tailles et marqueur interne avant Reset, ajouter le contexte d'entrée dans une version de sauvegarde explicite, conserver la lecture du format précédent.
  - [x] Répartir les responsabilités dans SegaEmu
    - [x] Déplacer Common/{MachineResources,SystemConfiguration}.cs vers Contracts/, SystemHardware.cs vers Constants/ et Common/Audio/SoundUnit*.cs vers Audio/ ; extraire SoundConfiguration.cs dans Contracts/ ; modifier les références SegaEmu et tests concernés.
    - [x] Créer artifacts/Emulation/segaemu-refactor/.work/extract-schedulers.ps1 : extraire les méthodes avec Roslyn en qualifiant les accès à la carte, sans changer leurs expressions ; supprimer cet outil avec .work après validation.
    - [x] Créer les composants Scheduling/{MegaDriveFrameScheduler,MegaCdFrameScheduler,EightBitFrameScheduler}.cs à partir des ordonnanceurs existants ; modifier SegaBoard.cs et Machines/*/*Machine.cs pour choisir le routage une fois à l'initialisation et conserver les mêmes algorithmes.
    - [x] Déplacer les fichiers partiels d'intégration SegaBoard vers Boards/ et Buses/ selon leur responsabilité, les chargeurs LoadRom vers Media/Loading/, supprimer imports et vides redondants, garder les protocoles matériels et la compatibilité SC-3000 existants sans inventer un clavier absent.
  - [x] Réduire les ressources et copies inutiles sans modifier les contrats partagés
    - [x] Modifier SegaEmu/Audio/Sound.Unit.cs et Sound.Unit.Context.cs : créer la FM et son buffer à la première utilisation nécessaire, préserver la compatibilité de contexte et le comportement des ports.
    - [x] Modifier SegaBoard.cs, Cartridge/CartridgeAddressSpace.cs et Media/Loading/LoadRom.cs : créer les buffers annexes et tables d'adressage à leur utilisation, dimensionner la ROM 8 bits avec ses réserves de firmware et croissance contrôlée.
    - [x] Modifier Services/ManagedCore.cs et ManagedCore.Output.cs, créer Services/ManagedCore.Persistence.cs : isoler les accès aux sauvegardes persistantes, conserver la dernière image quand le rendu est sauté, regrouper les copies contiguës, préserver la propriété et la durée de vie des tableaux publiés.
  - [x] Corriger les erreurs de compilation de la refonte
    - [x] Modifier Chips/Audio/TexasInstruments/SN76489/Instruction/Sn76489.cs, Controllers/Sega/Input/InputHardware.cs et InputHardware.Context.cs, CPU/Motorola/M68000/Execution/Services/Cpu68000.cs : terminer le parametre horloge, declarer configuration et spans, restaurer la primitive abs.
  - [x] Corriger la reserve des cartouches 8 bits
    - [x] Modifier SegaEmu/Boards/SegaBoard.cs : inclure les pages non mappees a 0x510000 dans la capacite initiale.
  - [x] Corriger la taille retournee des etats v3
    - [x] Modifier SegaEmu/State/SegaBoard.State.cs : compter le contexte des entrees deja recharge dans la taille retournee.
  - [x] Vérifier les contrats, les machines et les coûts de la refonte
    - [x] Modifier les tests autonomes existants et créer tests/RetroMediaLab.Chips.Tests/SegaEmu/ReusableChipTests.cs : vérifier CPU neutre et configurable, DMA PCM et reprise effective des protocoles d'entrée.
    - [x] Créer les relevés sous artifacts/Emulation/segaemu-refactor/ : vérifier les machines affectées sur programmes en mémoire, les états anciens/nouveaux et invalides, puis comparer les deux jeux MD/MCD ciblés en Debug et Release, sans compiler l'application ni les autres émulateurs.
    - [x] Modifier le banc temporaire .work/run.ps1 et Program.cs, créer .work/reference-source depuis 476fc8779 : étendre la référence et les campagnes à toutes les machines et à plusieurs ROM déjà utilisées, sans réintroduire les anciens prototypes ; conserver par jeu les écarts, problèmes, corrections et retests.
    - [x] Creer artifacts/Emulation/segaemu-refactor/.work/ChipsTests.csproj : compiler seulement les tests SegaEmu autonomes, journaliser Debug et Release ; contourner uniquement la compilation du test NEC etranger au perimetre, sans le modifier.
    - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OptionIntegrationTests.cs et Emulation/Sega/FirmwareIntegrationTests.cs : corriger les references qualifiees SE.Common vers Contracts et Audio ainsi que le champ paresseux _smsComponent ; creer .work/integration-tests/IntegrationTests.csproj pour les controles SegaEmu de reprise et ressources en Debug et Release.
    - [x] Modifier .work/run.ps1 : isoler les caches de compilation par configuration et etape ; creer invalid-after-Release.json et relancer Release apres reconstruction ciblee de Chips pour aligner sa version attendue.
    - [x] Modifier SegaEmu/Boards/SegaBoard.cs : conserver 8 Mio pour les fenetres BIOS historiques de 4 Mio a partir de 0x400000, corriger les erreurs des cinq tests options avec BIOS actif ; creer les retests 8 bits Debug et Release apres correction.
    - [x] Modifier SegaEmu/Constants/SystemHardware.cs et les fichiers SegaEmu qui le referencent : aligner son espace de noms sur Constants ; creer .work/clean-usings.ps1 pour retirer seulement les imports signales inutiles par Roslyn, puis creer les journaux de compilation du module Sega en Debug et Release et des tests finaux.
    - [x] Modifier .work/run.ps1 et .work/integration-tests/IntegrationTests.csproj : apres construction du module reel, utiliser directement ses DLL et Chips plutot que recompilation de copies source homonymes ; creer les campagnes finales completes Debug et Release, sans ambiguite de types anciens dans les caches du banc.
    - [x] Creer .work/reference-module depuis 476fc8779 et .work/build-reference.ps1 : construire Chips puis le module Sega de reference, avec leurs frontieres assemblees reelles et les seules dependances communes deja construites ; creer une nouvelle reference Debug et Release comparable aux DLL finales, en verifiant les empreintes de sorties precedentes.
    - [x] Modifier Chips/Audio/TexasInstruments/SN76489/Instruction/Sn76489.cs, CPU/Motorola/M68000/Execution/Services/{Cpu68000,Cpu68000.Tables}.cs, CPU/Zilog/Z80/Instruction/Services/CpuZ80.Tables.cs, Controllers/Sega/Input/InputHardware.cs et les tests SegaEmu modifies : retirer les espaces de fin de ligne et lignes finales surnumeraires signales par git diff --check.
    - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/ReusableChipTests.cs : ajouter une reprise de paquet souris au milieu du delai de reponse et des mouvements signes ; creer les journaux finaux des tests puces Debug et Release.
    - [x] Modifier Chips/CPU/Zilog/Z80/Instruction/Services/CpuZ80.cs et CpuZ80.Tables.cs, tests/RetroMediaLab.Chips.Tests/SegaEmu/InstructionCpuTests.cs : precalculer et partager les six tables selon le multiplicateur neutre fourni, conserver le ratio dynamique independant ; couvrir les horloges 1 et 15, archiver les premiers releves, reconstruire Chips seulement et retester toutes les machines dans les deux configurations.
    - [x] Supprimer artifacts/Emulation/segaemu-refactor/.work avec ses tests externes, binaires, états de référence et sessions, ainsi que compiler-command.txt, compiler-diagnostic.log, compiler-references.json et reference-resolution.json ; conserver journaux et mesures utiles.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu.md et SegaEmu-audit.md : documenter l'architecture effective, les contrats réutilisables, la compatibilité, les mesures et limites ; terminer les cases réellement réalisées.

- [x] Preparer le commit global demande
  - [x] Actualiser le statut documentaire
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu-audit.md : remplacer le statut temporaire non commite par la validation de la refonte sur refactor-sega-emu.

- [x] Valider Pico sur les nouvelles ROM et verifier le perimetre 32X
  - [x] Tester le materiel existant
    - [x] Creer artifacts/Emulation/segaemu-pico/.work/Program.cs et Run.ps1 : utiliser les DLL SegaEmu/Chips Debug et Release, executer cinq ROM Pico, mesurer les FPS, capturer des images et verifier stylet, bouton et pages, avec destruction des coeurs et sessions dans finally.
  - [x] Corriger les defauts constates
    - [x] Modifier SegaEmu/Buses/SegaBoard.MainMemory.cs : retourner les bits regionaux Pico JP/PAL/US/EU corrects.
    - [x] Modifier SegaEmu/State/SegaBoard.State.cs et Machines/Pico/PicoMachine.cs : ajouter un contexte de carte specialise et versionne pour sauvegarder/restaurer la page, en conservant la lecture v2/v3 et le format des autres machines.
    - [x] Creer tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/PicoIntegrationTests.cs : verifier les quatre codes regionaux, le contexte de page et le rejet avant mutation ; creer les releves de retest Debug/Release.
    - [x] Creer artifacts/References/Machines/Sega/PicoDrive-Pico/source-index.json : identifier les fichiers audio Pico amont manquants localement, avant de definir leur raccordement eventuel.
    - [x] Creer artifacts/References/Machines/Sega/PicoDrive-Pico/{pico.c,memory.c,xpcm.c} : conserver les sources audio et registres amont utiles au diagnostic.
    - [x] Creer src/RetroMediaLab.Chips/Audio/Sega/PicoAdpcm/PicoAdpcm.cs et PicoAdpcm.Context.cs : decoder autonome ADPCM esclave, FIFO 64 octets, gain, filtre, interruption et contexte, adapte des sources amont conservees.
    - [x] Modifier SegaEmu/Machines/Pico/PicoMachine.cs et creer PicoMachine.Audio.cs : posseder les registres Pico, brancher le decoder, son contexte, les acquittements IRQ et les ecritures audio ; retirer les anciens registres factices de Buses/SegaBoard.MainMemory.cs.
    - [x] Modifier SegaEmu/Boards/SegaBoard.cs, Boards/SegaBoard.Configuration.cs, Boards/SegaBoard.Initialization.cs, Buses/SegaBoard.ChipWiring.cs, Buses/MegaDriveCpuBus.cs et Scheduling/MegaDriveFrameScheduler.cs : ajouter les points de synchronisation audio et priorite IRQ facultatifs, conserver les chemins des autres machines.
    - [x] Creer tests/RetroMediaLab.Chips.Tests/SegaEmu/PicoAdpcmTests.cs ; etendre PicoIntegrationTests.cs pour FIFO, filtre, son et reprise de contexte, puis conserver les retests des ROM et les captures Debug/Release.
    - [x] Modifier SegaEmu/Media/Loading/LoadRom.cs et LoadRom.Region.cs : identifier Pico avant la detection regionale en conservant le changement de boutisme, appliquer la priorite PAL declaree par les en-tetes Pico (EF, 8F), verifier la region effective sans se fonder sur le nom du fichier ; etendre PicoIntegrationTests.cs et retester les captures.
    - [x] Modifier SegaEmu/Boards/SegaBoard.cs, Buses/SegaBoard.ChipWiring.cs et Machines/Pico/PicoMachine.Audio.cs : cabler HINT sur le niveau 5 propre a Pico au lieu du niveau 4 Mega Drive ; verifier ce signal dans PicoIntegrationTests.cs.
    - [x] Modifier SegaEmu/Services/ManagedCore.Input.Hardware.cs : permettre le stylet sur la zone livre en maintenant le bouton central, conserver clic gauche/contact et clic droit/bouton rouge ; verifier les coordonnees et pages via PicoIntegrationTests.cs sans media externe.
    - [x] Creer artifacts/Emulation/segaemu-pico/.work/Regression.cs et son projet : comparer Aladdin MD et Batman Returns MCD aux empreintes precedentes, verifier les etats en Debug et Release ; noter les releves et supprimer ce banc avec .work.
    - [x] Modifier Chips/Audio/Sega/PicoAdpcm/PicoAdpcm.Context.cs et PicoAdpcm.cs, tests/RetroMediaLab.Chips.Tests/SegaEmu/PicoAdpcmTests.cs : rejeter les horloges et compteurs de contexte corrompus avant mutation ; aligner les bornes du taux audio et retester les contrats.
    - [x] Modifier Chips/Audio/Sega/PicoAdpcm/PicoAdpcm.cs et Boards/SegaBoard.Initialization.cs : presenter la table du decoder en lignes et retirer les espaces de fin de ligne ; creer les empreintes des sources et medias testes.
    - [x] Copier les DLL et PDB Sega/Chips construites dans build/Debug/Retro Media Lab/Modules/sega et lib, puis les emplacements Release correspondants ; conserver src/RetroMediaLab.Emulation.Sega/module.json dans chaque module et verifier les empreintes.
    - [x] Creer artifacts/References/Machines/Sega/PicoDrive-Pico/common/pico.c : conserver la reference du cablage HINT et de la detection regionale utilisee pour la correction.
    - [x] Modifier artifacts/Emulation/segaemu-pico/.work/Program.cs et Run.ps1 : prolonger seulement Le Roi Lion en Debug a 900 trames par passage, car la fenetre courte ne couvre pas son demarrage audio ; conserver extended-results-Debug.json et les captures/audio correspondantes.
  - [x] Conserver le bilan et nettoyer
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu.md et SegaEmu-audit.md : noter les ROM, captures, vitesses, limites et la difference entre option generale 32X et support du coeur.
    - [x] Supprimer artifacts/Emulation/segaemu-pico/.work et ses sources, projets, binaires et sessions temporaires ; conserver mesures et captures.

- [x] Regler la sensibilite des peripheriques de pointage SegaEmu
  - [x] Raccorder le multiplicateur dans les entrees et les options
    - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Input.cs : appliquer un gain reglable aux deltas relatifs et au pointeur integre, conserver les fractions et consommer chaque mouvement une seule fois.
    - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs : proposer x0.25 a x8, x2 par defaut, dans Manettes sans redemarrage.
  - [x] Traduire le reglage
    - [x] Modifier src/RetroMediaLab.Emulation.Sega/Resources/*/Option.resx : ajouter titre et description traduits avec Argos ; conserver les multiplicateurs invariants dans 00-Base seulement.
  - [x] Adapter la presentation demandee pendant le travail
    - [x] Modifier src/RetroMediaLab.Emulation/Contracts/EmulationSettingsNumericRange.cs et App/Theme/Base/Functions/Views/Emulation/Settings/EmulationSettingsFieldControlFunctions.cs : ajouter une saisie numerique avec boutons par pas de 0.10, precision de 0.01 et curseur reglable au centieme, sans changer les autres champs.
    - [x] Modifier Sega/Emulators/SegaEmu/Constants/OptionConstants.cs et creer Constants/PointerConstants.cs : remplacer la liste initiale par une plage numerique, dans Souris et par port avec heritage du reglage Souris.
    - [x] Modifier Sega/Emulators/Common/Interop/Functions/CoreSettingsFunctions.cs, Factories/CoreMachineFactory.cs et SegaEmu/Factories/MachineFactory.cs : valider les plages et decrire les champs propres a chaque port de pointage seulement.
    - [x] Modifier SegaEmu/Services/ManagedCore.Input.cs et ManagedCore.Options.cs : accepter les valeurs au centieme, appliquer le reglage global ou celui du port, conserver positions et fractions independantes par port.
    - [x] Modifier Sega/Resources/*/Option.resx : ajuster titre et aide traduits, retirer les anciens libelles de choix devenus inutiles.
  - [x] Raccorder le nouveau controle aux themes existants
    - [x] Modifier src/RetroMediaLab.App/Theme/Common/ThemeBindingScope.cs et les quatre Theme/*/SettingsFieldView.cs : reconstruire une vue numerique independante, relier les valeurs et liberer les liaisons existantes a la fermeture.
  - [x] Completer les peripheriques analogiques de pointage
    - [x] Modifier SegaEmu/Constants/PointerConstants.cs, Services/ManagedCore.Input.cs et ManagedCore.Input.Hardware.cs : inclure Paddle Control et Sports Pad dans les champs par port, raccorder leur mouvement de souris regle sans supprimer leurs axes de manette existants.
    - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/PointerSensitivityTests.cs : verifier les deux peripheriques et le retour aux axes de manette apres leur mouvement.
  - [x] Valider et livrer
    - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/PointerSensitivityTests.cs : verifier centiemes, gain, fractions, bornes, peripheriques, ports independants, metadonnees et changement a chaud.
    - [x] Modifier artifacts/Emulation/segaemu-pointer/.work/PointerTests.csproj et creer les tests UI temporaires necessaires : executer uniquement les tests utiles et conserver les journaux Debug/Release.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu.md : documenter sensibilite, perimetre et validation ; construire les sorties locales necessaires a la livraison et les verifier.
    - [x] Supprimer artifacts/Emulation/segaemu-pointer/.work : retirer sources, projets temporaires, binaires et caches apres verification ; terminer les cases realisees.

- [x] Rassembler les references 32X pour une future implementation SegaEmu
  - [x] Constituer les sources techniques verifiees
    - [x] Creer artifacts/References/Machines/Sega/32X/source-index.json : enregistrer depots, revisions fixes, chemins locaux, URL et empreintes des references selectionnees.
    - [x] Creer artifacts/References/Machines/Sega/32X/PicoDrive/ : conserver les sources pertinentes des SH-2, bus, synchronisation, video et PWM depuis le depot amont.
    - [x] Creer artifacts/References/Machines/Sega/32X/ares/ : conserver les composants SH-2 et 32X utiles comme seconde implementation independante.
    - [x] Creer artifacts/References/Machines/Sega/32X/jgenesis/ : conserver les composants SH-2 et 32X et leurs notes techniques.
    - [x] Creer artifacts/References/Machines/Sega/32X/MAME/ : conserver les composants 32X/SH-2 utiles et les drapeaux effectifs du pilote.
    - [x] Creer artifacts/References/Machines/Sega/32X/manuals/ : conserver les manuels techniques Sega/Hitachi accessibles et leurs URL originales, sans BIOS ni ROM.
    - [x] Creer artifacts/References/Machines/Sega/32X/BlastEm/ : conserver les sources SH-2/32X de la release 1.0.0 et identifier sa revision Mercurial, car la FAQ historique est depassee.
    - [x] Creer artifacts/References/Machines/Sega/32X/manuals/32x-hardware-manual-supplement-2.md et indexer ses sources : conserver les corrections de synchronisation/interruptions a confronter aux scans Sega.
    - [x] Completer artifacts/References/Machines/Sega/32X/BlastEm/sh7095.c et sh7095.h : conserver le modele SoC utilise par BlastEm et distinguer SH7095/SH7604 dans le dossier.
    - [x] Completer artifacts/References/Machines/Sega/32X/source-index.json et MAME/src/mame/sega/mdconsole.cpp : ajouter les preuves des variantes, les limites et les liens de tests materiels existants.
    - [x] Supprimer artifacts/References/Machines/Sega/32X/BlastEm/blastem-1.0.0-source.tar.gz et manuals/32X-Hardware-Manual-Rev8.pdf (page HTML du miroir public, pas un PDF), apres extraction selective : conserver les quatorze sources utiles, les empreintes et la revision complete, sans conserver le reste du depot.
  - [x] Preparer le dossier de conception sans modifier l'emulateur
    - [x] Creer docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : lister les emulateurs confirmes, distinguer coeurs et interfaces, cartographier les registres/composants/horloges et les raccordements au SegaEmu actuel ; indiquer les points a verifier et un ordre de fabrication/test.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu.md : ajouter le lien vers ce dossier de recherche ; finaliser source-index.json avec les empreintes et verifier les fichiers telecharges et les liens locaux.

- [ ] Implementer le 32X dans SegaEmu et ses puces reutilisables
  - [x] Fabriquer et valider le processeur SH-2
    - [x] Creer artifacts/Emulation/segaemu-32x/.work/GenerateSh2.py : adapter les instructions et le decodeur de reference inspectes ; verifier chaque conversion avant compilation.
    - [x] Creer src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Contracts/ISh2Bus.cs, Sh2.cs, Sh2.Instructions.cs, Sh2.Decoder.cs et Sh2.Context.cs : instructions, exceptions, delay slots, horloge, interruptions et contexte sans dependance Sega.
    - [x] Creer tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs et artifacts/Emulation/segaemu-32x/.work/ChipsTests.csproj : valider instructions, branches, exceptions, interruptions et contexte sur bus en memoire ; conserver les journaux.
  - [x] Fabriquer les peripheriques et circuits du 32X
    - [x] Creer src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/Sh7095.cs et Sh7095.Context.cs : bus/cache, registres internes, FRT, watchdog, division, SCI, DMA et contexte du SoC autour du SH-2.
    - [x] Creer src/RetroMediaLab.Chips/Video/Sega/VDP32X/Vdp32X.cs et Vdp32X.Context.cs : framebuffer, palette, table de lignes, trois modes, overwrite, autofill, IRQ et contexte.
    - [x] Creer src/RetroMediaLab.Chips/Audio/Sega/PWM32X/Pwm32X.cs et Pwm32X.Context.cs : FIFO, cadence, routage, interruption/DREQ et audio horodate avec contexte.
    - [x] Creer tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs : valider les circuits et peripheriques sur memoire synthetique avant essais machine.
  - [x] Raccorder la machine et les reglages existants
    - [x] Modifier Chips/Video/Sega/VDP/Vdp.Output.cs : exposer un callback de ligne rendue et les indices de couleur empruntes, sans changer le rendu des machines sans extension.
    - [x] Creer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs et ses fichiers Bus, Registers, Scheduling, State, Boot : posseder les deux SoC, la SDRAM, les BIOS, les registres et la synchronisation avec la Mega Drive.
    - [x] Creer SegaEmu/Boards/SegaBoard.32X.cs : posseder un adaptateur optionnel, relier les bus, composer les lignes et detacher les callbacks dans Dispose.
    - [x] Creer SegaEmu/Machines/ThirtyTwoX/ThirtyTwoXMachine.cs ; modifier Boards/SegaBoard.cs, SegaBoard.Initialization.cs, Buses et Scheduling : raccorder cartouche, activation/reset, fenetres 68000/Z80, video composee, PWM et ordonnanceur ; conserver le chemin sans extension pour les autres machines et preparer la composition Mega-CD.
    - [x] Modifier SegaEmu/Constants/{CoreConstants,FirmwareConstants,OptionMachineConstants}.cs, Factories/BoardFactory.cs, Media/Loading et Services/ManagedCore : declarer le 32X, reconnaitre le contenu, charger les BIOS dedies et conserver manettes/clavier/souris par les services existants.
    - [x] Modifier SegaEmu/State/SegaBoard.State.cs et les ressources concernees dans Resources/* : versionner les etats 32X, cabler les reglages et traduire toutes les nouvelles chaines avec Argos.
    - [x] Creer tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs : verifier registres, demarrage, entrees et reprise d'etat par les raccordements publics du coeur.
  - [ ] Valider sur les ROM et livrer
    - [x] Creer artifacts/Emulation/segaemu-32x/.work/Runner.cs et son projet : executer plusieurs ROM 32X en Debug et Release, capturer video/audio, FPS et etats, liberer les coeurs et fichiers dans finally ; conserver les resultats et captures.
    - [x] Modifier SegaEmu/Cartridge/CartridgeAddressSpace.cs, Buses/MappedCpuBus.cs et Boards/SegaBoard.32X.cs : faire suivre aux lectures instructions les banques 32X superposees ; conserver les lectures directes des autres banques.
    - [x] Creer artifacts/Emulation/segaemu-32x/profile-before.nettrace, profile-before.speedscope.json et profile-before-top.txt : profiler Chaotix avec dotnet-trace et relever les couts propres/cumules avant toute optimisation supplementaire.
    - [ ] Modifier Chips/Controllers/Hitachi/SH7095/Sh7095.cs et Sh7095.Context.cs : remplacer les recalculs par pas CPU par une horloge de peripheriques a echeances, synchroniser les acces registres, recalculer les IRQ seulement sur changement et rendre DREQ explicite ; adapter Mega32X.cs et Mega32XChipTests.cs.
    - [ ] Modifier SegaEmu/Boards/SegaBoard.32X.cs : composer les pixels en place de droite a gauche, sans copie ni remise a zero de 4096 octets par ligne.
    - [ ] Modifier SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs et Mega32XIntegrationTests.cs : initialiser aussi GBR sans cartouche et verifier les fetchs 68000 superposes ainsi que le reset des deux SH-2.
    - [ ] Modifier SegaEmu/Boards/SegaBoard.32X.cs et Machines/ThirtyTwoX/Hardware/Mega32X.cs : distinguer le demarrage sur disque sans cartouche et conserver le VBR de reset pour le bootstrap CD.
    - [ ] Modifier artifacts/Emulation/segaemu-32x/.work/Runner.cs : fournir le BIOS Mega-CD local, ouvrir Corpse Killer Mega-CD 32X, capturer video/audio et verifier le contexte dans les deux configurations.
    - [ ] Creer artifacts/Emulation/segaemu-32x/.work/PredecodeSh2.py, Chips/CPU/Hitachi/SH2/Sh2.OpcodeTable.cs et modifier Sh2.Decoder.cs : precalculer les 65536 classes d instructions dans une table constante et utiliser un seul dispatch, comme Cpu68000.Tables.cs ; conserver les semantiques testees et verifier les sorties ROM.
    - [ ] Modifier Chips/CPU/Hitachi/SH2/Sh2.cs et creer SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Polling.cs : adapter la detection des attentes actives de PicoDrive memory.c (lectures repetees, suspension, reveil sur ecriture/IRQ/video), conserver les horloges de peripheriques et les metadonnees de reprise ; raccorder Bus, Registers, Scheduling et State puis verifier les jeux.
    - [ ] Modifier SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs et Boards/SegaBoard.32X.cs : lire directement les mots/longs SDRAM et ROM empruntee comme les banques du 68000, sans decomposition en multiples callbacks octet.
    - [ ] Modifier Chips/CPU/Hitachi/SH2/{Sh2.cs,Sh2.Instructions.cs,Sh2.Context.cs,Contracts/ISh2Bus.cs}, Controllers/Hitachi/SH7095/Sh7095.cs, Mega32X.Polling.cs et Mega32X.State.cs : reprendre les accelerations DT/BF et BRA/NOP de PicoDrive, borner le saut par les echeances, inhiber la detection de polling apres DT ; ajouter les comparaisons accelere/original dans Sh2Tests.cs.
    - [ ] Modifier SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs et Mega32XIntegrationTests.cs : conserver les vecteurs et fenetres natives Mega-CD sans cartouche, comme PicoDrive, au lieu de superposer le BIOS 68000 de cartouche.
    - [ ] Modifier Chips/CPU/Hitachi/SH2/{Sh2.cs,Contracts/ISh2Bus.cs} et Controllers/Hitachi/SH7095/Sh7095.cs : fusionner le fetch et son attente en un appel, lire directement les mots du cache et de sa RAM executable, sans double lecture octet ni try/finally sur le chemin courant ; verifier les memes tests et ROM.
    - [ ] Creer Chips/CPU/Hitachi/SH2/Sh2.Blocks.cs et Sh2.BlockDecoder.cs avec artifacts/Emulation/segaemu-32x/.work/GenerateBlocks.py ; modifier Sh2.cs, Sh2.Context.cs et ISh2Bus.cs : compiler les blocs SH-2 en IL natif, conserver l interpreteur, arreter aux branches/ecritures, invalider le code modifie et comparer les deux executions.
    - [ ] Modifier Controllers/Hitachi/SH7095/Sh7095.cs, Sh7095.Context.cs, Mega32X.cs, Mega32X.Bus.cs et Sh2Tests.cs : fournir les versions des pages de code et du cache, activer les blocs pour le SoC, les liberer au reset/chargement, verifier auto-modification, IRQ, contexte et ROM avant mesures Debug/Release.
    - [ ] Creer artifacts/References/Machines/Sega/32X/Gens/{sh2a.asm,sh2_io.asm,sh2.c,cpu_sh2.c,mem_sh2.asm,mem_m68k_32x.asm,g_32x.cpp,gens.txt,source-index.json} : conserver les sources Gens/GS, leurs blobs et empreintes ; confronter boucle SH-2, bus et ordonnanceur aux references PicoDrive, ares, jgenesis, BlastEm et MAME deja presentes.
    - [ ] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : noter les choix verifies de chaque implementation, les fonctions pertinentes et les ecarts du portage actuel, sans classer les sources par date.
    - [ ] Modifier Chips/CPU/Hitachi/SH2/{Sh2.cs,Sh2.Blocks.cs,Sh2.Context.cs,Contracts/ISh2Bus.cs} et Controllers/Hitachi/SH7095/{Sh7095.cs,Sh7095.Context.cs} : reprendre le budget CPU local de Gens, cumuler les horloges sans callback par instruction et synchroniser aux echeances, acces registres et sortie de tranche ; comparer les contextes aux tests et ROM.
    - [ ] Modifier Chips/CPU/Hitachi/SH2/Sh2.Blocks.cs : detecter une sortie de bloc sans avance des cycles, relever PC/budget/IRQ ; creer artifacts/Emulation/segaemu-32x/.work/StopHung.ps1 pour terminer le seul processus de test bloque dans finally et attendre sa destruction avant de reprendre.
    - [ ] Modifier Sh2.cs et Mega32X.Scheduling.cs temporairement : borner les iterations de diagnostic et relever cycles, PC et cibles si le backend ne rend pas la main ; retirer ces gardes temporaires apres correction.
    - [ ] Modifier Sh2.Blocks.cs, SH7095/Sh7095.cs et Mega32X.{cs,Bus.cs} : suivre les invalidations par ligne de 16 octets et seulement sur changement de contenu ; compter les compilations pour distinguer un blocage d une recompilation repetitive.
    - [ ] Modifier Sh2.Blocks.cs : conserver les mots instructions de chaque bloc et reutiliser le delegate si une modification de page ne touche pas ces mots ; verifier les recompilations observees a C00001E0/C00001E8 sur Chaotix.
    - [ ] Creer Chips/CPU/Hitachi/SH2/Sh2.BlockInliner.cs et modifier Sh2.Blocks.cs, Sh2.BlockDecoder.cs et GenerateBlocks.py : incorporer les corps IL des instructions et aides CPU dans les blocs natifs, avec resolution des generiques, locaux et branches, afin de supprimer les appels C# par instruction et de conserver un backend optimise en Debug ; comparer les routes.
    - [ ] Modifier Sh2.cs, Sh2.Blocks.cs et Sh2.BlockInliner.cs : compiler aussi la boucle de dispatch native et specialiser le bus externe emprunte par un cast verifie, pour supprimer les appels Debug restants ; modifier SH7095.Read16/Read32 pour les mots directs du cache-RAM ; verifier equivalence, traces et vrais binaires Debug/Release.
    - [ ] Creer Chips/CPU/Hitachi/SH2/Sh2.NativeRuntime.cs ; rendre Execute virtuel et Sh2 extensible ; adapter SH7095 et Sh2Tests.cs : copier une fois les methodes de l interpreteur et du bus dans un runtime IL optimise, avec dispatch natif et meme objet d etat, comme le chemin direct Gens ; desactiver les petits blocs par defaut et verifier les deux routes en Debug/Release.
    - [ ] Modifier Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Tables.cs et Video/Sega/VDP/{Vdp.Tables.cs,Vdp.cs}, CPU/Hitachi/SH2/Sh2.OpcodeTable.cs ; creer artifacts/Emulation/segaemu-32x/table-values.json : remplacer les vues constantes recreees a chaque acces par des tableaux statiques readonly initialises une fois, sans changer les valeurs ; comparer les empreintes des tables, les machines et le profil Debug.
    - [ ] Modifier les fichiers SH-2/SH7095 et ordonnanceur identifies par ce profil, en inscrivant chaque chemin et changement avant son execution ; comparer etats, images et temps sur les memes sequences, sans ignorer les pertes.
    - [ ] Modifier artifacts/Emulation/segaemu-32x/.work/Runner.cs : tester Start apres le demarrage, la reprise exacte video/audio/etat et les configurations Debug/Release ; conserver les captures intermediaires et les empreintes des DLL et ROM.
    - [ ] Modifier Chips/Controllers/Hitachi/SH7095/Sh7095.cs et Sh7095.Context.cs : specialiser le bus CPU par un proxy struct autour du SoC, sans changer ses registres, et mesurer le cout sur les memes ROM.
    - [ ] Modifier les fichiers des composants concernes par les defauts observes, en ajoutant d'abord chaque correction necessaire a cette liste ; retester les scenarios affectes et les machines SegaEmu preexistantes.
    - [ ] Modifier docs/projects/emulations/Sega/SegaEmu.md et SegaEmu-32X-recherche.md : noter implementation effective, tests, mesures et limites constatees ; construire les distributions locales necessaires et verifier les sorties.
    - [ ] Supprimer artifacts/Emulation/segaemu-32x/.work : retirer generateur, bancs externes, projets, binaires et sessions temporaires apres validation ; conserver sources de production, tests autonomes et resultats utiles.

- [x] Stabiliser les modifications apres les regressions de performance 32X
  - [x] Retirer les changements communs sans gain mesure
    - [x] Modifier src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Tables.cs, src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Tables.cs et Vdp.cs : restaurer exactement leur contenu HEAD ; ces changements de tables n'ont apporte aucun gain mesure.
  - [x] Verifier le retour aux tables initiales
    - [x] Creer artifacts/Emulation/segaemu-32x/stabilisation-tests-Debug.log : compiler uniquement Chips et les bancs existants, puis consigner les tests puces et machine 32X en Debug.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : consigner les changements retires et le resultat effectif des verifications, sans annoncer de gain non mesure.

- [x] Aligner le chemin SH-2 et la synchronisation 32X sur les sources deja collectees
  - [x] Corriger ensemble les acces et la cadence de travail
    - [x] Creer artifacts/Emulation/segaemu-32x/.work/before-source-alignment : sauvegarder les fichiers touches pour pouvoir retirer exactement cet ensemble si la comparaison regresse.
    - [x] Creer artifacts/Emulation/segaemu-32x/source-alignment-before-Debug.json et son journal avec le banc existant : conserver les 600 trames du meme jeu avant modification.
    - [x] Modifier src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/Sh7095.cs : factoriser le remplissage des lignes ; lire les mots et longs du cache directement ; separer les transferts DMA de la mise a jour courante pour conserver leur finally sans imposer ce chemin a tous les acces ; ne synchroniser les lectures IO temporelles qu'une fois par mot/long.
    - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Scheduling.cs : reprendre les portions de 84 cycles 68000 de Gens (588 horloges maitre), borner aux transitions de ligne/HBlank et conserver les reveils et echeances ; retirer la garde temporaire de diagnostic.
    - [x] Modifier Chips/CPU/Hitachi/SH2/Contracts/ISh2Bus.cs, SH7095/Sh7095.cs et SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs : distinguer le remplissage du cache d'une lecture applicative pour ne pas declencher la detection de polling lors du fetch ; conserver les lectures longues du cache de la source ares.
  - [x] Verifier l'ensemble en Debug puis Release
    - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs : verifier acces cache croisant une ligne, mots/longs IO et coherence du runtime natif avec l'interpreteur.
    - [x] Creer artifacts/Emulation/segaemu-32x/source-alignment-after-Debug.json et source-alignment-after-Release.json avec leurs journaux : compiler les seuls projets utiles, executer une fois les suites existantes par configuration et comparer le meme passage de 600 trames, video/audio/etat compris.
    - [x] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : relier chaque changement aux fonctions des sources, consigner resultats Debug puis Release et les limites observees ; retirer l'ensemble si les mesures ou le fonctionnement regressent.

- [x] Porter les plages de fetch directes de Gens sans retirer le cache
  - [x] Modifier Chips/CPU/Hitachi/SH2/{Contracts/ISh2Bus.cs,Sh2.cs}, Controllers/Hitachi/SH7095/{Sh7095.cs,Sh7095.Context.cs} et SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs : emprunter des plages de code directement lisibles, conserver les attentes et invalider les plages lors des remplissages/purges/changements de controle ou de contexte.
  - [x] Creer artifacts/Emulation/segaemu-32x/mapped-fetch-Debug.json et mapped-fetch-Release.json avec les journaux de tests existants : valider les configurations dans cet ordre sur les memes 600 trames ; retirer le changement si le fonctionnement ou les mesures regressent.
  - [x] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : consigner les resultats effectifs et le perimetre encore non valide.

- [x] Comparer les variantes Gens sans les exclure par leur origine
  - [x] Creer artifacts/References/Machines/Sega/32X/GensVariants/ : conserver les seuls fichiers SH-2, bus, ordonnanceur et historiques utiles de Gens Rerecording et des autres variantes dont les sources sont identifiees ; relever les revisions et fichiers absents.
  - [x] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : comparer les contenus avec Gens/GS deja collecte, distinguer identites, changements fonctionnels et changements de vitesse seulement etablis par le code ou les mesures.

- [x] Evaluer les corrections paralleles demandees par l'utilisateur
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs : verifier le changement de mapping et le code automodifie sans sortir de la tranche CPU, avec interpreteur et runtime natif ; retirer les cas endian de la variante rejetee.
  - [x] Creer artifacts/Emulation/segaemu-32x/parallel-{Debug,Release}.* et leurs journaux : compiler uniquement Chips, Sega et les bancs existants apres la fin des deux agents ; valider les tests une fois puis les memes passages ROM en Debug et Release, avec contexte et image.
  - [x] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : consigner les modifications integrees et leurs limites, conserver les mesures et captures utiles.
  - [x] Creer artifacts/Emulation/segaemu-32x/mapped-fetch-retained.png depuis la capture deja mesuree ; supprimer les fichiers temporaires *.bgra, *.sdram et *.state produits par source-alignment-*, mapped-fetch-* et parallel-* apres conservation des resultats JSON/journaux ; supprimer artifacts/Emulation/segaemu-32x/.work apres verification du chemin absolu et la fin des bancs.

- [ ] Controler en Debug les machines utilisant les puces modifiees
  - [x] Preparer les mesures ciblees
    - [x] Modifier `artifacts/Emulation/segaemu-32x/.work/Runner.cs` : accepter MegaDrive et MegaCd sans adaptateur 32X et conserver la liberation en finally ; aucune modification de production.
    - [x] Creer `artifacts/Emulation/segaemu-32x/check-current-*-Debug.json` et journaux : mesurer les memes jeux 32X, Aladdin MD et Batman Returns MCD, avec les DLL Debug actuelles, conserver FPS, empreintes, reprise et protocole exact.
    - [x] Creer `artifacts/Emulation/segaemu-32x/check-baseline-*-Debug.json` et journaux : reprendre les memes scenarios avec les DLL Debug conservees avant les nouvelles routes.
    - [x] Creer `artifacts/Emulation/segaemu-32x/check-isolate-*-Debug.json` et journaux : isoler la regression Virtua Racing par deux assemblages temporaires Chips/Sega avant-apres, restaurer les DLL actuelles dans finally ; ne pas presenter ces montages comme une livraison.
    - [x] Creer `artifacts/Emulation/segaemu-32x/.work/Sh2-before-clock-inline.cs` : conserver exactement le CPU avant retrait du nouvel inlining global.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.cs` : retirer seulement AggressiveInlining de step pour retrouver le comportement de la reference sur le chemin Switch.
    - [x] Creer `artifacts/Emulation/segaemu-32x/check-clock-inline-virtua-Debug.json` et journal : remesurer les memes 600 trames ; restaurer le fichier sauvegarde si cette modification ne corrige pas la regression.
    - [x] Creer `artifacts/Emulation/segaemu-32x/check-clock-inline-tests-Debug.log` et `check-clock-inline-{chaotix,doom}-Debug.json` : verifier les tests autonomes existants et les deux autres scenarios SH-2 apres retrait de cet attribut ; ne pas repeter MD/MCD dont le CPU modifie nest pas utilise.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu-32X-recherche.md` : comparer valeurs documentees et remesures par scenario, identifier pertes et limites, sans assimiler tests unitaires et non-regression de vitesse.
  - [ ] Completer le controle Release demande
    - [x] Creer `artifacts/Emulation/segaemu-32x/check-release-build.log` et `check-{current,baseline}-{md,mcd}-Release.json` avec journaux : construire seulement Chips, Sega et le banc Release ; mesurer 900 trames apres 60 de chauffe avec les deux ensembles de DLL, restaurer les DLL du banc dans finally.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Tables.cs` et `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Tables.cs` : remettre les sauvegardes table-before dont les blobs Git ont ete verifies identiques a HEAD, pour retirer le candidat de stockage des constantes.
    - [ ] Creer `artifacts/Emulation/segaemu-32x/check-retained-{md,mcd}-{Debug,Release}.json` et journaux : reconstruire Chips et recopier sa DLL dans le banc de chaque configuration, puis mesurer les memes cas sans changer Sega ni les scenarios.
    - [ ] Modifier `docs/projects/emulations/Sega/SegaEmu-32X-recherche.md` : ajouter valeurs historiques Release, comparaison exacte et conclusion separee Debug/Release sans extrapoler a tous les jeux.
  - [ ] Nettoyer les sorties de controle
    - [ ] Supprimer `artifacts/Emulation/segaemu-32x/check-*.bgra` et `check-*.state` apres conservation des empreintes JSON et captures utiles ; supprimer le banc temporaire avec le nettoyage final deja prevu.

- [ ] Poursuivre la reparation avec les routes de dispatch des sources et la validation CD32X
  - [ ] Preparer le banc compare sans modifier le travail demande aux agents
    - [ ] Creer artifacts/Emulation/segaemu-32x/.work/baseline/{Debug,Release} : conserver les DLL actuellement validees avant les nouvelles compilations.
    - [ ] Creer artifacts/Emulation/segaemu-32x/.work/{Directory.Build.props,Runner.cs,Runner.csproj,ChipsTests.csproj,MachineTests.csproj} : banc commun selectionnant les trois routes SH-2 sur le meme etat, captures et metriques CD32X, schemas de tests cibles ; liberer les coeurs dans finally.
  - [ ] Valider les corrections integrees
    - [ ] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs : verifier retrait et reactivation independants des deux demandes IRQ CMD sans perdre les autres interruptions.
    - [ ] Modifier tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs : comparer instructions, branchements, IRQ et reprise des trois dispatchs aux memes etats de reference.
    - [ ] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs et tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs : verifier la detection de polling sur deux mots adjacents avec reveil par ecriture et la boucle NOP/BRA -3/NOP sur budgets irreguliers apres les corrections des agents.
    - [ ] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs : verifier l'invalidation des blocs quand un octet de code P0 en cache change et lors de son eviction/remplissage, tout en conservant l'ancien contenu cache tant qu'il est valide.
    - [ ] Modifier tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs : verifier les suites arithmetiques fusionnees sur un bus a horloge differee, avec et sans interruption a l'interieur du budget.
    - [ ] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs et CPU/Hitachi/Sh2Tests.cs : verifier conservation des deux modeles memoire, horloges P0/P1 et cache-RAM avant comparaison des routes GensDirect.
    - [ ] Modifier tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs : verifier que la barriere SMC interrompt un bloc lorsqu'une lecture modifie l'instruction suivante.
    - [ ] Modifier tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2Tests.cs : comparer les liaisons de blocs avec des attentes de fetch non nulles sur des budgets courts et longs.
    - [ ] Creer artifacts/Emulation/segaemu-32x/dispatch-* et cd32x-* : relever la comparaison des routes en Debug puis Release, conserver la route gagnante et verifier plusieurs jeux ainsi que le CD32X avec captures.
    - [ ] Modifier temporairement SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Scheduling.cs et .work/Runner.cs : mesurer le temps racine CPU+bus sans compter deux fois les appels imbriques ; consigner cpu-cost-Debug.json puis restaurer le fichier ordonnanceur sauvegarde pour ne pas conserver l'instrumentation.
  - [ ] Livrer l'etat mesure et nettoyer les bancs
    - [ ] Modifier docs/projects/emulations/Sega/SegaEmu-32X-recherche.md : consigner comportement corrige, routes comparees, mesures et limites reelles.
    - [ ] Supprimer artifacts/Emulation/segaemu-32x/.work et les donnees brutes temporaires produites apres conservation des journaux/JSON/captures et verification des chemins.

Arret demande par l’utilisateur : tables 68000/VDP restaurees et verifiees identiques aux blobs d’origine ; aucune nouvelle optimisation ou mesure autorisee. Les validations restantes ne sont pas declarees terminees.


- [x] Retester les deux versions sur MD, MCD et 32X en Debug puis Release
  - [x] Executer le banc existant sans changement de production
    - [x] Creer `artifacts/Emulation/segaemu-32x/.work/Retest.ps1` : comparer pour chaque jeu les DLL conservees aux DLL actuelles de src/bin, verifier les empreintes chargees, attendre et liberer chaque processus dans finally, restaurer les DLL du banc dans finally.
    - [x] Creer `artifacts/Emulation/segaemu-32x/retest-force-build-{Debug,Release}.log` : forcer la reconstruction de Chips avec --no-incremental apres restauration de sources portant des dates anciennes, verifier les nouveaux SHA256 et remettre les DLL actuelles dans les deux bancs ; archiver les premiers releves retest-* sous invalid-incremental-retest-* avant relance.
    - [x] Creer `artifacts/Emulation/segaemu-32x/retest-{baseline,current}-{md,mcd,chaotix,doom,virtua}-{Debug,Release}.json` et journaux ainsi que `retest-executions.json` : mesurer sequentiellement les cinq jeux, 60 trames apres 60 de chauffe en Debug MD/MCD, 900 apres 60 en Release MD/MCD et 600 depuis demarrage pour les jeux 32X dans les deux configurations.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu-32X-recherche.md` : consigner le tableau Debug/Release avant-apres, les ecarts et les controles video/etat sur ce retest, sans attribuer de cause non mesuree.
  - [x] Nettoyer les fichiers temporaires du retest
    - [x] Supprimer `artifacts/Emulation/segaemu-32x/.work/Retest.ps1`, les `retest-*.bgra`, `retest-*.state`, `invalid-incremental-retest-*.bgra` et `invalid-incremental-retest-*.state` apres conservation des empreintes SHA256 dans les JSON ; conserver JSON/journaux et le banc encore necessaire aux travaux 32X non termines.


- [ ] Ameliorer le raccordement de Vdp.Output sans changer le rendu
  - [ ] Simplifier le chemin de sortie 32 bits
    - [x] Creer `artifacts/Emulation/segaemu-32x/.work/video-before/{Debug,Release}` : conserver les DLL Chips actuelles effectivement reconstruites et les deux fichiers Vdp.Output.cs/Vdp.Rendering.cs avant modification.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Output.cs` et `Vdp.Rendering.cs` : supprimer le renvoi RemapLineCore sur le chemin 32 bits, regrouper la conversion 32 bits avec les autres sorties et remplacer les ArrayPointer par des spans de ligne ; conserver les calculs LCD, geometrie et notification 32X.
  - [ ] Verifier le resultat en Debug puis Release
    - [x] Creer `tests/RetroMediaLab.Chips.Tests/SegaEmu/VdpOutputTests.cs` : verifier couleurs fixes et LCD, bords, entrelacement et ordre du callback sur des tampons en memoire ; inclure ce fichier dans le banc temporaire ChipsTests.csproj.
    - [x] Creer `artifacts/Emulation/segaemu-32x/.work/VideoCompare.ps1` : lancer chaque processus de mesure sequentiellement, verifier les SHA256 et fermer le processus dans finally ; restaurer les DLL du banc dans finally.
    - [x] Creer `artifacts/Emulation/segaemu-32x/video-output-*-{Debug,Release}.json` et journaux : reconstruire Chips avec --no-incremental, executer les tests autonomes existants et compares les machines MD/MCD/32X avant-apres sur Aladdin, Batman Returns et Chaotix ; conserver FPS et empreintes, pas de modification du code pendant les mesures.
    - [x] Creer `artifacts/Emulation/segaemu-32x/video-output-reverse-{before,after}-mcd-Release.json` et journaux : verifier uniquement la perte Release MCD observee en inversant l’ordre actuel puis anterieur, sans reconstruire ni relancer les autres tests.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Output.cs` et `Vdp.Rendering.cs` : retirer le candidat Span 32 bits dont la perte MCD Release se repete, restaurer la boucle 32 bits sauvegardee et garder uniquement le dispatch simplifie remap_line/RemapPackedLine.
    - [x] Creer `artifacts/Emulation/segaemu-32x/video-output-retained-*-{Debug,Release}.log` et `video-output-retained-{before,after}-mcd-{Debug,Release}.json` : reconstruire Chips, verifier les 55 tests puces et 28 tests machine par configuration, remesurer uniquement le cas MCD ayant fait rejeter le candidat.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Output.cs` et `Vdp.Rendering.cs` : restaurer exactement les sauvegardes video-before ; abandonner les deux variantes video mesurees plus lentes en MCD Release, sans lancer de troisieme variante.
    - [x] Creer `artifacts/Emulation/segaemu-32x/video-output-restored-build-{Debug,Release}.log` : reconstruire uniquement Chips pour aligner DLL et PDB avec les sources restaurees, sans nouvelle mesure ni nouvelle optimisation.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu-32X-recherche.md` : consigner changement, resultats et limites, sans annoncer un gain non mesure.
  - [x] Nettoyer les artefacts temporaires de ce controle
    - [x] Supprimer `artifacts/Emulation/segaemu-32x/video-output-*.bgra` et `video-output-*.state` apres conservation des empreintes ; supprimer `.work/VideoCompare.ps1`, les sources sauvegardees temporaires et DLL video-before apres validation, garder les tests autonomes.

Tentative Vdp.Output abandonnee : les variantes mesurees plus lentes ont toutes ete retirees. La tache principale d’amelioration ne peut pas etre cochee comme reussie. Les tests autonomes et les releves restent.


- [x] Conserver un journal des essais pour eviter leur repetition
  - [x] Consigner les decisions et leurs preuves
    - [x] Creer `docs/projects/emulations/Sega/SegaEmu-essais-deja-realises.md` : index court des candidats testes, perimetre, configurations, resultats, statut retire/experimental et fichiers de preuves ; distinguer hypotheses, mesures invalides et etat actuel.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu.md` : ajouter un lien visible vers ce journal avant de nouveaux essais.
    - [x] Creer `C:/Users/overt/.codex/memories/extensions/ad_hoc/notes/20261115-193358-segaemu-essais-rejetes.md` : enregistrer le rappel demande par l’utilisateur et le chemin du journal, sans modifier les autres fichiers memoire.


- [ ] Reparer les surcouts restants a partir des mesures courantes
  - [ ] Localiser les couts sur le code effectivement utilise
    - [x] Creer `artifacts/Emulation/segaemu-32x/.work/MeasureFix.ps1` : profiler uniquement Doom actuel en Debug puis Release avec dotnet-trace, verifier les DLL du banc contre src/bin, attendre et liberer les processus dans finally ; aucune modification de production pendant le diagnostic.
    - [x] Renommer `artifacts/Emulation/segaemu-32x/fix-doom-Debug` en `fix-doom-Debug.nettrace` et modifier `.work/MeasureFix.ps1` : parentheser le nom de sortie dans ArgumentList pour corriger son suffixe, reutiliser la trace Debug deja collectee sans la rejouer.
    - [x] Creer `artifacts/Emulation/segaemu-32x/fix-doom-{Debug,Release}.nettrace`, `.json`, journaux et rapports top : relever les piles chaudes sur 600 trames et separer le profil des mesures de vitesse sans instrumentation.
  - [ ] Corriger la synchronisation inutile des lectures cartouche 32X
    - [x] Creer `artifacts/Emulation/segaemu-32x/.work/rom-sync-before/{Debug,Release}` et les sauvegardes Mega32X.Bus.cs/Mega32X.Scheduling.cs : conserver les deux DLL Chips/Sega effectivement chargees avant modification pour une comparaison commune.
    - [x] Modifier `SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs` : lire directement les fenetres cartouche 0x880000-0x9fffff sans synchronisation peripherique comme les tables ROM Gens, avec banque et comportement ADEN inchanges ; conserver les synchronisations des autres plages.
    - [x] Modifier `SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Scheduling.cs` : retourner aussi lorsque la cible egale la derniere horloge, sans entrer dans le bloc de synchronisation vide.
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs` : verifier les quatre banques, les lectures directes sans avancer les SH-2 et la synchronisation maintenue lors des acces registres, avec destruction de la carte dans finally.
    - [ ] Creer `.work/RomSyncCompare.ps1`, `artifacts/Emulation/segaemu-32x/rom-sync-*-{Debug,Release}.json` et journaux : compiler seulement Sega, verifier les tests existants, comparer Doom/Chaotix/Virtua sur 600 trames en Debug puis Release, SHA256 des deux DLL verifies et processus liberes dans finally.
    - [x] Creer `artifacts/Emulation/segaemu-32x/rom-sync-{before,after}-chaotix-Debug.png` : convertir les captures existantes pour examiner la difference de sortie avant de retenir ou retirer la modification ; ne pas relancer la campagne tant que ce point est ouvert.
    - [x] Modifier `SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs` : retirer le bypass ROM qui decale l’animation de Chaotix et remettre le fichier sauvegarde ; conserver seulement le retour sans travail si l’horloge est identique.
    - [x] Creer `.work/peripheral-before-Sh7095.cs` puis modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/Sh7095.cs` : materialiser uniquement le compteur FRT avant l’echeance quand WDT/SCI/DMA sont inactifs, conserver la prochaine echeance absolue et le chemin complet pour tout evenement/peripherique actif ; ne changer ni registres, ni cycles, ni format d’etat.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs` : verifier lectures FRT juste avant l’echeance, comparaison/IRQ au cycle exact, mode remise a zero et sauvegarde/reprise de la fraction de cycle.
    - [ ] Creer `.work/PeripheralCompare.ps1` et `artifacts/Emulation/segaemu-32x/peripheral-*-{Debug,Release}.json` et journaux : recompiler Chips/Sega, verifier les tests puces et machines, comparer les trois jeux a la meme reference en exigeant les memes images ; ne pas reprendre le bypass ROM retire.
    - [x] Creer `.work/cache-lookup-before-Sh7095.cs` puis modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/Sh7095.cs` : reutiliser le dernier resultat de recherche de ligne pour la meme adresse de ligne et la meme version de mapping, sans modifier le cache simule ; tous les changements de tags/validite/CCR invalidant deja cette version.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Mega32XChipTests.cs` : verifier invalidation du resultat hote apres purge, ecriture du tableau de tags, changement deux/quatre voies et rechargement d’etat.
    - [x] Creer `.work/lookup-before/{Debug,Release}/retromedialab.chips.dll` : conserver les DLL precedant la memoisation et verifier leurs SHA256 contre peripheral-after-doom-*.json.
    - [ ] Creer `.work/CoreLookup.cs`, `.work/CoreLookup.csproj` et `artifacts/Emulation/segaemu-32x/cache-core-*-{Debug,Release}.json` : comparer un vrai programme SH-2 de lectures cachees en coeur seul, memes cycles/registres et temps separe du chargement, puis seulement lancer les jeux si le resultat justifie la suite ; liberer les ressources dans finally.
    - [ ] Creer `.work/CoreMeasure.ps1` : comparer le coeur seul avant/apres sur deux passages par configuration et ordre inverse au second, DLL verifiees, processus attendus/liberes et DLL restauree dans finally.
    - [ ] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/Sh7095.cs` : integrer la recherche de ligne dans FindLine sans appel LookupLine ajoute ; archiver les premiers releves cache-core-* sous cache-core-first-* et comparer cette forme sur le meme programme coeur seul avant tout test machine.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/Sh7095.cs` : restaurer peripheral-before-Sh7095.cs, retirer les chemins FRT/lookup sans gain global ; garder les tests de comportement utiles.
    - [x] Modifier `SegaEmu/Boards/SegaBoard.32X.cs` : preparer au chargement une vue ROM SH-2 big-endian de 4 Mio avec miroirs identiques aux callbacks, seulement pour une taille paire non nulle ; garder le chemin actuel pour les autres cas.
    - [x] Modifier `SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs` et `Mega32X.Bus.cs` : recevoir cette vue, l’exposer au mapping de fetch existant, lire directement les octets/mots/longs alignes ; conserver attentes, acces frontieres, callbacks de repli et horloges.
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs` : verifier les octets/mots/longs, les miroirs d’une ROM de 3 Mio, la frontiere 4 Mio et les attentes de fetch sur la vue preparee.
    - [ ] Modifier `.work/Runner.cs` : relever separement duree et allocations de creation/chargement afin de rendre visible le cout de la vue ROM, sans inclure ces operations dans les FPS ; reconstruire le banc Debug/Release.
    - [ ] Creer `.work/RomViewCompare.ps1` et `artifacts/Emulation/segaemu-32x/rom-view-*-{Debug,Release}.json` et journaux : reconstruire Chips/Sega restaures, verifier les suites ciblees puis les trois jeux sur les memes 600 trames ; arreter si les images different.
    - [ ] Modifier `.work/CoreLookup.cs` pour un mode --il et creer `artifacts/Emulation/segaemu-32x/rom-view-il-sizes.json` : relever sans execution de jeu les tailles IL des methodes Sh2Bus avant/apres afin de verifier l’impact sur le chemin SDRAM et le seuil d’inlining existant.
    - [ ] Creer `artifacts/Emulation/segaemu-32x/fix-doom-{Debug,Release}.speedscope.json`, `.work/AnalyzeTrace.py` et `fix-doom-callers.json` : attribuer les echantillons CreateSpan a leurs appelants et signaler les noms dynamiques ambigus au lieu de deduire une cause du seul top global.
    - [ ] Modifier `.work/CoreLookup.cs` pour un mode --literal et creer `literal-access-probe-Debug.json` et `literal-access-probe-Debug.asm` : verifier sur les tables existantes qu’un accesseur IL minuscule compile une fois peut lire le meme blob sans appel RuntimeHelpers par acces, sans modifier le stockage ni la production ; mesurer checksum identique et inspecter le code natif avant de proposer une correction.
  - [x] Corriger les acces aux constantes identifies dans le profil Debug
    - [x] Modifier `SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs` : remettre les methodes de donnees et Fetch32 anterieures, garder uniquement la vue ROM dans TryMapFetch apres les chemins SDRAM/BIOS, pour ne pas alourdir leurs acces frequents.
    - [x] Creer `src/RetroMediaLab.Chips/Common/Runtime/NativeLiteralAccessor.cs` en DEBUG seulement : compiler un accesseur pur vers le meme champ RVA immutable, verifier toutes les valeurs une fois et conserver un repli sur le getter original si la plateforme ou la forme IL ne convient pas ; aucun tableau copie.
    - [x] Creer `CPU/Motorola/M68000/Execution/Services/Cpu68000.DebugLiteralAccess.cs` et `Video/Sega/VDP/Vdp.DebugLiteralAccess.cs` en DEBUG seulement ; modifier uniquement les declarations d’accesseurs InstructionMap et atex_table dans leurs Tables.cs pour utiliser cet acces, garder les litteraux et les chemins Release identiques.
    - [x] Creer `tests/RetroMediaLab.Chips.Tests/SegaEmu/LiteralAccessTests.cs` : comparer la totalite des valeurs des accesseurs originaux/actifs et verifier que le raccourci est effectivement cree quand le JIT est disponible ; inclure ces tests dans le banc temporaire.
    - [x] Creer `.work/LiteralCompare.ps1`, `literal-*-{Debug,Release}.json`, journaux et `literal-native-Debug.asm` : reconstruire Chips/Sega, verifier les suites et comparer MD/MCD/32X sur les memes scenarios avant/apres, avec empreintes de DLL, images et etats ; relever le code natif reel du raccourci.
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu-essais-deja-realises.md` : consigner diagnostic et correction retenue ou rejetee avec ses preuves, avant toute repetition du candidat.
  - [x] Comparer temporairement sans vue ROM avant la decision utilisateur
    - [x] Modifier `SegaBoard.32X.cs` et `Mega32X.cs` : supprimer la copie ROM, son champ et son initialisation ; restaurer `Mega32X.Bus.cs` et `Mega32X.Scheduling.cs` depuis les sauvegardes avant essai pour isoler les seuls accesseurs Debug.
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs` : garder le controle des lectures et miroirs via le chemin original, retirer les assertions liees au mapping retire.
    - [x] Creer `.work/LiteralOnlyCompare.ps1` et `literal-only-*-{Debug,Release}.json` : reconstruire Chips/Sega, controler les suites ciblees, comparer les trois jeux 32X et MD/MCD aux memes references, sans la vue ROM ; recueillir le desassemblage de l’accesseur Debug dans `literal-native-Debug.asm`.
    - [x] Modifier `SegaEmu-essais-deja-realises.md` : consigner le retrait et les valeurs du controle isole, sans attribuer les variations des machines sans 32X au mapping ROM inactif.
  - [ ] Nettoyer le diagnostic temporaire
    - [ ] Supprimer `.work/MeasureFix.ps1` et les donnees brutes fix-doom-*.bgra/fix-doom-*.state apres conservation des empreintes ; garder traces, rapports et JSON ; supprimer aussi `.work/RomSyncCompare.ps1`, les sauvegardes rom-sync-before et les donnees rom-sync-*.bgra/rom-sync-*.state, peripheral-*.bgra/peripheral-*.state, `.work/PeripheralCompare.ps1` et `.work/peripheral-before-Sh7095.cs` apres validation et conservation des empreintes ; supprimer aussi `.work/CoreLookup.cs`, `.work/CoreLookup.csproj` et `.work/cache-lookup-before-Sh7095.cs` ainsi que `.work/CoreMeasure.ps1`, `.work/lookup-before` et leurs bin/obj temporaires apres usage ; supprimer `.work/RomViewCompare.ps1` et les donnees brutes rom-view-* apres conservation des preuves ; supprimer `.work/LiteralCompare.ps1`, `.work/AnalyzeTrace.py` et literal-*.bgra/literal-*.state apres conservation des empreintes.

- [x] Etudier la vue ROM separement selon la demande utilisateur
  - [x] Isoler le cout de la variante
    - [x] Creer `.work/rom-view-candidate/{Debug,Release}` : conserver les DLL deja mesurees avec vue ROM avant toute reconstruction sans vue.
    - [x] Modifier `.work/Runner.cs` : permettre de vider uniquement le champ ROM via reflection avant la premiere trame, sans changer les DLL comparees, et relever la taille effectivement active dans le JSON.
    - [x] Creer `.work/RomViewIsolated.ps1` et `rom-view-isolated-*.json` : comparer Virtua Racing avec et sans vue en gardant la meme DLL Chips, ordre inverse entre deux passages, puis profiler uniquement si la perte se repete ; attendre et liberer chaque processus dans finally.
    - [x] Modifier `.work/CoreLookup.cs` et creer `literal-release-il-comparison.json` : comparer signatures et corps IL Release avant/apres, distinguer les changements executables des variations de mesure.
    - [x] Modifier `SegaEmu-essais-deja-realises.md` : separer les mesures des accesseurs Debug de celles du mapping ROM et consigner le verdict seulement apres cette isolation.
    - [x] Modifier `SegaBoard.32X.cs`, `Mega32X.cs`, `Mega32X.Bus.cs`, `Mega32X.Scheduling.cs` et `Mega32XIntegrationTests.cs` : remettre la variante de vue ROM et son controle de mapping apres comparaison isolee, garder les callbacks originaux ; reconstruire les deux configurations et verifier les suites ciblees, comparer les corps IL Release au candidat conserve.
    - [x] Creer `literal-native-Debug.asm` : recueillir seulement le desassemblage des deux accesseurs durant les deux tests de valeurs, sans melanger ce processus a une mesure FPS.
    - [x] Creer `literal-comparisons.json` : conserver les trois campagnes et les empreintes des etats/captures avant nettoyage, avec les controles de sortie et la distinction des variantes.
    - [x] Supprimer `.work/RomViewIsolated.ps1`, `.work/rom-view-candidate` et les fichiers bruts temporaires apres conservation des mesures et empreintes.
- [x] Clore les preuves et retirer les outils temporaires de cette passe
  - [x] Conserver les conclusions et empreintes
    - [x] Modifier `docs/projects/emulations/Sega/SegaEmu-essais-deja-realises.md` : consigner profils, trois campagnes, contre-exemples et limites de causalite ; conserver `literal-comparisons.json` et les rapports IL/desassemblage.
    - [x] Supprimer les fichiers temporaires `.work/MeasureFix.ps1`, `RomSyncCompare.ps1`, `PeripheralCompare.ps1`, `CoreMeasure.ps1`, `RomViewCompare.ps1`, `LiteralCompare.ps1`, `LiteralOnlyCompare.ps1`, `RomViewIsolated.ps1`, `AnalyzeTrace.py`, `CoreLookup.cs`, `CoreLookup.csproj`, `peripheral-before-Sh7095.cs`, `cache-lookup-before-Sh7095.cs`, les repertoires `.work/rom-sync-before`, `lookup-before`, `rom-view-candidate`, `bin/CoreLookup`, `obj/CoreLookup`, et les bruts fix-doom-/rom-sync-/peripheral-/rom-view-/literal- en .bgra ou .state apres verification de leurs empreintes dans literal-comparisons.json ; ne pas supprimer le banc preexistant ni les tests autonomes.
### Taxi 2 en Release
- [ ] Identifier l’échec de démarrage Direct3D 9.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D9/PvrDx9Context.cs pour exposer la cause d’échec à l’appelant, en préservant la réinitialisation et la libération existantes.
  - [ ] Modifier artifacts/taxi2-release-av/results.md avec le résultat de l’essai Direct3D 9 et les mesures de cadence et de synchronisation dans RML.

- [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl, puis retirer .local-run s’il est vide.

- [x] Reproduire le démarrage Direct3D 9 avec le module Release instrumenté.
  - [x] Créer artifacts/taxi2-release-av/dx9-check/Probe.csproj et Program.cs pour initialiser la sortie vidéo SegaEmu et relever l’exception.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le résultat du démarrage.
  - [x] Supprimer artifacts/taxi2-release-av/dx9-check après l’essai.

- [x] Comparer les paramètres Direct3D 9 et reproduire le rejet hors de SegaEmu.
  - [x] Créer artifacts/taxi2-release-av/dx9-parameters/Probe.csproj et Program.cs, puis comparer les paramètres de CreateDevice un à un sur une fenêtre équivalente.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les codes de retour par variante.
  - [x] Supprimer artifacts/taxi2-release-av/dx9-parameters après l’essai.

- [x] Livrer les pixels Direct3D 11 dans le format de RML.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs pour copier directement les pixels XRGB, avec une lecture par image et les mêmes dimensions.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs pour exposer le chemin XRGB au module.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs pour publier les pixels XRGB avec les séquences et horodatages existants.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la comparaison des pixels et du débit avant et après.
- [x] Supprimer les journaux .local_agent_tasks.json et .local-run/stats.jsonl de la délégation XRGB, puis retirer le dossier vide.

- [x] Comparer le chemin vidéo XRGB sur Taxi 2.
  - [x] Créer artifacts/taxi2-release-av/xrgb-check/Bench.csproj et Program.cs pour mesurer le paquet et le candidat Release, en vérifiant chaque image et le PCM.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les FPS et empreintes.
  - [x] Supprimer artifacts/taxi2-release-av/xrgb-check après la comparaison.
- [x] Remplacer les DLL Chips et SegaEmu du paquet build/Release/Retro Media Lab par les deux DLL Release comparées.

- [ ] Mesurer la sortie réelle du paquet RML Release avec Taxi 2.
  - [ ] Créer une capture horodatée du logo et de la cinématique dans artifacts/taxi2-release-av pour chaque moteur, avec image et audio sur la même horloge.
  - [ ] Modifier artifacts/taxi2-release-av/results.md avec les FPS présentés, les coupures audio et le décalage mesuré.

- [x] Modifier artifacts/taxi2-release-av/results.md avec le résultat du lancement direct de retromedialab.exe et la disponibilité de sa fenêtre.

- [x] Vérifier Taxi 2 depuis la fenêtre Release ouverte par l’Explorateur.
  - [x] Créer artifacts/taxi2-release-av/rml-dynarec-logo.jpg et y enregistrer le logo et le compteur RML.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le relevé de la fenêtre et l’état de la mesure audio.
  - [x] Créer artifacts/taxi2-release-av/rml-dynarec-titre.jpg avec le titre Taxi 2 et le compteur RML.

- [ ] Isoler les coupures audio de la cinématique.
  - [x] Modifier artifacts/taxi2-release-av/results.md pour relever les silences du PCM produit par les deux moteurs dans les captures de référence.
  - [x] Créer dans artifacts/taxi2-release-av un relevé horodaté du PCM du paquet actuel sur le même passage, avant la sortie WASAPI, pour confirmer ou écarter les coupures à la source.

- [x] Comparer le PCM du paquet Release actuel.
  - [x] Créer artifacts/taxi2-release-av/pcm-check/Bench.csproj et Program.cs pour relever le pic PCM par bloc et les repères vidéo sur 3 600 appels dans chaque moteur.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les coupures observées.
  - [x] Supprimer artifacts/taxi2-release-av/pcm-check après les essais.

- [x] Corréler les silences de Taxi 2 avec le GD-ROM.
  - [x] Créer artifacts/taxi2-release-av/gd-pcm-check/Trace.csproj et Program.cs pour relever le PCM, la lecture de secteurs et le statut CDDA à chaque image.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les transitions autour des coupures.
  - [x] Supprimer artifacts/taxi2-release-av/gd-pcm-check après analyse.

- [x] Corréler le PCM aux transferts AICA.
  - [x] Créer artifacts/taxi2-release-av/aica-pcm-check/Bench.csproj et Program.cs pour échantillonner sans effet de bord les registres DMA GD-ROM et AICA avec le PCM de Taxi 2.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les observations sur les coupures.
  - [x] Supprimer artifacts/taxi2-release-av/aica-pcm-check après analyse.

- [x] Isoler le rôle du délai GD-ROM dans les coupures.
  - [x] Créer artifacts/taxi2-release-av/gd-speed-probe/Bench.csproj et Program.cs pour comparer le délai normal et le mode accéléré existant, en interpréteur, sans écrire dans la configuration RML.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la comparaison.
  - [x] Supprimer artifacts/taxi2-release-av/gd-speed-probe après analyse.

- [x] Identifier la lecture AICA pendant le silence.
  - [x] Créer artifacts/taxi2-release-av/aica-channels/Bench.csproj et Program.cs pour relever les canaux actifs, leurs échantillons décodés et les octets de leur zone audio.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la comparaison des deux moteurs.
  - [x] Supprimer artifacts/taxi2-release-av/aica-channels après analyse.

- [x] Confirmer le format et les données des canaux AICA 48 et 49.
  - [x] Créer artifacts/taxi2-release-av/aica-buffer/Bench.csproj et Program.cs pour sonder les adresses lues et les registres de format pendant la première coupure.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les valeurs mesurées.
  - [x] Supprimer artifacts/taxi2-release-av/aica-buffer après analyse.

- [x] Comparer les écritures DMA vers la RAM PCM.
  - [x] Créer artifacts/taxi2-release-av/aica-dma-trace/Bench.csproj et Program.cs pour rejouer Taxi 2 et recueillir la trace.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaInterface.cs pour compter les mots non nuls des transferts vers les deux tampons, puis restaurer le fichier à l’identique.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le résultat et supprimer le banc temporaire.

- [x] Identifier les écritures SH-4 dans la RAM source du PCM.
  - [x] Créer artifacts/taxi2-release-av/sh4-pcm-writes/Bench.csproj et Program.cs pour rejouer la première coupure en interpréteur.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interface.cs pour tracer les sites d’écriture dans les deux tampons source, puis restaurer les octets du fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les adresses et supprimer le banc temporaire.

- [x] Relever les adresses réelles du DMA en interpréteur.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaInterface.cs pour tracer les adresses source des transferts, puis restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les adresses observées et nettoyer le banc.

- [x] Identifier le chemin qui remplit les pages PCM source.
  - [x] Modifier temporairement Sh4.Memory.cs et Sh4.StoreQueueWriteback.cs sous src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour tracer les copies DMA et les écritures des Store Queues dans les trois pages, puis restaurer les fichiers.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les écritures attribuées et supprimer le banc après le diagnostic.

- [x] Tracer les écrivains après traduction MMU.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs pour relever l’adresse virtuelle, l’adresse physique et la valeur, puis restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les sites d’écriture relevés.

- [x] Identifier la provenance des valeurs aux deux sites SH-4.
  - [x] Créer artifacts/taxi2-release-av/pcm-operands/Bench.csproj et Program.cs pour rejouer la première coupure en interpréteur.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs pour relever les opcodes et registres aux sites PCM, puis restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les opérandes établis et supprimer le banc.

- [x] Identifier le producteur du tampon stéréo invité.
  - [x] Créer artifacts/taxi2-release-av/stereo-writer/Bench.csproj et Program.cs pour rejouer la première coupure.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs pour tracer les écritures vers le tampon stéréo et restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les résultats et supprimer le banc.

- [ ] Relever les instructions du chemin silencieux.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs pour relever les instructions du producteur silencieux et de son appelant, puis restaurer le fichier.
  - [ ] Modifier artifacts/taxi2-release-av/results.md avec l’identification de la branche et supprimer le banc.

- [x] Identifier la branche qui sélectionne le silence.
  - [x] Créer artifacts/taxi2-release-av/silence-branch/Bench.csproj et Program.cs pour rejouer Taxi 2.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs pour tracer l’appelant pendant son exécution, puis restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la branche relevée et supprimer le banc après analyse.

- [x] Comparer remplissage, copie et consommation du tampon PCM.
  - [x] Créer artifacts/taxi2-release-av/pcm-order/Bench.csproj et Program.cs pour rejouer la première coupure.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs pour horodater ces accès sur les mêmes adresses physiques, puis restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les délais par adresse et supprimer le banc après analyse.

- [x] Isoler le coût des instructions interprétées pendant la cinématique.
  - [x] Créer artifacts/taxi2-release-av/cycle-probe/Bench.csproj et Program.cs pour compter les coupures et relever la cadence.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Contracts.cs pour un essai à facteur réduit, puis restaurer les octets du fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le résultat sans déployer la variante, puis supprimer le banc.

- [x] Comparer la cinématique avec Flycast.
  - [x] Créer artifacts/taxi2-release-av/flycast-reference pour le binaire officiel portable et sa configuration isolée.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la version comparée, le moteur et les coupures observées.
  - [x] Supprimer artifacts/taxi2-release-av/flycast-reference après les essais.

- [x] Vérifier le démarrage graphique de Flycast avec Direct3D 11.
  - [x] Modifier artifacts/taxi2-release-av/flycast-reference/bin/emu.cfg pour sélectionner le moteur Direct3D 11 et créer une capture ciblée de la fenêtre.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la vérification de cette capture.

- [x] Vérifier le signal de Flycast à la sortie Windows.
  - [x] Créer artifacts/taxi2-release-av/flycast-reference/loopback/Probe.csproj et Program.cs pour mesurer les niveaux audio pendant le démarrage et la cinématique, avec contrôle de silence avant le lancement.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les limites et les mesures.

- [x] Comparer les deux moteurs Flycast.
  - [x] Modifier temporairement artifacts/taxi2-release-av/flycast-reference/bin/emu.cfg pour relever la sortie audio en dynarec, puis restaurer la configuration.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la comparaison et retirer le binaire et les traces temporaires après analyse.

- [x] Réutiliser le framebuffer de lecture OpenGL.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGlesDraw.cs pour réutiliser le framebuffer aux mêmes dimensions et restaurer la cible dans finally.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGles.cs pour libérer le framebuffer avant la destruction du contexte.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les images et les FPS avant et après.

- [x] Mesurer le framebuffer OpenGL réutilisé.
  - [x] Créer artifacts/taxi2-release-av/gl-reuse/Bench.csproj et Program.cs pour comparer les DLL sur 720 images de Taxi 2.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec empreintes et mesures, puis supprimer artifacts/taxi2-release-av/gl-reuse.

- [x] Intégrer le framebuffer OpenGL validé dans le paquet local.
  - [x] Remplacer build/Release/Retro Media Lab/lib/retromedialab.chips.dll par la DLL Release mesurée, puis vérifier son SHA-256.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le SHA-256 du paquet après copie.

- [x] Isoler les images manquantes sur Vulkan.
  - [x] Créer artifacts/taxi2-release-av/vulkan-frames/Bench.csproj et Program.cs pour compter les images en dynarec.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs pour tracer les invalidations de la dernière image, puis restaurer le fichier.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec l’attribution des images manquantes et supprimer le banc.

- [x] Mesurer le budget d’exécution du dynarec sans limite de cadence.
  - [x] Modifier artifacts/taxi2-release-av/vulkan-frames/Program.cs pour relever les durées avant et après la lecture vidéo en Direct3D 11 et Vulkan.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les durées et le plafond sans lecture vidéo.

- [x] Réduire les instructions de dispatch du dynarec x64.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour utiliser les déplacements relatifs à R15 dans la boucle principale et le débit des cycles du bloc.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le comparatif Direct3D 11, puis supprimer le banc temporaire artifacts/taxi2-release-av/vulkan-frames.

- [x] Réduire le coût de publication Direct3D 11 sans perte de trames.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs pour vectoriser la conversion XRGB par ligne si le gain est mesurable.
  - [x] Créer artifacts/taxi2-release-av/xrgb-bench/Bench.csproj et Program.cs pour comparer le débit et les empreintes des trames Taxi 2.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le coût de conversion et le débit en Release.
  - [x] Créer artifacts/taxi2-release-av/xrgb-bench/taxi2.nettrace et inscrire dans results.md les coûts CPU mesurés.
  - [x] Restaurer la conversion scalaire dans src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs si le gain SIMD reste incertain.
  - [x] Supprimer artifacts/taxi2-release-av/xrgb-bench après le comparatif et le profil CPU.

- [x] Évaluer le chaînage des branches conditionnelles SH-4 x64.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour évaluer un saut indirect via la FPCB après une branche conditionnelle, sous les mêmes gardes que les branches statiques.
  - [x] Créer artifacts/taxi2-release-av/conditional-chain/Bench.csproj et Program.cs pour comparer les deux DLL sur Taxi 2.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le comparatif Release et les empreintes des images.
  - [x] Retirer le changement de chaînage conditionnel de Sh4.X64Recompiler.cs si son coût avant lecture augmente.
  - [x] Supprimer artifacts/taxi2-release-av/conditional-chain après la mesure.
  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl ainsi que .local-run si vide.

- [x] Attribuer le coût des transitions du dynarec SH-4.
  - [x] Créer artifacts/taxi2-release-av/native-callbacks/Bench.csproj et Program.cs pour mesurer le coût cumulé du dispatch MMU et la fréquence du scheduler sur Taxi 2.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.cs et Sh4.RecompilerDriver.cs avec des compteurs réservés à ce banc.
  - [x] Modifier Program.cs du banc et temporairement Sh4.BlockManager.cs pour ventiler les appels par région virtuelle et séparer les adresses impaires.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les compteurs et les durées de référence.
  - [x] Restaurer Sh4.BlockManager.cs et Sh4.RecompilerDriver.cs et supprimer artifacts/taxi2-release-av/native-callbacks.
- [x] Accélérer le dispatch x64 de la région P1 à traduction identité.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour rejoindre la FPCB depuis les adresses paires de la région P1 en mode non strict.
  - [x] Créer artifacts/taxi2-release-av/p1-dispatch/Bench.csproj et Program.cs pour comparer les FPS, les temps avant lecture et les empreintes vidéo de Taxi 2.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le comparatif et supprimer le banc temporaire.
  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl générés par la délégation.

- [x] Intégrer le dispatch P1 mesuré dans le paquet RML Release.
  - [x] Construire src/RetroMediaLab.Chips/bin/Release/net10.0/retromedialab.chips.dll depuis le worktree avec le chemin P1.
  - [x] Remplacer build/Release/Retro Media Lab/lib/retromedialab.chips.dll par la DLL Release construite, puis vérifier son empreinte.
  - [ ] Modifier artifacts/taxi2-release-av/results.md avec l’empreinte de la DLL déployée.

- [x] Mesurer le potentiel du dispatch natif pour la région virtuelle 0.
  - [x] Créer artifacts/taxi2-release-av/mmu-recent/Bench.csproj et Program.cs pour relever les appels de dispatch en région 0 et la part résolue par la traduction récente.
  - [x] Modifier temporairement Sh4.BlockManager.cs et Sh4.FastMmu.cs dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour compter les succès de la traduction récente sans mélanger les accès données.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les résultats et restaurer les deux sources instrumentées.
  - [x] Supprimer artifacts/taxi2-release-av/mmu-recent après la mesure.

- [x] Réutiliser la traduction récente pendant le dispatch x64 MMU.
  - [x] Modifier Sh4.HardwareRegisters.cs et Sh4.CacheAndTlbController.Contracts.cs dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour épingler uniquement la banque CCN et exposer l’adresse de PTEH.
  - [x] Modifier Sh4.FastMmu.cs et Sh4.MmuCore.cs dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour exposer la traduction récente et ses entrées dans des emplacements stables.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour tester le masque, le VPN, l’ASID ou Shared avant de rejoindre la FPCB.
  - [x] Créer un banc temporaire dans artifacts/taxi2-release-av et modifier results.md avec le comparatif de débit et d’images.

  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl générés par Gemma.

- [x] Intégrer la traduction récente mesurée dans RML Release.
  - [x] Construire src/RetroMediaLab.Chips/bin/Release/net10.0/retromedialab.chips.dll avec le nouveau dispatch MMU.
  - [x] Remplacer build/Release/Retro Media Lab/lib/retromedialab.chips.dll et consigner son SHA-256 dans artifacts/taxi2-release-av/results.md.

- [x] Vérifier Taxi 2 dans RML Release.
  - [x] Créer artifacts/taxi2-release-av/rml-mmu-recent-intro.jpg avec la cinématique et le compteur.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le mode CPU, le débit observé et la fermeture de la session.

- [x] Vérifier l’horloge audio et vidéo de Taxi 2 avec les DLL déployées.
  - [x] Créer artifacts/taxi2-release-av/current-av/Bench.csproj et Program.cs pour relever timestamps, nombres d’échantillons et silences du logo et du film dans les deux moteurs.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les mesures et la portée du test.
  - [x] Supprimer artifacts/taxi2-release-av/current-av après ce relevé.

- [x] Mesurer le délai de la sortie WASAPI de RML.
  - [x] Créer artifacts/taxi2-release-av/wasapi-latency/Bench.csproj et Program.cs pour chronométrer un signal de test, de son insertion dans WasapiAudioOutput jusqu’à sa réception par le loopback.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les résultats de la sortie audio et supprimer le banc.

- [x] Relever la cadence de présentation et la file audio dans RML.
  - [x] Modifier temporairement src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs et src/RetroMediaLab.App/Services/Audio/WasapiAudioOutput.cs avec des événements EventPipe horodatés à la réception vidéo, après présentation et après écriture audio. Compiler la DLL de mesure dans artifacts/taxi2-release-av/rml-output-probe, puis restaurer les deux sources.
  - [x] Remplacer temporairement build/Release/Retro Media Lab/lib/retromedialab.app.dll par la DLL de mesure en gardant la DLL normale dans artifacts/taxi2-release-av/rml-output-probe.
  - [x] Modifier temporairement App.xaml.cs, MainWindow.EventsAndCommands.cs, EmulationSectionMachineFunctions.cs et MachineController.cs pour lancer automatiquement la configuration Taxi 2 dans le seul binaire de diagnostic.
  - [x] Créer artifacts/taxi2-release-av/rml-output-probe/rml-output-live.nettrace pendant le logo et la cinématique de Taxi 2 dans RML Release.
  - [x] Créer artifacts/taxi2-release-av/rml-output-probe/ReadTrace.ps1 pour calculer les quantiles puis supprimer les outils temporaires.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les intervalles de présentation et la profondeur de file audio puis restaurer les sources et le paquet.

- [x] Attribuer le coût du chemin interpréteur de Taxi 2.
  - [x] Créer artifacts/taxi2-release-av/interpreter-profile/Bench.csproj et Program.cs pour mesurer l’exécution séparément de la lecture vidéo et capturer une trace EventPipe.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le profil et supprimer le banc.

- [x] Ventiler le coût mesuré d’AicaUpdate.
  - [x] Créer artifacts/taxi2-release-av/aica-profile/Bench.csproj et Program.cs pour comparer ARM7 et AICA dans les deux modes SH-4.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.Recompiler.cs pour compter les appels et échantillonner séparément le moteur ARM7 et TimeStep.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la ventilation, restaurer la source et supprimer le banc.

- [x] Identifier les exceptions du SH-4 pendant la cinématique Taxi 2.
  - [x] Créer artifacts/taxi2-release-av/interpreter-exceptions/Bench.csproj et Program.cs pour relever la fréquence par événement et un PC d’exemple.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs pour compter les exceptions prises dans Run.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les résultats et restaurer la source. Le banc sert à vérifier le correctif.

- [x] Mesurer le coût du déroulement .NET pour les lectures d’instruction impaires.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs pour exposer le traitement de l’exception de lecture impaire via les registres et le piège existants.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs pour l’appeler depuis la boucle principale et conserver le traitement des delay slots.
  - [x] Créer un banc comparatif temporaire dans artifacts/taxi2-release-av et inscrire les mesures et empreintes image et PCM dans results.md, puis supprimer le banc.

  - [x] Retirer uniquement le raccourci expérimental de Sh4.MmuCore.cs et Sh4.Interpreter.Execution.cs après comparaison.
  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl générés par la délégation.

- [x] Réduire les accès dans la boucle normale de l’interpréteur SH-4.
  - [x] Modifier Sh4.Interpreter.Execution.cs, Sh4.Cycles.Contracts.cs et Sh4.Cycles.cs dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour lire une seule fois le descripteur et ne consulter la MMU que pour une adresse impaire lors du contrôle d’alignement.
  - [x] Créer un banc temporaire dans artifacts/taxi2-release-av pour comparer le débit et les empreintes image et PCM, puis consigner le résultat dans results.md.
  - [x] Supprimer artifacts/taxi2-release-av/opcode-fetch-ab et les journaux Gemma non suivis après comparaison.

- [x] Répéter le comparatif de la boucle interpréteur dans l’ordre inverse.
  - [x] Créer artifacts/taxi2-release-av/opcode-fetch-repeat/Bench.csproj et Program.cs pour répéter exactement l’intervalle mesuré avec les deux DLL.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les FPS, les durées avant lecture et les empreintes, puis supprimer le banc temporaire.

- [x] Intégrer la boucle interpréteur mesurée dans RML Release.
  - [x] Remplacer build/Release/Retro Media Lab/lib/retromedialab.chips.dll par la DLL Release mesurée et consigner son empreinte dans artifacts/taxi2-release-av/results.md.

- [x] Mesurer le dispatch direct des opcodes interprétés.
  - [x] Modifier Sh4.Interpreter.Execution.cs et Sh4.Interpreter.Contracts.cs dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour appeler le descripteur avec l’interpréteur en cours.
  - [x] Créer artifacts/taxi2-release-av/direct-opcode/Bench.csproj et Program.cs pour comparer les FPS, le PCM et les images.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec le comparatif et supprimer le banc et les journaux Gemma.

- [x] Comparer Taxi 2 en Debug et Release.
  - [x] Créer artifacts/taxi2-release-av/four-modes/Bench.csproj et Program.cs pour mesurer 720 trames après 2 280 appels de chauffe dans chaque mode.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les quatre mesures. Le banc sert aux comparaisons suivantes.

- [x] Préparer le commit du worktree.
  - [x] Supprimer les journaux locaux .local_agent_tasks.json et .local-run/stats.jsonl.

- [x] Contrôler la baisse relevée en dynarec Release sur Taxi 2.
  - [x] Utiliser artifacts/taxi2-release-av/four-modes et remplacer temporairement sa DLL Chips par celle du paquet RML, puis restaurer la DLL du banc et répéter le dernier binaire.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec la comparaison.

- [x] Isoler les étapes du dispatch SH-4 x64 à rendu identique.
  - [x] Créer quatre DLL de Chips dans artifacts/taxi2-release-av/four-modes à partir de 8862a8388, avec la boucle antérieure, XMM seul, XMM et P1, puis la traduction récente complète.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les mesures sur 720 images.

- [x] Isoler les coûts de capture de Direct3D 11 sur Taxi 2.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs pour chronométrer DrawCaptureTexture, CopyResource, Map et la copie XRGB.
  - [x] Modifier temporairement Dreamcast.Video.Output.cs et artifacts/taxi2-release-av/four-modes/Program.cs pour sélectionner le retour RGB ou XRGB, mesurer les phases et hacher les images, à SH-4 identique.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les résultats des passages alternés et les empreintes des images, puis restaurer les sources et supprimer les variantes temporaires.

- [x] Restaurer les binaires non instrumentés.
  - [x] Recompiler les DLL Release de Chips et SegaEmu dans leurs dossiers bin habituels après retrait des sondes de mesure.

- [x] Déployer le dispatch direct validé.
  - [x] Remplacer build/Release/Retro Media Lab/lib/retromedialab.chips.dll par la DLL mesurée et inscrire son SHA-256 dans artifacts/taxi2-release-av/results.md.

- [x] Mesurer l’appel direct lors de la lecture d’opcodes SH-4.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Contracts.cs pour appeler directement la lecture avec ou sans MMU en mode non strict, avec sélection dynamique.
  - [x] Créer artifacts/taxi2-release-av/direct-fetch/Bench.csproj et Program.cs pour comparer le débit, les images et le PCM sur Taxi 2.
  - [x] Restaurer la lecture par délégué dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Contracts.cs si les deux essais sont défavorables.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les mesures puis supprimer le banc et les journaux locaux.

- [x] Identifier la cause des recréations Vulkan avec Taxi 2.
  - [x] Créer artifacts/taxi2-release-av/vulkan-recreate/Bench.csproj et Program.cs pour relever les images publiées et les résultats Vulkan.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs pour compter les recréations par motif, les résultats Acquire et Present et les écarts de dimensions.
  - [x] Modifier artifacts/taxi2-release-av/results.md avec les résultats et restaurer la source. Le banc sert à vérifier le correctif.

- [x] Libérer les images du swapchain Vulkan en mode hébergé.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs pour présenter l’image Vulkan en attente après la lecture hébergée.
  - [x] Modifier artifacts/taxi2-release-av/vulkan-recreate/Program.cs pour comparer les images et le débit avant/après et reporter les mesures dans results.md.
  - [x] Supprimer artifacts/taxi2-release-av/vulkan-recreate et les journaux locaux après validation.

- [x] Déployer le correctif de présentation Vulkan dans RML Release.
  - [x] Remplacer build/Release/Retro Media Lab/lib/retromedialab.chips.dll par la DLL Vulkan mesurée et noter son SHA-256 dans artifacts/taxi2-release-av/results.md.

- [ ] Vérifier Vulkan dans la fenêtre RML Release.
  - [x] Créer artifacts/taxi2-release-av/rml-vulkan-profile/machine.json à partir du profil Dreamcast existant puis sélectionner temporairement Vulkan dans ce profil.
  - [ ] Créer une capture RML de Taxi 2 dans artifacts/taxi2-release-av et relever le compteur.
  - [x] Restaurer le profil Dreamcast et supprimer artifacts/taxi2-release-av/rml-vulkan-profile après fermeture de RML.
  - [ ] Modifier artifacts/taxi2-release-av/results.md avec le relevé.

- [ ] Optimiser l’ensemble de l’émulation Dreamcast.
  - [ ] Établir les références historiques.
    - [ ] Modifier docs/emulation/dreamcast-fps.md avec les anciens relevés, leur périmètre exact et les régressions reproduites à conditions identiques.
  - [ ] Étendre et améliorer la recompilation dynamique.
    - [ ] Modifier docs/emulation/dreamcast-fps.md avec les chemins SH-4, ARM7 et DSP AICA comparés à Flycast, nullDC et reicast et les gains mesurables à vérifier.
    - [ ] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour corriger les écarts établis de couverture, chaînage, sorties, code généré, mémoire, MMU, blocs et synchronisation. Préciser les autres fichiers concernés avant chaque intervention.
  - [ ] Réduire les surcoûts des interpréteurs et des composants matériels.
    - [ ] Modifier docs/emulation/dreamcast-fps.md avec les écarts structurels observés dans le dispatch, le scheduler, les bus, l’AICA, le DSP, le PVR et le DMA. Inscrire les corrections ciblées avant leur réalisation.
  - [ ] Revoir les sorties vidéo Dreamcast.
    - [ ] Modifier docs/emulation/dreamcast-fps.md avec les pipelines Direct3D 11, Vulkan, OpenGL et WPF, leur gestion OIT et leurs coûts de transfert, puis préciser les fichiers à modifier pour retirer Direct3D 9 et raccorder les choix de RML Video.
  - [ ] Valider le débit et la fidélité.
    - [ ] Modifier docs/emulation/dreamcast-fps.md avec les FPS par moteur CPU et vidéo en Debug et Release, les vérifications des timings matériels et les liens vers les captures sous artifacts.

- [x] Isoler les moteurs audio Dreamcast pour les comparaisons.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.cs, AicaDsp.X86.cs, AicaDsp.X64.cs et AicaDsp.Interpreter.cs dans le même dossier afin que seul AICA_DSP_DYNAREC_NONE sélectionne le DSP interprété.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le résultat de compilation des quatre combinaisons ARM7/DSP et les limites de cette vérification.

- [x] Nettoyer les fichiers temporaires de la validation audio.
  - [x] Supprimer artifacts/dreamcast-audio-variants, .local_agent_tasks.json et .local-run/stats.jsonl.

- [x] Mesurer séparément ARM7 et DSP sur Taxi 2.
  - [x] Créer artifacts/dreamcast-audio-ab/Bench.csproj et Program.cs à partir de la configuration du banc SegaEmu, avec mesures RunFrame, PCM et images sur 720 appels.
  - [x] Créer les quatre variantes Release de Chips et les relevés sous artifacts/dreamcast-audio-ab en alternant l’ordre des passages.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les mesures et les empreintes.
  - [x] Supprimer artifacts/dreamcast-audio-ab après consignation des résultats.

- [x] Vérifier le DSP AICA sur le chemin réellement utilisé par SegaEmu.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les valeurs par défaut de Flycast et la différence de couverture des tests DSP existants.
  - [x] Créer artifacts/dreamcast-dsp-ab/Bench.csproj et Program.cs pour activer le DSP dans le banc SegaEmu, vérifier qu’un microprogramme tourne, et comparer PCM et débit avec les deux moteurs DSP.
  - [x] Modifier artifacts/dreamcast-dsp-ab/Program.cs pour injecter un microprogramme AICA dans le banc et mesurer la progression du DSP, les FPS et le PCM.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats de cette comparaison puis supprimer artifacts/dreamcast-dsp-ab.

- [ ] Vérifier la fidélité et les performances de l’ARM7.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les écarts de décodage et de cycles entre Arm7Di.Interpreter.cs, Arm7Di.cs et arm-new.h/arm7.cpp de Flycast, puis préciser le premier état ou échantillon divergent.
  - [ ] Modifier les fichiers ARM7 identifiés par la comparaison pour corriger la divergence PCM et les surcoûts mesurés. Inscrire leurs chemins et les corrections avant édition.
- [ ] Exposer les trois sélecteurs indépendants dans RML.
  - [ ] Modifier src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.cs et src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.cs pour sélectionner leur moteur à l’exécution, après validation PCM des variantes. Préciser les fichiers des moteurs et les changements requis avant intervention.
  - [ ] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.cs pour raccorder SH-4 Interpréteur/Dynarec, ARM7 Interpréteur/Dynarec et DSP AICA Désactivé/Interpréteur/Dynarec aux réglages RML.
  - [ ] Modifier les ressources communes et traduites des réglages avec les seuls libellés manquants, en inscrivant les chemins exacts avant édition.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les preuves de sélection effective et de fidélité audio avant de valider les gains.

- [ ] Vérifier la fidélité du DSP AICA actif.
  - [ ] Créer sous artifacts un banc ciblé avec une entrée non nulle, comparer les registres de sortie et le PCM des deux moteurs au résultat attendu, puis consigner le résultat dans docs/emulation/dreamcast-fps.md.

- [x] Isoler le coût de sélection de la lecture d’opcode ARM7.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison du budget de cycles et de la lecture d’opcode initiale.
  - [x] Préparer une variante de src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.cs et Arm7Di.Interpreter.cs qui lit l’opcode dans RunInterpreter et passe directement l’opcode à ExecuteInstruction, comme le choix de lecture à la compilation dans Flycast. Comparer les images et le PCM à la référence ainsi que le temps par image avant de conserver la variante.

- [ ] Reproduire la divergence avec une granularité d’une trame.
  - [x] Créer artifacts/dreamcast-arm7-ab/Bench.csproj et Program.cs pour relever le PCM par trame et chronométrer RunFrame sur Taxi 2.
  - [ ] Créer les DLL de référence et candidate sous artifacts/dreamcast-arm7-ab, relever le premier échantillon divergent et comparer la variante de lecture ARM7.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec le résultat et supprimer artifacts/dreamcast-arm7-ab.

- [ ] Localiser l’origine du premier écart PCM de Taxi 2.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs pour relever le PC ARM7 et les empreintes des registres du mixeur avant les premiers échantillons audio. Créer les DLL de trace dans artifacts/dreamcast-arm7-ab puis restaurer la source.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec le premier état divergent et retirer les traces temporaires après le diagnostic.

- [x] Nettoyer les journaux de la délégation ARM7.
  - [x] Supprimer .local_agent_tasks.json, .local-run/stats.jsonl et le dossier .local-run devenu vide.

- [x] Comparer la progression ARM7 avec le cœur Flycast.
  - [x] Modifier temporairement artifacts/flycast-upstream/core/hw/aica/aica.cpp avec les mêmes relevés de PC et registres. Créer artifacts/dreamcast-arm7-ab/flycast-dynarec.dll, puis restaurer la source et le binaire de référence.
  - [x] Créer le banc d’exécution Flycast sous artifacts/dreamcast-arm7-ab, relever les traces sur le même BIOS et le même disque, puis modifier docs/emulation/dreamcast-fps.md avec les écarts.

- [x] Établir la cause temporelle de la divergence ARM7/AICA avant toute optimisation ARM7.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison Flycast/SegaEmu du budget, du décompte et du dépassement en fin de bloc, des écritures avant mixage, des interruptions et des branchements, en distinguant preuve et hypothèse.

- [x] Comparer la route ARM7 interprétée de Flycast.
  - [x] Créer artifacts/dreamcast-arm7-ab/flycast-interpreter.dll avec FEAT_AREC=DYNAREC_NONE et la même trace. Restaurer les fichiers Flycast modifiés et le binaire de référence après compilation.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le premier écart aligné entre les deux interpréteurs et entre les deux moteurs de Flycast.

- [x] Comparer le PCM de chaque moteur à Flycast.
  - [x] Modifier artifacts/dreamcast-arm7-ab/FlycastProbe.cs pour écrire le PCM et ses limites par image.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le premier écart PCM observé et sa relation avec la trace des registres.

- [x] Rendre sélectionnable le moteur ARM7 en conservant le dynarec par défaut.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.cs et Arm7Di.Recompiler.cs pour réunir le choix moteur, la tranche et l’anticipation IRQ sans modifier leurs calculs respectifs.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.Machine.cs pour exposer le choix ARM7 au module d’émulation.

  - [x] Créer deux DLL Chips Release sous artifacts/dreamcast-arm7-ab pour vérifier la compilation standard et ARM7_DYNAREC_NONE.

- [x] Nettoyer les journaux de la délégation du sélecteur ARM7.
  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl.

- [x] Raccorder le réglage ARM7 à SegaEmu.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs avec le réglage CPU ARM7 et les choix Interpréteur/Dynarec.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.cs pour appliquer ce choix avant LoadGame et rétablir la valeur par défaut à la fermeture.
  - [x] Modifier artifacts/dreamcast-arm7-ab/Program.cs et Bench.csproj pour tester chaque choix avec la même DLL et comparer le PCM à la référence.

- [x] Nettoyer les journaux du raccordement ARM7.
  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl.

- [x] Rendre sélectionnable le moteur DSP AICA.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.cs et AicaDsp.Interpreter.cs pour sélectionner le moteur interprété ou compilé lors de Step, en gardant la compilation et les timings existants.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.Machine.cs pour configurer le DSP avant l’initialisation de la machine.

  - [x] Créer des DLL Chips de validation dans artifacts/dreamcast-arm7-ab pour les builds DSP standard et interpréteur seul.

- [x] Raccorder les trois modes DSP dans SegaEmu.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs avec le choix dans Audio et les libellés communs.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.cs pour appliquer ce choix avant LoadGame et rétablir le défaut à la fermeture.
  - [x] Créer une DLL SegaEmu Release dans artifacts/dreamcast-arm7-ab pour vérifier la compilation.
  - [x] Supprimer .local_agent_tasks.json et .local-run/stats.jsonl.

- [x] Contrôler les trois réglages DSP avec un signal AICA.
  - [x] Créer artifacts/dreamcast-arm7-ab/DspProbe.cs et DspBench.csproj pour charger le même microprogramme et la même voix dans chaque mode et comparer le PCM après mixage.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats des trois modes.

- [x] Corriger les libellés ARM7 et DSP dans le panneau RML.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Resources/00-Base/Option.resx avec les noms invariants ARM7 et DSP AICA.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs pour utiliser ces clés.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/Common/Interop/Functions/CoreSettingsFunctions.cs pour résoudre les choix Emulation.Value via le catalogue partagé.

- [x] Vérifier la sauvegarde des trois choix Dreamcast.
  - [x] Créer artifacts/dreamcast-arm7-ab/SettingsProbe.cs et SettingsBench.csproj pour vérifier le catalogue et enregistrer deux combinaisons dans un profil isolé, puis relire machine.json.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le résultat.
  - [x] Supprimer les fichiers temporaires de validation dans artifacts/dreamcast-arm7-ab et les journaux de Gemma.

- [x] Chercher un gain structurel en Debug.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec un profil Debug de la machine complète par composant, comparé au Release, et les coûts dominants vérifiés.
  - [x] Inscrire les fichiers et le changement structurel retenu avant édition, puis le comparer au témoin Debug avec les mêmes images, PCM et cycles. Consigner le gain dans docs/emulation/dreamcast-fps.md.

- [x] Échantillonner la Dreamcast complète sur Taxi 2.
  - [x] Créer artifacts/dreamcast-arm7-ab/ProfileBench.csproj pour compiler le banc existant en Debug et Release dans des dossiers distincts.
  - [x] Créer les traces EventPipe Debug et Release sous artifacts/dreamcast-arm7-ab avec le même firmware, le même GDI et les mêmes moteurs.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les points chauds et les limites de l’échantillonnage, puis supprimer les sorties de profilage après exploitation.

- [x] Retirer la journalisation Holly du chemin Debug courant.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le profil Debug et Release de Taxi 2.
  - [x] Modifier src/RetroMediaLab.Chips/Controllers/NEC/Holly/Holly.System.Bus.cs pour réserver les traces des lectures et écritures au symbole HOLLY_REGISTER_TRACE. Les accès à Registers restent exécutés dans tous les builds.
  - [x] Créer les DLL et relevés Debug de comparaison sous artifacts/dreamcast-arm7-ab puis vérifier les images et le PCM. Supprimer les sorties de profilage après exploitation.

- [x] Nettoyer les sorties des essais Holly.
  - [x] Supprimer les fichiers et dossiers profil-* et holly-* de artifacts/dreamcast-arm7-ab et les journaux Gemma.

- [x] Retirer Direct3D 9 du backend Dreamcast.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs pour supprimer la sélection D3D9 et conserver les valeurs numériques des autres backends.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs pour retirer le choix D3D9. Les profils anciens doivent retomber sur Direct3D11.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRenderer.cs, PvrRuntime.cs, PvrConfiguration.cs, PowerVr2Ta.Vertices.cs et PvrHostOverlay.cs pour retirer le dispatch, les types et le contrat d’overlay D3D9.
  - [x] Supprimer les sources de src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D9 et retirer Vortice.Direct3D9 de src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj.
  - [x] Créer un build SegaEmu Release isolé dans artifacts et contrôler son catalogue et son chargement avec un ancien profil Direct3D9.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Factories/MachineFactory.cs pour afficher le choix Direct3D11 lors de la première ouverture d’un profil dont le backend n’est plus proposé.
  - [x] Créer RendererProbe.cs et RendererBench.csproj sous artifacts/dreamcast-arm7-ab pour ouvrir Taxi 2 avec une configuration Direct3D9 et vérifier le catalogue et une image.

- [x] Nettoyer le banc du retrait D3D9.
  - [x] Supprimer les sorties no-d3d9-* et renderer-* ainsi que RendererProbe.cs et RendererBench.csproj sous artifacts/dreamcast-arm7-ab et les journaux Gemma.

- [x] Rejouer le protocole de cadence historique de Sonic Adventure.
  - [x] Créer artifacts/dreamcast-arm7-ab/HistoricalProbe.cs et HistoricalBench.csproj pour le même GDI, HLE, Direct3D 11, 90 appels de chauffe et 300 images mesurées.
  - [x] Créer les quatre relevés Debug et Release avec interpréteur et dynarec SH-4 puis reporter les FPS et le contrôle de couleurs dans docs/emulation/dreamcast-fps.md.
  - [x] Supprimer les fichiers temporaires HistoricalProbe et historical-* sous artifacts/dreamcast-arm7-ab.

- [x] Raccorder les backends OIT OpenGL et Vulkan existants.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs pour ajouter OpenGlOit et VulkanOit, utiliser les fabriques existantes et garder le contrôle des capacités.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs pour fournir la surface et le résolveur OpenGL aux nouveaux modes.
  - [x] Créer sous artifacts/dreamcast-arm7-ab un banc temporaire qui démarre Taxi 2 dans les deux nouveaux modes et relève images, erreurs et débit.

- [x] Séparer dans RML le moteur graphique Dreamcast et l’OIT.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Resources/00-Base/Option.resx et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs pour ajouter OIT et retirer la variante combinée du catalogue.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Factories/MachineFactory.cs pour afficher les deux champs dans Rendu et convertir les anciennes variantes OIT en deux valeurs.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.cs pour sélectionner le backend standard ou OIT selon les deux valeurs.
  - [x] Modifier artifacts/dreamcast-arm7-ab/OitProbe.cs pour tester le réglage séparé sur les trois API et contrôler le profil historique.

- [x] Nettoyer le banc OIT.
  - [x] Supprimer OitBench.csproj, OitProbe.cs, les sorties oit-* sous artifacts/dreamcast-arm7-ab et les journaux Gemma.

- [x] Harmoniser la priorité du réglage OIT pour les anciens profils.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.cs afin que le choix explicite OIT désactivé prévale sur une ancienne valeur de renderer combinée. Préserver le comportement des profils anciens sans ce choix.
  - [x] Créer LegacyOitProbe.cs et LegacyOitBench.csproj dans artifacts/dreamcast-arm7-ab pour vérifier le backend effectivement initialisé avec et sans désactivation explicite, puis supprimer ce banc et les journaux de délégation.

- [x] Afficher le sélecteur OIT dans la carte Rendu de RML.
  - [x] Modifier src/RetroMediaLab.App/Theme/Base/Views/Controls/Emulation/Options/ModuleSettings/EmulationModuleSettingsSection.Layout.cs pour afficher tous les champs Renderer déclarés et conserver la présentation actuelle lorsqu’il y en a zéro ou un.

- [ ] Comparer les chemins chauds Debug à Flycast et nullDC avant correction.
  - [x] Créer artifacts/nulldc-upstream avec le dépôt source officiel nullDC-v1.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les différences de code observées et les preuves de cause. Inscrire les fichiers à corriger avant édition.

- [x] Vérifier la compilation de l’affichage du choix OIT.
  - [x] Créer une sortie Release de RetroMediaLab.App sous artifacts/dreamcast-arm7-ab/oit-app-check, puis supprimer cette sortie et son journal après contrôle.

- [ ] Mesurer le coût Debug restant après le correctif Holly.
  - [x] Créer artifacts/dreamcast-arm7-ab/PostHollyBench.csproj et une trace Debug sur 720 images de Taxi 2 avec les moteurs habituels.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec le coût dominant restant et son écart à Flycast et nullDC. Supprimer le banc temporaire après exploitation.

- [ ] Examiner le rendu OIT avec présentation WPF.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le chemin de présentation WPF et les données que SegaEmu lui transmet. Établir le chemin permettant de préserver l’OIT généré par le PowerVR2.
  - [ ] Inscrire les fichiers de présentation à modifier avant mise en œuvre et vérifier une scène avec transparences dans la fenêtre RML.

- [x] Localiser la perte Debug du SH-4 interprété.
  - [x] Modifier artifacts/dreamcast-arm7-ab/Program.cs pour sélectionner le moteur SH-4 et le nombre final de trames via le banc, puis créer les traces Debug et Release sur 300 images de Taxi 2.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les piles dominantes de l’interpréteur et comparer le chemin correspondant aux sources Flycast et nullDC.

- [x] Nettoyer la trace dynarec Debug après Holly.
  - [x] Supprimer les sorties post-holly-* et post-holly.* sous artifacts/dreamcast-arm7-ab après consignation des résultats.

- [x] Isoler le coût des traces SSA en Debug.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs pour rendre les traces détaillées par opération activables à la compilation, en conservant le diagnostic d’allocation sous-optimale.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le résultat A/B Debug de Taxi 2, les cycles et les empreintes image et PCM, puis supprimer les sorties temporaires de cet essai et les journaux générés par Gemma.

- [x] Vérifier la présentation WPF des trames OIT dans le bitmap.
  - [x] Créer artifacts/dreamcast-arm7-ab/WpfOitBench.csproj avec les références App et SegaEmu, et artifacts/dreamcast-arm7-ab/WpfOitBench.cs pour produire des sorties OIT et standard avec le même lancement, puis comparer les pixels par la surface WPF réelle.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la portée et le résultat du contrôle WPF, puis supprimer le banc temporaire, ses sorties et les journaux de délégation.

- [x] Vérifier l’OIT dans une fenêtre WPF avec le worker de RML.
  - [x] Créer artifacts/dreamcast-arm7-ab/AsyncOit.csproj et AsyncOit.cs pour héberger la surface de RML dans une fenêtre, comparer la sortie asynchrone aux pixels SegaEmu et fermer les ressources dans finally.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le résultat, puis supprimer les fichiers et sorties du banc et les journaux de délégation.

- [x] Isoler le coût de génération du code C# en Debug.
  - [x] Créer les sorties artifacts/dreamcast-arm7-ab/jit-debug-standard et jit-debug-optimized depuis le même banc Debug, avec Optimize comme seule différence, puis mesurer Taxi 2 dans les mêmes conditions.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les FPS, cycles et empreintes, puis supprimer les sorties temporaires.

- [x] Valider les choix WPF et OIT depuis la configuration RML.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Factories/MachineFactory.cs pour laisser le rendu PowerVR2 et OIT dans les réglages natifs SegaEmu et rétablir le sélecteur hôte WPF dans Affichage.
  - [x] Créer un contrôle temporaire sous artifacts/dreamcast-arm7-ab pour enregistrer et relire le choix WPF et le champ SegaEmu OIT avec le stockage de profils RML.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats de la relecture et supprimer les sorties temporaires du contrôle.

- [ ] Auditer les fichiers Dreamcast de SegaEmu et Chips.
  - [ ] Modifier docs/tasks/emulation/segaemu.md avec les chemins exacts des corrections établies par comparaison avec Flycast, nullDC et reicast, couvrant la machine et les puces raccordées.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les mesures et contrôles de fidélité des corrections retenues. Prévoir les découpages dans les tâches correspondantes uniquement lorsqu’ils permettent une optimisation mesurable.

- [x] Isoler les gains Debug de Chips.
  - [x] Créer artifacts/dreamcast-arm7-ab/ChipsDebugAB.targets pour définir Optimize uniquement dans RetroMediaLab.Chips et créer les deux sorties Debug sous artifacts/dreamcast-arm7-ab.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats Taxi 2, les cycles et empreintes, puis supprimer les sorties expérimentales et le fichier targets.

- [x] Ajouter la configuration DebugOptimized.
  - [x] Créer Directory.Build.props avec Optimize, les PDB portables et le symbole DEBUG pour la seule configuration DebugOptimized.
  - [x] Modifier RetroMediaLab.sln pour ajouter DebugOptimized et ses correspondances de projets pour Any CPU, x64 et x86.
  - [x] Modifier scripts/local-building.cmd et scripts/local-building/build.ps1 pour accepter DebugOptimized et publier dans build/DebugOptimized.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la vérification des trois configurations et les performances DebugOptimized constatées, puis supprimer les sorties temporaires des essais.

- [x] Rendre les traces P4 détaillées activables à la compilation.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MemoryMappedRegisters.cs pour conditionner les traces ordinaires DEBUG au symbole SH4_P4_TRACE. Garder les diagnostics Trace et les accès aux registres.
  - [x] Créer les sorties Debug avant et après sous artifacts/dreamcast-arm7-ab, mesurer Taxi 2 sur 720 images et comparer les cycles et empreintes vidéo et PCM.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats puis supprimer les sorties et journaux temporaires.

- [x] Contrôler les branches SIMD déjà présentes dans CheckBlock.
  - [x] Créer la sortie Release artifacts/dreamcast-arm7-ab/checkblock-base à partir de PostHollyBench.csproj et comparer les exécutions natives de Taxi 2 avec les capacités normales, SSE2 et scalaire.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le périmètre couvert, les cycles, empreintes et limites du contrôle puis supprimer les sorties temporaires.

- [x] Éliminer les copies d’entrées pendant les parcours du scheduler SH-4.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs pour lire les entrées par référence pendant la recherche de l’échéance et éviter les copies dans Tick sans conserver une référence au-delà d’un callback.
  - [x] Créer les sorties A/B sous artifacts/dreamcast-arm7-ab et vérifier Taxi 2, les cycles et empreintes vidéo et PCM. Modifier docs/emulation/dreamcast-fps.md avec les résultats puis supprimer les sorties et journaux temporaires.

- [x] Rétablir le scheduler après le comparatif.
  - [x] Restaurer src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs depuis la copie antérieure au candidat, car les débits des deux versions se recouvrent.

- [x] Éviter l’intermédiaire RGB en sortie Vulkan Dreamcast.
  - [x] Créer artifacts/dreamcast-arm7-ab/VulkanOutputBench.cs et VulkanOutputBench.csproj avec le choix Vulkan et OIT, puis construire la référence Release.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs pour produire directement le tableau XRGB à partir du tampon mappé dans le chemin temps réel et conserver la capture RGB existante.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs pour raccorder ce chemin aux deux moteurs Vulkan, standard et OIT.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec un contrôle Vulkan standard et OIT des images, cycles et PCM et supprimer les sorties temporaires.

- [x] Éviter l’intermédiaire RGB en sortie OpenGL Dreamcast.
  - [x] Créer artifacts/dreamcast-arm7-ab/GlOutputBench.cs et GlOutputBench.csproj avec le choix OIT et construire la référence Release.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGl.cs et PvrGlesDraw.cs pour lire directement les pixels XRGB et conserver la capture RGB.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs pour raccorder OpenGL standard et OIT à la sortie directe.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les mesures A/B, et supprimer le banc, ses sorties et les journaux de délégation.

- [x] Restaurer le chemin OpenGL après la comparaison.
  - [x] Restaurer src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGl.cs et PvrGlesDraw.cs et retirer le seul raccordement OpenGL dans PvrDx11FrameOutput.cs et Dreamcast.Video.Output.cs, en préservant Vulkan.

- [x] Isoler le décalage initial du PCM sur Taxi 2.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la corrélation des captures ARM7 avant mixage et du PCM hôte pour séparer le décalage commun aux deux moteurs de la différence propre au mode ARM7.

- [x] Relever la première échéance AICA en cycles SH-4.
  - [x] Créer une instrumentation temporaire dans src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs et dans artifacts/flycast-upstream/core/hw/aica/aica.cpp aux premières échéances AICA, avec le cycle courant, l’intervalle et la gigue.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les premières échéances comparées. Supprimer les sondes et sorties temporaires après exploitation.

- [x] Comparer la libération du reset ARM7 et les échéances AICA qui l’entourent.
  - [x] Créer des sondes temporaires dans AicaInterface.cs et Aica.cs sous src/RetroMediaLab.Chips/Audio/Yamaha/AICA, et dans aica_if.cpp et aica.cpp sous artifacts/flycast-upstream/core/hw/aica.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les écritures ARMRST et les échéances comparées, puis retirer les sondes, les sorties temporaires et les journaux de délégation.

- [x] Localiser le premier écart du SH-4 dans les échéances AICA de Taxi 2.
  - [x] Ajouter temporairement dans src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs et artifacts/flycast-upstream/core/hw/aica/aica.cpp un relevé du cycle, du PC et du budget du SH-4 avant les 2 435 premiers callbacks AICA.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la première divergence observée et retirer les sondes, les sorties et les journaux.

- [x] Comparer les coûts des blocs x64 compilés avant le premier écart.
  - [x] Ajouter temporairement dans Sh4.X64Recompiler.cs et artifacts/flycast-upstream/core/rec-x64/rec_x64.cpp les coûts invités à la compilation autour de la boucle BIOS 0x8C0000E8.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les divergences de coût, puis retirer les sondes et leurs sorties.

- [x] Isoler l’effet du chaînage direct x64 sur le retard ARMRST.
  - [x] Créer artifacts/dreamcast-arm7-ab/chain-phase-base et chain-phase-test avec PostHollyBench.csproj. Modifier temporairement Sh4.X64Recompiler.cs pour omettre EmitStaticBlockChain dans le candidat, puis restaurer le fichier.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison des cycles, trames et indices PCM. Supprimer les sorties temporaires et les journaux de délégation.

- [x] Vérifier le chemin rapide des échéances x64.
  - [x] Modifier temporairement Sh4.X64Recompiler.cs pour forcer le passage par UpdateSystemInterrupts et Aica.cs pour relever le budget à la 738e échéance, puis restaurer les deux fichiers.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les budgets et empreintes PCM du candidat et supprimer ses sorties.

- [x] Comparer le budget à l’entrée de la boucle BIOS.
  - [x] Ajouter temporairement dans Sh4.X64Recompiler.cs et artifacts/flycast-upstream/core/rec-x64/rec_x64.cpp une sonde pour les huit premières entrées des blocs 0x8C0000E0 et 0x8C0000E8.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le compteur exécuté avant le débit des blocs. Restaurer les sources et retirer les sorties des sondes.

- [x] Comparer les reprises de la boucle BIOS près du premier écart.
  - [x] Ajouter temporairement à Sh4.X64Recompiler.cs et artifacts/flycast-upstream/core/rec-x64/rec_x64.cpp une sonde des entrées du bloc 0x8C0000E8 entre les cycles 3 345 000 et 3 347 100.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la première différence et retirer les sondes et sorties temporaires.

- [x] Comparer les blocs à la transition du premier écart SH-4.
  - [x] Modifier temporairement Sh4.X64Recompiler.cs et artifacts/flycast-upstream/core/rec-x64/rec_x64.cpp pour relever tous les PC et compteurs entre les cycles 3 342 000 et 3 347 100.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la première différence puis supprimer les sondes et les sorties.

- [x] Aligner le cadencement VBlank du banc de référence.
  - [x] Modifier temporairement artifacts/flycast-upstream/shell/libretro/option.cpp pour démarrer avec VblankPacing actif dans le banc Flycast puis restaurer le fichier.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison PCM sans réalignement et retirer les sorties des sondes.

- [x] Isoler le rôle du cadencement VBlank dans SegaEmu.
  - [x] Modifier temporairement ManagedCore.Dreamcast.cs et AicaInterface.cs pour comparer les cycles des écritures ARMRST avec VblankPacing actif et inactif.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les cycles mesurés puis retirer les sondes et sorties temporaires.

- [ ] Appliquer les pistes Dreamcast ajoutées après le diagnostic de phase SH-4.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs pour ne lire FD que pour un opcode FPU. Créer deux sorties du banc Taxi 2 et consigner les mesures dans docs/emulation/dreamcast-fps.md, puis supprimer ces sorties.
  - [x] Modifier temporairement Sh4.OpcodeTable.cs, Sh4.OpcodeTable.Contracts.cs, Sh4.Interpreter.Execution.cs, Sh4.Cycles.cs et Sh4.Cycles.Contracts.cs sous src/RetroMediaLab.Chips/CPU/Hitachi/SH4 pour comparer une table d’indices 16 bits et des entrées d’exécution compactes. Mesurer Taxi 2 et consigner les résultats dans docs/emulation/dreamcast-fps.md avant de retirer les sorties d’essai.
  - [ ] Modifier Sh4.Interpreter.Execution.cs et Sh4.OpcodeTable.cs sous src/RetroMediaLab.Chips/CPU/Hitachi/SH4 selon les mesures des accès au contexte, des handlers et du dispatch compact, avec le même traitement des exceptions.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour adresser le PC, les cycles et les échéances via R15. Comparer les deux builds Release et supprimer les sorties après consignation dans docs/emulation/dreamcast-fps.md.
  - [ ] Modifier Sh4.X64Recompiler.cs sous le même dossier pour les gains vérifiés des accès mémoire, du contexte et des sauvegardes XMM. Inscrire les fichiers partiels à créer par famille avant découpage.
  - [x] Déplacer src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11FrameOutput.cs vers src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrFrameOutput.cs et renommer le type commun.
  - [x] Modifier Dreamcast.Video.Output.cs, ManagedCore.Dreamcast.cs, MachineFactory.cs et OptionConstants.cs dans SegaEmu pour utiliser le nouveau type ou espace de noms. Compiler SegaEmu en Release.
  - [ ] Modifier Dreamcast.Video.Output.cs dans SegaEmu si la conversion vectorisée ou la réutilisation des buffers apporte un gain sans écraser une trame publiée.
  - [ ] Modifier AicaSoundGenerator.cs et Aica.cs sous src/RetroMediaLab.Chips/Audio/Yamaha/AICA après comparaison des canaux actifs, dispatch, enveloppes, mixage, interruptions et MIDI. Inscrire les chemins Channel, Envelope, LFO, ADPCM, Mixer, Tables et VmuBeeper avant découpage et vérifier le PCM.
  - [x] Renommer ManagedCore.Dreamcast.cs en ManagedCore.Dreamcast.Lifecycle.cs sous src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services. Conserver la séquence de démarrage, de reset et de disposition.
  - [x] Créer dans ce dossier ManagedCore.Dreamcast.Configuration.cs, ManagedCore.Dreamcast.Input.cs, ManagedCore.Dreamcast.Network.cs, ManagedCore.Dreamcast.Audio.cs et ManagedCore.Dreamcast.Video.cs avec les membres actuels déplacés.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le contrôle PCM, vidéo et cycles du découpage, puis supprimer les sorties de banc et les journaux.

- [x] Vérifier le raccordement de PvrFrameOutput.
  - [x] Créer sous artifacts/dreamcast-arm7-ab FrameOutputSmoke.cs et FrameOutputSmoke.csproj pour lancer Taxi 2 avec les six choix PowerVR2 puis supprimer le banc et ses sorties.

- [x] Remplacer la liste MIDI AICA par une file FIFO.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs et AicaSoundGenerator.cs pour utiliser Queue<byte>, Enqueue et Dequeue en conservant les conditions de lecture et le format de sauvegarde.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le contrôle de compilation et supprimer les journaux de délégation.

- [x] Découper le générateur AICA en fichiers partiels.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.cs pour rendre la classe partielle et conserver le cycle de vie et les sauvegardes.
  - [x] Créer sous src/RetroMediaLab.Chips/Audio/Yamaha/AICA les fichiers AicaSoundGenerator.Channel.cs, AicaSoundGenerator.Envelope.cs, AicaSoundGenerator.Lfo.cs, AicaSoundGenerator.Adpcm.cs, AicaSoundGenerator.Mixer.cs, AicaSoundGenerator.Tables.cs et AicaSoundGenerator.VmuBeeper.cs par déplacement des membres existants.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la vérification PCM et supprimer les sorties et journaux temporaires du banc.

- [x] Comparer la conversion RGB OpenGL par SSSE3.
  - [x] Créer artifacts/dreamcast-arm7-ab/GlSimdBench.cs et GlSimdBench.csproj pour comparer les sorties OpenGL A/B.
  - [x] Modifier Dreamcast.Video.Output.cs sous src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast pour convertir quatre pixels par lecture SSSE3 et conserver la fin scalaire.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison et supprimer les sorties temporaires.

- [x] Restaurer la conversion RGB scalaire après le comparatif.
  - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs depuis la référence du banc, puis supprimer la copie.

- [x] Simplifier la sélection du niveau d’interruption ARM7.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs pour chercher le premier bit parmi les 11 sources de niveau, transmettre le masque pending complet et conserver la valeur zéro sans source reconnue.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le contrôle des masques et du PCM puis supprimer les sorties et journaux.

- [x] Éviter les écritures de mixage des canaux AICA inactifs.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs pour retourner lorsque Step(out ...) indique un canal inactif.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec le PCM et les mesures avant/après de Taxi 2 puis retirer les sorties temporaires.

- [x] Évaluer les pistes supplémentaires AICA, SH-4 et rendu Dreamcast.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs pour comparer le parcours des canaux actifs dans leur ordre d’origine et reconstruire leur masque au chargement. Reporter le comparatif PCM, vidéo, cycles et FPS dans docs/emulation/dreamcast-fps.md, puis supprimer les sorties temporaires.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs et AicaSoundGenerator.cs pour comparer les décodeurs spécialisés PCM16, PCM8, ADPCM, ADPCM Stream et bruit. Reporter les mesures dans docs/emulation/dreamcast-fps.md et supprimer les sorties temporaires.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs pour comparer les deux traces de bouclage. Comparer les sorties en Debug dans docs/emulation/dreamcast-fps.md et supprimer les sorties temporaires.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs pour comparer la réutilisation des coefficients du filtre à FEG et Q identiques. Reporter les mesures et le contrôle PCM dans docs/emulation/dreamcast-fps.md, puis supprimer les sorties temporaires.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison Flycast des sauvegardes XMM par appel et des sauvegardes ABI de la boucle commune.
  - [x] Modifier temporairement src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Configuration.cs pour éprouver le rendu multithread existant avec le cadencement VBlank et la synchronisation audio et vidéo. Reporter les comparaisons dans docs/emulation/dreamcast-fps.md et supprimer les sorties temporaires.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs et créer dans le même dossier Sh4.X64Recompiler.MainLoop.cs, Sh4.X64Recompiler.Memory.cs, Sh4.X64Recompiler.Integer.cs, Sh4.X64Recompiler.FloatingPoint.cs, Sh4.X64Recompiler.BlockChecks.cs, Sh4.X64Recompiler.Registers.cs et Sh4.X64Recompiler.Exceptions.cs en déplaçant les membres existants par famille.

- [ ] Vérifier Space Channel 5 sur une séquence jouée.
  - [x] Créer dans artifacts/dreamcast-arm7-ab un banc temporaire Space Channel 5 avec entrées manette et captures audio/vidéo horodatées pour vérifier le mixage AICA, les lectures GD-ROM et la synchro en jeu.
  - [x] Modifier artifacts/dreamcast-arm7-ab/SpaceChannelBench.cs pour enregistrer les entrées et les captures autour de la séquence rythmique, créer une sauvegarde à l’appel 12 840 et permettre la reprise de cette séquence, puis comparer les sorties PCM et vidéo entre interpréteur et dynarec.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les mesures et la scène testée, puis supprimer le banc temporaire et ses sorties.

- [x] Aligner le rendu multithread sur le contrat de cadencement de SegaEmu.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Configuration.cs pour coordonner le worker SH-4, le VBlank et la publication vidéo. Ajouter dans src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRenderer.cs et PvrRuntime.cs un réveil de la file indépendant des messages de présentation et un traitement de la file borné par la fin du producteur. Conserver les barrières VRAM de Flycast. Éviter une attente GPU systématique au VBlank et empêcher le SH-4 de commencer un budget sans appel RunFrame.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs pour arrêter le mode borné sans injecter de signal d’arrêt de la boucle continue. Vérifier le démarrage à froid et les reprises.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRenderer.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs pour injecter une erreur sur un message Render et une erreur côté producteur. Modifier artifacts/dreamcast-arm7-ab/SpaceChannelBench.cs pour vérifier la remontée de l’erreur et la disparition du producteur. Restaurer les sondes après mesure.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs pour préserver les deux erreurs si le producteur et le consommateur échouent dans le même appel et laisser la machine en état Error.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison PCM, cycles et images par appel sous Space Channel 5 pour Direct3D 11, OpenGL et Vulkan, chacun avec et sans OIT. Enregistrer les captures dans artifacts/dreamcast-arm7-ab et supprimer les sorties de compilation temporaires.
- [x] Intégrer le rendu multithread dans le réglage vidéo Dreamcast de RML.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/OptionConstants.cs et Services/ManagedCore.Dreamcast.Configuration.cs pour déclarer et appliquer le réglage Video indépendant du backend et de l’OIT, désactivé par défaut, en réutilisant le libellé traduit existant.
  - [x] Modifier artifacts/dreamcast-arm7-ab/SpaceChannelBench.cs pour vérifier la déclaration et consommer la même option que RML, puis modifier docs/emulation/dreamcast-fps.md avec les résultats.
- [x] Corriger la divergence intermittente Direct3D 11 multithread.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs pour relever les redimensionnements, le clip et l’état d’effacement avant la divergence. Reporter la cause dans docs/emulation/dreamcast-fps.md et retirer la sonde.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRenderer.cs pour décaler le signal RenderEnd après Render lors du diagnostic, puis restaurer le fichier et comparer les empreintes.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs pour publier la table des verrous VRAM après son initialisation complète. Compiler et comparer les reprises Direct3D 11.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs pour lire la texture couleur directement à taille et format identiques, puis comparer les passes et restaurer le fichier.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs pour comparer les empreintes de vertex, indices et matrices transmis au GPU par trame, puis retirer la sonde.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs et PvrDx11Texture.cs pour comparer les paramètres des shaders et le contenu envoyé aux textures avant la première divergence, puis restaurer les fichiers.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs et PvrTextureCache.cs pour initialiser les pixels hors de la zone convertie avant la mise à disposition de la texture planaire. Vérifier les empreintes image et PCM sur la séquence reproductrice.
  - [x] Modifier artifacts/dreamcast-arm7-ab/SpaceChannelBench.cs pour comparer chaque trame autour du premier écart à l’appel 13 478. Modifier la source du rendu ou du transfert identifiée par la comparaison, valider en passages alternés puis retirer les sondes.

- [ ] Localiser le premier écart PCM entre moteurs SH-4 dans Space Channel 5.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaMemory.cs et Aica.cs pour comparer les écritures AICA et les échéances d’échantillonnage autour de l’appel 12 866. Reporter les résultats et retirer les sondes.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs, AicaArmMemory.cs et AicaInterface.cs pour relever les transitions KeyOn/KeyOff, leur source et leur cycle autour de l’appel 12 866. Consigner le premier changement d’état et retirer les sondes.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Controllers/NEC/Holly/Holly.Area0.cs et src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaArmMemory.Contracts.cs pour identifier la commande qui précède les KeyOn des canaux 50 et 51. Reporter son adresse, son contenu et son cycle dans docs/emulation/dreamcast-fps.md, puis retirer les sondes.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Controllers/NEC/Holly/Holly.Area0.cs pour comparer le contenu actif de la file 0x012200 au signal 0x012400, puis retirer la sonde.
  - [x] Modifier temporairement artifacts/dreamcast-arm7-ab/SpaceChannelBench.cs pour comparer le PC et les cycles au chargement de l’état et à chaque appel précédant le premier paquet, puis restaurer le banc.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interrupts.cs pour relever le vecteur et SPC au premier VBlank après reprise, comparer les chemins SH-4 à Flycast et reporter les écarts avant de retirer les sondes.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs et Sh4.X64Recompiler.cs pour comparer les PC, coûts et changements du masque d’interruption jusqu’à 9 856 cycles après le chargement. Reporter la première divergence et retirer les sondes.

- [ ] Comparer chaque moteur SH-4 à son homologue Flycast sur Space Channel 5.
  - [x] Modifier temporairement artifacts/dreamcast-arm7-ab/FlycastProbe.cs pour vérifier le chargement du savestate commun dans Flycast.
  - [x] Modifier temporairement artifacts/flycast-upstream/core/hw/sh4/sh4_interrupts.cpp et shell/libretro/option.cpp pour relever le premier SPC et son cycle dans chaque moteur Flycast avec le même cadencement VBlank. Raccorder le chargement et la sélection moteur dans artifacts/dreamcast-arm7-ab/FlycastProbe.cs, puis restaurer les sources.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison de la première interruption par moteur.
  - [x] Modifier temporairement artifacts/dreamcast-arm7-ab/FlycastProbe.cs pour capturer le PCM sur 260 appels dans chaque moteur Flycast depuis le savestate commun, puis restaurer le banc.
  - [x] Modifier temporairement artifacts/dreamcast-arm7-ab/FlycastProbe.cs pour comparer la sortie PCM après reprise du savestate natif Flycast et du savestate commun. Reporter le diagnostic dans docs/emulation/dreamcast-fps.md et restaurer le banc.

  - [ ] Modifier temporairement artifacts/dreamcast-arm7-ab/FlycastProbe.cs pour charger le même savestate après un démarrage contrôlé et relever les cycles VBlank et les positions PCM, puis comparer ces fenêtres à SegaEmu pour chaque moteur.
  - [ ] Modifier temporairement les sondes du banc SegaEmu et du cœur Flycast pour comparer les écritures AICA et les premiers échantillons divergents autour des appels SegaEmu 12 879 et 12 994. Reporter la cause dans docs/emulation/dreamcast-fps.md, puis retirer les sondes.
  - [ ] Modifier temporairement artifacts/flycast-upstream/core/build.h et shell/libretro/option.cpp pour capturer le PCM de Flycast avec ARM7 et SH-4 interprétés. Comparer à la capture SegaEmu équivalente dans docs/emulation/dreamcast-fps.md, puis restaurer les sources.

- [ ] Reprendre la revue générale Dreamcast avant de poursuivre les écarts PCM de faible amplitude.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison entre le retour de Render() dans SegaEmu et celui de render() dans Flycast, en relevant les attentes conservées par RunFrame() après le VBlank.
  - [ ] Modifier docs/tasks/emulation/segaemu.md avec le chemin des corrections structurelles confirmées par la revue du raccordement de la machine et des puces.
  - [x] Modifier temporairement artifacts/dreamcast-arm7-ab/SpaceChannelBench.cs pour mesurer le temps avant et après le callback précédant la capture, puis restaurer le banc et consigner les résultats dans docs/emulation/dreamcast-fps.md.
  - [x] Modifier temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs et src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrFrameOutput.cs pour chronométrer la reconstruction, la fence, la conversion et la présentation séparément. Restaurer les sondes après mesure.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs pour réutiliser les ressources de lecture à paramètres identiques si la mesure confirme leur coût. Vérifier Vulkan et Vulkan OIT, en synchrone et multithread, sur le même savestate.

  - [ ] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs et PvrFrameOutput.cs si le transfert direct depuis la texture finale permet de supprimer le redessin et la présentation cachée en préservant le cycle de vie de la swapchain.
  - [ ] Modifier ces mêmes fichiers si une lecture Vulkan à plusieurs buffers préserve la séquence et la synchronisation des images publiées. Mesurer et vérifier les deux modes OIT.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec le profil des chemins PvrGlesDraw.cs et Direct3D11/PvrDx11Renderer.cs et inscrire les modifications confirmées pour chaque backend.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs pour garder une session de capture avec son pool de commandes privé, sa fence et ses ressources de dessin. Libérer avant le pool de descripteurs et le device.

  - [x] Modifier PvrVulkanDrawer.cs, PvrVulkanOitDrawer.cs, leurs fichiers Contracts.cs et PvrVulkanTexture.cs sous src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan pour autoriser la lecture des cibles écran sans leur allouer chacune un tampon CPU. Modifier PvrVulkanContext.cs pour tester la copie directe à taille identique et sans rotation. Comparer les pixels au chemin de référence. Essai A/B terminé, copie directe retirée après mesure.

- [ ] Séparer la présentation GPU et la capture CPU dans RML.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les contrats et propriétaires actuels dans src/RetroMediaLab.Emulation/Contracts/VideoFrame.cs, src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs et les surfaces VeldridVideoSurface.cs, OpenGlVideoSurface.cs et WpfVideoSurface.cs. Identifier les points de transfert, le partage possible par API et les usages qui nécessitent les pixels CPU.
  - [ ] Modifier docs/tasks/emulation/segaemu.md avec les fichiers à adapter pour acheminer une texture GPU avec sa durée de vie et sa synchronisation, puis pour conserver les chemins WPF et capture CPU. Couvrir Vulkan, Direct3D 11 et OpenGL.

  - [x] Modifier PvrVulkanContext.cs et PvrFrameOutput.cs sous src/RetroMediaLab.Chips/Video/NEC/PowerVr2 pour tester la suppression de la présentation cachée en mode capture, en conservant la cible finale et les ressources attendues par les renderers. Comparer les sorties aux captures de référence.

  - [ ] Modifier src/RetroMediaLab.Emulation/Contracts/VideoFrame.cs et src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs pour transporter une ressource GPU avec durée de vie et conserver une sortie CPU pour les consommateurs existants.
  - [ ] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs, PvrFrameOutput.cs, Dreamcast.Video.Output.cs et VeldridVideoSurface.cs pour valider une texture partagée entre les deux périphériques D3D11. Vérifier la libération lors du remplacement et le chemin CPU de capture.
  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/D3D11ShareProbe.cs et D3D11ShareProbe.csproj pour ouvrir une texture partagée entre deux périphériques et vérifier l’alternance des clés et les pixels. Supprimer le banc temporaire après mesure.

  - [ ] Modifier src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs, src/RetroMediaLab.Emulation.Sega/Common/Services/Machine.cs et src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs pour négocier la disponibilité GPU avant RunFrame et rendre les textures des images remplacées ou invalidées. Conserver le chemin de pixels CPU quand la surface ou les traitements en ont besoin.
  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/VeldridImportProbe.cs et VeldridImportProbe.csproj pour ouvrir une texture partagée sur le périphérique Veldrid, la copier avec une commande Veldrid, puis vérifier les pixels et la libération. Reporter le résultat et retirer le banc.

  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs et src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrFrameOutput.cs pour produire une image D3D11 partageable avec une consommation synchrone. Garder la cible CPU existante pour le repli et libérer la cible partagée à la fermeture.

  - [x] Modifier src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs, src/RetroMediaLab.Emulation.Sega/Common/Services/Machine.cs, Dreamcast.Video.Output.cs, ManagedCore.cs et ManagedCore.Dreamcast.Video.cs pour négocier une consommation D3D11 synchrone avant la capture. Garder la capture CPU en cas de refus et vérifier la compilation Release.

  - [x] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs et src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs pour importer la texture D3D11 et la copier sur le GPU, lire les pixels seulement sur demande de capture et laisser les traitements CPU sur leur chemin existant.

  - [ ] Modifier docs/emulation/dreamcast-fps.md avec la validation RML du chemin D3D11 partageable, de la capture à la demande et du basculement CPU. Enregistrer les captures de contrôle sous artifacts.

  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/HostD3D11Probe.cs et HostD3D11Probe.csproj pour afficher une texture SegaEmu dans une fenêtre Veldrid RML, vérifier les pixels avec le chemin CPU, capturer une image PNG et fermer la fenêtre.

  - [x] Modifier src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs pour détacher la sortie GPU de l’ancienne machine, ignorer ses callbacks tardifs et enregistrer la sortie auprès de la nouvelle machine.

  - [x] Modifier src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs et src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs pour transférer la dernière image GPU vers la nouvelle surface lors du changement de moteur, même en pause.

  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/PresenterProbe.cs et PresenterProbe.csproj pour faire tourner la machine SegaEmu dans le présentateur RML, basculer de D3D11 vers WPF en pause et comparer les captures. Retirer le banc après exécution.

  - [x] Modifier PvrGlesDraw.cs et PvrFrameOutput.cs sous src/RetroMediaLab.Chips/Video/NEC/PowerVr2 ainsi que Dreamcast.Video.Output.cs pour lire directement les pixels BGRA du chemin OpenGL bureau et conserver le repli RGB en GLES. Comparer les images, le PCM et les cycles OpenGL et OpenGL OIT.

  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/wgl-share-probe.py pour tester les formats sélectionnés par les deux fenêtres, partager une texture et remplacer le consommateur. Reporter et supprimer le script.

  - [x] Modifier Dreamcast.Windows.Video.Surface.cs et OpenGlVideoSurface.cs pour établir le groupe WGL avec le même format de pixels et recréer le consommateur en conservant le producteur. Vérifier OpenGL et OpenGL OIT avec la vraie texture SegaEmu.

  - [x] Modifier PvrGlesDraw.cs, PvrGl.cs et PvrFrameOutput.cs pour exposer la texture OpenGL au consommateur synchrone avec une fence, tout en réutilisant le dessin et la capture RGB existants.

  - [x] Modifier IEmulationVideo.cs, Machine.cs, Dreamcast.Windows.Video.Surface.cs, Dreamcast.Video.Output.cs et ManagedCore.Dreamcast.Video.cs pour acheminer la texture et la fence OpenGL avec le contexte WGL et conserver le repli CPU si le consommateur refuse.

  - [x] Modifier OpenGlVideoSurface.cs et MachineVideoPresenter.cs sous src/RetroMediaLab.App pour rejoindre le groupe WGL dans un contexte dédié, copier et afficher la texture sur le GPU, lire les pixels seulement à la demande et restaurer le contexte SegaEmu.

  - [x] Valider la présentation OpenGL native dans une fenêtre RML.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/HostGlProbe.cs et HostGlProbe.csproj pour afficher une texture SegaEmu dans la surface RML, vérifier les pixels avec la capture de repli et enregistrer les PNG pour OpenGL et OpenGL OIT.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats de la comparaison des pixels et les liens vers les captures.
    - [ ] Supprimer artifacts/dreamcast-arm7-ab/HostGlProbe.cs, HostGlProbe.csproj et les sorties de compilation du banc.
    - [x] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/OpenGlVideoSurface.cs pour définir le filtre de la texture avant sa première copie et refaire le contrôle sur les deux modes.

  - [x] Vérifier les changements de surface avec le présentateur RML.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/presenter-gl/PresenterGlProbe.cs et PresenterGlProbe.csproj pour vérifier le dernier framebuffer OpenGL en pause, son transfert vers WPF et la reprise OpenGL dans les deux modes.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats et les captures.
    - [x] Supprimer les sources et sorties temporaires du banc sous artifacts/dreamcast-arm7-ab/presenter-gl.

  - [x] Mesurer la présentation OpenGL native.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/gl-throughput/Probe.cs et Probe.csproj pour comparer le débit de la surface OpenGL RML avec lecture CPU et partage GPU en Release.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les débits, les contrôles de fidélité et l'emplacement des captures.
    - [x] Supprimer les sources, les sessions et les sorties de compilation du banc sous artifacts/dreamcast-arm7-ab/gl-throughput.

  - [x] Vérifier le format de la texture externe Vulkan avant le raccordement.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/Probe.cs et Probe.csproj pour interroger Vulkan sur l'import et l'export des formats RGBA8 et BGRA8, avec transfert et échantillonnage, et sur les sémaphores Win32.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les capacités observées et les conditions du partage entre périphériques.
    - [x] Supprimer les sources et sorties compilées du banc sous artifacts/dreamcast-arm7-ab/vulkan-external.

  - [x] Vérifier un transfert Vulkan entre deux périphériques réels.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/TransferProbe.cs et TransferProbe.csproj pour exporter une image depuis un périphérique Vulkan, importer sa mémoire dans Veldrid, synchroniser deux images successives et contrôler les pixels.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats du transfert et de la vérification des pixels.
    - [x] Supprimer les sources et sorties temporaires du banc TransferProbe.

  - [x] Raccorder la présentation Vulkan native en conservant la capture CPU.
    - [x] Créer src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanSharedFrame.cs pour contrôler la compatibilité, posséder la cible exportable et les sémaphores, et libérer les handles Windows à la fermeture.
    - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs et src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrFrameOutput.cs pour exporter l’image finale et ne la réutiliser qu’après sa restitution.
    - [x] Modifier src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs, src/RetroMediaLab.Emulation.Sega/Common/Services/Machine.cs, Dreamcast.Video.Output.cs et ManagedCore.Dreamcast.Video.cs pour négocier la présentation Vulkan et déclencher la capture CPU en cas de refus.
    - [x] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs et src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs pour importer la texture sur le périphérique Veldrid et ne lire les pixels que pour les captures ou le changement de surface.

  - [x] Vérifier le repli Vulkan dans SegaEmu.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/RejectProbe.cs et RejectProbe.csproj pour refuser les offres successives et comparer les sorties CPU à la référence Vulkan et Vulkan OIT.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats du repli.
    - [x] Supprimer les sources, sorties compilées et sessions du banc RejectProbe.
    - [x] Modifier src/RetroMediaLab.App/RetroMediaLab.App.csproj et créer src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VulkanSharedVideoFrame.cs pour importer la mémoire et gérer les commandes de transfert de propriété.

  - [x] Vérifier la présentation Vulkan native de SegaEmu dans RML.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/SurfaceProbe.cs et SurfaceProbe.csproj pour comparer les pixels de Vulkan et Vulkan OIT et vérifier la reprise après un refus, la capture à la demande.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats et les captures de contrôle.
    - [x] Supprimer les sources, sessions et sorties compilées du banc SurfaceProbe.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/PresenterProbe.cs et PresenterProbe.csproj pour vérifier les pixels transférés de Vulkan vers WPF en pause, puis la reprise en Vulkan, avec et sans OIT.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec le contrôle du basculement et les liens vers les captures.
    - [x] Supprimer les sources, sessions et sorties compilées du banc PresenterProbe.

  - [x] Mesurer la présentation Vulkan native.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/ThroughputProbe.cs et ThroughputProbe.csproj pour comparer le débit Vulkan et Vulkan OIT sur la surface RML, avec lecture CPU et partage GPU.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les FPS, le PCM, les cycles et les captures finales de chaque mode.
    - [x] Supprimer les sources, sessions et sorties compilées du banc ThroughputProbe.

  - [x] Sécuriser la recréation de la cible Vulkan.
    - [x] Modifier PvrVulkanSharedFrame.cs, PvrVulkanContext.cs, PvrFrameOutput.cs, IEmulationVideo.cs, Dreamcast.Video.Output.cs et VulkanSharedVideoFrame.cs pour identifier chaque allocation par une valeur distincte et réimporter la cible après recréation, même en cas de réutilisation des handles Windows.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/RestartProbe.cs et RestartProbe.csproj pour redémarrer SegaEmu en gardant la surface Vulkan et vérifier que la nouvelle allocation est importée et affichée.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats de la recréation.
    - [x] Supprimer les sources, sessions et sorties compilées du banc RestartProbe.

  - [x] Sécuriser l’acquisition et la restitution Vulkan.
    - [x] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VulkanSharedVideoFrame.cs et VeldridVideoSurface.cs pour soumettre l’acquisition, la copie GPU et la restitution ensemble. Garder la restitution même si la présentation de la swapchain échoue.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/AtomicProbe.cs et AtomicProbe.csproj pour contrôler la présentation Vulkan et Vulkan OIT et comparer l’image 24 aux captures CPU existantes.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les empreintes des captures après changement.
    - [x] Supprimer les sources, sessions et sorties compilées du banc AtomicProbe.

  - [x] Reprendre les mesures Vulkan après la soumission groupée.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-external/GroupedBench.cs et GroupedBench.csproj pour comparer le débit CPU et GPU sur 360 images dans la surface RML.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats, cycles, PCM et captures de contrôle.
    - [x] Supprimer les sources, sessions et sorties de compilation du banc GroupedBench.

  - [x] Mesurer la présentation Direct3D 11 native.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/d3d11-throughput/Probe.cs et Probe.csproj pour comparer le débit CPU et GPU sur 360 images dans la surface RML, avec et sans OIT.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les FPS, cycles, PCM et captures de contrôle.
    - [x] Supprimer les sources, sessions et sorties de compilation du banc Direct3D 11.

- [x] Corriger la publication et la présentation des VMU Dreamcast.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Input.cs et les réglages associés pour permettre deux VMU sur une manette.
  - [x] Modifier src/RetroMediaLab.App/Presenters/Emulation/Machine/PeripheralScreenOverlay.cs pour afficher tous les écrans configurés, dans le coin de leur port.
  - [x] Modifier les contrats vidéo, SegaEmu et MachineVideoPresenter.cs pour transmettre les changements LCD indépendamment des images principales, après avoir retracé PublishDreamcastPeripheralScreen jusqu’à PeripheralScreens.
  - [x] Modifier Dreamcast.Maple.Vmu.cs pour aligner la lecture et l’initialisation LCD sur le comportement vérifié dans Flycast.
  - [x] Modifier MachineVideoPresenter.cs pour journaliser les échecs de présentation GPU et corriger les consommateurs éventuels de métadonnées sans pixels après vérification.

  - [x] Vérifier deux écrans VMU sur le même port.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vmu/Probe.cs et Probe.csproj pour vérifier les deux VMU, leurs pixels initiaux et la notification LCD sans publication vidéo principale.
    - [x] Supprimer les sources, sessions et sorties de compilation du banc VMU.

- [ ] Augmenter le débit Vulkan de SegaEmu après les corrections VMU.
  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-performance/reference avec les sources de fd19ea87c et bench/Probe.cs et Probe.csproj pour mesurer la référence et le code actuel sur la même surface RML.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les coûts RunFrame et surface, les FPS et les contrôles de fidélité.
  - [x] Supprimer les sources, sessions et sorties de compilation du banc Vulkan.
  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-performance/Profile.cs et Profile.csproj pour attribuer le temps RunFrame au SH-4, au rendu PowerVR2, aux attentes GPU et à la capture.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les coûts mesurés et les résultats comparatifs.
  - [x] Supprimer les sources, sessions et sorties de compilation du profilage Vulkan.

- [ ] Corriger les pertes de débit du dynarec sur les scènes de référence. Atteindre au minimum 200 FPS en Debug ou DebugOptimized et dépasser nettement ce minimum en Release, en préservant la fidélité.
  - [x] Créer temporairement artifacts/dreamcast-arm7-ab/native-comparison/Probe.cs et Probe.csproj pour comparer le débit OpenGL de SegaEmu et Flycast natif libretro à durée audio équivalente.
  - [x] Modifier docs/emulation/dreamcast-fps.md avec les débits, les captures et les différences observées.
  - [x] Supprimer les sources et sorties compilées du premier banc native-comparison.
  - [ ] Créer temporairement un banc sous artifacts/dreamcast-arm7-ab/native-comparison qui relève les cycles Flycast et compare les moteurs au même point émulé.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les surcoûts C# attribués, les cycles, le PCM et la fidélité des images.

  - [x] Attribuer le coût avant publication aux threads de SegaEmu.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vulkan-thread-profile/ avec les sorties du banc SpaceChannelBench et les traces du rendu synchrone et multithread.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les piles significatives et la portée de la mesure.
    - [x] Supprimer les sessions et sorties de compilation du profilage, en gardant les relevés.

  - [x] Relever les cycles SH-4 de Flycast natif.
    - [x] Modifier temporairement artifacts/flycast-upstream/shell/libretro/libretro.cpp pour exporter sh4_sched_now64 dans une DLL de mesure, puis restaurer le fichier et la DLL préexistante.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/native-comparison/CycleProbe.cs et CycleProbe.csproj pour mesurer les cycles, le débit et les empreintes des deux moteurs.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les écarts de cadence émulation et les mesures comparables.
    - [x] Supprimer les sources, sessions et binaires temporaires du banc CycleProbe.

  - [x] Réduire les accès au contexte SH-4 dans les blocs x64.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/context-addressing/reference avec le banc SpaceChannelBench compilé avant changement.
    - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.XbyakBaseCompiler.cs pour émettre les accès aux registres SHIL non alloués avec le déplacement depuis R15.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/context-addressing/candidate avec le banc recompilé et comparer les images, le PCM, les cycles et le débit à la référence.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats A/B puis supprimer les deux dossiers compilés et les sessions temporaires.
    - [x] Restaurer src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.XbyakBaseCompiler.cs après l’essai si le débit moyen ne progresse pas.

  - [x] Réutiliser le thread producteur du rendu multithread entre les trames.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vblank-worker/reference avec le banc SpaceChannelBench compilé avant changement.
    - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs pour exécuter chaque budget VBlank sur le même thread producteur et attendre sa fermeture avant de libérer la machine.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/vblank-worker/candidate et comparer les cycles, images, PCM, fermeture et débit sur Vulkan multithread.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les résultats A/B et supprimer les binaires et sessions du banc.
    - [x] Restaurer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs, le résultat ne démontrant pas de gain.

  - [ ] Isoler les attentes et le travail avant publication.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les temps par thread de Dequeue, RenderEnd, WaitForFences et QueuePresent à partir de la trace Vulkan existante.
    - [x] Créer temporairement artifacts/dreamcast-arm7-ab/native-comparison/ExecutionProbe.cs et ExecutionProbe.csproj pour publier le PID et la plage exécutable SH-4 une fois au démarrage du banc.
    - [ ] Créer les relevés AMD uProf dans artifacts/dreamcast-arm7-ab/native-comparison/uprof et attribuer les échantillons au code SH-4 généré, aux callbacks C#, à AICA et à PowerVR2.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec la comparaison aux chemins dynarec de nullDC et les dépendances matérielles qui permettent ou empêchent de paralléliser les composants.
    - [ ] Supprimer les sources, sessions et binaires du banc ExecutionProbe après les mesures.

- [ ] Approfondir la conception du dynarec sur les blocs chauds.
  - [ ] Modifier artifacts/dreamcast-arm7-ab/native-comparison/ExecutionProbe.cs pour exporter les plages, PC invités et octets x64 du cache SH-4 après le profil.
  - [ ] Créer dans artifacts/dreamcast-arm7-ab/native-comparison/uprof les relevés des blocs chauds, les désassemblages SegaEmu et Flycast x64 et la comparaison du chaînage nullDC x86.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les coûts et les écarts par bloc, les limites de longueur, le chaînage, l’allocation hôte et les accès mémoire.
  - [ ] Modifier docs/tasks/emulation/segaemu.md avec les changements de génération justifiés par les blocs mesurés et les dépendances matérielles des composants.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec le résultat ReadyToRun et les contraintes de compatibilité NativeAOT.
- [x] Isoler la reprise à froid et préserver le tampon audio.
  - [x] Créer dans artifacts/dreamcast-arm7-ab les relevés séparés de reconstruction des blocs SH-4, de compilation des shaders et de reconstruction des textures.
  - [x] Modifier AicaAudioOutput.cs, Dreamcast.State.Serializer.cs et les fichiers de chargement Dreamcast pour restaurer le tampon PCM partiel en gardant la lecture des savestates existants.
  - [x] Créer les relevés de reprise PCM et de cadence de la surface Vulkan RML sur la scène tardive et une scène plus exigeante, en DebugOptimized et Release.
  - [x] Supprimer les sources, sorties de compilation et sessions temporaires du banc artifacts/dreamcast-arm7-ab/rml-surface-cadence après avoir inscrit les mesures dans docs/emulation/dreamcast-fps.md.

- [ ] Traiter les points de la revue de bc77cbc64.
  - [x] Modifier src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs pour borner les réponses PIO par la taille restante de leur tampon et initialiser la réponse de session sans disque.
  - [x] Évaluer le chaînage des deux destinations conditionnelles avec les contrôles de cycles, de MMU et d’invalidation existants.
    - [x] Modifier Sh4.X64Recompiler.cs pour émettre le candidat puis restaurer le code courant après la baisse mesurée sur Taxi 2.
    - [x] Créer dans artifacts/dreamcast-arm7-ab/sh4-two-way-chain les relevés des deux jeux et candidate.patch pour l’essai combiné.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les mesures et supprimer les binaires et sessions temporaires du banc.
  - [x] Évaluer les registres volatils dans les blocs SH-4 sans appel.
    - [x] Créer sous artifacts/dreamcast-arm7-ab/sh4-volatile-registers/baseline le binaire Release de référence du banc ExecutionProbe.
    - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64RegisterAllocator.cs pour étendre les pools de registres dans les blocs dont toutes les opérations sont émises sans appel, puis restaurer le code courant après les mesures.
    - [x] Créer sous artifacts/dreamcast-arm7-ab/sh4-volatile-registers les relevés alternés de cadence, PCM, images et cycles du banc ExecutionProbe.
    - [x] Modifier docs/emulation/dreamcast-fps.md avec les mesures et supprimer les binaires et sessions temporaires sous artifacts/dreamcast-arm7-ab/sh4-volatile-registers.
  - [x] Évaluer deux emplacements de transfert Vulkan.
    - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanContext.cs pour alterner deux images exportées et attendre leurs fences individuellement.
    - [x] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs pour conserver deux imports et réutiliser leurs ressources de copie.
    - [x] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VulkanSharedVideoFrame.cs et VeldridVideoSurface.cs pour attendre les copies brutes avant de libérer leur texture de destination.
    - [x] Créer sous artifacts/dreamcast-arm7-ab/vulkan-shared-ring les relevés de cadence, fermeture, recréation de la cible et fidélité sur la surface Vulkan.
    - [x] Restaurer les trois fichiers source après mesure, sauvegarder ring.patch et modifier docs/emulation/dreamcast-fps.md avec les résultats.
    - [x] Supprimer RingProbe.cs, RingProbe.csproj, les binaires et les sessions temporaires sous artifacts/dreamcast-arm7-ab/vulkan-shared-ring.
  - [ ] Modifier docs/emulation/dreamcast-fps.md avec les coûts observés dans src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs pour les verrous VRAM, les invalidations, les allocations, les transferts et la reprise après chargement.
  - [ ] Spécialiser les barrières Vulkan de la copie locale.
    - [ ] Modifier src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VulkanSharedVideoFrame.cs pour limiter les transitions de la texture locale aux étapes transfert et fragment, avec conservation du protocole de transfert de propriété externe.
    - [ ] Créer sous artifacts/dreamcast-catalogue les relevés de validation vidéo Vulkan et Vulkan OIT de la copie locale.
  - [ ] Modifier src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs pour réutiliser les tampons de réponse jusqu’à la fin effective du DMA.
  - [ ] Modifier src/RetroMediaLab.App/Presenters/Emulation/Machine/PeripheralScreenOverlay.cs pour réutiliser le Bitmap et le contrôle de chaque VMU, et le fichier qui définit PublishDreamcastPeripheralScreen pour ignorer les publications identiques.
  - [ ] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs pour évaluer les accès RAM spécialisés d’après les adresses établies par SHIL, avec protection et invalidation du code automodifiant.

- [ ] Mesurer les optimisations combinées du dynarec.
  - [ ] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs pour combiner la réutilisation des drapeaux et le chaînage conditionnel dans un candidat de mesure.
  - [ ] Créer sous artifacts/dreamcast-arm7-ab/sh4-combined les relevés alternés sur plusieurs jeux après chauffe, avec contrôle du PCM, des cycles et des images.
  - [ ] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs et Sh4.SsaRegisterAllocator.cs pour réduire les écritures intermédiaires démontrées redondantes.
  - [ ] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaOptimizer.cs pour traiter les redondances SHIL établies avant émission x64.
  - [ ] Créer sous artifacts/dreamcast-arm7-ab/rml-backend-cadence les comparatifs de scènes exigeantes sur la surface RML en Direct3D 11, OpenGL et Vulkan, avec et sans OIT, en DebugOptimized et Release.

- [x] Mesurer chaque jeu Dreamcast de G:\Retro.
  - [x] Créer les dix tableaux par jeu dans docs/emulation/dreamcast-fps-par-jeu.md à partir de la liste des disques dans G:\Retro.
  - [x] Créer dans le dossier temporaire rml-cadence-campaign les dix savestates jouables et définir les entrées par jeu dans Run-Cadence.ps1.
  - [x] Créer dans le dossier temporaire rml-cadence-campaign le lanceur Run-Cadence.ps1 pour exécuter chaque jeu en Debug, DebugOptimized et Release, en interpréteur et dynarec SH-4. Décliner Direct3D 11, OpenGL et Vulkan selon la présentation GPU native ou WPF, l’OIT activé ou désactivé et le rendu synchrone ou multithread. Utiliser une chauffe et une fenêtre de mesure identiques par jeu, sans limiteur de cadence. Poursuivre les essais après les plantages, blocages et incompatibilités.
  - [x] Modifier docs/emulation/dreamcast-fps-par-jeu.md après chaque passage. Garder la configuration fixe pendant la série de jeux et choisir le disque directement dans G:\Retro.
  - [x] Créer et actualiser docs/emulation/dreamcast-fps-par-jeu.md après chaque passage, avec un tableau par jeu, six colonnes build/moteur SH-4 et des lignes backend/OIT/présentation/multithread. Afficher Min / Moy / Max dans chaque cellule mesurée et signaler les anomalies graphiques ou audio, blocages, plantages et incompatibilités.
  - [x] Supprimer le lanceur Run-Cadence.ps1 et les sorties temporaires du banc sous rml-cadence-campaign après la vérification des tableaux.

- [x] Nettoyer les artefacts Dreamcast inutilisés.
  - [x] Supprimer les 27 dossiers de compilation devenus obsolètes sous artifacts/dreamcast-arm7-ab. Le répertoire et les autres dossiers historiques Dreamcast et Flycast étaient absents lors de la vérification finale.

- [x] Reprendre les mesures Dreamcast en PAL 50 Hz.
  - [x] Modifier le banc sous `%TEMP%/rml-cadence-campaign` pour vérifier la fréquence émulée de chaque scène avant de mesurer et créer les savestates jouables à 50 Hz qui manquent.
    - [x] Modifier `Program.cs` pour refuser une mesure PAL si la fréquence n’est pas à 50 Hz à la fin de la chauffe ou pendant la mesure.
    - [x] Modifier `Program.cs` pour configurer le mode PAL avant le démarrage des nouvelles scènes.
    - [x] Créer `crazy-taxi-arcade-pal.state` et copier la capture de course dans `artifacts/dreamcast-catalogue/screenshots/crazy-taxi/pal50-arcade.png`.
    - [x] Modifier `Program.cs` pour charger les savestates jouables existants, appliquer la configuration PAL via les registres vidéo et écrire une copie de contrôle à 50 Hz de Taxi 2 dans `%TEMP%/rml-cadence-campaign`.
    - [x] Modifier `Program.cs` pour sauvegarder des captures après la chauffe et à la fin de la mesure PAL, en dehors du chronométrage. Vérifier sur ces captures que Taxi 2 reste en course.
    - [x] Créer les copies PAL restantes dans `%TEMP%/rml-cadence-campaign` et copier les captures des scènes jouables dans `artifacts/dreamcast-catalogue/screenshots`.
    - [x] Modifier `Program.cs` et `Run-Cadence.ps1` dans `%TEMP%/rml-cadence-campaign` pour permettre une fenêtre identique sur toutes les configurations de Taxi 2, entièrement comprise dans la scène de conduite avant la fin du chrono.
  - [x] Modifier `docs/emulation/dreamcast-fps-par-jeu.md` à mesure que les nouveaux passages terminent. Conserver tous les relevés déjà inscrits à leur fréquence d’origine et compléter les cellules en attente avec des passages vérifiés à 50 Hz.
    - [x] Modifier `Run-Cadence.ps1` dans `%TEMP%/rml-cadence-campaign` pour sélectionner les copies PAL validées, contrôler la fréquence des mesures et conserver les résultats Vulkan WPF synchrones existants.
    - [x] Modifier `Run-Matrix.ps1` dans `%TEMP%/rml-cadence-campaign` pour enchaîner Release, DebugOptimized et Debug en PAL avec reprise des cellules restantes. Modifier `Run-Cadence.ps1` pour transmettre la main à ce script après le dernier lot Release en cours. Le passage à DebugOptimized a été exécuté.
    - [x] Modifier `Run-Cadence.ps1` pour isoler les DLL Veldrid dans les sorties PAL Release. Reprendre uniquement les dix cellules Direct3D 11 natives qui ont échoué sur `AdapterDescription.VendorId` et inscrire leurs mesures dans `docs/emulation/dreamcast-fps-par-jeu.md`.
    - [x] Modifier `docs/emulation/dreamcast-fps-par-jeu.md` et ajouter sous `artifacts/dreamcast-catalogue/screenshots` les relevés et captures de la matrice PAL.
  - [x] Modifier `docs/emulation/dreamcast-fps-anomalies.md` pour indiquer les jeux et configurations où la scène à 50 Hz ne peut pas être validée.
