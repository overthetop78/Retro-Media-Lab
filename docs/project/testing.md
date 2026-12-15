# Tests et contrôles actuels

La suite automatisée actuelle est décrite directement dans ce document. Les anciens plans de
reconstruction ont été retirés après intégration de leurs résultats.

Les commandes de cette page s’exécutent depuis la racine du dépôt.

Le groupe 1.1 de `tests/RetroMediaLab.Tests` vérifie les sept onglets et leurs états, le routage des commandes, les requêtes de dialogues et leurs réponses simulées, la disposition hors écran, le placement sur des géométries simulées et les propriétés/liaisons des contrôles. Les libellés des menus sont contrôlés dans les langues du catalogue sans imposer de traduction ni de lettre d’accès.

Les vues sont créées en mémoire sur un Dispatcher STA. Aucun affichage, handle de fenêtre natif ni focus réel n’est nécessaire. Les anciens scénarios interactifs ont été remplacés ; la modalité et le focus natifs de WPF ne font pas partie des résultats déclarés couverts.

Dernière validation locale en configuration `Release` : **1 579 tests réussis, 0 échec, 0 ignoré, en 18 secondes**.

Les 41 groupes couvrent les 122 tâches du plan, réparties entre l’application, l’interface, le matériel, les médias et l’émulation. Les scénarios exercent les opérations et leur annulation, les réglages et profils, la localisation, les commandes et le protocole, la reconnaissance des images, les conteneurs, les codecs, les systèmes de fichiers, les conversions et migrations, ainsi que les adaptateurs, entrées et sorties audio/vidéo de Retro Media Lab.

Les données sont synthétiques et les accès aux fichiers de données sont simulés en mémoire, y compris pour les réglages, les conteneurs et les migrations. Les périphériques, processus, services réseau et cœurs externes sont remplacés aux interfaces ; les traitements intégrés de Retro Media Lab sont réellement exécutés. Aucun scénario ne lance de moteur d’émulation ou `gw.exe`.

## Tests des images disque

[RetroMediaLab.LocalDiskImageTests](../../tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj) contient tous les tests de reconnaissance, lecture, écriture, conversion, conteneurs, codecs et systèmes de fichiers des images disque, qu'ils utilisent des données synthétiques ou le corpus local. Il reste séparé de la solution principale et du workflow de release. L'audit local utilise en lecture seule `F:\Rétro`, `F:\86Box\Isos`, `C:\Users\overt\Documents\Retro Media Lab\Emulation\HDD` et `C:\Users\overt\86Box VMs`, sans copier, déplacer ni modifier les médias.

Tout test qui dépend d'une image locale, d'un matériel, d'une application ou d'une DLL externe est
une validation manuelle locale exécutée par le développeur qui possède cette ressource. Ces tests
restent hors de `RetroMediaLab.sln`, des workflows GitHub, des contrôles automatiques et de la fabrication
des releases. Ils ne doivent jamais pouvoir bloquer ou déclencher une publication.

```powershell
dotnet test tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj
```

## Contrôles exécutés pendant la release

Le workflow `release.yml` restaure, compile en configuration `Release` et exécute `RetroMediaLab.Tests` avant de construire les paquets, pour les déclenchements manuels (dont les snapshots) et les tags de release. Une erreur de compilation, un test en échec ou l’absence de test exécuté bloque la suite du workflow et la publication. Le nombre de tests est contrôlé directement dans la sortie de `dotnet test`. Les nouveaux groupes ajoutés à ce projet seront automatiquement inclus, sans filtre de catégorie.

Ce raccordement est configuré ; sa première exécution sur GitHub reste à vérifier lors d’une release.

Après la construction des paquets, le workflow prépare et vérifie les sources du wiki, teste l’installation en anglais et en français, puis teste une mise à jour depuis une ancienne installation simulée. L’ancien audit qui ouvre l’application a été retiré du workflow ; les exigences UI hors écran sont suivies dans les groupes Interface du plan.

