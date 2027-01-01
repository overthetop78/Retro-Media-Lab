# Game & Watch — organisation et catalogue

## Principe retenu

**Une board par jeu = une machine RML = un appareil physique Game & Watch.**

Chaque appareil possède son jeu intégré. Deux appareils portant le même titre dans des séries différentes restent deux machines distinctes, avec leurs propres boards et configurations. Par exemple, Fire de la série Silver et Fire de la série Wide Screen sont séparés.

Les séries servent au classement et à la sélection dans l’interface. Le nombre d’écrans est une caractéristique de l’appareil ; il ne définit pas à lui seul une machine générique à partager entre les jeux.

## Horloge et alimentation persistante — Ball implémenté

Les piles de Ball alimentent aussi son horloge. Fermer RML ne doit pas équivaloir à retirer les piles de l'appareil.

- L'heure reste réglable avec les commandes de la machine.
- Conserver l'état nécessaire à l'horloge avec un horodatage hôte UTC de référence, propre à la configuration.
- À la reprise, faire avancer l'heure conservée du temps réellement écoulé depuis cette référence, sans rejouer toutes les trames de la période d'absence.
- Ne pas remplacer automatiquement l'heure réglée par l'heure actuelle du PC : le décalage choisi par l'utilisateur doit être conservé.
- Distinguer cette reprise d'horloge d'une restauration explicite de savestate, qui possède son propre état.

Ball conserve `clock.bin` dans les données de sa configuration : heure réglée, référence UTC, version et identité du programme. La reprise ajoute le temps écoulé sur un cycle de douze heures.

Cette exigence concerne aussi la Dreamcast. Le mécanisme de temps écoulé peut être partagé s'il existe déjà dans le SDK ; l'état et le raccordement matériels restent propres à chaque machine.

Ball utilise désormais une logique fonctionnelle C# sans exécution de ROM. Son savestate version 2 conserve les trajectoires, directions, pose, scores, mode, commandes, horloge et phases audio ; les pixels sont recalculés. Le rejeu de 180 trames a retrouvé les mêmes images, PCM et état final, y compris via le cœur RML. Voir [les résultats des savestates Nintendo](../Nintendo.Savestates.md).

## Sélection et création dans RML

La liste des machines Nintendo présente une seule entrée de regroupement **Game & Watch**, afin de ne pas afficher directement les 60 appareils dans cette liste.

Avant la création, deux sélecteurs permettent de choisir :

1. **Série** : Toutes, Silver, Gold, Wide Screen, Multi Screen vertical, Multi Screen horizontal, etc.
2. **Modèle / jeu** : les appareils correspondant à la série sélectionnée, avec leur image.

Exemple : **Game & Watch → Multi Screen vertical → Donkey Kong → Créer**.

Le bouton **Créer** crée la configuration du jeu sélectionné, raccordée à sa board et à ses paramètres. Il ne crée pas une machine Game & Watch générique dont on changerait ensuite le jeu.

Après création, RML affiche le nom précis de l’appareil, par exemple **Game & Watch — Donkey Kong**. Lorsque le titre existe dans plusieurs séries, la série permet de distinguer les appareils.

Chaque jeu conserve une identité de machine distincte. La règle actuelle de RML concernant les instances s’applique à chacune de ces machines ; le regroupement visuel ne transforme pas les jeux en plusieurs instances d’une même machine. Une configuration de Ball et une configuration de Donkey Kong correspondent ainsi à deux machines différentes.

## Organisation du code

Les boards sont rangées par série, puis par jeu, dans NintendoEmu :

```text
src/RetroMediaLab.Emulation.Nintendo/
└── Emulators/
    └── NintendoEmu/
        └── Machines/
            └── GameAndWatch/
                └── Boards/
                    ├── Silver/
                    │   ├── Ball/
                    │   │   ├── Ball.Board.cs
                    │   │   ├── Constants/
                    │   │   ├── Contracts/
                    │   │   └── Services/
                    │   ├── Flagman/
                    │   ├── Vermin/
                    │   ├── Fire/
                    │   └── Judge/
                    ├── Gold/
                    ├── WideScreen/
                    ├── MultiScreenVertical/
                    ├── MultiScreenHorizontal/
                    ├── NewWideScreen/
                    ├── TableTop/
                    ├── PanoramaScreen/
                    ├── SuperColor/
                    ├── MicroVsSystem/
                    ├── CrystalScreen/
                    └── SpecialEdition/
```

Les sous-dossiers de responsabilité sont créés selon les besoins réels de chaque board. Les fichiers suivent la nomenclature à points.

Les véritables puces restent dans `src/RetroMediaLab.Chips/<catégorie>/<fabricant>/<référence>/`. Une même puce peut être réutilisée par plusieurs boards. Les puces restent indépendantes de NintendoEmu et ne s’appellent pas directement entre elles ; les boards assurent les raccordements par leurs interfaces et contrats matériels.

Les libellés de séries, de sélection et de commandes utilisent les ressources communes du module. Les noms de machines vont dans `Model.resx`, les références matérielles dans `Hardware.resx`, les commandes dans `Controllers.resx`, les aides dans `Help.resx`, les erreurs dans `Error.resx` et les autres libellés dans `Emulation.resx`. `00-Base` contient toutes les clés ; `en-US` et les autres langues contiennent uniquement les textes à traduire.

## Sortie vidéo des écrans LCD

