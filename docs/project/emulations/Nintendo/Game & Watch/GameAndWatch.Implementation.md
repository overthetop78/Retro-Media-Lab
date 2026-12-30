# Game & Watch — réalisation des appareils restants

Ordre demandé : terminer chaque appareil avant le suivant, puis chaque série avant la suivante. Les dix Wide Screen précédents sont conservés sans annulation de leurs modifications. Aucun agent secondaire ou local n’est autorisé.

Chaque appareil reçoit ses règles fonctionnelles C#, une board propre, ses commandes GameInput configurables, son illustration, les ressources nécessaires, son horloge/réveil et son savestate. Les écrans multiples sont composés en une seule image vidéo pour RML. Aucune ROM interchangeable et aucun segment PNG au rendu. Les références restent dans `artifacts/References/Machines/Nintendo/GameAndWatch/`.

- [x] Multi Screen vertical
  - [x] OilPanic
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/OilPanic/Sources.md` : références du matériel, des règles et des deux écrans.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Oil Panic/Benchmarks/OilPanic.Vectors.py` : fabriquer les contours depuis les coordonnées UV et les silhouettes de référence ; sa suppression est incluse au nettoyage du banc après validation.
    - [x] Créer `Boards/MultiScreenVertical/OilPanic/Tables/OilPanic.Lcd.Paths.cs` et `OilPanic.Lcd.Bindings.cs` : décor et LCD vectoriels des deux écrans dans un repère commun.
    - [x] Créer `Boards/MultiScreenVertical/OilPanic/OilPanic.Board.cs`, `Constants/OilPanic.Constants.cs`, `Enums/OilPanic.Mode.cs`, `Services/OilPanic.Game.cs`, `Services/OilPanic.Input.cs`, `Services/OilPanic.Video.cs`, `Services/OilPanic.Audio.cs`, `Services/OilPanic.Clock.cs`, `State/OilPanic.Game.State.cs` et `State/OilPanic.Board.State.cs` : jeu, entrées, événements, vidéo/audio, heure persistante et restauration validée.
    - [x] Créer `Functions/OilPanic.Configuration.cs` et `Functions/OilPanic.Input.Functions.cs`, puis modifier les catalogues Nintendo et les profils de commandes App existants : raccordement de Oil Panic à RML et GameInput, illustration de l’appareil, libellés dans les ressources communes et langues concernées.
    - [x] Créer `Common/Functions/GameAndWatch.Lcd.Tables.cs`, modifier `RetroMediaLab.Emulation.Nintendo.csproj` et `Tables/OilPanic.Lcd.Paths.cs`, et créer `Tables/MultiScreenVertical.OilPanic.Lcd.bin` : embarquer les mêmes contours en table vectorielle compressée, afin de respecter la limite du tas de chaînes C#.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Oil Panic/OilPanic.Tests.FPS.md` : fonctionnement, protocole, résultats réels et limites.
    - [x] Modifier `Tables/MultiScreenVertical.OilPanic.Lcd.bin` et le générateur temporaire : éliminer le tramage du fond de référence, conserver les formes LCD inchangées et refaire les captures des deux dalles.
    - [x] Créer le banc temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Oil Panic/Benchmarks/OilPanic.Validation.cs` et son projet, puis écrire les captures dans `Captures/` et les résultats dans `Results/` : commandes, parties, deux écrans, horloge/réveil, savestate et erreurs de restauration. Supprimer ensuite ces fichiers temporaires et leurs sorties `Current/`.
  - [x] DonkeyKong
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/DonkeyKong/Sources.md` et les références associées : règles, identité DK-52, maillages et contours des deux LCD.
    - [x] Créer `Boards/MultiScreenVertical/DonkeyKong/Tables/DonkeyKong.Lcd.Paths.cs`, `DonkeyKong.Lcd.Bindings.cs` et `MultiScreenVertical.DonkeyKong.Lcd.bin` à l’aide du générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Donkey Kong/Benchmarks/DonkeyKong.Vectors.py`, supprimé au nettoyage du banc.
    - [x] Créer `Boards/MultiScreenVertical/DonkeyKong/DonkeyKong.Board.cs` et ses fichiers `Constants/DonkeyKong.Constants.cs`, `Enums/DonkeyKong.Mode.cs`, `Services/DonkeyKong.Game.cs`, `Services/DonkeyKong.Input.cs`, `Services/DonkeyKong.Video.cs`, `Services/DonkeyKong.Audio.cs`, `Services/DonkeyKong.Clock.cs`, `State/DonkeyKong.Game.State.cs` et `State/DonkeyKong.Board.State.cs` : jeu, deux écrans, entrées, événements et état autonome.
    - [x] Créer `Functions/DonkeyKong.Configuration.cs`, `Functions/DonkeyKong.Input.Functions.cs`, le profil `Nintendo.GameAndWatch.DonkeyKong.cs` et modifier les catalogues Nintendo/App, ressources et illustrations : raccorder les commandes et les deux écrans à RML.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Donkey Kong/DonkeyKong.Tests.FPS.md` : fonctionnement, protocole, résultats réels et limites.
    - [x] Créer le banc temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Donkey Kong/Benchmarks/DonkeyKong.Validation.cs` et son projet : vérifier les deux écrans, commandes, parcours, vies, horloge et savestates, puis écrire `Results/` et `Captures/` ; supprimer ensuite le banc et ses sorties `Current/`.
    - [x] Modifier `DonkeyKong.Vectors.py` et `Tables/MultiScreenVertical.DonkeyKong.Lcd.bin` : supprimer les ombres photographiques des encres vectorisées, conserver les plateformes et contrôler les nouvelles captures avant nettoyage du banc.
  - [x] MickeyAndDonald
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/MickeyAndDonald/Sources.md` et les références associées : règles DM-53, maillages et contours des deux LCD.
    - [x] Créer `Boards/MultiScreenVertical/MickeyAndDonald/Tables/MickeyAndDonald.Lcd.Paths.cs`, `MickeyAndDonald.Lcd.Bindings.cs` et `MultiScreenVertical.MickeyAndDonald.Lcd.bin` au moyen du générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Mickey & Donald/Benchmarks/MickeyAndDonald.Vectors.py`, supprimé après validation.
    - [x] Créer `Boards/MultiScreenVertical/MickeyAndDonald/MickeyAndDonald.Board.cs`, `Constants/MickeyAndDonald.Constants.cs`, `Enums/MickeyAndDonald.Mode.cs`, les services Game, Input, Video, Audio et Clock, et les fichiers State : règles propres, entrées, deux écrans, heure et savestate.
    - [x] Créer les fichiers Configuration et Input.Functions de cette board et le profil App `Nintendo.GameAndWatch.MickeyAndDonald.cs` ; modifier les catalogues Nintendo/App, ressources communes et illustrations pour son raccordement RML/GameInput.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Mickey & Donald/MickeyAndDonald.Tests.FPS.md` : fonctionnement et résultats vérifiés.
    - [x] Créer le banc temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Mickey & Donald/Benchmarks/MickeyAndDonald.Validation.cs` et son projet : contrôler les règles, les deux LCD, l’heure et les états, écrire Results et Captures puis supprimer le banc et ses sorties Current.
  - [x] GreenHouse
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/GreenHouse/Sources.md` et les références associées : règles GH-54, identité matérielle et les deux LCD.
    - [x] Créer `Boards/MultiScreenVertical/GreenHouse/Tables/GreenHouse.Lcd.Paths.cs`, `GreenHouse.Lcd.Bindings.cs` et `MultiScreenVertical.GreenHouse.Lcd.bin` au moyen du générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Green House/Benchmarks/GreenHouse.Vectors.py`, supprimé après validation.
    - [x] Modifier `Boards/MultiScreenVertical/MickeyAndDonald/MickeyAndDonald.Board.cs` : corriger le masque du panneau à 31 pour conserver ACL ; inclure son contrôle dans le banc Green House avant livraison.
    - [x] Créer `Boards/MultiScreenVertical/GreenHouse/GreenHouse.Board.cs`, `Constants/GreenHouse.Constants.cs`, `Enums/GreenHouse.Mode.cs`, les services Game, Input, Video, Audio et Clock, et les fichiers State : règles, entrées, deux LCD, heure et savestate propres à GH-54.
    - [x] Créer les fichiers Configuration et Input.Functions de cette board et le profil App `Nintendo.GameAndWatch.GreenHouse.cs` ; modifier les catalogues Nintendo/App, ressources communes et illustrations pour son raccordement RML/GameInput.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Green House/GreenHouse.Tests.FPS.md` : fonctionnement et résultats vérifiés.
    - [x] Créer le banc temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Green House/Benchmarks/GreenHouse.Validation.cs` et son projet : contrôler les règles, les deux LCD, l’heure et les états, vérifier aussi ACL de Mickey & Donald, écrire Results et Captures puis supprimer le banc et ses sorties Current.
  - [x] DonkeyKongII
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/DonkeyKongII/Sources.md` et les références associées : règles JR-55, identité matérielle et les deux LCD.
    - [x] Créer `Boards/MultiScreenVertical/DonkeyKongII/Tables/DonkeyKongII.Lcd.Paths.cs`, `DonkeyKongII.Lcd.Bindings.cs` et `MultiScreenVertical.DonkeyKongII.Lcd.bin` au moyen du générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Donkey Kong II/Benchmarks/DonkeyKongII.Vectors.py`, supprimé après validation.
    - [x] Créer `Boards/MultiScreenVertical/DonkeyKongII/DonkeyKongII.Board.cs`, `Constants/DonkeyKongII.Constants.cs`, `Enums/DonkeyKongII.Mode.cs`, les services Game, Enemies, Keys, Input, Video, Audio et Clock (`Services/DonkeyKongII.Game.cs`, `DonkeyKongII.Enemies.cs`, `DonkeyKongII.Keys.cs` et fichiers associés), et les fichiers State : règles, entrées, deux LCD, heure et savestate propres à JR-55.
    - [x] Créer les fichiers Configuration et Input.Functions de cette board et le profil App `Nintendo.GameAndWatch.DonkeyKongII.cs` ; modifier les catalogues Nintendo/App, ressources communes et illustrations pour son raccordement RML/GameInput.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Donkey Kong II/DonkeyKongII.Tests.FPS.md` : fonctionnement et résultats vérifiés.
    - [x] Créer le banc temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Donkey Kong II/Benchmarks/DonkeyKongII.Validation.cs` et son projet : contrôler les règles, les deux LCD, l’heure et les états, écrire Results et Captures puis supprimer le banc et ses sorties Current.
  - [x] Pinball
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Sources.md` et les références associées : identifier les règles PB-59, les documents et sources disponibles, le matériel et les deux LCD avant tout portage fonctionnel.
      - [x] Modifier `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Sources.md` et récupérer les références associées : notice, artworks, programme PB-59 et SVG vérifiés depuis MDK.
      - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Analysis.py` : désassembler le programme avec le compteur LFSR SM511 et écrire `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Pinball.Program.asm` ; supprimer cet outil avec le banc après validation.
      - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Trace.py` : relever hors application les accès RAM/LCD et les branchements du programme de référence, sans lecture des données musicales, puis écrire `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Pinball.Trace.json` ; supprimer cet outil avec le banc après validation.
      - [x] Modifier `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Sources.md` : consigner les routines et tables établies avant le portage des règles.
    - [x] Créer `Boards/MultiScreenVertical/Pinball/Tables/Pinball.Lcd.Paths.cs`, `Pinball.Lcd.Bindings.cs` et `MultiScreenVertical.Pinball.Lcd.bin` au moyen du générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Vectors.py`, supprimé après validation.
    - [x] Créer `Boards/MultiScreenVertical/Pinball/Pinball.Board.cs`, `Constants/Pinball.Constants.cs`, `Enums/Pinball.Mode.cs`, les services Game, Input, Video, Audio et Clock, et les fichiers State : règles, entrées, deux LCD, heure et savestate propres à PB-59.
      - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Analysis.py` : inclure les sauts conditionnels de EXCI/EXCD dans le parcours statique, puis actualiser le relevé et `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Sources.md` avant d’en tirer les routines de jeu.
      - [x] Créer `Boards/MultiScreenVertical/Pinball/Constants/Pinball.Constants.cs` et `Enums/Pinball.Mode.cs` : dimensions des deux dalles, fréquences et états fonctionnels du jeu PB-59.
      - [x] Créer `Boards/MultiScreenVertical/Pinball/State/Pinball.Game.State.cs` et `Pinball.Board.cs` : état propriétaire, durée de vie, vidéo/audio, trames et entrées via les contrats existants.
      - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Trace.py` et `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Pinball.Trace.json` : relever les bifurcations avec pressions brèves des batteurs et les incréments du compteur de score, pour alimenter les routes C# sans inventer des liaisons géométriques.
      - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Port.py` : convertir les routines fixes du programme PB-59 en branches C# compilées dans `Services/Pinball.Routes.cs`, sans tableau d’opcodes ni ROM à charger à l’exécution ; supprimer ce générateur avec le banc final.
      - [x] Modifier `Boards/MultiScreenVertical/Pinball/State/Pinball.Game.State.cs` et `Pinball.Board.cs`, puis créer `Services/Pinball.Game.cs` : raccorder les continuations fixes, les compteurs et les sorties LCD du programme porté ; remplacer l’état de billes provisoire par l’état réellement nécessaire à ces routines.
      - [x] Créer `Boards/MultiScreenVertical/Pinball/Services/Pinball.Game.cs` et `Pinball.Routes.cs` : parcours des billes, force du lance-bille, batteurs, porte, scores, réserves A et multibille B.
      - [x] Créer `Boards/MultiScreenVertical/Pinball/Services/Pinball.Input.cs`, `Pinball.Video.cs`, `Pinball.Audio.cs` et `Pinball.Clock.cs` : boutons, deux LCD composés, effets sonores, heure/réveil et persistance entre sessions.
        - [x] Créer `Boards/MultiScreenVertical/Pinball/Services/Pinball.Input.cs` et `Pinball.Audio.cs` : scan des commandes et effets fonctionnels non musicaux, sans donnée de mélodie.
        - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Vectors.py` et `Boards/MultiScreenVertical/Pinball/Tables/Pinball.Lcd.Bindings.cs`, puis créer `Services/Pinball.Video.cs` : associer les sorties fixes aux 130 groupes vectoriels et composer les deux dalles.
        - [x] Créer `Boards/MultiScreenVertical/Pinball/Services/Pinball.Clock.cs` : pile logique, heure réglée plus durée réelle écoulée, meilleurs scores et réveil persistant.
      - [x] Créer `Boards/MultiScreenVertical/Pinball/State/Pinball.Board.State.cs` : capture versionnée et restauration atomique des états fonctionnels.
    - [x] Créer les fichiers Configuration et Input.Functions de cette board et le profil App `Nintendo.GameAndWatch.Pinball.cs` ; modifier les catalogues Nintendo/App, ressources communes et illustrations pour son raccordement RML/GameInput.
      - [x] Créer `Boards/MultiScreenVertical/Pinball/Functions/Pinball.Configuration.cs` et `Pinball.Input.Functions.cs` : raccordement natif, informations SM511, deux groupes GameInput et commandes configurables gauche/droite/options.
      - [x] Modifier `Common/Machines/Common/Constants/Model.Constants.cs`, `Model.Resource.Constants.cs`, `Emulated.Peripheral.Constants.cs`, `Common/Machines/Common/Dictionaries/Model.Catalog.cs`, `GameAndWatch.Catalog.cs`, `Native.Panel.Catalog.cs`, `Controller.Visual.Catalog.cs`, `Emulated.Peripheral.Catalog.cs`, `Common/Machines/Common/Functions/Input.Peripheral.Control.Bindings.cs`, `Emulators/NintendoEmu/Dictionaries/Model.Catalog.cs` et `src/RetroMediaLab.Emulation/Constants/Peripherals/Peripheral.Hardware.Ids.cs` : enregistrer l'appareil PB-59 et ses commandes sans branche de sélection supplémentaire.
      - [x] Modifier `Resources/00-Base/Model.resx` et `Hardware.resx` : ajouter le nom invariant Pinball et la référence matérielle Sharp SM511 ; réutiliser les traductions existantes des commandes dans toutes les langues.
      - [x] Créer `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/Nintendo.GameAndWatch.Pinball.cs`, modifier `Controller.Artwork.File.Names.cs` et `Controller.Artwork.Catalog.Profiles.cs`, puis créer `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-pinball.png` et `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchPinball.png` : associer l'illustration PB-59 et les zones physiques des deux boutons et du panneau.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Pinball.Tests.FPS.md` : fonctionnement et résultats vérifiés.
    - [x] Créer le banc temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Validation.cs` et son projet : contrôler les règles, les deux LCD, l’heure et les états, écrire Results et Captures puis supprimer le banc, `Pinball.Analysis.py`, `Pinball.Trace.py`, `Pinball.Port.py`, `Pinball.Vectors.py` et ses sorties Current.
      - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Port.py` et `Services/Pinball.Routes.cs` : retirer les instructions C# inatteignables après les continuations invalides, avant compilation du module.
      - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Trace.py`, créer `Pinball.Oracle.py` dans le même dossier et écrire `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Pinball.Oracle.json` : référence indépendante des continuations C#, avec le coût correct des appels sautés et le même signal sonore de substitution, sans donnée musicale ; supprimer le générateur avec le banc final.
      - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/Pinball.Validation.cs` et `Pinball.Validation.csproj` : contrôles ciblés des routines, entrées, images, PCM, horloge, pile et restauration atomique ; libération des boards et cœurs dans finally/using.
      - [x] Modifier `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Pinball.Tests.FPS.md`, puis écrire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Results/Pinball.Validation.DebugOptimized.json` et les images dans `Captures/` : consigner uniquement les vérifications réellement exécutées.
      - [x] Modifier `docs/project/emulations/Nintendo/Game & Watch/GameAndWatch.md` et `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Pinball/Sources.md` : lier le rapport Pinball et consigner les 106 contrôles, les limites sonores et le protocole de pertes confirmé par la référence.
      - [x] Supprimer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Pinball/Benchmarks/` et `Current/` après validation, en conservant Results et Captures.

  - [x] BlackJack
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/BlackJack/Sources.md` et les références associées : programme BJ-60 et deux SVG contrôlés par empreinte, notice et artworks ; établir les règles A/B, les commandes, les trois banques LCD SM512 et les données de pile avant le raccordement.
      - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/BlackJack/Sources.md`, `bj-60.program`, `gnw_bjack_top.svg` et `gnw_bjack_bottom.svg` : identité matérielle SM512, quatre boutons de jeu et récupération ciblée sans fichier de mélodie.
      - [x] Modifier `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/BlackJack/Sources.md` et créer la notice et les artworks de référence dans le même dossier : identifier les mises, actions A/B, deux écrans, heure/réveil et données persistantes du programme.
        - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/BlackJack/BlackJack.Manual.pdf`, ses rendus `BlackJack.Manual.Page*.png`, les artworks et modifier `Sources.md` : relever les règles dans la notice.
        - [x] Créer les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Black Jack/Benchmarks/BlackJack.Analysis.py` et `BlackJack.Trace.py` puis `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/BlackJack/BlackJack.Program.asm` et `BlackJack.Trace.json` : établir les états de jeu, les banques LCD et la carte des données de pile ; supprimer les helpers dans le nettoyage final déjà prévu.
    - [x] Créer `Boards/MultiScreenVertical/BlackJack/Tables/BlackJack.Lcd.Paths.cs`, `BlackJack.Lcd.Bindings.cs` et `MultiScreenVertical.BlackJack.Lcd.bin` avec le générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Black Jack/Benchmarks/BlackJack.Vectors.py`, supprimé après validation : tracés des deux dalles et sorties A/B/BS/C du SM512.
    - [x] Créer `Boards/MultiScreenVertical/BlackJack/BlackJack.Board.cs`, `Constants/BlackJack.Constants.cs`, `State/BlackJack.Game.State.cs`, les services Game, Routes, Input, Video, Audio et Clock, puis `State/BlackJack.Board.State.cs` : programme fixe C#, quatre commandes physiques, deux dalles, pile et restauration atomique. Le générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Black Jack/Benchmarks/BlackJack.Port.py` est supprimé après validation.
    - [x] Créer `Boards/MultiScreenVertical/BlackJack/Functions/BlackJack.Configuration.cs` et `BlackJack.Input.Functions.cs`, le profil App `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.BlackJack.cs`, puis modifier les catalogues Nintendo/App, identifiants SDK et ressources 00-Base/en-US/autres langues : matériel SM512, quatre commandes configurables GameInput, Options et illustrations 320 × 320 dans les dossiers Machines et Controllers.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Black Jack/BlackJack.Tests.FPS.md` et modifier `docs/project/emulations/Nintendo/Game & Watch/GameAndWatch.md` : fonctionnement, protocole, résultats réels, captures et limites.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Black Jack/Benchmarks/BlackJack.Validation.cs` et son projet : contrôler parties A/B et règles de mises, commandes, deux dalles, heure/réveil, pile et savestate ; écrire Results et Captures, puis supprimer Benchmarks et Current avec leurs générateurs et sorties temporaires.
      - [x] Créer `Benchmarks/BlackJack.Validation.cs` et `BlackJack.Validation.csproj` dans ce banc : premiers contrôles A/B, horloge, 180 trames restaurées, état tronqué et 14 captures ; écrire `Results/BlackJack.Validation.DebugOptimized.json`.
      - [x] Modifier `Benchmarks/BlackJack.Validation.cs` : vérifier les mises, sept combinaisons B, pénalités, réveil, passage de minuit, 125 secondes hors session et cœur RML ; compléter le JSON de résultats avec le même module.
      - [x] Supprimer `Benchmarks/` et `Current/` de ce banc après validation et mise à jour des documents, en conservant `Results/` et `Captures/`.
  - [x] Squish
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Squish/Sources.md`, `mg-61`, `gnw_squish_top.svg`, `gnw_squish_bottom.svg`, la notice et les artworks : identifier le programme, les règles A/B, les déplacements de labyrinthe, les entrées, l’heure/réveil et les données de pile.
      - [x] Créer dans le dossier de référence `Sources.md`, `mg-61`, les deux SVG, `Squish.Manual.pdf`, ses rendus `Squish.Manual.Page*.png`, `Squish.Console.Reference.jpg` et les artworks : empreintes et règles de la notice relevées.
      - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Squish/sm510.cpp`, `sm510.h` et `hh_sm510.h`, puis les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Squish/Benchmarks/Squish.Analysis.py` et `Squish.Trace.py` : créer `Squish.Program.asm`, `Squish.Trace.json` et modifier `Sources.md` pour établir les données d’heure, réveil, scores et sorties LCD. Supprimer ces helpers dans le nettoyage final prévu.
    - [x] Créer `Boards/MultiScreenVertical/Squish/Tables/Squish.Lcd.Paths.cs`, `Squish.Lcd.Bindings.cs` et `MultiScreenVertical.Squish.Lcd.bin` : contours des deux dalles et décor vectoriel ; créer puis supprimer le générateur temporaire `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Squish/Benchmarks/Squish.Vectors.py`.
    - [x] Créer `Boards/MultiScreenVertical/Squish/Squish.Board.cs`, `Constants/Squish.Constants.cs`, les fichiers State et Services Game/Routes/Input/Video/Audio/Clock : logique fixe MG-61, quatre directions, deux dalles, pile et restauration atomique. Les helpers temporaires `Benchmarks/Squish.Analysis.py`, `Squish.Trace.py` et `Squish.Port.py` sont supprimés après validation.
    - [x] Créer `Boards/MultiScreenVertical/Squish/Functions/Squish.Configuration.cs` et `Squish.Input.Functions.cs`, `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.Squish.cs`, les PNG `Assets/Machines/GameAndWatchSquish.png` et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-squish.png` ; modifier les catalogues Nintendo/App, identifiants SDK et ressources 00-Base/en-US/autres langues : appareil MG-61, quatre directions GameInput, Options, images détourées et zones de boutons.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Squish/Squish.Tests.FPS.md` et modifier `docs/project/emulations/Nintendo/Game & Watch/GameAndWatch.md` : fonctionnement, protocole, résultats réels, captures et limites.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Squish/Benchmarks/Squish.Validation.cs` et son projet : contrôler parties A/B et déplacements du labyrinthe, quatre directions, collisions, fins de partie, deux dalles, heure/réveil, pile et savestate ; écrire Results/Captures, puis supprimer Benchmarks et Current avec leurs helpers et sorties temporaires.
      - [x] Créer `Benchmarks/Squish.Validation.cs` et `Squish.Validation.csproj` dans ce banc : premiers contrôles des deux dalles, points naturels, sélection après fin de partie, retours à l’heure, filtrage LCD et rejeu de 180 trames ; écrire `Results/Squish.Validation.DebugOptimized.json` et les captures.
      - [x] Modifier `Benchmarks/Squish.Validation.cs` : vérifier l’attaque d’insectes et les points d’une phase B en scènes ciblées, l’annulation des pertes à 300 points, l’heure/réveil et 125 secondes hors session, les affectations GameInput et le cœur RML ; compléter le JSON avec le même module.
      - [x] Supprimer `Benchmarks/` et `Current/` de ce banc après validation et mise à jour des documents, ainsi que `Results/Squish.Validation.Extended.DebugOptimized.json` des essais échoués ; conserver le résultat final et `Captures/`.
  - [x] BombSweeper
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/BombSweeper/Sources.md`, `bd-62.program`, les deux SVG et les artworks : identifier le BD-62, ses règles, ses commandes et ses sorties ; exclure la mélodie originale.
    - [x] Créer dans ce dossier `BombSweeper.Program.asm` et `BombSweeper.Trace.json` avec les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Bomb Sweeper/Benchmarks/BombSweeper.Analysis.py` et `BombSweeper.Trace.py` : établir les états de jeu et les données de pile.
    - [x] Créer `Boards/MultiScreenVertical/BombSweeper/` avec `BombSweeper.Board.cs`, Constants, State, Services Game/Routes/Input/Video/Audio/Clock, Tables et Functions : routines fixes BD-62, deux dalles vectorielles, commandes, pile et état versionné ; créer puis supprimer les générateurs temporaires dans le banc.
    - [x] Modifier les catalogues Nintendo/SDK/App et 00-Base, créer `Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.BombSweeper.cs` et les deux PNG Machines/Controllers : raccordement de l’appareil, GameInput et commandes Options ; réutiliser les traductions existantes.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Bomb Sweeper/BombSweeper.Tests.FPS.md`, modifier `GameAndWatch.md` : fonctionnement et limites, tableaux FPS/temps sans valeurs inventées.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Bomb Sweeper/Benchmarks/BombSweeper.Validation.cs` et son projet : contrôler les parties, deux dalles, commandes, heure/réveil, pile et savestate ; écrire Results/Captures puis supprimer Benchmarks/Current après consignation.
      - [x] Modifier `Benchmarks/BombSweeper.Validation.cs` : rendre une trame lors des captures du rejeu rapide, puis restaurer le contexte ; remplacer les captures obsolètes `Captures/Maze*.png` et leur résultat incomplet par les preuves A/B correctement rendues.
      - [x] Supprimer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Bomb Sweeper/Benchmarks/`, `Current/` et les éventuels résultats Extended d’essais échoués après consignation ; conserver Results/Captures et les références.
  - [x] Safebuster
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Safebuster/Sources.md`, `jb-63.program`, les deux SVG, la notice et les artworks : identifier le JB-63, les règles de réception/vidage des bombes, les commandes et sorties ; exclure la mélodie originale.
    - [x] Modifier `src/RetroMediaLab.Emulation.Nintendo/Resources/00-Base/Controllers.resx` : supprimer la clé inutilisée `Controllers.GameWatchBombSweeper` ajoutée au lot précédent ; conserver la clé de nom existante `Emulation.Nintendo.Controller.GameWatchBombSweeper`.
    - [x] Créer dans ce dossier `Safebuster.Program.asm` et `Safebuster.Trace.json`, avec les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Safebuster/Benchmarks/Safebuster.Analysis.py` et `Safebuster.Trace.py` : établir les états de jeu et données persistantes.
    - [x] Créer `Boards/MultiScreenVertical/Safebuster/` avec `Safebuster.Board.cs`, Constants, State, Services Game/Routes/Input/Video/Audio/Clock, Tables et Functions : routines fixes JB-63, deux dalles vectorielles, commandes, pile et état versionné ; supprimer les générateurs temporaires du banc après usage.
    - [x] Modifier les catalogues Nintendo/SDK/App et 00-Base ; créer `Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.Safebuster.cs` et les deux PNG Machines/Controllers : appareil, GameInput, Options et images détourées ; réutiliser les traductions existantes.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Safebuster/Safebuster.Tests.FPS.md`, modifier `GameAndWatch.md` : fonctionnement, protocole, résultats et limites, tableaux FPS/temps sans valeurs inventées.
    - [x] Modifier `Boards/MultiScreenVertical/Safebuster/Services/Safebuster.Game.cs` : remplacer le point d’arrêt d’initialisation hérité 800 par DC8, confirmé à 940 ticks par le relevé JB-63.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Safebuster/Benchmarks/Safebuster.Validation.cs` et son projet : contrôler parties A/B, réception/vidage, pertes, heure/réveil, pile, GameInput et savestates ; écrire Results/Captures puis supprimer Benchmarks/Current après consignation.
      - [x] Modifier `Benchmarks/Safebuster.Trace.py`, `Safebuster.Trace.json`, `Benchmarks/Safebuster.Validation.cs` et `Sources.md` : scènes ciblées de vidage à gauche/droite, comparaison panier vide/plein sur la réception suivante et annulation des pertes à 200 points ; compléter Results/Captures avec le module inchangé.
      - [x] Supprimer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Safebuster/Benchmarks/`, `Current/` et les éventuels résultats Extended d’essais échoués après consignation ; conserver Results/Captures et les références.
  - [x] GoldCliff
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/GoldCliff/Sources.md`, `mv-64.program`, les deux SVG, la notice et les artworks : identifier le MV-64, les règles de plates-formes/clefs, Game/Continue, commandes et sorties ; exclure la mélodie originale.
    - [x] Créer dans ce dossier `GoldCliff.Program.asm` et `GoldCliff.Trace.json`, avec les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Gold Cliff/Benchmarks/GoldCliff.Analysis.py` et `GoldCliff.Trace.py` : établir les états de jeu et données persistantes.
    - [x] Créer `Boards/MultiScreenVertical/GoldCliff/` avec `GoldCliff.Board.cs`, Constants, State, Services Game/Routes/Input/Video/Audio/Clock, Tables et Functions : routines fixes MV-64, deux dalles vectorielles, quatre directions/saut, pile et état versionné ; supprimer les générateurs temporaires du banc après usage.
    - [x] Modifier les catalogues Nintendo/SDK/App et 00-Base/en-US/autres langues ; créer `Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.GoldCliff.cs` et les deux PNG Machines/Controllers : appareil, GameInput, Options Game/Continue et images détourées ; réutiliser les traductions communes et Argos pour les clés nouvelles nécessaires.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Gold Cliff/GoldCliff.Tests.FPS.md`, modifier `GameAndWatch.md` : fonctionnement, protocole, résultats et limites, tableaux FPS/temps sans valeurs inventées.
    - [x] Modifier `Benchmarks/GoldCliff.Vectors.py` et `Boards/MultiScreenVertical/GoldCliff/Tables/MultiScreenVertical.GoldCliff.Lcd.bin` : séparer les encres vertes du papier légèrement teinté, puis régénérer les captures avec le module corrigé.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Gold Cliff/Benchmarks/GoldCliff.Validation.cs` et son projet : contrôler départ/Continue, déplacements/saut, pertes et score, heure/réveil, pile, GameInput et savestates ; écrire Results/Captures puis supprimer Benchmarks/Current après consignation.
  - [x] Zelda
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenVertical/Zelda/Sources.md`, `zl-65.program`, les deux SVG et les artworks/notice : identifier règles, commandes et données persistantes, sans télécharger la mélodie.
    - [x] Créer `Zelda.Program.asm` et `Zelda.Trace.json` dans ces références, avec les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Zelda/Benchmarks/Zelda.Analysis.py` et `Zelda.Trace.py` : établir les états de jeu et de pile.
    - [x] Créer `Boards/MultiScreenVertical/Zelda/` avec `Zelda.Board.cs`, Constants, State, Services, Functions et Tables : routines fixes ZL-65, deux dalles vectorielles, commandes, horloge, réveil, pile et savestate versionné.
    - [x] Modifier les catalogues Nintendo/SDK/App et les ressources communes ; créer `Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.Zelda.cs`, `Assets/Machines/GameAndWatchZelda.png` et `App/Assets/Controllers/nintendo-game-watch-zelda.png` : raccordements, GameInput et illustrations détourées, traductions communes réutilisées.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen vertical/Zelda/Zelda.Tests.FPS.md`, modifier `GameAndWatch.md` : commandes, protocole, résultats et limites sans FPS inventés.
    - [x] Modifier `Boards/MultiScreenVertical/Zelda/Services/Zelda.Clock.cs` : conserver aussi le quartet 0x24 associé au record et au dépassement du compteur, afin de ne pas perdre le symbole épée hors session.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen vertical/Zelda/Benchmarks/Zelda.Validation.cs` et son projet : commandes, combat/progression, Continue, pile, horloge et savestates ; écrire Results/Captures puis supprimer Benchmarks/Current après consignation.
