# Contrats disque et encapsulation des médias

Référence : audit utilisateur d6332108-eaab-4912-92f2-a8ae553b2fe5 et rectifications explicites sur les dépendances.

## Réalisation

- [x] Séparer les contrats matériels des images disque
  - [x] Créer `MediaEngine/Interfaces/IDiskImage.cs` et modifier `IMediaRuntimeDisk.cs` : géométrie et secteurs séparés des opérations de format, métadonnées et persistance ; énumération physique obligatoire.
  - [x] Créer `Chips/Controllers/Common/Interfaces/IDisk.Geometry.cs`, `IDisk.Sector.cs` et `IDisk.Sectors.cs` : contrats matériels sans référence à MediaEngine.
  - [x] Supprimer les anciens `Chips/Controllers/Common/Contracts/DiskSector.cs` et `Interfaces/IDiskImage.cs` ; conserver `IDriveSignals.cs`.
  - [x] Modifier ATA PIO et HD63463 et leurs raccordements : transmettre séparément les signaux mécaniques ; conserver les commandes et horloges.
- [x] Raccorder le SDK et Acorn
  - [x] Modifier `IEmulationDiskImage.cs`, `IEmulationDriveMechanics.cs` et `EmulationMediaProcessingService.Disks.cs` ; créer `EmulationDiskSectorView.cs` : vue sur le secteur canonique sans copie des données et diagnostics.
  - [x] Supprimer `Emulation/Contracts/EmulationDiskSector.cs` et corriger les appelants Acorn et les doubles de tests.
  - [x] Conserver `PrivateAssets="all"` pour MediaEngine dans le SDK ; supprimer la référence et les imports MediaEngine introduits provisoirement dans Chips.
- [x] Raccorder Sega au SDK
  - [x] Créer `IEmulationPcmPlayback.cs` et `EmulationMediaProcessingService.Pcm.cs` ; modifier `MediaPcmPlayback.cs` : même session PCM derrière le SDK.
  - [x] Modifier `ManagedCore.cs` et `Sc3000Cassette.cs` : utiliser `EmulationTapeSignal` et le service tape existant.
  - [x] Créer `IEmulationOpticalDisc.cs`, `IEmulationGdRomDisc.cs` et les relais `EmulationMediaProcessingService.Optical.cs` et `.GdRom.cs` ; modifier les raccordements CD/GD-ROM sans changer les algorithmes de lecture ni de précache.
  - [x] Modifier `StorageConstants.cs` et `Sf7000DiskDrive.cs` ; créer `EmulationDisk.Encoding.cs` et `EmulationMediaProcessingService.Encoding.cs` : constantes et encodage MFM existants accessibles par le SDK.
  - [x] Supprimer la référence directe MediaEngine dans `RetroMediaLab.Emulation.Sega.csproj`.
- [x] Archiver le graphe fourni
  - [x] Créer `docs/architecture/project-dependencies.md` : graphe Mermaid, couleurs, légende et état historique 09f9ff1.
- [x] Validation finale
  - [x] Actualiser ce fichier avec les résultats ciblés Debug/Release, les dépendances compilées et les limites vérifiées.

## Architecture obtenue

`Emulation.xxx → Emulation → MediaEngine` pour les services médias. Chips et MediaEngine restent indépendants. Emulation raccorde les deux bibliothèques. Les références directes historiques Acorn/Sega vers Chips restent hors de cette suppression ciblée de dépendance média.

`MediaDiskSector` reste la représentation concrète de production. `IDiskSector` est une vue matérielle en lecture seule ; le relais interne SDK conserve les mêmes mémoires pour les données, CRC et préfixes, ainsi que les diagnostics, marques supprimées et tailles enregistrées. `GetTrackSectors` transmet l'ordre enregistré, sans `Distinct` ni reconstruction par numéro logique.

L'ajout initial de Chips → MediaEngine a été retiré conformément à la rectification utilisateur. Les sessions PCM/optiques existantes sont relayées, sans nouveau décodeur ni modification de leurs algorithmes. Le transfert de propriété est protégé par `finally` ; le consommateur libère la session.

## Validation finale

- SDK Debug : compilation réussie.
- Sega Debug sans référence MediaEngine : compilation réussie.
- ATA PIO + HD63463 : **201/201 Debug (325 ms)** et **201/201 Release (339 ms)**.
- Contrôles SDK/Acorn/flux et métadonnées optiques : **250/250 Debug (32 s)** et **250/250 Release (13 s)**.

Les durées de suites ne sont pas des mesures de performance des composants. Aucun gain FPS n'est revendiqué pour cette réorganisation.

Les compilations du projet de tests ont également validé ses références (application et modules) dans les deux configurations. Les contrôles fonctionnels couvrent notamment les marques supprimées, CRC enregistrés, identifiants dupliqués et ordre physique, accès non alignés, formatage et signaux mécaniques.

Contrôle des références des DLL Debug et Release : Chips ne référence pas MediaEngine ; MediaEngine ne référence pas Chips ; Acorn et Sega ne référencent pas MediaEngine ; Emulation référence bien les deux bibliothèques. Aucun nouveau fichier de tests ni artefact temporaire n'a été ajouté. Les vérifications optiques exécutées couvrent les métadonnées existantes ; aucune partie jouée ni comparaison PCM sur jeu n'a été effectuée dans ce lot architectural.