Ces contrôles peuvent aussi être lancés localement après le packaging. Exemple pour les paquets `0.1.3` :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/tests/test-installer.ps1 -SetupPath dist/Retro-Media-Lab-0.1.3-win-x64-setup.exe -ExpectedVersion 0.1.3 -InstallerLanguage english
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/tests/test-installer.ps1 -SetupPath dist/Retro-Media-Lab-0.1.3-win-x64-setup.exe -ExpectedVersion 0.1.3 -InstallerLanguage french
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/tests/test-installer-upgrade.ps1 -CurrentVersion 0.1.3
```

| Contrôle | Ce qu’il vérifie |
|---|---|
| Installation | Installation silencieuse dans un dossier isolé sous `dist`, fichiers attendus, version, langue, puis désinstallation et nettoyage. |
| Mise à jour | Installation d’une ancienne version simulée, ajout de restes d’un ancien runtime .NET, mise à jour et suppression de ces fichiers obsolètes, puis désinstallation. |

Les contrôles d’installation refusent de démarrer si une installation Retro Media Lab est déjà enregistrée pour l’utilisateur.

## Validation du socle MediaEngine commun

La validation locale du socle commun a été exécutée en configuration `Debug`, sans les corpus locaux
de médias. Les quatre projets concernés compilent sans avertissement ni erreur :

```powershell
dotnet build src/RetroMediaLab.MediaEngine/RetroMediaLab.MediaEngine.csproj --no-restore --configuration Debug --verbosity quiet
dotnet build src/RetroMediaLab.App/RetroMediaLab.App.csproj --no-restore --configuration Debug --verbosity quiet
dotnet build src/RetroMediaLab.Emulation.Commodore/RetroMediaLab.Emulation.Commodore.csproj --no-restore --configuration Debug --verbosity quiet
dotnet build src/RetroMediaLab.Emulation.Atari/RetroMediaLab.Emulation.Atari.csproj --no-restore --configuration Debug --verbosity quiet
```

Les tests ciblés du registre de reconnaissance, des représentations de disquettes, de la conversion,
du partage du document et des frontières entre projets ont ensuite produit **10 réussites, 0 échec
et 0 test ignoré** :

```powershell
dotnet test tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj --no-restore --configuration Debug --filter "FullyQualifiedName~MediaRecognitionRegistryTests|FullyQualifiedName~FloppyMediaReadingTests|FullyQualifiedName~MediaConversionServiceTests|FullyQualifiedName~MediaExplorerTests" --verbosity quiet
dotnet test tests/RetroMediaLab.Tests/RetroMediaLab.Tests.csproj --no-restore --configuration Debug --filter "FullyQualifiedName~MediaEngineProjectBoundaryTests" --verbosity quiet
```

Le script de construction Debug standard a ensuite terminé avec succès :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/local-building/build.ps1 -Configuration Debug
```

Le script a produit l'application sans module d'émulation préinstallé. La présence de
`build/Debug/Retro Media Lab/retromedialab.exe` a été vérifiée après sa terminaison.

## Validation des vues de médias

Les tests généraux du Visualiseur ont été exécutés en configuration `Debug`, sans fichier du
corpus privé. Les **14 scénarios ont réussi, sans échec ni test ignoré** :

```powershell
dotnet test tests/RetroMediaLab.Tests/RetroMediaLab.Tests.csproj --no-restore --configuration Debug --filter "FullyQualifiedName~MediaVisualizationRoutingTests|FullyQualifiedName~FloppyVisualizationTests|FullyQualifiedName~OtherMediaVisualizationTests|FullyQualifiedName~MediaVisualizationLayoutTests" --verbosity minimal
```

Ils contrôlent le routage de `Flux`, `Sectors`, `Blocks`, `OpticalTracks` et `Sequential`, la
séparation des informations de flux et de secteurs, les sélections 64 bits, les informations
absentes, la progression, les tailles de fenêtre, les ressources de thèmes et les noms accessibles.
Les documents Blocks, OpticalTracks et Sequential employés ici sont synthétiques : leurs Readers
de fichiers sont ajoutés dans les feuilles suivantes.