- [x] Multi Screen horizontal
  - [x] MarioBros
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenHorizontal/MarioBros/Sources.md`, `mw-56`, les deux SVG et les artworks/notice : identifier commandes, règles et pile du MW-56.
    - [x] Créer `MarioBros.Program.asm` et `MarioBros.Trace.json` dans ces références, avec les helpers temporaires `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen horizontal/Mario Bros/Benchmarks/MarioBros.Analysis.py` et `MarioBros.Trace.py` : établir les états de jeu et données persistantes.
    - [x] Créer `Boards/MultiScreenHorizontal/MarioBros/` avec `MarioBros.Board.cs`, Constants, State, Services, Functions et Tables : routines fixes, deux dalles horizontales vectorielles, quatre boutons de jeu, horloge/réveil, pile et savestate.
    - [x] Modifier les catalogues Nintendo/SDK/App et les ressources communes ; créer `Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.MarioBros.cs`, `Assets/Machines/GameAndWatchMarioBros.png` et `App/Assets/Controllers/nintendo-game-watch-mario-bros.png` : raccordements, GameInput et illustrations détourées, traductions communes.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen horizontal/Mario Bros/MarioBros.Tests.FPS.md`, modifier `GameAndWatch.md` : commandes, protocole, résultats et limites sans FPS inventés.
    - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen horizontal/Mario Bros/Benchmarks/MarioBros.Validation.cs` et son projet : parties A/B, caisses, commandes, pile, horloge et savestates ; écrire Results/Captures puis supprimer Benchmarks/Current après consignation.
  - [x] RainShower
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenHorizontal/RainShower/Sources.md`, `lp-57`, les deux SVG et les références d’artwork/notice ; créer le téléchargement temporaire dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen horizontal/Rain Shower/Benchmarks/RainShower.Reference.py`, puis le supprimer après utilisation : vérifier les empreintes, le SM510, les commandes et les règles propres au LP-57.
    - [x] Créer dans ce même banc `RainShower.Analysis.py` et `RainShower.Trace.py`, puis écrire dans les références `RainShower.Program.asm` et les relevés des parcours : établir initialisation, entrées, score, horloge, réveil et records sans reprendre arbitrairement les adresses MW-56 ; supprimer les helpers après consignation.
    - [x] Créer `Boards/MultiScreenHorizontal/RainShower/RainShower.Board.cs`, `Constants/RainShower.Constants.cs`, `State/RainShower.Game.State.cs`, `RainShower.Board.State.cs`, `Services/RainShower.Game.cs`, `RainShower.Input.cs`, `RainShower.Video.cs`, `RainShower.Audio.cs`, `RainShower.Clock.cs`, `Tables/RainShower.Fixed.Program.cs` : appeler le SM510 autonome, fournir le programme LP-57, raccorder S1/S2/S3, conserver la dalle et l’audio dans la board ; contexte courant uniquement.
    - [x] Créer `Benchmarks/RainShower.Vectors.py`, `Boards/MultiScreenHorizontal/RainShower/Tables/RainShower.Lcd.Paths.cs` et `MultiScreenHorizontal.RainShower.Lcd.bin` : appliquer les transformations et tous les identifiants LCD, vectoriser les décors imprimés puis vérifier la capture tout allumé ; supprimer le convertisseur temporaire après consignation.
    - [x] Modifier les catalogues Nintendo, les ressources 00-Base puis les traductions nécessaires, les bindings GameInput et les profils App ; créer les deux illustrations Machines/Controllers et `Functions/RainShower.Input.Functions.cs` : enregistrer le LP-57 avec un pad directionnel/L-R et Options.
    - [x] Créer le banc `Benchmarks/RainShower.Validation.cs` et son projet, écrire les résultats dans `Results/` et les images dans `Captures/` : contrôler A/B, déplacement, L/R, pile, horloge et restauration ; supprimer Benchmarks/Current après consignation.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen horizontal/Rain Shower/RainShower.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : consigner comportements établis, mesures et limites.
  - [x] Lifeboat
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/MultiScreenHorizontal/Lifeboat/Sources.md`, `tc-58`, les deux SVG et les références d’artwork/notice ; créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen horizontal/Lifeboat/Benchmarks/Lifeboat.Reference.py` pour leur récupération vérifiée, puis le supprimer après usage.
    - [x] Créer dans ce même banc `Lifeboat.Analysis.py` et `Lifeboat.Trace.py`, puis écrire dans les références `Lifeboat.Program.asm`, `Lifeboat.Program.json` et les parcours de contrôle : établir les données propres au TC-58 ; supprimer les helpers après consignation.
    - [x] Créer sous `Boards/MultiScreenHorizontal/Lifeboat/` `Lifeboat.Board.cs`, `Constants/Lifeboat.Constants.cs`, `State/Lifeboat.Game.State.cs`, `Lifeboat.Board.State.cs`, `Services/Lifeboat.Game.cs`, `Lifeboat.Input.cs`, `Lifeboat.Video.cs`, `Lifeboat.Audio.cs`, `Lifeboat.Clock.cs`, `Tables/Lifeboat.Fixed.Program.cs` : appeler le SM510, fournir le programme fixe TC-58, raccorder S1/S2, conserver la dalle/audio dans la board ; pile capturée à une frontière firmware stable sans modifier l’état courant, formats courants seulement.
    - [x] Créer `Benchmarks/Lifeboat.Vectors.py`, `Tables/Lifeboat.Lcd.Paths.cs`, `Lifeboat.Lcd.Bindings.cs` et `MultiScreenHorizontal.Lifeboat.Lcd.bin` : appliquer les transformations et les titres LCD, caler les décors imprimés ; supprimer le convertisseur temporaire après capture de contrôle.
    - [x] Créer `Functions/Lifeboat.Configuration.cs` et `Lifeboat.Input.Functions.cs`, modifier les catalogues Nintendo/SDK/App et 00-Base, créer `Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.Lifeboat.cs` et les illustrations Machines/Controllers : jeu fixe, gauche/droite et Options via GameInput, traductions communes existantes.
    - [x] Créer `Benchmarks/Lifeboat.Validation.cs` et son projet, écrire Results/Captures : comparer les 330 étapes de RAM A/B, vérifier entrées, rejeu, horloge, réveil et records persistants pendant le maintien B ; supprimer Benchmarks/Current après consignation.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/Multi Screen horizontal/Lifeboat/Lifeboat.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : consigner résultats, captures et limites.
- [ ] New Wide Screen
  - [x] DonkeyKongJr
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/DonkeyKongJr/Sources.md`, `dj-101`, `gnw_dkjr.svg` et les références d’artwork/notice ; créer le téléchargement temporaire dans `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Donkey Kong Jr/Benchmarks/DonkeyKongJr.Reference.py`, vérifier les empreintes puis supprimer ce helper après utilisation.
    - [x] Créer dans ce même banc `DonkeyKongJr.Analysis.py` et `DonkeyKongJr.Trace.py`, puis écrire dans les références le programme désassemblé, les descripteurs et parcours de contrôle : établir les entrées, l’initialisation, l’horloge et les records propres au DJ-101 ; supprimer les helpers après consignation.
    - [x] Créer sous `Boards/NewWideScreen/DonkeyKongJr/` `DonkeyKongJr.Board.cs`, `Constants/DonkeyKongJr.Constants.cs`, `State/DonkeyKongJr.Game.State.cs`, `DonkeyKongJr.Board.State.cs`, `Services/DonkeyKongJr.Game.cs`, `DonkeyKongJr.Input.cs`, `DonkeyKongJr.Video.cs`, `DonkeyKongJr.Audio.cs`, `DonkeyKongJr.Clock.cs`, `Tables/DonkeyKongJr.Fixed.Program.cs` : SM510 autonome, programme fixe DJ-101, S1 saut/S2 directions/S3 options, horloge et pile propres, état courant uniquement.
    - [x] Créer `Benchmarks/DonkeyKongJr.Vectors.py`, `Tables/DonkeyKongJr.Lcd.Paths.cs`, `DonkeyKongJr.Lcd.Bindings.cs` et `NewWideScreen.DonkeyKongJr.Lcd.bin` : récupérer les tracés LCD avec toutes leurs transformations, composer le décor imprimé en vecteurs, écrire une capture tout allumé ; supprimer le convertisseur après validation.
    - [x] Créer `Functions/DonkeyKongJr.Configuration.cs`, `Functions/DonkeyKongJr.Input.Functions.cs`, le profil App et les illustrations Machines/Controllers ; modifier les catalogues Nintendo/SDK/App et 00-Base pour le DJ-101, réutiliser les traductions communes des directions, saut et options.
    - [x] Créer `Benchmarks/DonkeyKongJr.Validation.cs` et son projet : comparer les parcours RAM à la référence, vérifier A/B, saut/directions, état, horloge et pile ; écrire Results/Captures puis supprimer les helpers et Current après consignation.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/New Wide Screen/Donkey Kong Jr/DonkeyKongJr.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : matériel, commandes, contrôles et limites ; conserver les FPS non mesurés vides.
  - [x] MariosCementFactory
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/MariosCementFactory/Sources.md`, `ml-102_577`, `gnw_mariocm.svg` et les références d'artwork/notice ; créer le téléchargement temporaire dans `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Mario’s Cement Factory/Benchmarks/MariosCementFactory.Reference.py`, vérifier les empreintes puis supprimer ce helper après utilisation.
    - [x] Créer dans ce même banc `MariosCementFactory.Analysis.py` et `MariosCementFactory.Trace.py`, puis écrire dans les références les descripteurs, le désassemblage et les parcours de contrôle : établir reset, entrées, score, records, horloge et pile propres au ML-102 ; supprimer les helpers après consignation.
    - [x] Créer sous `Boards/NewWideScreen/MariosCementFactory/` `MariosCementFactory.Board.cs`, `Constants/MariosCementFactory.Constants.cs`, `State/MariosCementFactory.Game.State.cs`, `MariosCementFactory.Board.State.cs`, `Services/MariosCementFactory.Game.cs`, `MariosCementFactory.Input.cs`, `MariosCementFactory.Video.cs`, `MariosCementFactory.Audio.cs`, `MariosCementFactory.Clock.cs` et `Tables/MariosCementFactory.Fixed.Program.cs` : appeler le SM510 autonome, programme fixe ML-102, S1 gauche/droite/ouverture et S2 options, état courant seulement.
    - [x] Créer `Benchmarks/MariosCementFactory.Vectors.py`, `Tables/MariosCementFactory.Lcd.Paths.cs`, `MariosCementFactory.Lcd.Bindings.cs` et `NewWideScreen.MariosCementFactory.Lcd.bin` : convertir tous les groupes LCD et le décor imprimé en vecteurs, contrôler la capture tout allumé, supprimer le convertisseur après consignation.
    - [x] Créer `Functions/MariosCementFactory.Configuration.cs`, `MariosCementFactory.Input.Functions.cs`, le profil App et les illustrations Machines/Controllers ; modifier catalogues Nintendo/SDK/App et 00-Base, réutiliser les traductions communes de gauche/droite/ouverture/options.
    - [x] Créer `Benchmarks/MariosCementFactory.Validation.cs` et son projet : parcours RAM de référence A/B, commandes, images/PCM, état, horloge, pile et cœur RML ; écrire Results/Captures puis supprimer helpers et Current.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/New Wide Screen/Mario’s Cement Factory/MariosCementFactory.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : matériel, commandes, résultats et limites sans FPS inventés.
  - [x] Manhole
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/Manhole/Sources.md`, `nh-103`, `gnw_manhole.svg` et les références d'artwork/notice ; créer `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Manhole/Benchmarks/Manhole.Reference.py` pour leur récupération vérifiée, puis le supprimer après usage.
    - [x] Créer dans ce même banc `Manhole.Analysis.py` et `Manhole.Trace.py`, puis écrire dans les références le désassemblage, les descripteurs et parcours A/B : établir les entrées, l'initialisation, l'horloge et les records propres au NH-103 ; supprimer les helpers après consignation.
    - [x] Créer sous `Boards/NewWideScreen/Manhole/` `Manhole.Board.cs`, `Constants/Manhole.Constants.cs`, `State/Manhole.Game.State.cs`, `Manhole.Board.State.cs`, `Services/Manhole.Game.cs`, `Manhole.Input.cs`, `Manhole.Video.cs`, `Manhole.Audio.cs`, `Manhole.Clock.cs` et `Tables/Manhole.Fixed.Program.cs` : appeler le SM510 autonome, programme fixe NH-103, S1 quatre positions et S2 options ; identité distincte GameAndWatchManholeNewWideScreen.
    - [x] Créer `Benchmarks/Manhole.Vectors.py`, `Tables/Manhole.Lcd.Paths.cs`, `Manhole.Lcd.Bindings.cs` et `NewWideScreen.Manhole.Lcd.bin` : convertir tous les groupes LCD et le décor imprimé en vecteurs ; contrôler la capture tout allumé et supprimer le convertisseur après consignation.
    - [x] Créer `Functions/Manhole.Configuration.cs`, `Manhole.Input.Functions.cs`, le profil App et les illustrations Machines/Controllers ; modifier catalogues Nintendo/SDK/App et 00-Base avec des identifiants distincts du Gold ; réutiliser les traductions communes des quatre positions et Options.
    - [x] Créer `Benchmarks/Manhole.Validation.cs` et son projet : comparer la RAM A/B, vérifier les commandes, images/PCM, état, horloge, pile et cœur RML ; écrire Results/Captures puis supprimer helpers et Current.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/New Wide Screen/Manhole/Manhole.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : matériel, commandes, résultats et limites sans FPS inventés.
  - [x] TropicalFish
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/TropicalFish/Sources.md`, `tf-104`, `gnw_tfish.svg` et les références d'artwork/notice ; créer `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Tropical Fish/Benchmarks/TropicalFish.Reference.py` pour leur récupération vérifiée, puis le supprimer après usage.
    - [x] Créer dans ce même banc `TropicalFish.Analysis.py` et `TropicalFish.Trace.py`, puis écrire dans les références le désassemblage, les descripteurs et parcours A/B : établir les entrées, l'initialisation, l'horloge et les records propres au TF-104 ; supprimer les helpers après consignation.
    - [x] Créer sous `Boards/NewWideScreen/TropicalFish/` `TropicalFish.Board.cs`, `Constants/TropicalFish.Constants.cs`, `State/TropicalFish.Game.State.cs`, `TropicalFish.Board.State.cs`, `Services/TropicalFish.Game.cs`, `TropicalFish.Input.cs`, `TropicalFish.Video.cs`, `TropicalFish.Audio.cs`, `TropicalFish.Clock.cs` et `Tables/TropicalFish.Fixed.Program.cs` : appeler le SM510 autonome, programme fixe TF-104, S1 gauche/droite et S2 options.
    - [x] Créer `Benchmarks/TropicalFish.Vectors.py`, `Tables/TropicalFish.Lcd.Paths.cs`, `TropicalFish.Lcd.Bindings.cs` et `NewWideScreen.TropicalFish.Lcd.bin` : convertir tous les groupes LCD et le décor imprimé en vecteurs ; contrôler la capture tout allumé et supprimer le convertisseur après consignation.
    - [x] Créer `Functions/TropicalFish.Configuration.cs`, `TropicalFish.Input.Functions.cs`, le profil App et les illustrations Machines/Controllers ; modifier catalogues Nintendo/SDK/App et 00-Base, réutiliser les traductions communes gauche/droite/Options.
    - [x] Créer `Benchmarks/TropicalFish.Validation.cs`, `TropicalFish.Validation.Main.cs` et son projet : comparer la RAM A/B, vérifier commandes, images/PCM, état, horloge, pile et cœur RML ; intercepter les erreurs au point d’entrée avec diagnostic et code de sortie non nul, sans désactiver les contrôles ni laisser de processus ; écrire Results/Captures puis supprimer helpers et Current.
    - [x] Créer `docs/project/emulations/Nintendo/Game & Watch/New Wide Screen/Tropical Fish/TropicalFish.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : matériel, commandes, résultats et limites sans FPS inventés.
  - [ ] SuperMarioBros
    - [x] Créer `artifacts/References/Machines/Nintendo/GameAndWatch/NewWideScreen/SuperMarioBros/Sources.md`, `ym-105.program`, `gnw_smbn.svg` et les références d'artwork/notice ; créer `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Super Mario Bros/Benchmarks/SuperMarioBros.Reference.py` pour récupérer uniquement programme, tracés et documentation avec empreintes vérifiées, puis le supprimer après usage. Les données musicales originales doivent provenir d'un fichier fourni ou d'une bibliothèque autorisée ; leur chemin local est demandé.
    - [ ] Créer dans ce même banc `SuperMarioBros.Analysis.py` et `SuperMarioBros.Trace.py`, puis écrire dans les références le désassemblage, les descripteurs et parcours de contrôle : établir SM511, initialisation, entrées, horloge et records propres au YM-105 ; ne pas inventer les données sonores manquantes ; supprimer les helpers après consignation.
    - [ ] Créer sous `Boards/NewWideScreen/SuperMarioBros/` `SuperMarioBros.Board.cs`, `Constants/SuperMarioBros.Constants.cs`, `State/SuperMarioBros.Game.State.cs`, `SuperMarioBros.Board.State.cs`, `Services/SuperMarioBros.Game.cs`, `SuperMarioBros.Input.cs`, `SuperMarioBros.Video.cs`, `SuperMarioBros.Audio.cs`, `SuperMarioBros.Clock.cs` et `Tables/SuperMarioBros.Fixed.Program.cs` : appeler le SM511 autonome avec le programme fixe et les données sonores autorisées, S1 fonctions/S2 directions/S3 saut ; état courant uniquement.
    - [ ] Créer `Benchmarks/SuperMarioBros.Vectors.py`, `Tables/SuperMarioBros.Lcd.Paths.cs`, `SuperMarioBros.Lcd.Bindings.cs` et `NewWideScreen.SuperMarioBros.Lcd.bin` : convertir tous les groupes LCD et le décor imprimé en vecteurs ; contrôler la capture tout allumé et supprimer le convertisseur après consignation.
    - [ ] Créer `Functions/SuperMarioBros.Configuration.cs`, `SuperMarioBros.Input.Functions.cs`, le profil App et les illustrations Machines/Controllers ; modifier catalogues Nintendo/SDK/App et 00-Base après validation, réutiliser les traductions communes des directions, saut et fonctions.
    - [ ] Créer `Benchmarks/SuperMarioBros.Validation.cs`, `SuperMarioBros.Validation.Main.cs` et son projet : comparer la RAM de référence, vérifier commandes, jeu, images/PCM, état, horloge, pile et cœur RML ; conserver diagnostic et code d'échec sans exception non interceptée ; écrire Results/Captures puis supprimer helpers et Current.
    - [ ] Créer `docs/project/emulations/Nintendo/Game & Watch/New Wide Screen/Super Mario Bros/SuperMarioBros.Tests.FPS.md`, modifier `GameAndWatch.md` et `Sources.md` : matériel, commandes, résultats et limites sans FPS inventés ; ne pas déclarer les parcours sonores validés tant que leurs données manquent.
  - [ ] Climber
    - [ ] Créer `Boards/NewWideScreen/Climber/Climber.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] BalloonFight
    - [ ] Créer `Boards/NewWideScreen/BalloonFight/BalloonFight.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] MarioTheJuggler
    - [ ] Créer `Boards/NewWideScreen/MarioTheJuggler/MarioTheJuggler.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
- [ ] Table Top
  - [ ] DonkeyKongJr
    - [ ] Créer `Boards/TableTop/DonkeyKongJr/DonkeyKongJr.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] MariosCementFactory
    - [ ] Créer `Boards/TableTop/MariosCementFactory/MariosCementFactory.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] Snoopy
    - [ ] Créer `Boards/TableTop/Snoopy/Snoopy.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] Popeye
    - [ ] Créer `Boards/TableTop/Popeye/Popeye.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
- [ ] Panorama Screen
  - [ ] Snoopy
    - [ ] Créer `Boards/PanoramaScreen/Snoopy/Snoopy.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] Popeye
    - [ ] Créer `Boards/PanoramaScreen/Popeye/Popeye.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] DonkeyKongJr
    - [ ] Créer `Boards/PanoramaScreen/DonkeyKongJr/DonkeyKongJr.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] MariosBombsAway
    - [ ] Créer `Boards/PanoramaScreen/MariosBombsAway/MariosBombsAway.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] MickeyMouse
    - [ ] Créer `Boards/PanoramaScreen/MickeyMouse/MickeyMouse.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] DonkeyKongCircus
    - [ ] Créer `Boards/PanoramaScreen/DonkeyKongCircus/DonkeyKongCircus.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
- [ ] Super Color
  - [ ] SpitballSparky
    - [ ] Créer `Boards/SuperColor/SpitballSparky/SpitballSparky.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] CrabGrab
    - [ ] Créer `Boards/SuperColor/CrabGrab/CrabGrab.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
- [ ] Micro VS. System
  - [ ] Boxing
    - [ ] Créer `Boards/MicroVsSystem/Boxing/Boxing.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] DonkeyKong3
    - [ ] Créer `Boards/MicroVsSystem/DonkeyKong3/DonkeyKong3.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] DonkeyKongHockey
    - [ ] Créer `Boards/MicroVsSystem/DonkeyKongHockey/DonkeyKongHockey.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
