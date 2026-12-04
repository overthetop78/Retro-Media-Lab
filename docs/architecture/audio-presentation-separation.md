# Séparation de la restitution audio

Périmètre : déplacer et mutualiser l'existant, sans changer les algorithmes,
les profils, les identifiants, les volumes ni les ressources sonores. Les sons
électroniques émulés restent dans Chips et les machines.

- [x] 1. Contrats indépendants des moteurs.
  - [x] Créer `src/RetroMediaLab.Audio.Contracts/RetroMediaLab.Audio.Contracts.csproj` et y déplacer les sept contrats PCM actuellement dans Emulation, sans changer leurs noms publics.
  - [x] Modifier `RetroMediaLab.Emulation.csproj`, `EmulationModuleLoadContext.cs` et ajouter `AudioTypeForwarders.cs` pour partager et distribuer ces contrats sans rompre les références binaires existantes.
  - [x] Modifier `RetroMediaLab.AudioPresentation.csproj` pour référencer les contrats, sans référence à Emulation.
- [x] 2. Séparer les commandes des lecteurs et leur restitution.
  - [x] Ajouter aux contrats les interfaces de rendu mécanique et déplacer les contrats d'état, de position et les identifiants partagés ; conserver leurs noms publics par redirection de types.
  - [x] Déplacer les fonctions, profils et métadonnées mécaniques de MediaEngine vers `AudioPresentation/MechanicalSounds`, et les ressources vers `AudioPresentation/Resources/Sounds`, sans changement de contenu.
  - [x] Créer le service et le rendu mécanique dans AudioPresentation en reprenant les files, offsets et calculs existants ; modifier `MediaDriveMechanics` pour conserver uniquement les commandes et l'état physique et déléguer sa façade audio au service fourni par l'hôte.
  - [x] Modifier les façades `MediaRuntimePreparationService` et la composition MediaEngine pour recevoir le service de restitution, sans référence à AudioPresentation ; les opérations média sans restitution doivent rester utilisables.
- [x] 3. Restitution commune et composition de l'application.
  - [x] Déplacer `MediaDriveAudioController.cs` et ses constantes dans AudioPresentation, remplacer ses sources concrètes par les contrats communs et supprimer toute commande de moteur depuis la boucle audio.
  - [x] Modifier la composition App et ses références aux ressources pour fournir explicitement le service, les notifications et le backend ; conserver le chemin déployé `Assets/MechanicalAudio`.
  - [x] Adapter uniquement les tests audio concernés aux nouveaux propriétaires et ajouter le contrôle empêchant la restitution de piloter les moteurs des outils média.
- [x] 4. Validation ciblée.
  - [x] Modifier l’import de `EmulationModuleSettingsSection.cs` pour suivre le backend WASAPI déplacé et nettoyer les espaces finaux de `MediaDriveMechanics.cs`.
  - [x] Ajouter `RetroMediaLab.Audio.Contracts.csproj` à `RetroMediaLab.sln` et conserver l'accesseur événementiel public existant dans `IMediaRuntimePreparation.cs` pour les consommateurs binaires.
  - [x] Fixer `AssemblyVersion` à `2.0.0.0` dans `RetroMediaLab.Audio.Contracts.csproj`, indépendamment de la version de publication de l'application ou des modules ; conserver un contrat binaire unique dans le contexte partagé.
  - [x] Ajouter à `MechanicalAudioPlaybackTests.cs` l'assertion de version stable du contrat audio et la valider avec les tests de présentation concernés.
  - [x] Déplacer la déclaration de contenu sonore de `RetroMediaLab.App.csproj` vers la cible Windows de `RetroMediaLab.AudioPresentation.csproj`, en conservant `Assets/MechanicalAudio` en sortie, pour qu'un hôte sans App reçoive aussi la banque.
  - [x] Inscrire ici les résultats des tests audio existants, de la compilation portable et de la compilation Debug avec tous les modules ; contrôler les dépendances et la conservation des ressources.

## Compatibilité et fidélité

Les noms qualifiés publics existants sont conservés dans le projet de contrats,
avec `TypeForwardedTo` depuis les anciennes assemblies. Ce choix évite une
réécriture des modules et ne signifie pas une dépendance aux moteurs.

Le service de restitution est fourni explicitement par la composition hôte.
Un lecteur sans service peut fonctionner sans son ; une demande explicite de
rendu sans service doit signaler l'absence de raccordement, jamais produire
silencieusement un faux rendu. La restitution ne commande ni moteur, ni tête,
ni accès média. Les compteurs d'opérations restent dans MediaEngine.

Les volumes PCM et mécaniques existants restent indépendants. Aucun nouveau
son, profil, ralentissement de lecture ou algorithme de mixage n'est ajouté.

## Résultats

Extraction réalisée et validée ci-dessous. Les résultats décrivent les tests
automatisés ciblés ; aucune écoute sur périphérique physique n'est revendiquée.

Ressources déplacées : 1759 fichiers, chemins relatifs et SHA-256 identiques avant/après déplacement.

### Raccordement explicite

