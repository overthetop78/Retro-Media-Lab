# Directives de développement, d'audit et de validation

## 1. Respect du périmètre

- Respecter strictement la demande de l'utilisateur, sans extrapolation ni initiative hors périmètre.
- Respecter l'ordre des travaux demandé.
- Ne pas modifier d'autres composants pour compenser les défauts potentiels du composant étudié.
- Signaler et documenter les problèmes hors périmètre, sans les corriger sans autorisation.
- Ne pas transformer une demande d'analyse, de vérification ou de mesure en un chantier de développement.
- Ne pas introduire de fonctionnalité, d'abstraction ou de mécanisme non demandé.
- Ne pas utiliser d'agent IA secondaire ou local, notamment Gemma, sans autorisation explicite.
- Ajouter les nouvelles tâches demandées à la suite des tâches en cours, sauf indication contraire de l'utilisateur.
- Ne pas interrompre inutilement les travaux pour demander une décision pouvant être prise à partir des consignes existantes.

## 2. Analyse préalable

- Avant chaque modification, identifier précisément le problème, sa cause et les éléments concernés.
- Déterminer les validations réellement nécessaires avant de modifier le code.
- Examiner l'implémentation existante avant de proposer une nouvelle solution.
- Privilégier la correction de la cause réelle plutôt que les contournements et les correctifs superficiels.
- Ne pas introduire d'hypothèse non vérifiée comme un fait établi.
- Ne pas refaire une analyse déjà effectuée si aucun changement ne la remet en cause.
- Ne pas multiplier les recherches, lectures de fichiers et inventaires lorsque les informations nécessaires sont déjà disponibles.
- Consulter prioritairement la documentation existante et le code source actuel.
- Ne pas parcourir systématiquement les anciens fichiers temporaires ou résultats de tests.

## 3. Architecture et dépendances

- Respecter strictement les responsabilités de chaque projet.
- Vérifier l'emplacement architectural d'un composant avant de le modifier, le compléter ou l'optimiser.
- Ne pas placer dans Chips un assemblage matériel complet, une machine, un lecteur complet ou un firmware HLE lorsqu'il ne représente pas un véritable circuit intégré.
- Identifier les composants selon leur fabricant et leur référence matérielle réelle.
- Ne pas inventer une référence matérielle pour une implémentation dont l'identité exacte n'est pas établie.
- Conserver les comportements spécifiques aux machines dans les projets Emulation correspondants.
- Ne pas dupliquer une fonctionnalité déjà disponible dans un autre projet.
- Réutiliser les contrats, interfaces et services existants avant d'en créer de nouveaux.

### 3.1. Chips

- Chips contient les implémentations des circuits intégrés et leurs contrats matériels.
- Chips doit rester indépendant des autres projets RetroMediaLab.
- Chips ne doit appeler aucun service appartenant à Emulation, MediaEngine, MediaFileSystems, MediaAnalysis ou Application.
- Les interactions avec les autres composants doivent passer par des interfaces matérielles, des signaux ou des callbacks appropriés.
- Les projets Emulation assemblent les puces et leur fournissent les raccordements nécessaires.
- Ne pas introduire de dépendance vers une implémentation concrète d'une machine.
- Ne pas introduire de logique de lecture de formats de fichiers ou de supports dans Chips.
- Les fonctionnalités communes à plusieurs révisions d'une puce doivent être mutualisées.
- Spécialiser uniquement les différences matérielles réelles entre les révisions.
- Ne pas pénaliser une ancienne révision avec les fonctionnalités supplémentaires d'une autre révision lorsqu'elles ne sont pas utilisées.

### 3.2. Emulation et Emulation.*

- Emulation expose les contrats et services communs nécessaires aux machines.
- Les projets Emulation.Sega, Emulation.Acorn et autres projets équivalents assemblent les composants matériels.
- Les cartographies mémoire, raccordements matériels, schedulers propres aux machines et firmwares HLE appartiennent aux couches d'émulation appropriées.
- Les machines récupèrent les données des médias à travers les contrats et services existants.
- Les machines transmettent ensuite les données aux composants matériels concernés.
- Ne pas introduire de dépendance inverse depuis Chips ou MediaEngine vers une machine.

### 3.3. MediaEngine

- MediaEngine assure la lecture, l'écriture, la conversion et le traitement des supports et formats pris en charge.
- Centraliser les traitements génériques des médias dans MediaEngine.
- Centraliser notamment la lecture des secteurs, pistes, blocs, banques mémoire, sous-canaux et données audio.
- Réutiliser les lecteurs et sessions de médias existants.
- Ne pas créer de lecteur concurrent pour un format déjà pris en charge.
- Ne pas dupliquer les parseurs, décodeurs ou mécanismes de reconstruction dans les projets Emulation ou Chips.
- Ne pas introduire de connaissance des machines ou de leurs puces dans MediaEngine.
- Respecter les particularités des supports physiques et les limitations de lecture ou d'écriture propres à chaque support.

### 3.4. MediaFileSystems et MediaAnalysis

- MediaFileSystems assure l'interprétation et l'exploration des systèmes de fichiers et structures de données des supports.
- MediaAnalysis assure l'identification, l'analyse et la vérification des contenus et caractéristiques des médias.
- Respecter la séparation entre lecture physique ou logique du support, exploration de son contenu et analyse de ses données.
- Ne pas déplacer arbitrairement ces responsabilités dans les projets d'émulation.