- [ ] Crystal Screen
  - [ ] SuperMarioBros
    - [ ] Créer `Boards/CrystalScreen/SuperMarioBros/SuperMarioBros.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] Climber
    - [ ] Créer `Boards/CrystalScreen/Climber/Climber.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
  - [ ] BalloonFight
    - [ ] Créer `Boards/CrystalScreen/BalloonFight/BalloonFight.Board.cs` et les fichiers de responsabilités associés : appareil autonome, règles propres, écran, audio, commandes, horloge et état. Compléter avant exécution les actions de raccordement et de validation avec leurs chemins précis.
- [ ] Édition spéciale YM-901
  - [ ] Modifier `docs/project/emulations/Nintendo/Game & Watch/GameAndWatch.md` : établir les différences matérielles et graphiques avec YM-105 et YM-801, identifier les éventuelles implémentations déjà présentes et documenter la décision.
  - [ ] Créer, si l’appareil est distinct comme prévu au catalogue, `Boards/SpecialEdition/SuperMarioBrosYm901/SuperMarioBrosYm901.Board.cs` et ses raccordements propres à partir des différences établies.
- [ ] Livraison complète
  - [ ] Modifier les fiches machine : conserver les résultats et protocoles vérifiés, sans inventer des FPS.
  - [ ] Construire `build/DebugOptimized/Retro Media Lab/retromedialab.exe` et les 24 modules par `scripts/local-building.cmd --building=debugoptimized --modules=A`, puis vérifier les fichiers produits et les images livrées.
  - [ ] Modifier ce document : cocher uniquement les réalisations effectives ; mettre ensuite l’objectif en pause selon la demande utilisateur.