La machine compose le fond fixe et les segments LCD actifs dans une seule image vidéo envoyée à RML. Le fond est préparé au chargement ; les changements de segments mettent à jour cette composition. Les shaders de RML s’appliquent à l’image ainsi obtenue.

Pour un appareil Multi Screen, cette même image contient le fond des deux écrans et leurs segments, dans la disposition verticale ou horizontale de l’appareil. RML reçoit une seule surface vidéo pour cette machine.

Les éléments réellement communs aux boards, notamment la composition des écrans, sont rangés dans `GameAndWatch/Common/`. Les dimensions, raccordements et paramètres matériels restent fournis par chaque board. Les contrats déjà disponibles dans NintendoEmu sont réutilisés.

## Réalisation de la première machine

Commencer par la première Game & Watch et sa board dans le dossier de sa série, puis raccorder cette machine à NintendoEmu. L’exemple initial retenu pour l’arborescence est **Silver / Ball**.

Les deux sélecteurs RML sont ensuite mis en place pour choisir la série et le jeu avant de créer sa configuration. Les autres appareils sont ajoutés en conservant une board et une identité de machine par jeu physique.

## Catalogue classique 1980–1991

Catalogue fourni par l’utilisateur. « Double écran » correspond à la série Multi Screen, séparée ici entre appareils verticaux et horizontaux. Les variantes de titre signalées sous un même appareil ne sont pas comptées comme des machines supplémentaires.

### Silver — 5 appareils

- Ball
- Flagman
- Vermin
- Fire
- Judge

### Gold — 3 appareils

- Manhole
- Helmet
- Lion

### Wide Screen — 10 appareils

- Parachute
- Octopus
- Popeye
- Chef
- Mickey Mouse
- Egg
- Fire
- Turtle Bridge
- Fire Attack
- Snoopy Tennis

### Multi Screen vertical — 12 appareils

- Oil Panic
- Donkey Kong
- Mickey & Donald
- Green House
- Donkey Kong II
- Pinball
- Black Jack
- Squish
- Bomb Sweeper
- Safebuster
- Gold Cliff
- Zelda

### Multi Screen horizontal — 3 appareils

- Mario Bros.
- Rain Shower
- Lifeboat

### New Wide Screen — 8 appareils

- Donkey Kong Jr.
- Mario’s Cement Factory
- Manhole
- Tropical Fish
- Super Mario Bros.
- Climber
- Balloon Fight
- Mario the Juggler

### Table Top — 4 appareils

- Donkey Kong Jr.
- Mario’s Cement Factory
- Snoopy
- Popeye

### Panorama Screen — 6 appareils

- Snoopy
- Popeye
- Donkey Kong Jr.
- Mario’s Bombs Away
- Mickey Mouse
- Donkey Kong Circus

### Super Color — 2 appareils

- Spitball Sparky
- Crab Grab

### Micro VS. System — 3 appareils

- Boxing — également commercialisé sous le nom *Punch-Out!!*
- Donkey Kong 3
- Donkey Kong Hockey

### Crystal Screen — 3 appareils

- Super Mario Bros.
- Climber
- Balloon Fight

### Édition spéciale — 1 appareil

- Super Mario Bros. **YM-901** — boîtier jaune « Disk-kun », distribué comme récompense au Japon en 1987.

### Décompte

Les onze groupes de séries, en comptant les deux orientations Multi Screen séparément, totalisent **59 appareils commercialisés normalement**. L’édition spéciale YM-901 porte le total à **60 appareils**.

Les titres répétés désignent bien des appareils distincts selon leur série. Le titre seul ne suffit donc pas à identifier une machine ; le classement conserve au minimum sa série et son jeu.

## Périmètre du Common Game & Watch

`Machines/GameAndWatch/Common/` accueille les mécanismes indépendants du jeu et de sa puce. Il ne contient pas une board générale sélectionnant les appareils.

- `Contracts/GameAndWatch.Lcd.Layout.cs` décrit les paramètres du LCD fournis par la board.
- `Services/GameAndWatch.Lcd.cs` compose le fond fixe et les segments actifs dans une seule image vidéo. Les tracés SVG sont préparés au chargement ; les tampons sont réutilisés pendant l'exécution.
- Les constantes ne sont mutualisées que si leur valeur et leur signification sont réellement communes. La première board ne suffit pas à établir qu'une fréquence, une résolution ou une temporisation vaut pour tous les appareils.

Chaque board conserve ses dimensions, son assemblage matériel, ses raccordements LCD et d'entrée, ses fréquences, ses paramètres de persistance et les références de ses fichiers. La puce conserve son jeu d'instructions et son état dans `Chips`.

Le composeur SVG Common a servi à la première version de Ball. La version fonctionnelle actuelle de Ball utilise son propre rendu fixe ; ce composeur ne fait plus partie de son parcours. Les appareils suivants pourront la réutiliser lorsque leurs besoins correspondent à ce contrat ; la prise en charge des doubles écrans reste à réaliser selon le principe d'une image composée unique déjà défini ci-dessus.

## Références fournies pour le catalogue