Le build destiné à la vérification visuelle a ensuite été recréé avec la commande standard :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/local-building/build.ps1 -Configuration Debug
```

Le script a terminé avec succès et la présence de
`build/Debug/Retro Media Lab/retromedialab.exe` a été vérifiée. Dans cette version :

- ouvrir un fichier `.scp` depuis l'onglet **Visualisation** affiche la vue Flux ;
- ouvrir une image de disquette sectorielle reconnue, par exemple ADF, ST, MSA, ATR, D64, D71,
  D81, DSK, IMG, IMD, TD0, HFE ou 86F, affiche la vue Sectors sans fabriquer de faux flux ;
- les vues Blocks, OpticalTracks et Sequential sont enregistrées et couvertes par les tests
  synthétiques ; elles deviendront accessibles depuis l'onglet **Visualisation** dès que les
  Readers HDD, CD/DVD/optiques et tape/bande des feuilles suivantes fourniront ces
  représentations.

## Validation automatisée des autres familles de médias

Les Readers, structures et parcours d'Explorateur ajoutés pour les disques durs, les médias
optiques et les médias séquentiels ont été validés séparément en configuration `Debug`. Ces
contrôles ne dépendent pas des corpus locaux et ne constituent pas les essais manuels
finaux des images réelles.

```powershell
dotnet test tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj --no-restore --filter "FullyQualifiedName~RawHardDiskMediaTests"
dotnet test tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj --no-restore --filter "FullyQualifiedName~OpticalMediaTests"
dotnet test tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj --no-restore --filter "FullyQualifiedName~SequentialMediaTests"
dotnet test tests/RetroMediaLab.Tests/RetroMediaLab.Tests.csproj --no-restore --filter "FullyQualifiedName~OtherMediaExplorerScenarios"
```

Résultats obtenus :

- HDD : **5 réussites**, couvrant l'adressage 64 bits, MBR, EBR, GPT et le volume direct sans
  géométrie connue ;
- CD/DVD et optique : **4 réussites**, couvrant les déclarations BIN/CUE, les fichiers associés,
  les secteurs bruts, les sessions, les pistes et un volume ISO 9660 minimal ;
- tape et bande : **3 réussites**, couvrant une chronologie WAV stéréo, les pistes et faces
  déclarées ainsi que les segments non décodés ;
- Explorateur : **3 réussites**, couvrant le changement de partition HDD, le filtrage des pistes
  par session optique et l'affichage d'un contenu séquentiel.

Les images HDD et ISO 9660 ainsi que les documents de représentation sont construits en mémoire.
Le scénario WAV crée un fichier synthétique minimal dans le dossier temporaire du système parce
que le Reader WAV valide un véritable conteneur RIFF ; ce fichier est supprimé par le scénario dans
tous les cas. Aucun fichier des quatre racines d'audit n'est lu par ces commandes.

La construction Debug complète exécutée après ces validations a également réussi :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/local-building/build.ps1 -Configuration Debug
```

Le script a produit l'application sans module d'émulation préinstallé. La présence de
`build/Debug/Retro Media Lab/retromedialab.exe` a été vérifiée après sa terminaison.

## Validation autonome des compléments HDD

Les tests généraux des services HDD d'émulation et des Readers, Writers et conversions HDD de
MediaEngine ont été exécutés ensemble en configuration `Debug`, sans utiliser les corpus locaux :

```powershell
dotnet test tests/RetroMediaLab.LocalDiskImageTests/RetroMediaLab.LocalDiskImageTests.csproj -c Debug --no-restore --filter "FullyQualifiedName~RetroMediaLab.Tests.Emulation.HardDisks|FullyQualifiedName~RetroMediaLab.Tests.MediaEngine.HardDisk" --nologo -v:quiet
```

Résultat : **422 réussites, 0 échec et 0 test ignoré**. Cet ensemble couvre notamment les capacités
et compositions HDD, les variantes de conteneurs et systèmes de fichiers, les dépendances par
chemin, UUID ou SHA-1, la publication et la suppression collectives ainsi que la conversion par
plages avec annulation et préservation de la destination.