`App.OnStartup` fournit `MechanicalAudioService` à la composition MediaEngine
avant le chargement des modules. Les lecteurs nouvellement créés empruntent un
renderer propre. Les hôtes SDK qui demandent du rendu mécanique doivent fournir
ce même service avant de créer leurs lecteurs. Le PCM électronique ne dépend
pas de ce service. Les appels historiques de catalogue et de rendu restent des
façades vers le service ; sans service, ils signalent explicitement le manque.

Le décodeur FLAC existant est isolé dans la cible Windows (Media Foundation).
La cible portable conserve WAV et le rééchantillonnage ; elle n'invente pas de
nouveau décodeur FLAC. La banque FLAC existante conserve donc son prérequis
Windows antérieur.

### Contrôles déjà exécutés

- Compilation `AudioPresentation`, cible portable `net10.0`, Debug : réussie,
  zéro avertissement, zéro erreur (`artifacts/audio-mechanical-portable-build.log`).
- Comparaison aux sources HEAD : 42 fichiers de calculs, catalogues et métadonnées
  identiques après normalisation des espaces de noms et extraction du décodeur
  Windows. Les algorithmes et sélections d'échantillons ne sont pas réécrits.
- Banque : 1 759 fichiers, tous conservés, SHA-256 et chemins relatifs identiques.
- Première compilation Windows : import WASAPI oublié dans la vue des réglages,
  corrigé dans la vue ; aucun contournement de compilation.

La validation finale de la compilation complète et des tests figure ci-dessous.

### Publication Debug intermédiaire

Le script Debug a construit les 24 modules et l'exécutable, avec 1 759 ressources
sonores déployées et aucune entrée de module manquante. Le contrôle PE a ensuite
repéré que la DLL MediaEngine publiée par l'application précédait le dernier
ajout de compatibilité de l'accesseur `IMediaRuntimePreparation.AudioAvailable`,
réintroduit pendant la compilation des modules. Une publication finale sera
exécutée après les tests, sans autre modification de sources entre-temps.

### Tests ciblés

- 38 réussites, zéro échec : PCM multicanal, volume/mute/lifecycle, égaliseur,
  continuité des fragments mécaniques et résolution des profils enregistrés
  (`artifacts/audio-mechanical-core-tests.log`).
- 5 réussites, zéro échec : remplissage selon la consommation, moteur piloté
  uniquement par son propriétaire pour les deux sources (média et émulation),
  continuité/volume/pause/arrêt de bande, indépendance des assemblies de
  présentation et de contrats (`artifacts/audio-mechanical-presentation-tests.log`).
- Ces sorties sont simulées, sans ouverture d'un périphérique audio réel.
  Aucune campagne de benchmarks n'a été exécutée pour ce déplacement.

### Identité des contrats partagés

Le script transmet `Version=0.4.1` à la publication hôte et `Version=2.0.0`
aux modules actuels. Sans version d'assembly explicite, le nouveau contrat audio
héritait de ces numéros différents (constaté dans les métadonnées des DLL).
Son identité est désormais fixée à `2.0.0.0`, selon le même principe que le SDK,
sans changer les versions de paquets, de modules ou d'application. La dernière
publication doit inclure cette propriété dès son commencement.

La déclaration de déploiement de la banque appartient à la cible Windows de
AudioPresentation. Elle se propage par la référence de projet aux hôtes, sans
référence à App ni à un émulateur et sans réintroduire la banque dans les modules.
Le chemin déployé reste `Assets/MechanicalAudio`, comme avant.

Le test d'identité du contrat (`AssemblyVersion=2.0.0.0`) et les quatre autres
cas de présentation ont été rejoués après fixation de la version : 5 réussites,
zéro échec. La propriété de la banque est ensuite passée au projet de
présentation ; la publication finale doit contrôler son déploiement transitif.

## Validation finale — 4 décembre 2026

- `scripts\local-building.cmd --building=debug --modules=A` : réussi,
  avec les 24 modules et toutes leurs assemblies d'entrée présentes.
- Exécutable : `build/Debug/Retro Media Lab/retromedialab.exe`.
- DLL de contrats livrée : `retromedialab.audio.contracts`, version `2.0.0.0`.
- Accesseur public historique `IMediaRuntimePreparation.add_AudioAvailable` :
  présence confirmée dans les métadonnées de la DLL MediaEngine livrée.
- Banque finale : 1 759 fichiers, tous les chemins relatifs et SHA-256 sont
  identiques entre `AudioPresentation/Resources/Sounds` et les ressources livrées.
- La cible Windows d'AudioPresentation seule déploie également ces 1 759 fichiers.
- Compilation portable finale : réussie, zéro avertissement, zéro erreur.
- Tests ciblés : 38 + 5 réussites, zéro échec. Aucun benchmark ajouté.
- `git diff --check` : réussi. Le plan d'optimisation Dreamcast n'a pas été modifié.

Les sorties physiques de test sont simulées. Les calculs mécaniques, les profils,
les sons électroniques, les formats de sauvegarde et les volumes existants ne
sont pas réinventés. Les consommateurs historiques conservent leurs noms de
contrats, via les redirections de types. Les opérations média sans restitution
restent indépendantes du service audio ; les hôtes qui demandent du rendu
mécanique fournissent explicitement `MechanicalAudioService` à leur composition.