### 3.5. Machines, puces et modules intégrés

- Principe d’encapsulation : rien de l’implémentation d’une puce n’est visible ni accessible de l’extérieur, sauf son API publique explicitement définie. Les modules, constantes, états internes, helpers et types d’implémentation restent internes à la puce ; ne pas les rendre publics pour faciliter un raccordement.
- Chaque dossier `Machines/<Machine>/` possède la carte et les raccordements de sa machine : cartographie mémoire, routes entre composants, interruptions, DMA et ordonnancement.
- Chaque board est propre à une seule machine. Une variante utilisant des puces différentes possède sa propre board, même si une partie de son code ressemble à celui d’une autre variante. Ne pas utiliser une board générale pour sélectionner plusieurs assemblages matériels par des branches ou des paramètres de modèle.
- Cette règle s’applique à tous les émulateurs, notamment AcornEmu et SegaEmu ; les chemins Sega ci-dessous sont seulement des exemples.
- Ranger la board dans le dossier de la machine ou de sa famille, avec le nom de la variante et la nomenclature à points : `SegaEmu/Machines/Dreamcast/Dreamcast.Board.cs`, `SegaEmu/Machines/MasterSystem/MasterSystem.Board.cs`, `SegaEmu/Machines/MasterSystem/MasterSystemII.Board.cs`, `SegaEmu/Machines/MegaDrive/MegaDrive.Board.cs`, `SegaEmu/Machines/MegaDrive/MegaDriveII.Board.cs`, `SegaEmu/Machines/MegaCd/MegaCd.Board.cs`, `SegaEmu/Machines/MegaCd/MegaCdII.Board.cs`.
- La board possède et raccorde uniquement les composants du montage qu’elle représente. Ne pas placer cet assemblage dans un dossier `Common` partagé entre plusieurs machines ou dans une puce.
- Deux puces physiquement distinctes ne doivent jamais s’appeler directement, posséder l’instance de l’autre ou accéder à ses modules. La machine réalise leurs routes au moyen des contrats matériels, bus, signaux ou callbacks des puces.
- Un module intégré physiquement à une puce appartient à cette puce : son code, son état, sa durée de vie et ses raccordements internes restent dans le dossier et sous la responsabilité de la puce propriétaire.
- Une puce peut appeler ses propres modules internes et assurer leurs échanges. Les modules ne doivent pas communiquer directement avec l’extérieur de leur puce.
- Tout consommateur extérieur, y compris la carte mère, passe par l’API de la puce propriétaire pour atteindre une fonction de ses modules. Il ne doit ni importer leurs namespaces internes, ni les instancier, ni les appeler directement. Par exemple, la machine appelle Holly, qui donne accès aux fonctions de son PowerVR2.
- Les consommateurs extérieurs ne doivent pas importer les classes de constantes internes d’une puce. Ils utilisent son API publique et ses contrats matériels. Si une valeur est nécessaire aux échanges, l’exposer explicitement dans ces contrats, sans rendre accessible toute la classe de constantes interne.
- Un alias `using` ne change pas cette règle : c’est la dépendance vers l’intérieur de la puce qui compte, même lorsque son nom est masqué par un alias explicite.
- Une référence de fabricant ou de modèle peut identifier un module interne, mais ne le transforme pas en puce externe autonome.
- Lorsqu’une fonction existe à la fois comme module intégré et comme véritable puce externe, conserver deux implémentations distinctes, chacune à sa place et avec son identité. Par exemple, les MEMC, IOC et VIDC intégrés à l’ARM250 restent internes ; les versions externes des anciens Archimedes et de l’A3000 sont des puces séparées raccordées par leur carte.
- Ne pas faire hériter une puce externe de l’implémentation d’un module ARM250, ni lui imposer les contrats d’accès de l’ARM250. Ne pas déplacer les vrais composants externes dans une puce qui ne les contient pas physiquement.
- Un déplacement de fichiers doit également corriger les namespaces, la propriété des instances et les appels des consommateurs. Changer seulement l’emplacement ne corrige pas un accès direct interdit.
- Le choix, la répartition, les budgets, les échéances et le calibrage du multithreading appartiennent à la machine, selon l’option utilisateur et les possibilités de son montage. Les puces restent autonomes ; elles ne choisissent ni ne créent implicitement leurs threads.

### 3.6. Dynarec et multithreading des puces et machines