Le build Debug standard exécuté après ces validations a terminé avec succès :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/local-building/build.ps1 -Configuration Debug
```

Le script a produit l'application sans module d'émulation préinstallé. La présence de
`build/Debug/Retro Media Lab/retromedialab.exe` a été vérifiée après sa terminaison.

## Ancien contrôle interactif, manuel uniquement

`scripts/tests/test-app-accessibility.ps1` reste disponible pour ouvrir l’exécutable empaqueté, contrôler son redimensionnement avec le DPI Windows et inspecter les noms accessibles. Ce script nécessite un bureau ; il n’est plus appelé par le workflow de release ni par `RetroMediaLab.Tests`. Les tests hors écran ne sont pas présentés comme un remplacement de sa vérification du cadre natif.

## Contrat de fermeture WPF et graphique

La fermeture d'une machine attend maintenant la terminaison réelle de son thread de présentation
avant de détruire la surface vidéo. La limite précédente de trois secondes ne peut donc plus laisser
une surface, un signal ou un jeton d'annulation en attente. Les surfaces WPF, OpenGL, Direct3D 11 et
Vulkan vident aussi leurs images conservées ; les surfaces Veldrid attendent l'inactivité du
périphérique avant de libérer ses ressources.

Les fenêtres plein écran sont fermées même lorsqu'elles sont cachées. La fenêtre d'inspection
détachée annule son travail, détache ses événements et vide son contenu avec la fenêtre principale.
Au départ de l'application, les éventuelles fenêtres secondaires restantes sont fermées et leur
arbre de contenu est libéré avant la fin du `Dispatcher`.

L'infrastructure WPF des tests applique le même principe après chaque scénario : fermeture et
vidage des fenêtres sur le thread STA, traitement de la file WPF jusqu'à la priorité
`ApplicationIdle`, puis arrêt explicite de l'`Application` et du `Dispatcher` à la destruction de
la fixture. Elle attend ensuite la terminaison du thread et les finaliseurs. Cette modification n'a
pas déclenché l'audit manuel des corpus locaux ni lancé l'application.

L'exécutable `RetroMediaLab.LocalDiskImageTests` libère dans son bloc `finally` l'éventuelle `Application`
WPF chargée par l'analyse, ses fenêtres, son `Dispatcher` et les objets en attente de finalisation.
Le script `scripts/temp/analyze-media-data.ps1` démarre chaque
invocation `dotnet` sans créer de fenêtre, attend sa terminaison,
arrête son arbre de processus si l'exécution est interrompue et libère l'objet processus avant de
passer au média suivant. Ce contrat s'applique aussi aux erreurs de reconnaissance et de validation.

## Méthodologie de profilage des optimisations RML

Lorsque les mesures avant/après révèlent un surcoût inexpliqué, utiliser AMD uProf (`AMDuProfCLI.exe`) et PerfView avant de multiplier les benchmarks ou de modifier le code. AMD uProf est installé et opérationnel ; PerfView se trouve dans `C:\Tools\PerfView`. Ne pas refaire leur installation ni modifier les paramètres Windows pour les utiliser.

- Comparer les mêmes données et états invités, moteurs, paramètres .NET et fenêtres de chauffe/mesure, en Debug et Release. Alterner A/B/B/A si nécessaire et isoler les modifications indépendantes.
- Séparer les FPS sans instrumentation des captures de profilage. Borner la charge utile après la chauffe ; distinguer compilation initiale, exécution à chaud, allocations et GC.
- Employer AMD uProf pour les coûts CPU et les compteurs matériels disponibles ; PerfView pour les piles et événements .NET, JIT, allocations et GC. Compléter par EventPipe et le désassemblage JIT lorsque les captures natives ne couvrent pas correctement le code managé.
- Vérifier la couverture réelle des données. Une capture ETW réussie sans échantillons CPU n’est pas un profil CPU exploitable. Un symbole managé absent d’AMD n’établit pas un coût nul. Les temps échantillonnés ne donnent pas des nombres exacts d’appels.
- Examiner d’abord les fonctions responsables du temps observé ; ne pas optimiser un autre composant pour compenser une régression non attribuée. Ne conserver une optimisation qu’après validation fonctionnelle et bénéfice mesuré.
- Classer les captures dans `artifacts/Tests_Chips/.../Profiling` ou `artifacts/Tests_Machines/.../Profiling`, consolider les conclusions dans le rapport Markdown concerné et retirer les instruments temporaires. Fermer les cœurs, processus et sessions de profilage dans `finally`, y compris après un échec.

WPR et xperf ne constituent pas les outils à relancer systématiquement : leurs difficultés précédentes ne justifient pas de remplacer les outils déjà disponibles ni de modifier le système.
