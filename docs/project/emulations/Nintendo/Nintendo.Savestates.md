# Savestates des machines natives Nintendo et horloge Dreamcast

Mise à jour Ball : le moteur est désormais fonctionnel en C#, sans ROM/SVG externes. Son contexte version 2 remplace le contexte CPU/LCD de la première implémentation et ne charge pas ces anciens savestates. La persistance d'horloge lit encore le fichier version 1 (heure et instant UTC) et écrit la version 2, sans référence au programme. Rejeu de 180 trames et raccordement au cœur RML vérifiés ; détails dans [Game & Watch](Game%20%26%20Watch/GameAndWatch.md). Les mesures SM5A historiques ci-dessous concernent la version remplacée.

## Plan de réalisation

- [x] Contextes des puces
  - [x] Créer `src/RetroMediaLab.Chips/Common/Random/Services/SeededRandom.cs` : générateur compatible avec Random(seed), dont l'état est exportable sans réflexion ni rejeu.
  - [x] Créer `src/RetroMediaLab.Chips/Custom/Mitsubishi/M5881x/Common/State/M5881x.Model.Context.cs` et `M5881x.Context.cs` : contexte du modèle et de ses entrées ; raccorder `IM5881x` et la façade ; remplacer Random par SeededRandom dans les états et constructeurs M5881x et M58820P.
  - [x] Corriger le classement demandé : déplacer `Common/Random/Services/SeededRandom.cs` vers `Custom/Mitsubishi/M5881x/Common/State/M5881x.Random.cs`, créer le contexte privé équivalent `Custom/Mitsubishi/M58820P/State/M58820P.Random.cs`, modifier leurs références et supprimer les dossiers Common/Random devenus vides.
  - [x] Créer `src/RetroMediaLab.Chips/Custom/Mitsubishi/M58820P/State/M58820P.Context.cs` : course, trafic, aléatoire et audio.
  - [x] Créer `src/RetroMediaLab.Chips/Custom/Mitsubishi/M58821P/State/M58821P.Context.cs` : briques, balle, score et audio.
  - [x] Créer `src/RetroMediaLab.Chips/CPU/Sharp/SM5A/State/Sm5A.Context.cs` : état CPU, RAM, diviseur et LCD.
  - [x] Créer `src/RetroMediaLab.Emulation.Nintendo/Emulators/NintendoEmu/Machines/GameAndWatch/Common/State/GameAndWatch.Lcd.Context.cs` : persistance LCD.
- [x] Contextes des boards
  - [x] Créer `src/RetroMediaLab.Emulation.Nintendo/Emulators/NintendoEmu/State/Nintendo.Machine.State.cs` : enveloppe versionnée et contrôlée.
  - [x] Créer `Machines/ColorTvGame6/State/ColorTvGame6.Board.State.cs` sous NintendoEmu : puce, révision, positions et sélecteurs.
  - [x] Créer `Machines/ColorTvGame15/State/ColorTvGame15.Board.State.cs` sous NintendoEmu : puce, révision, positions et sélecteurs.
  - [x] Créer `Machines/ColorTvGameRacing112/State/ColorTvGameRacing112.Board.State.cs` sous NintendoEmu : puce, volant, boîte et sélecteurs.
  - [x] Créer `Machines/ColorTvGameBlockKuzushi/State/ColorTvGameBlockKuzushi.Board.State.cs` sous NintendoEmu : puce, molette et sélecteurs.
  - [x] Créer `Machines/ComputerTvGame/State/ComputerTvGame.Board.State.cs` sous NintendoEmu : CPU, mémoires, phases et audio.
  - [x] Créer `Machines/GameAndWatch/Boards/Silver/Ball/State/Ball.Board.State.cs` sous NintendoEmu : MCU, LCD, entrées et audio.
- [x] Dreamcast
  - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/Rtc/State/Aica.Rtc.Context.cs`, `State/Aica.Interface.Context.cs` et `Services/Aica.Chip.cs` : choix explicite de capture/restauration de l'heure, sans changement de longueur du contexte.
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/State/Services/Dreamcast.State.Serializer.cs` : exclure l'heure des états ordinaires et conserver le comportement des rollbacks.
- [x] Validation et documentation
  - [x] Créer un banc temporaire dans `artifacts/Tests_Machines/Nintendo/Savestates/Benchmarks/` : comparer Random(seed), reprises vidéo/PCM/états des six boards et contexte RTC.
  - [x] Modifier les fichiers privés `M5881x.Random.cs` et `M58820P.Random.cs` : séparer les services, constantes, champs et contextes dans les sous-dossiers correspondants de chaque propriétaire.
  - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Aica.Chip.cs` : conserver les surcharges publiques existantes à deux arguments.
  - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Storage/Dreamcast.Rtc.Storage.cs` et compléter `Storage/Constants/Dreamcast.Storage.Constants.cs` : persister la valeur RTC et l'instant UTC dans le dossier de configuration.
  - [x] Modifier `Dreamcast.Board.cs`, `Content/Dreamcast.Content.Unload.cs` et `Storage/Dreamcast.Host.Storage.cs` dans cette machine : charger l'heure plus le temps écoulé, préserver le RTC aux resets et sauvegarder avant libération.
  - [x] Modifier le banc temporaire pour vérifier les fichiers incompatibles, les surcharges publiques AICA et la persistance RTC sans démarrer le rendu Dreamcast.
  - [x] Reconstruire `build/DebugOptimized/Retro Media Lab/retromedialab.exe` et tous les modules via `scripts/local-building.cmd --building=debugoptimized --modules=A`, puis vérifier les fichiers produits.
  - [x] Modifier ce document avec les résultats vérifiés et les limites ; actualiser les exigences correspondantes dans `Game & Watch/GameAndWatch.md` et `../Sega/Dreamcast/Dreamcast.Corrections.md`.
  - [x] Supprimer le banc temporaire `artifacts/Tests_Machines/Nintendo/Savestates/` et ses sorties après validation.