- Appliquer aussi l’encapsulation à `Common/Dynarec` et `Common/Multithreading` : seuls leurs points d’entrée et contrats explicitement prévus pour les consommateurs constituent leur API. Les caches, tables, buffers, états et mécanismes de synchronisation d’implémentation restent internes. Toute différence nécessaire doit être justifiée par leur rôle de services génériques partagés, et non par un accès de commodité à leurs détails internes.
- Organiser le raccordement par machine : inventorier ses puces et leurs modules programmables, puis traiter chaque puce. Réutiliser ensuite cette puce dans les autres machines, avec leurs propres raccordements.
- Le dynarec concerne les CPU, DSP et autres unités exécutant un jeu d’instructions programmable. Ne pas l’appliquer automatiquement aux DMA, FIFO, timers, contrôleurs à logique fixe ou listes de commandes vidéo.
- La puce possède la connaissance de son jeu d’instructions, son décodage, sa traduction, son état invité et ses effets matériels. Pour un DSP ou CPU intégré, ce raccordement appartient à la puce propriétaire du module.
- `Chips/Common/Dynarec/` fournit les mécanismes génériques de compilation et d’exécution native. Il ne contient ni particularité de machine, ni politique propre à une puce. Les capacités et paramètres spécifiques sont fournis par leur propriétaire ; ne pas imposer une valeur arbitraire commune à toutes les puces.
- Adapter les puces aux API du dynarec commun. Ne modifier ce dernier que pour un défaut réel ou une évolution générique explicitement demandée, jamais pour y introduire les choix particuliers d’une puce.
- La machine choisit les modes d’exécution autorisés et applique les options utilisateur. Activer le dynarec doit réellement raccorder l’unité concernée au moteur natif ; ne pas présenter une simple boucle d’interprétation comme une traduction native.
- Le choix interpréteur/dynarec est indépendant du choix mono/multithreading : les deux modes peuvent être exécutés sur un worker si le montage le permet.
- `Chips/Common/Multithreading/` fournit la coordination générique, les workers, les commandes sur le propriétaire, la pause, l’arrêt et l’exclusivité. Il ne choisit pas les puces à paralléliser et ne calibre pas leur temps émulé.
- La machine décide des unités exécutées sur ses workers, selon les dépendances matérielles et l’option utilisateur. Elle fournit les budgets et échéances et synchronise les bus, DMA, interruptions et mémoires partagées aux moments nécessaires.
- Une machine qui n’envoie aucun travail sur un autre thread reste mono, même si l’option multithreading est activée. Ne pas créer un thread ni une synchronisation sans travail parallèle prévu par cette machine.
- Une puce conserve son état et ses points d’entrée autonomes ; la machine peut les appeler directement en mono ou depuis le worker propriétaire en multi. La puce doit permettre la sortie coopérative nécessaire à la pause, à l’arrêt et à l’exclusivité, sans choisir elle-même sa politique de threading.
- Chaque instance possède son état invité et sa durée de vie. Ne jamais exécuter simultanément la même instance sur plusieurs threads. Le partage éventuel d’un cache de code ne permet pas de partager sans protection les états, mappings ou tables appartenant à des propriétaires distincts.
- Les commandes de mapping, de restauration et de réinitialisation sont demandées par la machine et exécutées par le thread propriétaire. Une demande d’invalidation n’est pas une commande de mapping.
- Une exécution active rend sa session avant d’attendre une exclusivité ; elle ne doit jamais attendre son propre arrêt. Une pause ou un arrêt doit également pouvoir annuler une attente d’entrée dans le groupe.
- La machine déclenche la fermeture et rejoint effectivement ses workers. Les puces et ressources appartenant à un worker sont libérées sur leur thread propriétaire, dans son bloc `finally`, avant sa terminaison. La machine libère ensuite les ressources dont son thread principal est propriétaire, dans son propre bloc `finally`. Ne pas détruire une ressource empruntée à un autre propriétaire.
- Conserver les raccordements dynarec et multithreading distincts des déplacements et corrections d’appartenance matérielle. Respecter les étapes et limites de commit demandées par l’utilisateur.

## 4. Organisation et nommage du code

- Respecter l'organisation existante des projets.
- Classer les composants selon leur catégorie, leur fabricant et leur référence matérielle.
- Utiliser des dossiers correspondant aux responsabilités réelles des fichiers.
- Séparer les constantes, contrats, interfaces, énumérations, services et états lorsque cela est pertinent.
- Découper les fichiers volumineux par responsabilité fonctionnelle.
- Ne pas créer de découpage artificiel produisant inutilement des fichiers ou des abstractions.
- Utiliser la convention de nommage à points pour les fichiers C# :

  `Composant.Fonction.SousFonction.cs`

- Appliquer cette convention à l'ensemble des fichiers concernés par une réorganisation.
- Renommer également les types et actualiser les références lorsque leur nom ne correspond plus à leur responsabilité.
- Ne pas confondre le nom d'un fichier avec le nom d'un type C#.
- Ne jamais utiliser un alias `using` composé d’une seule lettre, comme `using C = ...`, `using D = ...` ou `using N = ...`. Employer un nom explicite qui indique le type, le composant ou le rôle réel, par exemple `Dynarec`, `Arm250Constants` ou `HollyChip`, pour permettre une lecture immédiate du code et éviter les conflits d’alias.
- Respecter les références officielles des composants.
- Éviter les préfixes propres à une machine pour les composants matériels génériques.
- Ne pas conserver d'anciens fichiers, alias ou implémentations devenus inutiles après un déplacement.
- Vérifier les références des consommateurs après chaque réorganisation.

Exemple :

```text
Controllers/
└── Fabricant/
    └── Composant/
        ├── Constants/
        ├── Contracts/
        ├── Enums/
        ├── Interfaces/
        └── Services/
            ├── Composant.cs
            ├── Control/
            ├── Registers/
            ├── Dma/
            ├── Interrupts/
            └── State/
```

Ne créer que les dossiers et fichiers réellement nécessaires au composant.

## 5. Fidélité fonctionnelle, simplification et performances

### 5.1. Objectif de l'émulation