Les chemins `Boards/` ci-dessus sont relatifs à `src/RetroMediaLab.Emulation.Nintendo/Emulators/NintendoEmu/Machines/GameAndWatch/`.

## Corrections demandées pendant la réalisation

Demande courante de l’utilisateur : ranger les profils Nintendo par machine et reprendre le détourage des PNG récents défectueux, sans modifier les images déjà validées. Le classement est réalisé. Le détourage par script conserve les pixels des consoles et corrige ensemble les doubles Machines/Controllers ainsi que leurs zones de boutons.

- [x] Classement des profils Nintendo
  - [x] Déplacer `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/Nintendo.GameAndWatch.*.cs` dans `Profiles/Nintendo/GameAndWatch/`, sans changer leur contenu ni leur namespace partagé.
  - [x] Déplacer les fichiers `Nintendo.ColorTvGame6.cs`, `Nintendo.ColorTvGame15.cs`, `Nintendo.BlockKuzushi.cs`, `Nintendo.Racing112.cs` et `Nintendo.ComputerTvGame.cs` dans les sous-dossiers de leur machine sous `Profiles/Nintendo/`.
  - [x] Modifier les chemins futurs de profils dans ce document : créer désormais Black Jack dans `Profiles/Nintendo/GameAndWatch/` ; vérifier l’inclusion récursive et les empreintes des fichiers déplacés.