- [Liste des jeux Game & Watch](https://en.wikipedia.org/wiki/List_of_Game_%26_Watch_games)
- [Les Game & Watch — Game Forever](https://www.gameforever.fr/gamewatch.php)
- [Game & Watch — séries et édition spéciale](https://en.wikipedia.org/wiki/Game_%26_Watch)

## Plan de finition de Ball dans RML

- [x] Horloge persistante
  - [x] Modifier ce document pour suivre la finition de Ball et de son parcours RML.
  - [x] Créer `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Benchmarks/Clock/Clock.Validation.csproj` et `Clock.Validation.cs` : observer les données d'heure du programme, vérifier le changement manuel et préparer la validation de reprise.
  - [x] Créer `src/RetroMediaLab.Chips/CPU/Sharp/SM5A/State/Sm5A.Memory.Context.cs` : capture/restauration validée de la RAM du MCU, sans connaissance de Ball ni de son heure.
  - [x] Créer `Boards/Silver/Ball/Constants/Ball.Clock.Constants.cs` et `Boards/Silver/Ball/Services/Ball.Clock.cs` sous `Machines/GameAndWatch` : données d'horloge vérifiées, conversion et ajout du temps écoulé.
  - [x] Créer `Boards/Silver/Ball/State/Ball.Clock.Persistence.cs` sous `Machines/GameAndWatch` : fichier persistant versionné, instant UTC, chargement et sauvegarde.
  - [x] Modifier `INintendo.Machine.cs`, `Emulator.Core.cs` et `Ball.Board.cs` dans NintendoEmu pour raccorder le dossier de données et la fermeture du propriétaire.
  - [x] Modifier le banc `Clock.Validation.cs` pour vérifier la persistance, le changement manuel et les passages d'heure ; consigner les résultats.
- [x] Sélection et configuration dans RML
  - [x] Raccorder le catalogue
    - [x] Modifier `src/RetroMediaLab.Emulation/Contracts/Emulation.Machine.Definition.cs` : métadonnées optionnelles de groupe et de série.
    - [x] Modifier `Common/Machines/Common/Constants/Model.Constants.cs`, `Dictionaries/Model.Catalog.cs` et `Dictionaries/Machine.Catalog.cs` dans Nintendo : identité physique Ball, rattachement au groupe GameWatch et à Silver.
    - [x] Modifier les fonctions d'entrée sous `Common/Machines/Common/Functions/` dans Nintendo et `Ball.Input.Functions.cs` : commandes, onglets Options/Pad 1 et visuels dédiés ; renommer `Input.Functions.ColorTvGame.cs` en `Input.Functions.Native.Panels.cs` et ses helpers pour inclure Ball sans le classer comme Color TV-Game.
    - [x] Créer `Peripheral.Nintendo.GameAndWatch.Ball.Constants.cs` et `Peripheral.Hardware.Catalog.Nintendo.GameAndWatch.Ball.cs` aux emplacements homologues des autres manettes Nintendo, puis raccorder `Peripheral.Hardware.Ids.cs` et `Peripheral.Hardware.Catalog.Nintendo.Gamepads.cs`.
  - [x] Raccorder les vues
    - [x] Créer `src/RetroMediaLab.App/Theme/Base/Views/Controls/Emulation/Options/ModuleSettings/Emulation.Module.Settings.Section.Variants.cs` : filtres et choix de machine physique.
    - [x] Modifier `Emulation.Module.Settings.Section.cs`, `ModuleSettings/Emulation.Module.Settings.Section.Persistence.cs` et `.Layout.cs` dans cette vue : racines de catalogue, création et édition du modèle choisi.
    - [x] Raccorder la présentation existante et modifier les quatre `Module.Settings.View.xaml.cs` des thèmes Orbit/WindowsXP/Windows95/Windows31 pour exposer les mêmes sélecteurs.
    - [x] Créer `Boards/Silver/Ball/Constants/Ball.Display.Constants.cs` et modifier `Common/Contracts/GameAndWatch.Lcd.Layout.cs`, `Common/Services/GameAndWatch.Lcd.cs`, `Ball.Board.cs` sous GameAndWatch : support LCD olive propre à Ball, sous ses segments.
  - [x] Modifier les ressources `00-Base`, puis `en-US`, puis les autres langues : noms, sélection et commandes de Ball, en réutilisant les clés communes.
  - [x] Ajouter les images et leurs zones de commande
    - [x] Créer `src/RetroMediaLab.Emulation.Nintendo/Assets/Machines/GameAndWatchBall.png` (512 pixels de large) et `src/RetroMediaLab.App/Assets/Controllers/nintendo-game-watch-ball.png` (1024 pixels de large) à partir de la photo détourée, sans modifier les boutons.
    - [x] Créer `Profiles/Nintendo/Nintendo.GameAndWatch.Ball.cs` dans ControllerVisualization et modifier `Controller.Artwork.File.Names.cs` / `Controller.Artwork.Catalog.Profiles.cs` : zones Left/Right et ACL/Game A/Game B/Time sur la même image.
  - [x] Modifier les ressources Controllers de l'application à partir des traductions Argos déjà produites pour le module : TIME traduit, Game A/B invariants uniquement en 00-Base.
  - [x] Copier `ac-01` et `gnw_ball.svg` depuis les références locales dans `AppData/Roaming/Retro Media Lab/Emulation/Machines/nintendo/GameAndWatchBall/Firmware/`, sans écraser de fichier existant ; conserver la sélection par les champs ROM/LCD de RML.
- [x] Validation finale
  - [x] Modifier `Clock.Validation.cs` : vérifier la persistance en mode jeu, le catalogue, les champs ROM/LCD, les commandes GameInput et la couleur des pixels ; créer `Captures/Ball.Clock.Persisted.png` et `Captures/Ball.GameA.Olive.png` dans le banc Ball existant.
  - [x] Reconstruire l'application et les 24 modules dans `build/DebugOptimized/Retro Media Lab/` avec le script existant, puis vérifier les fichiers produits.
  - [x] Corriger les quatre libellés français demandés dans les catalogues `src/*/Resources/fr-FR/**/Controllers.resx` : Placer, Passer et clic des gâchettes gauche/droite.
  - [x] Modifier `scripts/tools/translate-resx-argos.py` : conserver les quatre libellés français validés lors des futures traductions Argos.
  - [x] Reconstruire les ressources françaises de l'application avec sa version existante et recopier uniquement `Languages/fr-FR.dll` dans le build final ; vérifier les valeurs embarquées, sans retirer les modules.
  - [x] Modifier `Clock.Validation.csproj` / `Clock.Validation.cs` pour utiliser les assemblies construites et vérifier le sélecteur, la création et la réédition de la configuration dans une fenêtre RML temporaire ; créer `Captures/Ball.RML.Configuration.fr-FR.png`, puis consigner les résultats dans ce document.
  - [x] Supprimer `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Benchmarks/Clock/` et ses sorties temporaires.

### Données d'heure vérifiées dans AC-01

Sur le programme SHA-1 `8270cb61f9fbff252eafec411b4c67f0171f8687`, la RAM compacte de 65 quartets contient les dizaines/unités d'heure aux indices 60/61, de minutes 62/63, les dizaines de secondes en 64 et les unités de secondes en 51. Les passages 11:59:58 → 12:00:00 et 12:59:58 → 1:00:00 ont été exécutés par le programme, sans modification de son code. L'heure est affichée sur un cycle de douze heures.

La photo fournie par l'utilisateur précise la teinte LCD olive/kaki : aucun décor à ajouter, seulement une couleur de support propre à Ball sous les segments. L'image de la console est indépendante de cette sortie vidéo.

Reprise d’horloge validée : réglage manuel 8 h, référence UTC reculée de deux heures, reprise à 10 h. Le programme confirme également les changements manuels des heures et minutes avant validation par TIME.

## Correction de nomenclature des fichiers modifiés

- [x] Corriger les noms et leurs références
  - [x] Renommer les 30 `src/RetroMediaLab.App/Resources/<langue>/Emulation/EmulationMachine.resx` en `Emulation.Machine.resx` et modifier `Constants/Localization/LocalizationCatalogNames.cs` pour charger ce catalogue.
  - [x] Renommer les fichiers C# modifiés : `EmulationMachineDefinition.cs` en `Emulation.Machine.Definition.cs`, `ModelConstants.cs` en `Model.Constants.cs`, `MachineCatalog.cs` en `Machine.Catalog.cs`, `ModelCatalog.cs` en `Model.Catalog.cs`, `Input.Functions.NativePanels.cs` en `Input.Functions.Native.Panels.cs`, les fichiers `EmulationModuleSettingsSection*` modifiés en `Emulation.Module.Settings.Section*`, et les trois fichiers `GameWatchBall` en `GameAndWatch.Ball`.
  - [x] Renommer les quatre paires de vues `ModuleSettingsView.xaml` / `.xaml.cs` en `Module.Settings.View.xaml` / `.xaml.cs` ; actualiser les références de chemins existantes.
  - [x] Modifier ce document pour actualiser les chemins ; vérifier les catalogues XML et reconstruire les fichiers de l'application concernés.

- [x] Finaliser le relevé de nomenclature
  - [x] Renommer `src/RetroMediaLab.App/Constants/Localization/LocalizationCatalogNames.cs` en `Localization.Catalog.Names.cs` : conserver le type et le contenu du chargeur.
  - [x] Modifier `GameAndWatch.md` et `Nintendo.Savestates.md` : chemins actuels et résultats de validation ; supprimer le banc temporaire `Benchmarks/Clock/` après utilisation et vérifier le diff.

### Validation finale du 29 décembre 2026

Application DebugOptimized et 24 modules construits. Après renommage, recompilation de l'application : zéro erreur, zéro avertissement ; application et 29 satellites actualisés. Les 30 catalogues `Emulation.Machine.resx`, base comprise, sont des XML valides. Les renommages conservent types, clés de traduction et identifiants de machine.

Une fenêtre WPF RML temporaire utilisant les assemblies construites a vérifié la racine Game & Watch, les sélecteurs Silver/Ball, les chemins ROM/LCD et la réédition de la configuration créée par le module dans un stockage isolé. Le test ne simule pas un clic sur Créer. Fenêtre et dispatcher ont été fermés ; la capture est conservée dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Captures/Ball.RML.Configuration.fr-FR.png`. Les deux captures d'horloge et de jeu restent dans ce même dossier.

## Correction de la vue Général signalée

- [x] Corriger la présentation existante
  - [x] Modifier `Emulators/NintendoEmu/Factories/NintendoEmu.Machine.Factory.cs` dans Nintendo : déclarer l'installation intégrée sans recherche de versions externes via `CanSearchReleases = false`.
  - [x] Modifier `Emulation.Module.Settings.Section.Variants.cs` : employer le formulaire compact existant pour Série/Modèle et filtrer les informations redondantes du groupe déjà présentées par les sélecteurs et le panneau émulateur. Raccorder ce même descriptif dans `.Layout.cs` et `EmulationModuleSettingsSection.Presentation.cs`.
  - [x] Renommer le fichier de présentation modifié en `Emulation.Module.Settings.Section.Presentation.cs` ; conserver son type et ses références.
  - [x] Reconstruire l'application avec tous les modules dans `build/DebugOptimized/Retro Media Lab/`, vérifier la réussite et les fichiers produits ; consigner le résultat dans ce document.

Build de cette correction réussi : application et 24 modules présents. La suppression des sélections ROM/LCD et le remplacement du moteur Ball restent distincts de cette correction de présentation.

## Remplacement de Ball par une implémentation fonctionnelle C#

- [x] Remplacer l'exécution du programme externe
  - [x] Ajouter dans `artifacts/References/Machines/Nintendo/GameAndWatch/Silver/Ball/` les descriptions des règles, trajectoires et temporisations utilisées ; compléter `Sources.md` pour identifier leur provenance.
  - [x] Modifier `Ball.Board.cs` et créer les fichiers propres au jeu sous `Enums/`, `State/`, `Tables/`, `Services/` et `Constants/` : boucle fonctionnelle, commandes, trajectoires, score, fin de partie et bips ; retirer la dépendance SM5A de la board.
  - [x] Modifier `Services/Ball.Clock.cs`, `Constants/Ball.Clock.Constants.cs`, `State/Ball.Clock.Persistence.cs` et `State/Ball.Board.State.cs` : horloge directe, persistance du temps écoulé et sauvegarde du nouvel état versionné.
  - [x] Créer le rendu fixe de Ball dans son dossier `Services/` et ses données dans `Tables/` ; supprimer la sélection externe du dessin LCD et de la ROM dans `Functions/Ball.Configuration.cs` et les constantes devenues inutiles.
  - [x] Modifier les ressources Ball devenues inutiles en 00-Base et dans les langues, puis modifier le banc Ball existant pour vérifier commandes, score, échec, horloge et restauration sans fichiers ROM/SVG.
  - [x] Reconstruire les assemblies concernées, actualiser le module Nintendo du build existant et consigner les vérifications dans ce document.

- [x] Ranger les sorties du banc existant
  - [x] Modifier `artifacts/Tests_Machines/Nintendo/Game & Watch/Silver/Ball/Benchmarks/Ball.Validation.csproj` pour placer les sorties dans `../Current/<configuration>/` ; déplacer les sorties DebugOptimized générées vers ce dossier.
  - [x] Modifier `GameAndWatch.md` et `Nintendo.Savestates.md` : architecture fonctionnelle, captures, résultats et limites du remplacement ; conserver les références historiques sans les présenter comme validation du nouveau moteur.

### Résultat du remplacement fonctionnel

Ball démarre sans ROM ni SVG externe. Les anciens champs firmware de sa configuration sont ignorés ; aucun fichier utilisateur n'est déplacé ou supprimé. L'onglet ROM n'est plus proposé pour ce modèle par le module. Le SM5A reste disponible dans Chips, mais la board Ball ne l'exécute plus. Les contours fixes proviennent des références existantes ; ils n'ont pas été redessinés.

Banc existant exécuté en DebugOptimized : Game A jusqu'à 120 points, Game B jusqu'à 100, points par 1/10, échec sur une balle manquée, neuf valeurs de cadence de référence, réglage manuel d'heure, progression de l'horloge, persistance et rejeu vidéo/PCM/état identique sur 180 trames. Le cœur NintendoEmu initialise, sauvegarde et restaure Ball sans fichiers externes ; le descriptif RML masque l'onglet ROM. Les captures `Ball.Functional.*.png` sont dans le dossier Captures du banc Ball, et le résultat dans `Results/Ball.Functional.Validation.json`. Les binaires du banc sont dans `Current/DebugOptimized/`.

Module reconstruit sans erreur ni avertissement, version d'assembly 2.0.0.0 conservée ; DLL/PDB actualisées dans `build/DebugOptimized/Retro Media Lab/Modules/nintendo/`, empreinte source/destination identique. Les 24 modules du build complet restent présents.

Limites : il s'agit d'une implémentation fonctionnelle par événements, pas d'une simulation cycle par cycle. Les pas utilisent la cadence dérivée des mesures de référence, sans reproduire les variations de quelques cycles ni le défaut historique du compteur à la période 15. Les sons sont synthétisés aux fréquences/durées documentées. La fidélité de tous les cas extrêmes n'est pas affirmée et aucun nouveau résultat FPS n'est annoncé. Les anciennes validations SM5A/ROM mentionnées plus haut décrivent l'implémentation remplacée ; elles ne valident pas ce nouveau moteur.

## Mesures FPS de Ball

[Tests FPS de Ball — Silver](Silver/Ball/Ball.Tests.FPS.md) : protocole, résultats Debug/DebugOptimized/Release et empreintes des scènes.

## Flagman disponible

[Flagman — Silver](Silver/Flagman/Flagman.Tests.FPS.md) possède sa propre board et son moteur fonctionnel C#, avec les quatre commandes, les modes A/B, l’horloge et les savestates. Ball et Flagman sont regroupés sous Game & Watch/Silver par le catalogue de classement.

Les trois autres Silver sont raccordés à NintendoEmu : [Vermin](Silver/Vermin/Vermin.Tests.FPS.md), [Fire](Silver/Fire/Fire.Tests.FPS.md) et [Judge](Silver/Judge/Judge.Tests.FPS.md), chacun avec sa board, ses commandes et son état.


### Implémentations Gold

Les trois appareils sont raccordés à NintendoEmu, avec jeu direct C#, décor et LCD vectoriels, commandes GameInput, réveil, horloge persistante et états sauvegardés :

- [Manhole](Gold/Manhole/Manhole.Tests.FPS.md)
- [Helmet](Gold/Helmet/Helmet.Tests.FPS.md)
- [Lion](Gold/Lion/Lion.Tests.FPS.md)

### Contrôle de l’affichage complet

Une capture avec tous les segments LCD allumés est conservée pour chacun des huit appareils implémentés, dans `artifacts/Tests_Machines/Nintendo/Game & Watch/<série>/<jeu>/Captures/<jeu>.AllLcd.png` : Silver (Ball, Flagman, Vermin, Fire, Judge) et Gold (Manhole, Helmet, Lion).

Pour les Gold, les contours du décor et des LCD utilisent un repère d’écran commun, relevé dans les données de référence. Les silhouettes restent vectorielles : les images des sources ne sont pas chargées pendant l’émulation.

### Coût du rendu commun monochrome

Contrôle ciblé lors de l’ajout des décors couleur : tampon 1650 × 1080, tracés et correspondances LCD de Vermin, dessin de toutes les correspondances à chaque passage, 1 s de chauffe puis 3 s de mesure par passage, ordre avant/après/après/avant, DebugOptimized. Ce relevé mesure le rendu commun et la copie du tampon, pas les FPS d’une machine.

| Traitement | Avant 1 (µs) | Après 1 (µs) | Après 2 (µs) | Avant 2 (µs) |
| --- | ---: | ---: | ---: | ---: |
| Image LCD complète | 3216,615 | 3080,715 | 3100,762 | 2853,781 |

Empreinte de l’image identique sur les quatre passages : `5F07A891385D144BD392FF810D98D6004E03D1141C34F3B01855960AE058767F`. La moyenne passe de 3035,198 à 3090,738 µs (+1,83 %) ; l’écart entre les deux passages avant atteint 12 %. Cette dispersion ne permet pas de conclure à un effet de vitesse de cette taille. Aucun gain de performances n’est revendiqué.

### Implémentations Wide Screen

Les dix appareils ont une board, un écran vectoriel et des commandes propres, avec horloge, réveil, persistance et savestate. Fire FR-27 reste distinct de Fire RC-04 Silver. Les fiches ci-dessous contiennent le protocole et le tableau FPS ; aucune mesure FPS n’est inventée.

- [Parachute](Wide%20Screen/Parachute/Parachute.Tests.FPS.md)
- [Octopus](Wide%20Screen/Octopus/Octopus.Tests.FPS.md)
- [Popeye](Wide%20Screen/Popeye/Popeye.Tests.FPS.md)
- [Chef](Wide%20Screen/Chef/Chef.Tests.FPS.md)
- [Mickey Mouse](Wide%20Screen/Mickey%20Mouse/MickeyMouse.Tests.FPS.md)
- [Egg](Wide%20Screen/Egg/Egg.Tests.FPS.md)
- [Fire](Wide%20Screen/Fire/Fire.Tests.FPS.md)
- [Turtle Bridge](Wide%20Screen/Turtle%20Bridge/TurtleBridge.Tests.FPS.md)
- [Fire Attack](Wide%20Screen/Fire%20Attack/FireAttack.Tests.FPS.md)
- [Snoopy Tennis](Wide%20Screen/Snoopy%20Tennis/SnoopyTennis.Tests.FPS.md)

Les captures avec tous les LCD allumés sont classées dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Wide Screen/<jeu>/Captures/<jeu>.AllLcd.png`.

Validation du 30 décembre 2026 : **150 contrôles réussis en DebugOptimized** (quinze par appareil), dont les parties A/B, la fin de partie, les réglages et le déclenchement du réveil, la reprise identique de 600 trames et 125 secondes de temps RTC écoulé hors session. **70 captures** sont conservées. Les animations de perte et de prime sont simplifiées ; les bips sont synthétisés. Le banc temporaire et ses binaires ont été supprimés après utilisation ; les fiches machine conservent le protocole et les résultats utiles.

### Multi Screen vertical

[Oil Panic](Multi%20Screen%20vertical/Oil%20Panic/OilPanic.Tests.FPS.md) dispose de sa board et de ses deux LCD composés en une image vidéo. Validation DebugOptimized : 22 contrôles, dont les deux compteurs d’erreurs, les versements et primes, les parties A/B et la reprise de 600 trames. Les autres appareils suivent l’ordre du [plan de réalisation](GameAndWatch.Implementation.md).

[Donkey Kong DK-52](Multi%20Screen%20vertical/Donkey%20Kong/DonkeyKong.Tests.FPS.md) : 43 contrôles DebugOptimized, parcours naturel des deux LCD jusqu’au premier câble en A/B, quatre scènes ciblées de grue et reprise de 600 trames sur le crochet. Les limites de ce protocole sont précisées dans sa fiche.

## Mickey & Donald — Multi Screen vertical

Appareil DM-53 raccordé à NintendoEmu, deux dalles composées, commandes indépendantes Mickey/Donald et états persistants. [Résultats de validation](<Multi Screen vertical/Mickey & Donald/MickeyAndDonald.Tests.FPS.md>) : 41 contrôles, dont le premier niveau naturel sans erreur en A/B.

## Green House — Multi Screen vertical

Appareil GH-54 raccordé à NintendoEmu, deux dalles composées, déplacements différés et pulvérisation configurables. [Résultats de validation](<Multi Screen vertical/Green House/GreenHouse.Tests.FPS.md>) : 67 contrôles, dont dix points sans erreur dans les parties naturelles A/B.

## Donkey Kong II — Multi Screen vertical

Appareil JR-55 raccordé à NintendoEmu, deux dalles composées, saut combiné et clé en mouvement. [Résultats de validation](<Multi Screen vertical/Donkey Kong II/DonkeyKongII.Tests.FPS.md>) : 74 contrôles, dont les parcours naturels A/B jusqu’à la première serrure sans perte de vie et le sauvetage de Kong en scènes ciblées.

## Pinball — Multi Screen vertical

Appareil PB-59 raccordé à NintendoEmu, deux dalles composées et commandes des deux paires de batteurs. [Résultats de validation](<Multi Screen vertical/Pinball/Pinball.Tests.FPS.md>) : **106 contrôles DebugOptimized et 16 captures**, dont comparaison indépendante de 69 étapes, trois pertes naturelles en A, fins de partie, multibille B aux seuils ciblés, pile avec 125 secondes écoulées et rejeu identique de 600 trames. Les routines sont fixées en C#, sans ROM ou SVG sélectionnable. Le signal sonore est une substitution fonctionnelle ; les mélodies originales ne sont pas reproduites.

## Black Jack — Multi Screen vertical

La board BJ-60 est raccordée à NintendoEmu : deux dalles, quatre commandes GameInput, heure sur 24 heures, réveil, pile et savestate. **45 contrôles DebugOptimized et 26 captures**, dont les sept combinaisons B et les pénalités en scènes ciblées, le passage de minuit avec réveil, 125 secondes hors session et un rejeu identique de 180 trames. [Fiche de test](<Multi Screen vertical/Black Jack/BlackJack.Tests.FPS.md>). Aucun FPS mesuré ; son de substitution fonctionnel.

## Squish — Multi Screen vertical

La board MG-61 et ses raccordements sont créés : deux dalles, quatre directions, heure/réveil, pile et savestate, avec filtrage des segments LCD transitoires. 36 contrôles et 24 captures valident les parties A/B ciblées, l’heure/réveil, la pile, GameInput et les savestates. [Fiche de test](<Multi Screen vertical/Squish/Squish.Tests.FPS.md>).

## Bomb Sweeper — Multi Screen vertical

La board BD-62 et ses raccordements sont créés : deux dalles, quatre directions, heure/réveil, pile et savestate. 29 contrôles et 22 captures : labyrinthes A/B terminés naturellement, 80 étapes de RAM identiques au relevé indépendant, GameInput, heure/réveil, pile et savestates. [Fiche de test](<Multi Screen vertical/Bomb Sweeper/BombSweeper.Tests.FPS.md>).

## Safebuster — Multi Screen vertical

La board JB-63 et ses raccordements sont créés : deux dalles, gauche/droite, heure/réveil, pile et savestate. 35 contrôles et 27 captures : 273 étapes de RAM identiques au relevé indépendant, réception/vidage, quatrième bombe, bonus à 200 points, GameInput, heure/réveil, pile et savestates. [Fiche de test](<Multi Screen vertical/Safebuster/Safebuster.Tests.FPS.md>).

## Gold Cliff — Multi Screen vertical

La board MV-64 et ses raccordements sont créés : deux dalles, quatre directions/saut, Game/Continue, heure/réveil, pile et savestate. 37 contrôles réussis, dont 207 étapes comparées sur toute la RAM, trois pertes naturelles, checkpoint Continue, GameInput, pile et rejeu exact de 180 trames. 18 captures conservées ; les récompenses de fin de niveau et un parcours humain complet restent sans contrôle dédié. [Fiche de test](<Multi Screen vertical/Gold Cliff/GoldCliff.Tests.FPS.md>).

## Zelda — Multi Screen vertical

La board ZL-65 et ses raccordements sont créés : deux dalles vectorielles, combat, commandes, heure/réveil, pile et savestate. 39 contrôles réussis, dont 340 étapes RAM, un Goblin vaincu, escalier vers la deuxième chambre, fin de partie et checkpoint Continue. 19 captures ; parcours des huit mondes et objets sans contrôle dédié. [Fiche de test](<Multi Screen vertical/Zelda/Zelda.Tests.FPS.md>).

## Mario Bros. — Multi Screen horizontal

La board MW-56 appelle le SM510 autonome de Chips et compose ses deux dalles côte à côte avec 123 groupes LCD. Les 37 contrôles fonctionnels courants passent ; voir les limites et mesures de board dans la fiche. [Fiche de test](<Multi Screen horizontal/Mario Bros/MarioBros.Tests.FPS.md>).

### Rain Shower — LP-57

Board propre au LP-57 avec SM510 autonome, trois groupes d’entrées, directions et L/R via GameInput, deux dalles horizontales et 131 groupes LCD vectoriels. Les 39 contrôles courants passent, dont 330 étapes de RAM A/B, rejeu image/PCM, pile et trois fautes naturelles. [Fiche de test](<Multi Screen horizontal/Rain Shower/RainShower.Tests.FPS.md>).

### Lifeboat — TC-58

Board propre au TC-58 avec SM510 autonome, gauche/droite et Options via GameInput, deux dalles horizontales et 114 groupes LCD vectoriels. Les 32 contrôles courants passent, dont 330 étapes de RAM A/B, rejeu image/PCM et pile correcte pendant l’affichage du record B. [Fiche de test](<Multi Screen horizontal/Lifeboat/Lifeboat.Tests.FPS.md>).

## Donkey Kong Jr. New Wide Screen — DJ-101

Raccordement au SM510 autonome, programme fixe DJ-101, commandes directionnelles et saut par GameInput, panneau Options séparé. Vidéo d'une dalle 1647 × 1080 composée en vecteurs : décor imprimé et 94 groupes LCD. Savestate courant, heure réglée conservée avec temps écoulé, records A/B et alarme. Voir [la fiche DJ-101](New%20Wide%20Screen/Donkey%20Kong%20Jr/DonkeyKongJr.Tests.FPS.md) pour les validations et limites. Ce modèle est distinct des autres appareils Donkey Kong Jr.

## Mario’s Cement Factory New Wide Screen — ML-102

Board propre au ML-102 avec SM510 autonome, distinct du Table Top CM-72. Gauche/droite et ouverture, Options séparé, GameInput et commandes reconfigurables. Vidéo vectorielle 1647 × 1080 avec 129 groupes LCD et décor imprimé ; savestate et pile avec heure réglée + temps écoulé, records A/B et alarme. Voir [la fiche ML-102](New%20Wide%20Screen/Mario’s%20Cement%20Factory/MariosCementFactory.Tests.FPS.md) pour les résultats et limites.

## Manhole New Wide Screen — NH-103

Le NH-103 possède sa propre board et son SM510, distinct du Gold MH-06. Identité RML GameAndWatchManholeNewWideScreen ; quatre positions de plaque et Options raccordés à GameInput. Vidéo vectorielle avec 107 groupes LCD, savestate, pile, heure réglée + temps écoulé, records A/B et alarme. Voir [la fiche NH-103](New%20Wide%20Screen/Manhole/Manhole.Tests.FPS.md) pour les résultats et limites.

## Tropical Fish New Wide Screen — TF-104

Board propre au TF-104 avec SM510 autonome. Gauche/droite et Options raccordés à GameInput, vidéo vectorielle avec 116 groupes LCD, savestate, pile, heure réglée + temps écoulé, records A/B et alarme. Les échanges transitoires heure/alarme sont pris en compte lors de la capture. Voir [la fiche TF-104](New%20Wide%20Screen/Tropical%20Fish/TropicalFish.Tests.FPS.md) pour les résultats et limites.

## Édition spéciale Super Mario Bros. — YM-901-S

L’édition de 1987 existe bien : boîtier jaune Disk-kun et distribution au Japon comme prix du concours Famicom Grand Prix: F1 Race. Son gameplay est celui des versions YM-801 et YM-105. Le personnage Mario y utilise le dessin détaillé également présent sur YM-105, contrairement au dessin simplifié de YM-801. Sources : [présentation des trois versions](https://www.mariowiki.com/Super_Mario_Bros._(Game_%26_Watch)) et [FAQ YM-901](https://www.gameandwatch.ch/en/faq-questions-answers/super-mario-bros-ym-901.html), consultées le 31 décembre 2026.

RML possède déjà deux appareils séparés : `Boards/NewWideScreen/SuperMarioBros/` (YM-105) et `Boards/CrystalScreen/SuperMarioBros/` (YM-801), chacun avec ses dessins et raccordements. Il n’existe pas actuellement de board YM-901-S. La référence matérielle locale `artifacts/References/Machines/Nintendo/GameAndWatch/Silver/Ball/hh_sm510.cpp` regroupe les trois versions sous SM511 et suppose leur programme identique jusqu’à preuve contraire ; elle ne fournit pas de relevé indépendant du programme YM-901-S. Les deux boards existantes ne suffisent donc pas à établir une identité complète de cet appareil. Aucune troisième board n’est créée à partir de cette seule supposition, et aucune dimension physique du YM-901-S n’est déduite des photographies.

## Attribution des illustrations

Boxing BX-301 : photographie de Miguel Discart (24 février 2021, Pixel Museum), [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Nintendo_Game_%26_Watch_-_Boxing.jpg), sous [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0/). L’illustration dérivée destinée aux fichiers `nintendo-game-watch-boxing.png` et `GameAndWatchBoxing.png` conserve cette licence ; modifications : détourage du fond et évidement de la fenêtre LCD.

## Table Top, Panorama et Micro VS. — état courant

Les treize appareils sont raccordés à leur board propre, au SM511 de Chips, aux catalogues et aux profils de commandes. Fond et segments sont préparés une seule fois ; les captures sans LCD et avec tous les LCD sont conservées dans chaque banc. Table Top : 800 × 602, 93:70 ; Panorama : 800 × 412, 68:35 ; Micro VS. : 800 × 247, 94:29, deux manettes indépendantes et panneau séparé. Les coins des treize modèles récents ont été revus sans reprendre les dessins déjà approuvés.

Le catalogue contient 59 boards. Les fiches FPS de chaque modèle contiennent les mesures DebugOptimized et leur référence Git. Les limites de provenance CJ-71/CJ-93, SM-73/SM-91 et PG-74/PG-92 restent explicites dans les références de chaque Table Top ; aucune identité de programme indépendamment prouvée n’est affirmée pour ces trois paires. CM-72 dispose de sa donnée propre. Pour Donkey Kong 3, seule la fenêtre Game B retenue est silencieuse, avec PCM contrôlé contre R1 du SM511 direct ; Game A produit un PCM non nul.