- Reproduire le comportement observable du composant matériel, sans imposer une reproduction exacte de son fonctionnement interne.
- Privilégier une émulation fonctionnelle, performante et compatible avec les logiciels utilisant le composant.
- Ne pas chercher systématiquement une précision cycle par cycle lorsque celle-ci n'apporte aucun bénéfice fonctionnel.
- La fidélité matérielle interne n'est pas une fin en soi.
- Les performances constituent un objectif prioritaire de l'émulation.
- Utiliser les documentations matérielles pour comprendre les fonctionnalités, les comportements attendus et les contraintes réellement nécessaires.

### 5.2. Simplification et optimisation

- Autoriser et encourager la simplification des mécanismes matériels lorsque le comportement observable reste suffisamment fidèle.
- Remplacer les traitements matériels complexes par des algorithmes logiciels plus efficaces lorsque cela est possible.
- Ne pas reproduire une limitation matérielle interne lorsqu'elle n'a aucune incidence sur le fonctionnement des logiciels émulés.
- Regrouper les opérations, les cycles, les transferts et les événements lorsque leur traitement individuel n'est pas nécessaire.
- Privilégier les traitements par échéance, par bloc, par lot ou par événement plutôt que les boucles cycle par cycle.
- Utiliser les capacités des processeurs modernes : SIMD, SSE2, AVX2, tables précalculées, caches, accès mémoire directs et compilation dynamique lorsque celle-ci est pertinente.
- Éviter les simulations intermédiaires dont les résultats ne sont jamais observés ni utilisés.
- Ne pas reproduire systématiquement chaque signal électrique, chaque broche ou chaque état interne si leur simulation n'est pas nécessaire.
- Ne pas ajouter de traitement coûteux pour une fonctionnalité inutilisée.
- Privilégier les chemins rapides pour les usages courants et isoler les traitements complexes ou occasionnels.
- Ne pas complexifier une implémentation rapide et fonctionnelle uniquement pour la rapprocher de l'architecture électronique originale.

### 5.3. Précision nécessaire

- Préserver les registres, interruptions, compteurs, échanges de données et effets secondaires réellement observables.
- Respecter les fréquences et temporisations matérielles lorsque celles-ci influencent le fonctionnement des logiciels.
- Autoriser les approximations temporelles lorsqu'elles n'entraînent pas de problème fonctionnel significatif.
- Distinguer le temps émulé du temps d'exécution sur la machine hôte.
- Augmenter la précision uniquement lorsqu'elle est nécessaire pour corriger un défaut, améliorer la compatibilité ou satisfaire une demande explicite.
- Ne pas imposer une précision supérieure à celle réellement nécessaire au fonctionnement de la machine.
- Ne pas considérer le fonctionnement interne du matériel original comme l'unique méthode d'implémentation acceptable.
- Documenter les approximations significatives sans les considérer systématiquement comme des défauts à corriger.

### 5.4. Arbitrage entre précision et performances

- Rechercher systématiquement le meilleur compromis entre compatibilité, fidélité fonctionnelle, simplicité et performances.
- À comportement fonctionnel équivalent, privilégier systématiquement l'implémentation la plus rapide.
- Ne pas accepter automatiquement une perte de performances sous prétexte d'améliorer la fidélité matérielle.
- Lorsqu'une amélioration de précision entraîne un surcoût significatif, rechercher une implémentation alternative plus efficace.
- Ne pas remplacer un algorithme rapide et validé par une simulation matérielle détaillée sans bénéfice fonctionnel démontré.
- Ne créer plusieurs niveaux de précision que lorsque leur intérêt est réel et justifié.
- Lorsqu'un mode précis est nécessaire, préserver autant que possible un mode rapide pour les usages courants.
- Ne pas sacrifier la compatibilité ou introduire de défaut fonctionnel pour obtenir artificiellement de meilleures performances.

### 5.5. États et contextes

- Conserver uniquement les états internes nécessaires au fonctionnement et à la restauration correcte du composant.
- Ne pas sauvegarder les états intermédiaires qui peuvent être recalculés efficacement.
- Privilégier des contextes compacts et rapides à capturer et à restaurer.
- Ne modifier le format des contextes que lorsque cela est nécessaire.
- Versionner les formats de contexte lorsque leur structure évolue.

### 5.6. Validation

- Vérifier les résultats fonctionnels plutôt que chercher systématiquement une identité du fonctionnement interne.
- Comparer les données, registres, interruptions, images, PCM et comportements observables lorsque cela est pertinent.
- Mesurer systématiquement le coût des améliorations de précision susceptibles d'affecter les performances.
- Conserver les simplifications et optimisations dont les bénéfices sont démontrés et dont les résultats fonctionnels restent satisfaisants.
- Ne pas poursuivre une recherche de fidélité matérielle supplémentaire lorsqu'elle n'apporte aucune amélioration concrète.

Le matériel original définit le comportement à reproduire, mais
n'impose pas la manière de l'implémenter.

L'objectif est d'émuler efficacement le matériel, pas de reproduire
inutilement toute sa complexité électronique.

## 6. Sélection et pertinence des tests