- [x] Détourage des PNG récents
  - [x] Modifier `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchPinball.png` et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-pinball.png` : supprimer le fond extérieur opaque et son padding, conserver intégralement le matériel représenté et ses inscriptions.
    - [x] Modifier ces deux PNG après contrôle visuel du détourage et de la conservation des détails.
    - [x] Modifier `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.Pinball.cs` : recalculer les zones des boutons selon le cadrage final, sans changer les commandes.
  - [x] Modifier `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchDonkeyKong.png` et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-donkey-kong.png` : supprimer le fond extérieur opaque et son padding, conserver intégralement le matériel représenté et ses inscriptions.
    - [x] Modifier ces deux PNG après contrôle visuel du détourage et de la conservation des détails.
    - [x] Modifier `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.DonkeyKong.cs` : recalculer les zones des boutons selon le cadrage final, sans changer les commandes.
  - [x] Modifier `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchMickeyAndDonald.png` et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-mickey-and-donald.png` : supprimer le fond extérieur opaque et son padding, conserver intégralement le matériel représenté et ses inscriptions.
    - [x] Modifier ces deux PNG après contrôle visuel du détourage et de la conservation des détails.
    - [x] Modifier `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.MickeyAndDonald.cs` : recalculer les zones des boutons selon le cadrage final, sans changer les commandes.
  - [x] Modifier `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchGreenHouse.png` et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-green-house.png` : supprimer le fond extérieur opaque et son padding, conserver intégralement le matériel représenté et ses inscriptions.
    - [x] Modifier ces deux PNG après contrôle visuel du détourage et de la conservation des détails.
    - [x] Modifier `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.GreenHouse.cs` : recalculer les zones des boutons selon le cadrage final, sans changer les commandes.
  - [x] Modifier `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchDonkeyKongII.png` et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-donkey-kong-ii.png` : supprimer le fond extérieur opaque et son padding, conserver intégralement le matériel représenté et ses inscriptions.
    - [x] Modifier ces deux PNG après contrôle visuel du détourage et de la conservation des détails.
    - [x] Modifier `src/RetroMediaLab.App/Theme/Base/Views/Controls/Options/ControllerVisualization/Profiles/Nintendo/GameAndWatch/Nintendo.GameAndWatch.DonkeyKongII.cs` : recalculer les zones des boutons selon le cadrage final, sans changer les commandes.

Les cinq PNG récents opaques identifiés pour correction sont `GameAndWatchDonkeyKong.png`, `GameAndWatchMickeyAndDonald.png`, `GameAndWatchGreenHouse.png`, `GameAndWatchDonkeyKongII.png` et `GameAndWatchPinball.png`, avec leur double `nintendo-game-watch-*.png` côté Controllers. Les images Silver/Gold déjà validées et les autres PNG correctement détourés restent conservés.

Détourage : le premier lot généré est écarté car certains détails et inscriptions sont altérés. Aucun PNG de production remplacé par ce lot. La correction doit conserver les appareils et leurs commandes.

Détourage corrigé : cinq paires Machines/Controllers identiques, alpha extérieur 0, pixels matériels conservés et zones des boutons recalées au cadrage. Contrôle visuel des cinq fichiers Controllers effectué. Les 291 autres PNG des deux dossiers restent identiques.

## Correction de la séparation puces/boards

Demande explicite : fournir toutes les puces manquantes et corriger les raccordements, au-delà de la seule référence SM512. Cette conformité reste nécessaire avant de déclarer l'ensemble livré. Les résultats fonctionnels précédents ne valident pas cette séparation.

- [x] Modifier ce document : inventorier les références des puces déclarées et vérifier leur présence et leur instanciation effective dans les boards actuelles.
- [ ] Famille Sharp SM51x
  - [x] Créer `src/RetroMediaLab.Chips/CPU/Sharp/SM51x/Common/Interfaces/ISm51x.Pins.cs` et `Contracts/Sm51x.FixedProgram.cs` : contrat matériel de broches et programme fixe fourni par le propriétaire ; aucune dépendance vers Emulation ni jeu particulier.
  - [x] Créer sous `src/RetroMediaLab.Chips/CPU/Sharp/SM51x/Common/` les fichiers `Constants/Sm51x.Constants.cs`, `Enums/Sm51x.Instruction.cs`, `State/Sm51x.State.cs` et `Services/Sm51x.Execution.cs`, `Sm51x.Lcd.cs`, `Sm51x.Clock.cs`, `Sm51x.Context.cs` : état CPU et fonctions matérielles internes partagés uniquement entre les modèles réellement compatibles.
  - [x] Créer `src/RetroMediaLab.Chips/CPU/Sharp/SM510/Services/Sm510.cs`, `SM511/Services/Sm511.cs` et `SM512/Services/Sm512.cs` : trois composants matériels distincts, API publique encapsulée, paramètres et différences internes justifiés par les références.
  - [x] Déplacer `src/RetroMediaLab.Chips/CPU/Sharp/SM51x/Common/` vers `src/RetroMediaLab.Chips/CPU/Sharp/Common/SM51x/` : nommer clairement le code partagé, corriger les namespaces et les imports des trois modèles ; aucune puce ne possède ni n'appelle une autre puce.
  - [x] Déplacer `Sharp/Common/SM51x/` vers `Sharp/SM51x/Common/` et `Sharp/SM510/`, `Sharp/SM511/`, `Sharp/SM512/` vers les sous-dossiers correspondants de `Sharp/SM51x/` : respecter la famille et ses modèles, corriger tous les namespaces concernés puis supprimer les dossiers devenus vides.
- [ ] Raccordements de tous les modèles Game & Watch
  - [x] Modifier `Boards/MultiScreenHorizontal/MarioBros/MarioBros.Board.cs`, `State/MarioBros.Game.State.cs` et `Services/MarioBros.Game.cs`, `MarioBros.Input.cs`, `MarioBros.Video.cs`, `MarioBros.Audio.cs`, `MarioBros.Clock.cs` : confier l'exécution, la mémoire et les broches au SM510 ; conserver la dalle physique, les commandes, l'audio et la pile dans la board.
  - [x] Remplacer `Boards/MultiScreenHorizontal/MarioBros/Services/MarioBros.Routes.cs` par `Tables/MarioBros.Fixed.Program.cs` : conserver le programme fixe comme descripteur immuable, supprimer les fonctions CPU de la board.
  - [x] Modifier `Boards/MultiScreenHorizontal/MarioBros/State/MarioBros.Board.State.cs` : sauvegarder le contexte opaque de la puce, les entrées, la dalle et l'audio de la machine ; contrôler la restauration et consigner le changement de format.
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen horizontal/Mario Bros/Benchmarks/MarioBros.Vectors.py` et `Boards/MultiScreenHorizontal/MarioBros/Tables/MultiScreenHorizontal.MarioBros.Lcd.bin` : prendre tous les éléments LCD identifiés par `title`, appliquer leurs matrices SVG héritées et les références `use` ; régénérer les captures de contrôle.
  - [ ] Modifier les fichiers des boards SM510/SM511/SM512 inventoriées ci-dessous : retirer les états CPU et fonctions matérielles locales, appeler la puce propriétaire et conserver le firmware fixe, les entrées/sorties, la composition vidéo et la pile propres à chaque appareil ; préserver les résultats existants.
  - [ ] Modifier les boards SM5A inventoriées ci-dessous : réutiliser le SM5A autonome existant lorsque la board reproduit encore ses fonctions internes ; vérifier les éventuelles lacunes nécessaires sans créer une seconde puce concurrente.
  - [ ] Modifier les tâches et raccordements des appareils restant à réaliser : identifier la référence matérielle avant création, traiter les modèles Table Top encore incertains à partir de leurs propres sources et ne pas inventer une autre puce.
- [ ] Validation et consignation
  - [ ] Créer les bancs temporaires nécessaires sous `artifacts/Tests_Chips/Sharp/SM51x/Benchmarks/` et compléter les bancs de machines concernés : vérifier état CPU, entrées/sorties, LCD, son, horloge, pile et restauration, puis écrire leurs résultats et supprimer les bancs et sorties temporaires.
  - [ ] Modifier ce document et les fiches machine : consigner les raccordements réellement corrigés, les contrôles exécutés et les limites ; effectuer la livraison complète prévue seulement après ces corrections.

### Inventaire courant des boards