Les API de contexte restent autonomes par puce. Aucun état de bus, de fenêtre ou de périphérique hôte n'est transféré dans Chips. Les savestates passent par les commandes RML existantes ; aucune migration de fichiers utilisateur n'est ajoutée.

## Résultat livré — 29 décembre 2026

Les six boards natives déclarent maintenant `SupportsSaveStates = true` et implémentent `SaveState/LoadState`. Le cœur NintendoEmu et les commandes RML existantes les utilisent sans nouveau mécanisme de sauvegarde parallèle.

L'enveloppe interne est en version 1 : identité de machine, empreinte SHA-256 du contenu et état binaire. Les contextes des puces sont eux aussi versionnés. La révision Mitsubishi et le programme ROM des machines programmables sont vérifiés. Les tampons vidéo sont reconstruits sans exécuter une nouvelle trame ; les phases et échantillons audio sont restaurés. Les entrées matérielles et les fronts de boutons déjà consommés sont conservés ; les périphériques hôtes ne sont pas sérialisés.

`Chips/Common/Random` a été retiré. Les générateurs nécessaires aux modèles fonctionnels M5881x et M58820P restent privés à leurs propriétaires, avec constantes, services, champs et contextes séparés.

### Vérifications fonctionnelles Debug

Pour chaque variante : 180 trames de préparation, capture, exécution de 360 trames, restauration dans une autre instance et comparaison à chaque trame de la vidéo, du PCM et du contexte complet. L'image et le PCM immédiatement après restauration sont également comparés.

| Machine / révision | Taille du contexte interne | Reprise de 360 trames |
|---|---:|---|
| Color TV-Game 6 CTG-6S | 2 162 octets | Vidéo, PCM et état identiques |
| Color TV-Game 6 CTG-6V | 2 162 octets | Vidéo, PCM et état identiques |
| Color TV-Game 15 CTG-15S | 2 168 octets | Vidéo, PCM et état identiques |
| Color TV-Game 15 CTG-15V | 2 168 octets | Vidéo, PCM et état identiques |
| Color TV-Game Racing 112 | 2 123 octets | Vidéo, PCM et état identiques |
| Color TV-Game Block Kuzushi | 1 813 octets | Vidéo, PCM et état identiques |
| Computer TV-Game | 2 368 octets | Vidéo, PCM et état identiques |
| Game & Watch Ball | 1 881 octets | Vidéo, PCM et état identiques |

Vérifications supplémentaires :

- Pour les deux générateurs privés : 10 000 tirages sur chacun des cinq seeds `int.MinValue`, -1, 0, 17 et `int.MaxValue`, comparés à `System.Random(seed)` sur l'intervalle [-55, 367[ ; aucune différence.
- Refus des contextes tronqués, altérés ou d'une autre machine. Le refus des contextes altérés et inter-machines ne modifie pas l'état courant.
- Sur chacune des six machines, commandes `SaveState/LoadState` du cœur RML exécutées avec comparaison de 60 trames de reprise.
- RTC AICA : l'heure ancienne est ignorée au chargement ordinaire ; un nouveau contexte contient zéro à sa place, avec une longueur inchangée. L'heure courante continue d'avancer. Le rollback restaure toujours sa propre horloge.
- Persistance Dreamcast dans une configuration de test isolée : valeur manuelle 1 000 000, référence UTC reculée de deux heures, reprise à 1 007 200 secondes, dans la tolérance de deux secondes du lancement. Cette validation ne démarre pas le BIOS ni un jeu Dreamcast.

### Horloge Dreamcast

Le fichier `rtc.bin` est enregistré dans le dossier de données de la configuration fourni à SegaEmu, à côté de ses autres données persistantes. Format : version 1 (Int32), compteur RTC (UInt32), instant UTC (Int64 en ticks). La fermeture sauvegarde le compteur avant le reset de libération. À l'initialisation, le temps écoulé en secondes est ajouté à ce compteur ; le réglage manuel n'est pas remplacé par l'heure du PC. Un reset à froid conserve aussi la valeur courante.

Le format binaire des savestates Dreamcast garde sa longueur : le champ historique de l'heure reste réservé. Les anciens contextes sont consommés mais leur ancienne heure n'est pas appliquée lors d'un chargement ordinaire. Les mécanismes de validation externes des fichiers RML restent inchangés.

### Compilation

Compilation ciblée Debug Nintendo/Sega réussie sans avertissement ni erreur. Build complet `scripts/local-building.cmd --building=debugoptimized --modules=A` réussi ; présence de l'exécutable et des 24 modules vérifiée contre leurs manifestes sources.

Application : `build/DebugOptimized/Retro Media Lab/retromedialab.exe`.

Ces vérifications ne constituent pas une mesure de FPS ni une nouvelle validation de fidélité matérielle. L'horloge de Ball entre deux sessions est maintenant persistante : heure réglée + temps UTC écoulé, sans imposer l'heure du PC. Son état interne reste inclus dans le savestate. Voir [Game & Watch](Game%20%26%20Watch/GameAndWatch.md) pour les vérifications de reprise.

Le banc temporaire et toutes ses sorties ont été supprimés après consignation de ces résultats.