- Identifier précisément ce que chaque test doit vérifier et pourquoi il est pertinent.
- Réutiliser prioritairement les tests existants.
- Exécuter uniquement les tests concernés par les modifications.
- Ajouter de nouveaux tests uniquement lorsqu'un comportement important n'est pas déjà couvert.
- Ne pas multiplier les tests redondants ou sans rapport direct avec la modification.
- Ne pas relancer des validations déjà réussies si aucune modification ne les remet en cause.
- Lorsqu'un test échoue, rechercher sa cause réelle avant de modifier le code.
- Ne jamais modifier les résultats attendus d'un test uniquement pour le faire réussir.
- Utiliser des oracles indépendants lorsque la correction modifie un comportement auparavant erroné.
- Signaler séparément les échecs préexistants ou hors périmètre.
- Présenter les comportements effectivement vérifiés, et non uniquement le nombre de tests réussis.
- Ne pas créer systématiquement un nouveau projet de tests temporaire lorsqu'un projet existant convient.
- Classer les tests permanents selon le composant, la machine ou le projet réellement testé.

## 7. Validation des performances

- Toute modification d'un chemin d'exécution critique doit faire l'objet d'une mesure avant et après.
- Établir une référence avant toute modification susceptible d'affecter les performances.
- Réutiliser une référence existante lorsque son protocole, ses sources et ses paramètres restent valides.
- Comparer les versions dans des conditions strictement identiques : configuration, charge de travail, paramètres, données et durée de mesure.
- Utiliser des mesures suffisamment représentatives pour distinguer un gain réel de la dispersion naturelle.
- Employer, lorsque nécessaire, un protocole alterné A/B/B/A pour limiter l'influence des variations de charge.
- Mesurer chaque optimisation indépendamment avant de la combiner avec d'autres.
- Comparer les performances en Debug et en Release lorsque la modification peut affecter différemment ces configurations.
- Vérifier les effets de l'inlining, des appels de méthodes et du code généré par le JIT lorsqu'un chemin critique est modifié.
- Ne pas considérer un renommage, un déplacement de code ou une extraction de méthodes comme automatiquement neutre en performances.
- Ne pas confondre le temps d'exécution d'une suite de tests avec les performances du composant testé.
- Ne pas annoncer de gain ou de régression sans résultats chiffrés suffisamment fiables.
- Vérifier les allocations mémoire dans les chemins critiques.
- Privilégier les tampons réutilisables et les traitements sans allocation pendant l'émulation.
- Utiliser AMD μProf, PerfMon, EventPipe ou le désassemblage JIT uniquement lorsqu'ils apportent des informations nécessaires à l'analyse.
- Ne pas lancer systématiquement plusieurs outils de profilage lorsque les mesures classiques suffisent.
- Ne pas modifier les paramètres du système d'exploitation sans autorisation.
- Ne pas présenter les échantillons d'un profileur comme des nombres exacts d'appels.

## 8. Performances intrinsèques et intégration

- Lors de l'audit d'un composant, mesurer prioritairement ses performances intrinsèques.
- Distinguer le coût du composant de celui de son intégration dans une machine ou dans l'application.
- Ne pas utiliser systématiquement les FPS de la machine complète comme unique indicateur de performance.
- Une optimisation locale démontrée peut être conservée même si elle n'améliore pas significativement les FPS globaux, à condition de préserver la fidélité et de ne pas introduire de régression significative.
- Ne pas modifier un composant correct et performant pour compenser les défauts éventuels d'un scheduler, d'un CPU, d'un bus ou d'un autre composant.
- Reporter les problèmes d'intégration à l'audit du composant ou de la machine responsable.
- Si l'utilisateur demande uniquement une mesure locale, ne pas lancer de benchmark de la machine complète.
- Lorsqu'une validation de machine est nécessaire, utiliser les configurations pertinentes parmi :
  - Debug interpréteur.
  - Debug dynarec.
  - Release interpréteur.
  - Release dynarec.
- Ne pas tester un dynarec sur un composant ne disposant pas de jeu d'instructions programmable.
- Comparer autant que possible les états invités, les cycles, les images, le PCM, les interruptions et les données transférées.
- Ne pas attribuer une variation de FPS à une modification locale lorsque le déroulement du programme invité a également changé.

## 9. Conservation des optimisations

- Conserver uniquement les optimisations dont le bénéfice est démontré et reproductible sur des scénarios pertinents.
- Retirer les optimisations sans bénéfice mesurable ou introduisant une régression significative.
- Ne pas conserver une optimisation uniquement parce qu'elle paraît théoriquement plus rapide.
- Ne pas dégrader les performances pour améliorer uniquement l'organisation ou l'esthétique du code.
- Si une réorganisation introduit une régression, identifier et corriger sa cause sans abandonner inutilement l'objectif architectural.
- Préserver les corrections matérielles validées lors du retrait d'une optimisation.
- Ne pas complexifier inutilement le code pour obtenir un gain négligeable.
- Ne pas poursuivre les optimisations lorsque les objectifs demandés sont atteints.
- Ne pas multiplier les variantes d'optimisation sans avoir identifié la cause du coût observé.
- Ne pas chercher à corriger une régression de performances qui n'est pas reproductible.
- Documenter les surcoûts justifiés par une correction matérielle nécessaire.

## 10. Compilations ciblées

- Limiter les compilations aux projets nécessaires à la validation.
- Réutiliser les assemblies et les dépendances déjà compilées lorsqu'elles sont toujours valides.
- Ne pas lancer de compilation globale pour une modification locale sans nécessité identifiée.
- Ne pas recompiler systématiquement tous les modules après chaque modification.
- Ne pas recompiler plusieurs fois un projet inchangé sans justification.
- Distinguer une compilation de validation d'une campagne de tests.
- Ne pas transformer des avertissements de compilation hors périmètre en nouveaux travaux de correction.
- Réserver les compilations globales aux modifications transversales, aux validations qui les nécessitent réellement ou aux demandes explicites de l'utilisateur.
- Ne pas créer de copie complète du dépôt lorsqu'une référence ciblée suffit.
- Ne pas reconstruire une ancienne référence lorsque des binaires valides et identifiés sont déjà disponibles.