| Board | Puce déclarée | Implémentation dans Chips | Instanciation trouvée dans la board |
| --- | --- | --- | --- |
| `Gold\Helmet` | SM5A | Présente | Non |
| `Gold\Lion` | SM5A | Présente | Non |
| `Gold\Manhole` | SM5A | Présente | Non |
| `MultiScreenHorizontal\MarioBros` | SM510 | Présente et contrôlée | Oui |
| `MultiScreenHorizontal\RainShower` | SM510 | Présente et contrôlée | Oui |
| `MultiScreenHorizontal\Lifeboat` | SM510 | Présente et contrôlée | Oui |
| `MultiScreenVertical\BlackJack` | SM512 | Créée, validation en cours | Non |
| `MultiScreenVertical\BombSweeper` | SM512 | Créée, validation en cours | Non |
| `MultiScreenVertical\DonkeyKong` | SM510 | Créée, validation en cours | Non |
| `MultiScreenVertical\DonkeyKongII` | SM510 | Créée, validation en cours | Non |
| `MultiScreenVertical\GoldCliff` | SM512 | Créée, validation en cours | Non |
| `MultiScreenVertical\GreenHouse` | SM510 | Créée, validation en cours | Non |
| `MultiScreenVertical\MickeyAndDonald` | SM510 | Créée, validation en cours | Non |
| `MultiScreenVertical\OilPanic` | SM510 | Créée, validation en cours | Non |
| `MultiScreenVertical\Pinball` | SM511 | Créée, validation en cours | Non |
| `MultiScreenVertical\Safebuster` | SM511 | Créée, validation en cours | Non |
| `MultiScreenVertical\Squish` | SM510 | Créée, validation en cours | Non |
| `MultiScreenVertical\Zelda` | SM512 | Créée, validation en cours | Non |
| `Silver\Ball` | SM5A | Présente | Non |
| `Silver\Fire` | SM5A | Présente | Non |
| `Silver\Flagman` | SM5A | Présente | Non |
| `Silver\Judge` | SM5A | Présente | Non |
| `Silver\Vermin` | SM5A | Présente | Non |
| `WideScreen\Chef` | SM5A | Présente | Non |
| `WideScreen\Egg` | SM5A | Présente | Non |
| `WideScreen\Fire` | SM5A | Présente | Non |
| `WideScreen\FireAttack` | SM510 | Créée, validation en cours | Non |
| `WideScreen\MickeyMouse` | SM5A | Présente | Non |
| `WideScreen\Octopus` | SM5A | Présente | Non |
| `WideScreen\Parachute` | SM5A | Présente | Non |
| `WideScreen\Popeye` | SM5A | Présente | Non |
| `WideScreen\SnoopyTennis` | SM510 | Créée, validation en cours | Non |
| `WideScreen\TurtleBridge` | SM510 | Créée, validation en cours | Non |

La table locale de référence `artifacts/References/Machines/Nintendo/GameAndWatch/Silver/Ball/hh_sm510.cpp` identifie les quatre familles SM5A, SM510, SM511 et SM512 pour les classiques du périmètre. Elle marque encore certaines identifications Table Top comme supposées : ces indications ne constituent pas une confirmation matérielle. Le prototype Tetris Jr. et le remake Ball de 2010 ne font pas partie du lot demandé.

### Premier contrôle autonome des SM51x

Les trois composants sont créés sous `src/RetroMediaLab.Chips/CPU/Sharp/SM51x/SM510`, `SM511` et `SM512`. Le code commun de famille est dans `SM51x/Common` ; aucune puce ne référence un autre modèle. L'état CPU reste privé au composant propriétaire ; les broches, le programme fixe et les contextes copiés constituent les contrats d'échange.

Compilation Chips DebugOptimized réussie sans avertissement. 29 contrôles autonomes réussis : initialisation SM510 à 832 ticks, 490 étapes comparées sur toute la RAM avec les parcours Mario Bros. A/B, rejouabilité et refus atomique des états invalides, banques LCD distinctes SM511/SM512, calcul/adressage, W/PTW et contrôleur sonore sur des données synthétiques non musicales. Ces contrôles ne remplacent ni les campagnes complètes SM511/SM512, ni les vérifications de chaque instruction, ni le raccordement des machines, encore à effectuer.

Résultats : `artifacts/Tests_Chips/Sharp/SM51x/Results/Sm51x.Validation.DebugOptimized.json`. Les fichiers temporaires du banc restent utilisés pour les raccordements en cours et seront supprimés après la campagne. Les anciens dossiers `Sharp/Common`, `Sharp/SM510`, `Sharp/SM511`, `Sharp/SM512` ont été retirés après déplacement ; aucun dossier vide ne subsiste sous Sharp à ce contrôle.

Assembly Chips contrôlée : SHA-256 `ab566abb2cd9d21f6a27ec90e05951d2fc4a871f03aa3fd0a773a8184bc37631`.

### Suppression de la compatibilité ancienne demandée