## 11. Présentation des résultats

- Présenter immédiatement les résultats chiffrés obtenus, sans attendre la fin de l'ensemble des travaux.
- Indiquer les valeurs avant et après, les unités, les configurations et les écarts en pourcentage.
- Fournir les valeurs minimales, moyennes, médianes et maximales lorsqu'elles sont pertinentes.
- Distinguer les résultats mesurés, les estimations, les hypothèses et les conclusions démontrées.
- Ne pas masquer une régression derrière une réussite fonctionnelle.
- Ne pas présenter une optimisation comme efficace sans fournir les mesures correspondantes.
- Préciser les limites des mesures, les validations manquantes et les éventuelles différences de protocole.
- Les tests fonctionnels contrôlent le comportement et la fidélité, mais ne prouvent pas l'absence de régression de performances.
- Un gain de performances ne prouve pas la fidélité matérielle.
- Utiliser les unités adaptées : ns, µs, ms, secondes, FPS, octets et pourcentages.
- Ne pas répéter inutilement les résultats déjà présentés.
- Ne pas produire de messages de progression sans information nouvelle ou utile.

## 12. Documentation et traçabilité

- Documenter les corrections réellement effectuées, leurs raisons et leurs résultats.
- Conserver les références techniques utilisées.
- Consigner les protocoles, les références Git et les résultats de mesure utiles aux comparaisons futures dans les documents Markdown.
- Documenter les optimisations essayées, conservées ou retirées, ainsi que les raisons de ces décisions.
- Ne pas supprimer les références de performances historiques utiles présentes dans la documentation.
- Ne pas modifier inutilement la documentation après chaque opération intermédiaire.
- Maintenir une documentation concise, exploitable et conforme au code réellement livré.
- Réutiliser et compléter la documentation existante d'un composant plutôt que multiplier les documents redondants.
- Les documents Markdown doivent être autonomes et compréhensibles après suppression des fichiers temporaires.
- Ne pas utiliser un journal temporaire comme unique preuve ou unique source d'un résultat définitif.
- Ne pas laisser de références indispensables vers des fichiers temporaires destinés à être supprimés.
- Ne conserver les journaux bruts de manière permanente que lorsqu'une nécessité précise est identifiée.

## 13. Organisation et gestion du dossier artifacts

### 13.1. Rôle du dossier

- Le dossier `artifacts` est principalement un espace de travail temporaire.
- Il ne constitue pas un historique permanent des audits, compilations, tests ou benchmarks.
- Respecter et réutiliser les dossiers de classement déjà présents.
- Ne pas créer une nouvelle arborescence lorsqu'une arborescence appropriée existe déjà.
- Ne pas multiplier les dossiers temporaires à la racine.
- Ne pas créer un nouveau dossier par audit, par tentative, par lot ou par commit.
- Ne pas utiliser les anciens artifacts comme source principale d'informations.
- Consulter prioritairement le code, Git et la documentation Markdown.
- Ne pas parcourir récursivement l'intégralité du dossier artifacts sans nécessité explicite.

### 13.2. Arborescence commune

Utiliser l'organisation suivante en priorité, en réutilisant les dossiers existants correspondants :

```text
artifacts/
├── Tests_Chips/
│   ├── Audio/
│   │   └── Yamaha/
│   │       └── YM2612/
│   ├── Controllers/
│   │   ├── Sanyo/
│   │   │   └── LC8951/
│   │   └── Sega/
│   │       ├── GAPS/
│   │       └── MCE/
│   ├── CPU/
│   │   └── Hitachi/
│   │       └── SH7095/
│   ├── Memory/
│   ├── Network/
│   └── Video/
├── Tests_Machines/
│   ├── Sega/
│   │   ├── Dreamcast/
│   │   ├── Saturn/
│   │   ├── MegaCd/
│   │   └── MegaDrive/
│   └── Acorn/
├── Tests_MediaEngine/
│   ├── Optical/
│   ├── Floppy/
│   ├── HardDisk/
│   └── Cartridge/
├── Tests_MediaFileSystems/
├── Tests_MediaAnalysis/
├── Tests_Emulation/
├── Tests_Application/
├── References/
└── Tools/
```

- Cette arborescence constitue une convention de classement, et non une obligation de créer tous les dossiers.
- Créer uniquement les dossiers nécessaires aux travaux en cours.
- Reprendre autant que possible la hiérarchie des projets et composants sources.
- Si des dossiers équivalents existent sous d'autres noms, les harmoniser lorsque le nettoyage est autorisé.
- Ne pas conserver deux arborescences concurrentes pour la même responsabilité.
- Les tests d'une machine complète doivent être classés sous `Tests_Machines`.
- Les tests intrinsèques d'une puce doivent être classés sous `Tests_Chips`.
- Les tests de lecture et traitement des médias doivent être classés sous le projet Media concerné.

### 13.3. Organisation interne des tests

Utiliser une organisation commune pour chaque composant ou machine.

Exemple :

```text
artifacts/Tests_Machines/Sega/Dreamcast/
├── Baseline/
│   ├── Debug/
│   └── Release/
├── Current/
│   ├── Debug/
│   └── Release/
├── Benchmarks/
├── Profiling/
│   ├── AMD/
│   ├── PerfMon/
│   ├── EventPipe/
│   └── JIT/
├── Captures/
├── Results/
└── Temporary/
```

- Baseline contient les références avant modification.
- Current contient les binaires ou références après modification.
- Benchmarks contient les outils et configurations de mesure temporaires.
- Profiling contient les relevés des profileurs.
- Captures contient les captures nécessaires à la validation.
- Results contient les résultats de travail avant leur consolidation documentaire.
- Temporary contient les sources, projets et fichiers temporaires qui ne correspondent pas aux autres catégories.
- Réutiliser les mêmes dossiers au cours des audits successifs.
- Ne créer que les sous-dossiers réellement utilisés.

### 13.4. Nommage des fichiers artifacts

- Utiliser des noms explicites, stables et cohérents.
- Utiliser la convention de nommage à points.
- Ne pas placer de hash de commit dans les noms de dossiers à la racine.
- Ne pas créer de dossiers portant des noms tels que :

  - `composant-review`
  - `composant-lot2`
  - `composant-lot3-results`
  - `composant-followup`
  - `composant-refactor`
  - `composant-audit-commit`
  - `composant-corrections-commit`

- Identifier les commits de référence dans les résultats et la documentation plutôt que dans une multiplication de dossiers.
- Distinguer clairement les configurations Debug et Release ainsi que les versions Baseline et Current.

Exemples :

```text
Dreamcast.Taxi2.Baseline.Debug.Interpreter.json
Dreamcast.Taxi2.Current.Release.Dynarec.json
Lc8951.Decoder.Baseline.Debug.json
Lc8951.Decoder.Current.Release.json
Gaps.Dma.Results.json
Gaps.Dma.Tests.Debug.log
```

### 13.5. Réutilisation des outils et bancs

- Vérifier l'existence d'un outil ou d'un banc approprié avant d'en créer un nouveau.
- Réutiliser les projets de tests et benchmarks existants.
- Ne pas recréer un outil identique pour chaque audit.
- Ne pas multiplier les scripts de comparaison, de profilage ou de validation réalisant les mêmes opérations.
- Ne pas créer d'outil complexe lorsqu'une commande existante ou une comparaison simple suffit.
- Centraliser les outils réellement réutilisables dans le dossier `Tools` ou dans le dossier d'outillage permanent déjà prévu par le dépôt.
- Les outils spécifiques à une seule validation doivent rester dans le dossier temporaire du composant concerné.
- Ne pas parcourir tous les anciens artifacts pour rechercher un outil.
- Ne pas conserver de multiples copies du même outil ou de ses binaires.
- Ne pas créer de nouveau banc de machine si un banc existant peut effectuer la même mesure.

### 13.6. Références techniques

- Centraliser les références techniques réutilisables dans le dossier `References` existant.
- Classer les références par catégorie, fabricant et composant.

Exemple :

```text
References/
├── Chips/
│   ├── Hitachi/
│   │   └── SH7034/
│   ├── Sanyo/
│   │   └── LC8951/
│   └── Yamaha/
│       └── YM2612/
├── Machines/
│   └── Sega/
│       ├── Dreamcast/
│       └── Saturn/
└── Media/
    └── Optical/
```

- Conserver uniquement les documents réellement utiles : manuels, datasheets, spécifications, schémas et références matérielles.
- Ne pas télécharger plusieurs fois une documentation déjà disponible localement.
- Ne pas mélanger les références techniques permanentes avec les résultats temporaires des benchmarks.
- Ne pas supprimer une référence technique indispensable lors d'un nettoyage.
- Ne pas créer plusieurs dossiers References concurrents.
- Si un dossier permanent de références existe en dehors de artifacts, l'utiliser prioritairement.

### 13.7. Conservation des résultats

- Reporter les résultats définitifs dans les documents Markdown appropriés.
- Conserver dans la documentation :
  - Les références Git avant et après.
  - Le protocole utilisé.
  - Les configurations matérielles et logicielles pertinentes.
  - Les mesures avant et après.
  - Les écarts en pourcentage.
  - Les allocations mémoire.
  - Les résultats fonctionnels.
  - Les réserves et limitations.
  - Les références techniques nécessaires.
- Ne pas conserver systématiquement les journaux intermédiaires.
- Ne pas conserver toutes les tentatives de benchmark sous forme de fichiers distincts.
- Ne pas conserver des copies historiques de DLL lorsque leur source et leur référence Git sont identifiées.
- Ne pas conserver des fichiers temporaires uniquement parce qu'ils ont été produits pendant un audit.
- Toute exception de conservation doit être justifiée par une utilité réelle et identifiée.

### 13.8. Nettoyage des artifacts