- [x] Retirer les lecteurs et validations des anciens formats.
  - [x] Supprimer `Sm51x.Context.Legacy.cs` et `MarioBros.Board.State.Legacy.cs`, puis modifier `Sm51x.Context.cs` et `MarioBros.Board.State.cs` pour accepter uniquement leur format courant.
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Multi Screen horizontal/Mario Bros/Benchmarks/MarioBros.Validation.cs` pour retirer les exports et contrôles de migration ; supprimer les fichiers temporaires correspondants dans `Current/`.
  - [x] Modifier ce document pour retirer la tâche de création des importeurs annulée.

## Priorité utilisateur : FPS de tous les Game & Watch implémentés

Campagne demandée maintenant, avant la reprise de Donkey Kong Jr. New Wide Screen et du reste du lot. Périmètre mesuré : les 33 boards Game & Watch existantes au moment de la demande, uniquement ; les quatre New Wide Screen ajoutés ensuite n’ont pas encore de mesure FPS. Les autres machines Nintendo et les autres marques sont exclues.

- [ ] Mesures des 33 appareils en DebugOptimized ; Debug/Release reportés à la demande utilisateur, nettoyage commun après la correction Fire.
  - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Benchmarks/GameAndWatch.Fps.Manifest.json`, `GameAndWatch.Fps.csproj` et `GameAndWatch.Fps.cs` : inventaire exhaustif des 33 modèles présents lors des mesures, scènes A/B ou jeu unique à états courants, entrées préenregistrées, rejeu déterministe et empreintes image/PCM ; réutiliser les bancs Ball/Flagman existants.
  - [x] Créer puis supprimer `artifacts/Tests_Machines/Nintendo/Game & Watch/Benchmarks/GameAndWatch.Fps.Run.ps1` après l’annulation des passages Debug/Release demandée par l’utilisateur : démarrage Debug interrompu avant mesure, arrêt du pilote vérifié, aucun relevé Debug/Release ajouté à cette série.
  - [x] Construire le banc et ses dépendances dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Current/DebugOptimized/` ; écrire les états et entrées des 64 scènes dans `States/` de chaque appareil et les 33 relevés DebugOptimized dans `Results/`, sans toucher Reference.
  - [x] Modifier les 33 fiches `docs/project/emulations/Nintendo/Game & Watch/<série>/<jeu>/*.Tests.FPS.md` : remplir le tableau FPS avec les résultats vérifiés et préciser configuration, charge de travail, durées et limites ; conserver les relevés historiques distincts.
  - [ ] Supprimer le projet, le code et le manifeste temporaires `Benchmarks/GameAndWatch.Fps.*` et les builds de campagne `Current/` après consignation ; conserver les bancs Ball/Flagman préexistants, les états réutilisables et les résultats utiles ; supprimer les dossiers devenus vides.

  - [x] Supprimer les fichiers intermédiaires `Results/<jeu>.Campaign.Failure.<configuration>.json` seulement lorsqu’un résultat réussi de la même mesure les remplace.

Présentation des FPS précisée par l’utilisateur : reprendre exactement les huit colonnes du fichier `docs/project/emulations/Tests.Machines.FPS.Reference.md`. Remplir la ligne Fonctionnel C# vide ; sinon créer une ligne courte datée. Les libellés décrivant les actions et les mentions « campagne courante » sont retirés. Référence Git réelle, avec `+ worktree` pour les modifications non commitées.

### DJ-101 New Wide Screen — contrôle terminé

Board propre et SM510 autonome raccordés ; 94 groupes LCD et 20 tracés de décor composés en vecteurs, illustrations Machines/Controllers identiques 320 × 194 avec alpha. Les libellés de commandes réutilisent les 30 bases/langues existantes ; noms invariants ajoutés uniquement à 00-Base.

15 contrôles de validation terminés en DebugOptimized : 662 étapes RAM A/B, rejeu image/PCM de 180 trames par mode, scène animée et son actif, refus atomique des états tronqués, horloge émulée 125 s, heure réglée + 125 s de fermeture simulée, records A/B et alarme, vidéo/audio/savestate via le cœur RML. SHA-256 Nintendo : `7894F07AC39135407E553C11902ACE2D555170660D4B27880F5DEF651A1012EF`. Résultats et captures conservés sous `artifacts/Tests_Machines/Nintendo/Game & Watch/New Wide Screen/Donkey Kong Jr/`. Helpers, projet et builds temporaires supprimés après contrôle. Aucune mesure FPS encore établie pour ce nouveau modèle. Les parties complètes et le bonus 300 points restent hors de ce parcours court ; la livraison App complète reste à effectuer après le lot.

### ML-102 New Wide Screen — contrôle terminé

SM510 autonome et programme fixe ML-102, 129 groupes LCD et 20 tracés de décor vectoriel. Commandes gauche/droite/ouverture et Options raccordées au circuit GameInput ; Open traduit par Argos dans les langues existantes, invariants seulement en 00-Base. Illustrations Machines/Controllers identiques 320 × 194 avec alpha.

15 contrôles DebugOptimized réussis, dont 662 étapes RAM A/B, rejeu image/PCM de 180 trames par mode, refus atomique des états tronqués, horloge émulée et temps de fermeture simulé de 125 s, records/alarme et cœur RML. Résultats et captures conservés dans le banc de la machine ; helpers et Current supprimés. Les parties complètes, le bonus et chaque débordement/chute ne sont pas couverts séparément. Aucune mesure FPS encore établie. La livraison App complète reste prévue après le lot.

## Demande ajoutée : correction des redessins inutiles de Fire Silver

- [x] Corriger et mesurer Fire sur le même rejeu enregistré.
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Benchmarks/GameAndWatch.Fps.cs` si nécessaire pour isoler Fire avec ses scènes existantes et écrire sa référence avant correction dans `Silver/Fire/Results/`, sans changer le scénario ni les contrôles d'image/PCM.
  - [x] Modifier `Boards/Silver/Fire/Services/Fire.Input.cs` : invalider le rendu seulement lorsque la pose ou un autre état visible change ; préserver les contacts, sons et transitions du jeu.
  - [x] Créer `Boards/Silver/Fire/State/Fire.Video.State.cs`, modifier `Services/Fire.Video.cs` : mémoriser uniquement la description visible de la dernière image et éviter de la recomposer à l'identique, sans changer l'avancement du jeu ni les événements sonores ; invalider ce cache dans tout chemin de diagnostic qui remplace l'image.
  - [x] Modifier `docs/project/emulations/Nintendo/Game & Watch/Silver/Fire/Fire.Tests.FPS.md` : consigner la comparaison avant/après en DebugOptimized, les contrôles image/PCM et la limite du gain effectivement mesuré ; compléter les postes de temps seulement s'ils sont réellement mesurés.
  - [x] Supprimer les fichiers et builds temporaires propres à cette comparaison sous le banc Game & Watch après consignation, en préservant les scènes, résultats et bancs préexistants.

Comparaison Fire terminée : +80,89 % sur la moyenne A/B/B/A, images et PCM identiques. Copie binaire avant correction supprimée ; banc commun conservé pour le raccordement Ball/Flagman suivant.

### NH-103 New Wide Screen — contrôle terminé

SM510 autonome, programme fixe NH-103 et identité RML distincte du Gold. 107 groupes LCD et 20 tracés de décor vectoriel ; illustrations Machines/Controllers identiques 320 × 194 avec alpha. Les quatre positions et Options réutilisent les traductions existantes.

25 contrôles DebugOptimized réussis, dont 662 étapes RAM A/B, huit routes physiques, rejeu image/PCM de 180 trames par mode, état tronqué refusé sans mutation, horloge émulée et temps de fermeture simulé de 125 s, records/alarme et cœur RML. L'échange temporaire des records pendant B est effectivement rencontré ; la capture de pile attend une frontière valide et conserve le contexte intégral. Résultats et captures conservés, helpers et Current supprimés. Pas de FPS mesurés pour ce nouveau modèle ; partie complète et bonus non contrôlés séparément. La livraison App complète reste prévue après le lot.

### TF-104 New Wide Screen — contrôle terminé

SM510 autonome et programme fixe TF-104, 116 groupes LCD et 20 tracés de décor vectoriel ; illustrations Machines/Controllers identiques 320 × 194 avec alpha. Six routes physiques contrôlées ; Game A/B sont S2=2/4. Les ressources communes des directions sont réutilisées depuis App.

24 contrôles DebugOptimized réussis, dont 662 étapes RAM A/B, rejeu image/PCM de 180 trames par mode, état tronqué refusé sans mutation, horloge émulée et fermeture simulée de 125 s, records/alarme et cœur RML. L'échange heure/alarme est rencontré dès l'appui Alarm ; capture et lecture normalisées conservent le contexte et l'heure réelle. Deux comparaisons ciblées supplémentaires de 331 et 248 étapes ont vérifié l'horloge/alarme.

L'erreur du banc venait d'un contrôle lancé trop tard, après la fin possible de l'échange ; son déclenchement est corrigé. Les erreurs des nouveaux bancs sont interceptées au point d'entrée et signalées avec un code de sortie non nul ; les validations ne sont pas désactivées. Résultats et captures conservés, helpers et Current supprimés. Pas de FPS mesurés pour ce nouveau modèle ; partie complète et bonus non contrôlés séparément. Livraison App complète toujours prévue après le lot.

### YM-105 New Wide Screen — références prêtes, dépendance sonore en attente

Programme de 4 096 octets, SVG propre, artwork et notice récupérés et vérifiés ; helper de récupération supprimé. Programme commun obtenu depuis l'entrée ym-801.program du paquet parent avec le SHA-1 attendu du YM-105, SVG depuis le paquet clone. Aucun tableau sonore original téléchargé.

Désassemblage et descripteurs SM511 écrits. Les observations Time/Game s'arrêtent avant TMEL à 111 (5 316/5 508 ticks) : aucune fin sonore inventée et aucune partie complète annoncée. Le fichier ym-105.melody manque dans G:/Retro, les références du projet et le stockage Nintendo local de RML consultés ; son chemin a été demandé. La board et son enregistrement ne sont pas cochés comme réalisés. Les helpers d'analyse restent utilisés pour cette reprise.

## Finalisation des scènes Ball / Flagman déjà préparées

- [x] Vérifier les scènes réutilisables sans refaire les mesures FPS.
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Benchmarks/GameAndWatch.Fps.cs` : ajouter une commande d'export des états et commandes A/B des bancs Ball/Flagman existants, vérifier leurs empreintes contre les résultats mesurés et écrire `Results/GameAndWatch.Scenes.DebugOptimized.json` ; conserver les erreurs interceptées et leur code de sortie non nul.
  - [x] Modifier ce document : consigner les vérifications effectives et préciser que le banc commun reste utilisé par la correction Fire ajoutée à la suite ; supprimer seulement `Benchmarks/GameAndWatch.Fps.Run.ps1`, pilote Debug/Release annulé, après contrôle qu'aucun de ses processus ne reste actif.

Scènes Ball/Flagman exportées puis relues : deux scènes A/B de 600 trames par appareil, empreintes identiques aux relevés FPS existants. `Results/GameAndWatch.Scenes.DebugOptimized.json` consigne le contrôle ; aucun FPS remesuré ni remplacé. Vérification croisée terminée pour les 33 fiches, leurs résultats et les 64 couples JSON/état binaire. Le banc commun et Current restent utilisés pour la correction Fire en attente ; seul le pilote Debug/Release annulé a été supprimé après contrôle des processus.

## Demande ajoutée : renderer commun pour Ball et Flagman

- [x] Terminer leur raccordement au renderer LCD partagé après la correction Fire en cours.
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Benchmarks/GameAndWatch.Fps.cs`, `Silver/Ball/Benchmarks/Ball.Fps.cs` et `Silver/Flagman/Benchmarks/Flagman.Fps.cs` : permettre un nom de résultat distinct et ajouter une comparaison Ball/Flagman sur les scènes A/B sauvegardées, conserver les références avant/après dans Results sans remplacer les anciens relevés.
  - [x] Modifier `Common/Services/GameAndWatch.Lcd.Display.cs` : ajouter le tracé indexé des segments visibles, sans décodage ni table propre à un jeu et sans allocation par image.
  - [x] Modifier `Boards/Silver/Ball/Ball.Board.cs` et le décodeur LCD local : passer par `Common/Services/GameAndWatch.Lcd.Display.cs`, conserver les données et le décodage propres à Ball, renommer `Services/Ball.Display.cs` en `Services/Ball.Lcd.Decoder.cs` : conserver seulement le décodage local et confier le tracé au renderer partagé.
  - [x] Modifier `Boards/Silver/Flagman/Flagman.Board.cs` et le décodeur LCD local : utiliser le même renderer commun, conserver les données et le décodage propres à Flagman, renommer `Services/Flagman.Display.cs` en `Services/Flagman.Lcd.Decoder.cs` : conserver seulement le décodage local et confier le tracé au renderer partagé.
  - [x] Modifier `Silver/Ball/Ball.Tests.FPS.md`, `Silver/Flagman/Flagman.Tests.FPS.md` et ce document : consigner les vérifications image/PCM et le format des états inchangé et les FPS comparables ; corriger toute régression introduite par le raccordement avant validation.
  - [x] Supprimer les instruments et builds temporaires propres à cette comparaison après consignation, préserver les bancs préexistants, les scènes, résultats et captures utiles.

Raccordement Ball/Flagman compilé sans erreur ni avertissement. Quatre passages alternés par jeu, mêmes scènes A/B et empreintes image/PCM échantillonnées identiques. Ball : 21721.101 → 21085.295 FPS (−2,93 %) ; Flagman : 12493.837 → 12918.088 FPS (+3,40 %). Comparaison acceptée par l’utilisateur ; données et décodages propres à chaque jeu conservés sans déplacement de leurs tables. Copie binaire comparative supprimée ; banc commun encore utilisé par la correction Gold ajoutée ensuite.

## Demande ajoutée : code des Gold comparé à Judge

- [ ] Examiner le code en premier, corriger les différences inutiles, puis vérifier les corrections.
  - [x] Modifier ce document : relever les différences concrètes des chemins jeu/entrée/vidéo de Manhole, Helmet et Lion face à Judge, sans attribuer un coût mesuré à une simple lecture.
  - [x] Créer une copie ciblée `artifacts/Tests_Machines/Nintendo/Game & Watch/Current/DebugOptimized/net10.0/Gold.Before.dll` du module actuel, pour comparer le même binaire Gold avant correction après examen du code.
  - [x] Modifier `Boards/Gold/{Manhole,Helmet,Lion}/Services/*.Game.cs` et `*.Video.cs`, créer leurs `State/*.Video.State.cs` : invalider sur changement de pose effectif et comparer les segments visibles avant recomposition, sans changer règles, contacts, sons ou format des états.
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Benchmarks/GameAndWatch.Fps.cs` : comparer les trois Gold sur leurs scènes enregistrées sans écraser les résultats historiques.
  - [x] Modifier les fiches Gold `Manhole/Manhole.Tests.FPS.md`, `Helmet/Helmet.Tests.FPS.md` et `Lion/Lion.Tests.FPS.md` : consigner les corrections et leurs validations sur les scènes existantes, après correction du code.

Lecture Gold/Judge : les quatre boards utilisent déjà `GameAndWatchLcdDisplay`. `RunFrame` et le calcul des échantillons audio suivent le même schéma. Les trois `MovePlayer` Gold marquent toutefois le rendu sale sans vérifier le changement de pose. Manhole conserve les contacts et points dans `AddPoint`, Helmet les collisions dans `CheckCollision` ; ces effets doivent rester exécutés. Lion peut demander un rendu lorsqu’une tentative de mouvement ne change aucun lion, ou lorsqu’il prépare une fuite sans déplacement visible. Les trois horloges Gold invalident aussi chaque trame d’alarme alors que le symbole ne bascule que par demi-seconde. Ces différences sont constatées dans le code ; aucun coût chiffré ne leur est encore attribué.


  - [ ] Conservation demandée par l’utilisateur : conserver les bancs et builds réutilisables ; répartir leur exécution par machine, sans nettoyage global.

Validation Gold terminée : même rejeu enregistré A/B et mêmes empreintes image/PCM avant/après. Manhole 10397.824 → 12954.218 FPS (+24,59 %) ; Helmet 7660.597 → 11980.317 (+56,39 %) ; Lion 7263.003 → 8326.037 (+14,64 %), DebugOptimized. Les corrections portent sur les invalidations et recompositions identiques, sans changer règles, audio ni formats d'états. Les fiches propres aux machines contiennent les valeurs, le commit, les empreintes des scènes et des assemblies et le protocole, indépendamment des JSON. Cette comparaison ne mesure pas les coûts par circuit et ne démontre pas à elle seule toute la répartition de l'écart avec Judge.

## Demande ajoutée : banc par machine et décor fixe de Lion

- [x] Rendre le banc Lion autonome puis corriger uniquement le redessin de son décor fixe.
  - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Benchmarks/Lion.Fps.csproj` et `Lion.Fps.cs` : reprendre le rejeu, les contrôles image/PCM et la mesure existants pour cette seule machine, avec ses états et résultats locaux et les builds dans son `Current/` ; conserver ce banc.
  - [x] Modifier `Common/Services/GameAndWatch.Lcd.Display.cs` et `Boards/Gold/Lion/Lion.Board.cs` : préparer le groupe de décor fixe une seule fois à l’initialisation, recopier ses pixels à chaque image modifiée puis dessiner les LCD comme avant ; conserver exactement les formes et couleurs.
  - [x] Modifier `Gold/Lion/Lion.Tests.FPS.md` : consigner les vérifications pixel/PCM et les mesures comparables du banc Lion, retenir uniquement un changement sans régression significative.
- [x] Poursuivre la répartition des autres bancs par machine.
  - [x] Créer les bancs autonomes des autres machines déjà mesurées sous leurs propres `Benchmarks/`, avec leurs scènes locales et `Current/` ; conserver les bancs Ball/Flagman existants et les résultats historiques.

## Demande ajoutée : tous les décors fixes préparés au démarrage

- [ ] Appliquer la préparation unique aux décors fixes des Game & Watch concernés, sans réduire la précision des dessins.
  - [ ] Modifier ce document : inventorier les groupes imprimés fixes et les deux circuits de rendu existants à partir des boards et des renderers actuels.
  - [ ] Modifier les boards et renderers concernés : charger/préparer les dessins fixes uniquement à l’initialisation, réutiliser leurs pixels sous les segments LCD sans changer leurs détails, couleurs, placement ni composition des doubles écrans.
  - [ ] Modifier les bancs propres aux machines et leurs fiches : vérifier les rejeux image/PCM existants après raccordement et consigner les vérifications et mesures utiles dans les documents Markdown autonomes ; conserver les bancs.

Lion : fond imprimé préparé une seule fois, sans simplification des tracés. Banc autonome conservé dans Gold/Lion/Benchmarks, builds locaux Current. Rejeux complets A/B pixel et PCM identiques ; 7893.524 → 11203.864 FPS (+41,94 %) en DebugOptimized. Fiche Markdown autonome renseignée. Généralisation des fonds et répartition des autres bancs encore à réaliser.

## Priorité utilisateur : précision du fond de Lion avant les captures

- [ ] Corriger le seul décor fixe de Lion à partir de la référence locale originale.
  - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Benchmarks/Lion.Background.py` : relever finement les contours imprimés depuis `artifacts/References/Machines/Nintendo/GameAndWatch/Gold/Lion/screen.jpg`, conserver l’échelle native et écrire uniquement les tracés `inlayOchre` et `inlayGreen` dans `Boards/Gold/Lion/Tables/Lion.Lcd.Paths.cs` ; vérifier que tous les tracés LCD restent identiques.
  - [x] Modifier `Gold/Lion/Benchmarks/Lion.Fps.cs` : ajouter la capture du fond seul et de tous les LCD avec le vrai renderer, dans `Lion/Captures/`, en conservant les captures existantes et en libérant les ressources dans les blocs using/finally.
  - [x] Modifier `Gold/Lion/Lion.Tests.FPS.md` et `artifacts/References/Machines/Nintendo/GameAndWatch/Gold/Lion/Sources.md` : consigner la source, la précision du relevé et les validations visuelles, sans annoncer une identité avec une photographie que le rendu ne reproduit pas.

Répartition des bancs : 30 bancs FPS autonomes ajoutés aux dossiers propres aux machines déjà mesurées, en complément de Ball, Flagman et Lion. Tous reprennent le même rejeu de 120 trames et les vérifications image/PCM existantes ; les projets désignent une seule machine et utilisent son Current et ses Results. Les bancs et résultats existants sont conservés. Sources écrites ; compilations ciblées de contrôle encore à effectuer, aucun FPS remesuré. L’ancien banc global absent n’a pas été recréé.

  - [x] Modifier ce document après vérification : contrôler les chemins et scènes des 33 bancs ; compiler les bancs Helmet et Zelda pour vérifier les deux variantes A/B et jeu unique, dans leurs Current/DebugOptimized propres, sans remesurer les FPS.

Contrôle de la répartition terminé : 31 projets FPS autonomes désignent chacun une machine unique, leurs scènes locales et leur propre Current ; chemins des ProjectReference, nombres d'entrées par scène et libération des boards vérifiés. Ball/Flagman préexistants conservés, soit 33 machines déjà mesurées avec leur banc propre. Helmet (A/B) et Zelda (jeu unique) compilent sans erreur ni avertissement en DebugOptimized ; les 29 autres nouveaux projets n'ont pas été compilés individuellement. Aucun FPS remesuré pendant cette répartition.

Précision du décor Lion : générateur et commande de captures préparés, commande compilée sans erreur ; aucune géométrie de décor remplacée et aucune capture révisée générée. Le module Python cv2 manque dans les interpréteurs disponibles et son installation a été demandée. La source et les contours actuels restent intacts dans cette attente.

## Demande immédiate : fournir les captures Lion disponibles

- [x] Produire les deux captures du rendu actuel sans les présenter comme le fond de précision corrigée.
  - [x] Modifier `Gold/Lion/Benchmarks/Lion.Fps.cs` : nommer les captures `Lion.Background.png` et `Lion.AllLcd.Current.png`, sans écraser `Lion.AllLcd.png` ; compiler et exécuter la commande `captures` du banc Lion.
  - [x] Modifier `Gold/Lion/Lion.Tests.FPS.md` : indiquer les chemins des deux captures et préciser qu’elles montrent les contours actuels, avant le nouveau relevé.

Relevé Lion exécuté après installation autorisée d’OpenCV : 1 657 sommets ocre, 3 389 verts, sans approximation polygonale supplémentaire. Empreinte de tous les chemins lcd.* inchangée. Commande de capture étiquetée ajoutée dans Lion.Fps.cs pour écrire les deux images Precise sans écraser les captures précédentes.

  - [ ] Modifier `Gold/Lion/Benchmarks/Lion.Fps.cs` : ajouter un rejeu de validation sans chronométrage qui consigne les empreintes image/PCM/état de chaque scène ; comparer le module de référence avant correction visuelle avec le nouveau, puis modifier uniquement les empreintes d'image attendues de `Gold/Lion/States/Lion.Fps.GameA.json` et `Lion.Fps.GameB.json` si PCM et états restent identiques et les contrôles du décor passent ; préserver les fixtures précédentes.

Précision Lion : tracés sur bords de cellules, 2 160 sommets ocre et 5 568 verts ; surface des masques source conservée exactement. Captures Precise fond seul et tous LCD produites, comparées à la référence et documentées. Deux rejeux A/B avant/après conservent exactement le PCM et les états de toutes les trames ; références visuelles anciennes préservées, nouvelles empreintes de décor consignées. La géométrie des LCD n’a pas été modifiée.

## Demande ajoutée : vérifier le placement des LCD de Lion

- [ ] Vérifier le placement des éléments LCD par rapport au décor original.
  - [x] Créer `Gold/Lion/Benchmarks/Lion.Lcd.Placement.py` : projeter les silhouettes alpha de référence sur les UV de l’écran, comparer leurs emplacements aux contours LCD actuels et écrire les écarts dans `Lion/Results/Lion.Lcd.Placement.json`.
  - [x] Modifier `Gold/Lion/Lion.Tests.FPS.md` : comparer les coordonnées actuelles des lions, dompteurs, chiffres et indicateurs aux géométries et UV de référence, consigner le calage observé et les écarts éventuels ; ne pas déplacer les éléments sur une hypothèse.

## Correction demandée : GAME A et GAME B de Lion

- [ ] Recaler les deux libellés sous la cage conformément aux photos fournies.
  - [x] Modifier `Boards/Gold/Lion/Tables/Lion.Lcd.Paths.cs` : translater seulement lcd.GameA/lcd.GameB vers une ligne de base commune sous la cage, centrés dans les espaces entre cage et végétation ; consigner les décalages dérivés des repères dans `Lion/Results/Lion.Label.Alignment.json`.
  - [x] Modifier les références de rejeu Lion après contrôle PCM/états inchangés et produire `Lion.Background.Aligned.png` / `Lion.AllLcd.Aligned.png` via son banc ; préserver les fixtures et captures précédentes.
  - [x] Modifier `Gold/Lion/Lion.Tests.FPS.md` : consigner le calage, la comparaison des autres segments et les poses réellement différentes ; conserver des formes distinctes quand la référence n’est pas identique.

## Repères supplémentaires fournis pour Lion

- [ ] Recaler les lions sans déplacer la cage et vérifier le contour de la figure d’alarme sans déplacer celle-ci.
  - [x] Modifier `Gold/Lion/Benchmarks/Lion.Fps.cs` : produire une superposition de contrôle du SVG LCD de référence sur le décor actuel, afin de comparer le placement et le corps de la figure d’alarme.
  - [x] Modifier les seuls tracés Lion concernés après comparaison : rapprocher les queues des colonnes centrales du barreau central et aligner les museaux des colonnes voisines sur leurs barreaux, par translation uniquement ; conserver la cage.
  - [x] Modifier le seul contour d’alarme si une partie de corps supplémentaire est confirmée, sans déplacer tête, bras ni cloche ; produire les captures et consigner les vérifications dans la fiche Lion.

Demande immédiate : remplacer les captures canoniques Lion.Background.png et Lion.AllLcd.png par le rendu corrigé, et non conserver seulement des variantes Precise. Alignements des museaux et queues reportés par translations des seuls lions concernés ; cage inchangée. Libellés GAME A/B descendus sous la cage et GAME B recentré. Figure d’alarme à vérifier séparément : sa position ne doit pas changer.

- [ ] Coins carrés de l’herbe Lion et captures canoniques.
  - [x] Modifier `Gold/Lion/Benchmarks/Lion.Background.py` : compléter les seules découpes arrondies des coins inférieurs de l’herbe, conserver les marges et la sortie rectangulaire ; régénérer les données de décor.
  - [x] Modifier les captures `Lion.Background.png` / `Lion.AllLcd.png` avec le renderer corrigé et consigner les changements dans la fiche Lion.

  - [x] Modifier `Gold/Lion/Benchmarks/Lion.Fps.cs` : actualiser aussi les captures habituelles Game A/B, horloge, réglage/sonnerie d’alarme et fin de partie à partir d’états réellement exécutés, sans toucher aux captures de référence ; conserver le banc réutilisable.

Figure d’alarme Lion : morceau dépassant à gauche confirmé par la découpe utilisateur. Seul le contour extérieur de lcd.alarm1 est découpé à la limite gauche visible du LCD, sans déplacement ; contours intérieurs, tête, bras, cloche et autres segments conservés. Captures canoniques à régénérer après compilation et vérification.

Contrôles Lion complétés : corps dépassant retiré après confirmation utilisateur, captures canoniques remplacées dans dix fichiers et modes effectivement atteints ; sorties propres, aucune fenêtre ou processus de test restant. PCM/états des deux rejeux identiques, empreintes visuelles courantes vérifiées. Marges de la capture mesurées 54/43/80/42 px (gauche/droite/haut/bas) et distinction cadrage/espace du dessin consignée dans la fiche. Aucune correction de cadrage supplémentaire effectuée pendant cette analyse.

## Correction demandée : marges Lion et nouveau relevé FPS

- [x] Équilibrer le cadrage sans changer le placement relatif, puis mesurer le rendu final.
  - [x] Modifier `Common/Services/GameAndWatch.Lcd.Display.cs`, `Boards/Gold/Lion/Constants/Lion.Constants.cs`, `Lion.Board.cs` et `Gold/Lion/Benchmarks/Lion.Fps.cs` : appliquer une translation de sortie commune de −6 px en X et −19 px en Y, dérivée des marges 54/43/80/42 ; conserver dimensions, formes et positions relatives et préparer le fond une seule fois.
  - [x] Modifier les captures habituelles Lion avec le renderer recentré, vérifier les nouvelles marges, comparer les états/PCM des deux rejeux et préserver les références visuelles avant cadrage ; renouveler seulement les empreintes des images intentionnellement recentrées.
  - [x] Modifier `Gold/Lion/Lion.Tests.FPS.md` : inscrire le FPS DebugOptimized final et le témoin avant marges mesurés avec le même protocole, le commit, les empreintes, les allocations et les nouvelles marges ; ne pas effacer l’historique.

Lion final : 11069.365 FPS en DebugOptimized ; témoin avant marges 11227.752, même protocole et mêmes entrées. Marges finales 48/49/61/61 pixels. Captures remplacées, PCM/états A/B identiques, références visuelles précédentes conservées ; fiche autonome renseignée avant commit.

## Commit du worktree demandé

- [x] Enregistrer les travaux présents sans poursuivre d’autre modification fonctionnelle avant le commit.
  - [x] Modifier l’index `.git/index` avec les fichiers source, ressources et documents du worktree après contrôle du diff ; conserver les bancs et captures locaux.
  - [x] Créer le commit Git dans `.git/objects/` puis vérifier l’identifiant et l’état du worktree ; communiquer le FPS final de Lion et le commit.

## Demande utilisateur : fond et LCD de Helmet

- [x] Corriger Helmet à partir de la photo fournie et de la référence locale, sans déplacer les personnages corrects.
  - [x] Créer `Gold/Helmet/Benchmarks/Helmet.Background.py` : relever finement bâtiment, végétation, toit et sol depuis `References/Machines/Nintendo/GameAndWatch/Gold/Helmet/screen.jpg`, séparer les cailloux pour contrôler leur hauteur ; modifier uniquement les données imprimées de `Boards/Gold/Helmet/Tables/Helmet.Lcd.Paths.cs`.
  - [x] Modifier `Boards/Gold/Helmet/Helmet.Board.cs` : préparer le groupe Inlay une seule fois dans le constructeur, et conserver les positions des personnages.
  - [x] Modifier les seuls contours LCD débordants de Helmet après comparaison : retirer le bout de corps à droite de la figure supérieure et le surplus au bout de la main du personnage tombé, sans déplacer les personnages.
  - [x] Modifier `Gold/Helmet/Benchmarks/Helmet.Fps.cs` : produire les captures du fond seul et de tous les LCD ; contrôler la préparation unique par lecture du constructeur et du renderer, sans nouvelle campagne PCM/états ou FPS ; conserver le banc et les références précédentes.
  - [x] Modifier `Gold/Helmet/Helmet.Tests.FPS.md` : consigner les sources, les corrections de dessin et de placement, les captures et les validations réelles.


## Ajustement demandé : dernière pose de Helmet avant la porte

- [x] Reculer la pose montrée par l’utilisateur, sans modifier la porte ou les règles du jeu.
  - [x] Modifier `Boards/Gold/Helmet/Tables/Helmet.Lcd.Paths.cs` : translater uniquement `lcd.player6` vers la gauche, en conservant sa forme et sa hauteur.
  - [x] Remplacer `Gold/Helmet/Captures/Helmet.AllLcd.png` via le banc Helmet existant après compilation ciblée ; conserver le fond seul.
  - [x] Modifier `Gold/Helmet/Helmet.Tests.FPS.md` : consigner le déplacement visuel et la capture remplacée, sans nouveau relevé FPS.


## Vérification demandée : pose et porte de Helmet

- [x] Identifier l’écart entre le fond, les LCD et la référence avant de retoucher leur placement.
  - [x] Créer `Gold/Helmet/Benchmarks/Helmet.Lcd.Placement.py` : comparer les bornes des poses et des portes aux coordonnées de la référence locale ; écrire le relevé dans `Gold/Helmet/Results/Helmet.Lcd.Placement.json`.
  - [x] Modifier `Gold/Helmet/Benchmarks/Helmet.Fps.cs` : ajouter une capture de comparaison des tracés SVG indépendants sur le fond, dans `Gold/Helmet/Captures/Helmet.Reference.Svg.png`.
  - [x] Modifier `Boards/Gold/Helmet/Tables/Helmet.Lcd.Paths.cs` : rétablir `lcd.player6` à sa position de référence et remplacer la capture tous LCD ; conserver le fond, car la dernière photo ne confirme pas le déplacement du mur précédemment supposé.
  - [x] Modifier `Gold/Helmet/Helmet.Tests.FPS.md` : consigner le diagnostic et distinguer l’erreur démontrée du simple ajustement visuel précédent.


## Correction demandée : contour de la main avant la porte de Helmet

- [x] Ajuster le bras tendu d’après la dernière photo, sans déplacer la pose ou le décor.
  - [x] Modifier `Boards/Gold/Helmet/Tables/Helmet.Lcd.Paths.cs` : réduire seulement l’extension horizontale de l’avant-bras et de la main de `lcd.player6`, après recalage visuel par les cadres de porte ; conserver tête, tronc, jambes et hauteur.
  - [x] Remplacer `Gold/Helmet/Captures/Helmet.AllLcd.png` avec le banc existant après compilation ciblée ; inspecter le contour et l’écart au montant.
  - [x] Modifier `Gold/Helmet/Helmet.Tests.FPS.md` : consigner le recalage, l’ajustement local et ses limites photographiques, sans ajouter de mesure FPS.


## Demande utilisateur : FPS Helmet et commit du worktree

- [x] Mesurer Helmet et enregistrer le worktree.
  - [x] Modifier `Gold/Helmet/Helmet.Tests.FPS.md` : supprimer le rapport depuis « Correction du rendu — 30 décembre 2026 » jusqu’à la fin, en conservant les résultats FPS historiques du tableau.
  - [x] Modifier les références visuelles `Gold/Helmet/States/Helmet.Fps.GameA.json` et `Helmet.Fps.GameB.json` après vérification des PCM/états avec le témoin précédant les changements graphiques ; conserver les anciennes références. Écrire le relevé courant dans `Results/Helmet.Replay.Final.json`.
  - [x] Créer `Gold/Helmet/Results/Helmet.Fps.Final.DebugOptimized.json` avec le banc existant, puis modifier `Gold/Helmet/Helmet.Tests.FPS.md` : ajouter uniquement la ligne FPS mesurée et le commit de référence ; supprimer le paragraphe de commentaires et le rapport de correction.
  - [x] Modifier `Boards/Gold/Helmet/Tables/Helmet.Lcd.Paths.cs` et `Gold/Helmet/Benchmarks/Helmet.Background.py` : rétablir les espaces entre commandes et coordonnées SVG, sans changer les valeurs ni les tracés.
  - [x] Modifier l’index `.git/index` avec le worktree vérifié, créer le commit dans `.git/objects/` et vérifier son identifiant et l’état final.