- Nettoyer les fichiers temporaires à la clôture de chaque chantier.
- Supprimer les anciennes références binaires devenues inutiles.
- Supprimer les projets, sources et scripts temporaires non réutilisables.
- Supprimer les journaux de compilation et de tests intermédiaires.
- Supprimer les résultats bruts devenus inutiles après consolidation documentaire.
- Supprimer les captures temporaires ne présentant plus d'intérêt.
- Supprimer les dossiers obsolètes et redondants après vérification de leur contenu utile.
- Ne pas conserver un dossier entier lorsqu'un seul fichier mérite d'être préservé.
- Ne pas relire individuellement des centaines de journaux lorsque les résultats définitifs sont déjà consignés.
- Vérifier qu'aucun processus actif n'utilise les fichiers destinés à être supprimés.
- Préserver les fichiers nécessaires aux travaux en cours.
- Préserver les références techniques permanentes et les outils réutilisables.
- Ne jamais supprimer un fichier suivi par Git sans autorisation explicite.
- Ne pas supprimer de données personnelles, de médias ou de fichiers extérieurs au chantier.
- Demander l'autorisation avant un nettoyage massif de fichiers appartenant à des travaux antérieurs.
- Ne pas relancer de tests ou de compilations uniquement pour valider la suppression de fichiers temporaires.

L'arborescence commune peut rester en place entre les chantiers. Son contenu temporaire doit être supprimé lorsqu'il n'est plus nécessaire.

L'objectif est de conserver un espace de travail organisé, réutilisable et aussi vide que possible en dehors des travaux actifs.

## 14. Diagnostics, constantes et localisation

- Appliquer cette séparation à tous les prochains audits et aux projets concernés par leurs modifications.
- Placer signatures matérielles, identifiants, protocoles, noms officiels de composants et diagnostics techniques dans les constantes appropriées ; aucun texte littéral dans les méthodes.
- Nommer également les valeurs numériques fixes identifiables (capacités, dimensions, adresses, masques, bits de registre, offsets et signatures) dans les fichiers de constantes appropriés, sans modifier leurs valeurs ni les algorithmes.
- Ne pas dupliquer une constante existante lorsqu'elle peut être réutilisée.
- Mutualiser les identifiants d'erreurs génériques, par exemple CRC ou contexte invalide : ne pas les dupliquer pour chaque puce.
- Le composant et les valeurs associées sont des paramètres séparés.
- Réserver les erreurs propres à une puce aux situations matériellement spécifiques.
- Chips expose des identifiants et paramètres, jamais des textes destinés à l'affichage ni des appels à un service de traduction.
- Ne pas ajouter de dépendance vers un projet supérieur.
- Traduire les textes destinés à l'utilisateur dans la couche supérieure avec la localisation existante, sans second système ni coût de traduction dans les chemins d'exécution des puces.
- Réutiliser les traductions communes dans toutes les langues ; conserver les valeurs invariantes dans la base commune.
- Préserver les paramètres de format dans toutes les traductions.
- Ne pas effectuer de résolution de traduction ou de construction de chaînes dans les chemins critiques.
- Ne pas lancer une nouvelle campagne de traduction lorsqu'aucun texte utilisateur n'a changé.

## 15. Gestion de Git

- Ne créer aucun commit sans autorisation explicite de l'utilisateur.
- Ne réaliser aucun push sans autorisation explicite.
- Ne pas modifier ou supprimer les commits existants sans autorisation.
- Ne pas annuler les modifications de l'utilisateur.
- Vérifier l'état du dépôt avant toute opération susceptible de modifier des fichiers.
- Limiter les modifications et l'indexation Git au périmètre demandé.
- Ne pas inclure les artifacts temporaires dans les commits.
- Ne pas forcer l'ajout de fichiers ignorés par Git.
- Ne pas utiliser d'opération destructive globale pour nettoyer le dépôt.
- Ne pas supprimer les fichiers suivis par Git sous prétexte qu'ils se trouvent dans artifacts.
- Vérifier le diff final avant la clôture des travaux.
- Signaler les modifications préexistantes et hors périmètre sans les altérer.

## 16. Clôture des travaux

- Considérer le travail comme terminé lorsque les objectifs demandés sont atteints et les validations pertinentes réussies.
- Ne pas rechercher de nouvelles optimisations ou corrections après avoir atteint ces objectifs.
- Consolider les résultats définitifs dans la documentation Markdown.
- Nettoyer les fichiers temporaires conformément aux règles de gestion du dossier artifacts.
- Préserver uniquement les références, outils et preuves dont la conservation reste réellement nécessaire.
- Ne pas relancer une campagne complète de tests ou une compilation globale pour un simple nettoyage de fichiers temporaires.
- Présenter un bilan final des modifications, des performances, des validations et des éventuelles réserves.
- Ne pas commencer un autre chantier sans demande explicite de l'utilisateur.
- Lorsque toutes les tâches demandées sont terminées, mettre l'objectif en pause et attendre les nouvelles instructions.
- Ne pas mettre prématurément l'objectif en pause lorsqu'il reste des tâches réalisables dans le périmètre demandé.

## 17. Principe fondamental

Analyser → Corriger → Mesurer → Valider → Documenter → Nettoyer → Terminer.

Chaque action doit répondre à un besoin réel de la demande.

Ne pas multiplier les opérations inutiles, les tests redondants, les compilations répétitives, les recherches hors périmètre ou les outils temporaires.

Ne pas refaire un travail déjà réalisé et validé sans raison identifiée.

Réutiliser l'existant avant de créer de nouveaux fichiers, dossiers, outils, interfaces ou services.

La fidélité matérielle, la qualité architecturale, les performances et l'efficacité du travail sont des objectifs complémentaires.

Aucun ne doit être sacrifié sans justification et sans autorisation de l'utilisateur.
