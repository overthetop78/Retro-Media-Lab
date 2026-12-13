# Retro Media Lab — Refonte des périphériques

**Version :** 1.1 — 12 décembre 2026  
**Statut :** cahier des charges fonctionnel et plan de réalisation en cours ; règle de remplacement corrigée.  
**Branche de référence :** `osd-support`, commit [`acc91a8c`](https://github.com/overthetop78/Retro-Media-Lab/commit/acc91a8c3bd4ea0f139632b7ac47dedf2b63f459).  
**Emplacement dans RML :** `docs/machines/Sega/Common/Input/Peripherals.Refactoring.Plan.md`.

## 1. Objectif et périmètre

Remplacer les onglets principaux Clavier, Souris et Manettes par un seul onglet **Périphériques**, générique pour les consoles et ordinateurs. Représenter les véritables connecteurs et commandes intégrées de la machine, leurs périphériques compatibles, leurs affectations hôtes et leurs réglages. Ne pas créer de logique propre à une marque dans App ou dans le SDK commun.

Réaliser d'abord **RetroMediaLab.Emulation / SDK et RetroMediaLab.App ensemble**, puis adapter Sega, Acorn et les autres familles. Les imprimantes, scanners, modems, MIDI, LED et retour de force doivent être prévus architecturalement, mais leur implémentation n'appartient pas à ce lot. Conserver les sorties de vibration existantes. Ne pas lancer un chantier CPU, vidéo, audio, stockage ou sauvegardes d'état.

Ce document fixe les comportements convenus ; les noms de nouveaux types, signatures, structures JSON et chemins de nouveaux fichiers restent des propositions techniques à arrêter après inspection du code. Il ne constitue pas un patch compilé.

## 2. Organisation de l'interface

- Un onglet principal **Périphériques**, contenant une collection dynamique de sous-onglets au même niveau (organisation A validée).
- Afficher tous les connecteurs concernés disponibles sur le modèle et les extensions installées, même vides. Le choix « Aucun » se trouve dans le sous-onglet du connecteur, pas dans un écran extérieur.
- Connecteurs polyvalents : Port 1, Port 2, Série 1, Série 2, Parallèle 1, USB 1, etc., selon le matériel réel et les capacités déclarées du cœur.
- Clavier ou souris intégrés, ou exclusivement dédiés : nom « Clavier » / « Souris », périphérique présent par défaut, sans sélecteur inutile. Les commandes intégrées ne doivent pas être présentées comme un port manette physique fictif.
- Game Gear : commandes intégrées (libellé « Intégré » ou « Joypad » à finaliser), aucun choix de port manette supplémentaire fictif. Pico : commandes intégrées, stylet et autres commandes réelles.
- Les ports n'imposent pas de source hôte. Un port joystick acceptant une souris propose ce périphérique parmi ses choix ; aucune création d'un onglet principal Souris supplémentaire.
- Les entrées, sorties et connecteurs bidirectionnels peuvent partager ce même onglet. La direction est une propriété matérielle, pas un critère d'organisation de l'interface.
- Extensions : installation/retrait de matériel supplémentaire ; les connecteurs qu'il apporte apparaissent/disparaissent dans Périphériques. Exemple : carte audio PC apportant un connecteur MIDI/joystick. Ne pas inventer deux connecteurs indépendants si le matériel possède un connecteur partagé.
- Stockage, Audio et Vidéo restent séparés de cette refonte ; ne pas déplacer leurs réglages existants. Les futures interfaces MIDI, série, parallèle, imprimantes, etc. pourront proposer leurs paramètres propres à la place du tableau de binds si nécessaire.

### 2.1. Adaptateurs et sous-ports

Le port parent reste visible pour sélectionner/retirer l'adaptateur. Ses prises sont des sous-onglets frères (pas des onglets imbriqués dans le parent), avec des libellés hiérarchiques stables.

```text
Mega Drive — Périphériques
├── Port 1       [Team Player]
├── Port 1.1     [Manette]
├── Port 1.2     [Manette]
├── Port 1.3     [Aucun]
├── Port 1.4     [Manette]
└── Port 2       [Manette]
```

Cette présentation contient six sous-onglets, dont un adaptateur parent et cinq prises terminales configurables. Avec deux multitaps de quatre prises : huit prises terminales, plus deux parents. Pour une console à quatre ports acceptant quatre adaptateurs de quatre prises : seize prises terminales, uniquement si le matériel le permet. Ne jamais confondre nombre de connecteurs affichés, nombre de prises utilisables et nombre de périphériques connectés.

Le module décrit les limites réelles, les compatibilités par port et les relations parent/enfant. Pas de maximum universel 2/4/8/16. Pas de multitap fictif ni de duplication artificielle d'un port. J-Cart : option existante dans le lecteur cartouche, prises J-Cart 1 et 2 configurables sans jeu chargé ; effet matériel uniquement si cartouche compatible et option active. Refuser les combinaisons non prises en charge (ne pas écraser de slots matériels). Les affectations des prises masquées sont conservées.

## 3. Architecture et responsabilités

```text
Infrastructure / acquisition matérielle hôte
    ├── API spécifiques au système d'exploitation
    ├── détection des périphériques physiques
    ├── coordination et dédoublonnage des acquisitions GameInput/WinRT
    ├── lecture des commandes et états physiques
    └── communication avec les sorties matérielles
                    ↓
Emulation / SDK
    ├── catalogue matériel commun
    ├── topologie déclarée par les modules
    ├── profils d'affectation
    ├── résolution des commandes
    └── états émulés par connecteur
                    ↓
Modules familiaux (SegaEmu, AcornEmu…)
    ├── périphériques compatibles
    ├── commandes matérielles exposées
    └── traduction en signaux et protocoles
                    ↓
Chips
    └── circuits intégrés et protocoles matériels

App / interface utilisateur
    ├── configuration
    ├── capture interactive
    ├── gestion du focus
    ├── localisation
    └── visualisation SVG
```

App construit l'interface à partir des descriptions du SDK. Les modules ne choisissent pas les appareils hôtes, ne connaissent pas les modèles de manettes Windows et ne basculent pas automatiquement de source selon le dernier mouvement. Chips ne dépend ni d'App ni de GameInput. La traduction des caractères du clavier hôte reste dans App et le traitement de la matrice/clavier invité dans l'émulation.

### Acquisition Windows — étapes 8 à 10

`WindowsInputAcquisition` centralise les moteurs GameInput et RawGameController existants dans Infrastructure : énumération, instantanés, dédoublonnage, lecture détaillée, rafraîchissement et vibrations. App fournit le mécanisme de passage sur son Dispatcher et le détache à la fermeture ; Infrastructure ne référence pas WPF.

Les contrats `WindowsControllerSnapshot`, `WindowsPhysicalInputState` et `RawGameControllerState` restent disponibles pour les deux cibles d’Infrastructure. Les directions WinRT sont converties dans Infrastructure vers `GameInputSwitchPosition`. Seuls le contrat contenant le périphérique WinRT natif et les services Windows concernés sont exclus de `net10.0`.

Dans App, `WindowsEmulationInputReader` projette les instantanés physiques vers les commandes SDK et applique la calibration existante ; `WindowsEmulationInputMapper` convertit le clavier et agrège les pointeurs en conservant leurs identifiants. `WindowsControllerSource` raccorde les consommateurs existants. `EmulationHostInputState` ne dépend pas de WinRT. L’interface de stockage des profils et son implémentation sont séparées sans changement de persistance. Aucun module d’émulation n’est modifié par ces étapes.

### 3.1. Contrats à concevoir/réutiliser

Décrire de manière générique :

- Identifiant permanent du connecteur, parent éventuel, ordre d'affichage, nom/localisation, catégorie physique, direction entrée/sortie/bidirectionnelle, caractère intégré/dédié/optionnel.
- Périphériques compatibles, périphérique sélectionné, commandes intégrées et prises ajoutées par une extension ou un adaptateur.
- Identifiant stable de chaque périphérique (type/modèle) et de ses commandes ; catégories de commandes numériques, axes analogiques complets, directions, axes relatifs ou absolus, boutons, sorties et paramètres spécifiques.
- Affectation par défaut facultative déclarée par le module, unité/plage matérielle, capacité de pointage et de HotSwap, référence SVG facultative.
- État résolu par connecteur, indépendant de l'ordre d'affichage ; préserver les sorties existantes et les mécanismes de sérialisation/transport interprocessus.

Réutiliser les contrats et mécanismes existants lorsqu'ils répondent aux besoins. Remplacer progressivement les éléments obsolètes, par lots cohérents : chaque lot fournit le nouveau code complet, raccorde les consommateurs concernés dans Emulation/SDK et App et supprime le code qu'il remplace. Ne créer aucune couche de compatibilité, aucun mode legacy, aucun alias obsolète ni chemin d'exécution parallèle pour les modules non adaptés. Ne pas supprimer en masse les anciens composants avant de disposer de leur remplacement. Les modules familiaux seront adaptés seulement en phase 2 ; leur compilation et leur fonctionnement ne sont pas exigés pendant la phase 1.

## 4. Configuration et persistance

**Configuration de machine** = profil enregistré. **Instance** = exécution d'une machine à partir de cette configuration. Deux instances de la même configuration partagent les mêmes affectations sauvegardées ; chacune conserve son propre état d'exécution et son focus.

La sélection des périphériques et les binds sont des données séparées dans la configuration. Les binds sont indexés par **configuration de machine → connecteur permanent → type/modèle de périphérique émulé → commande émulée**. Le périphérique actuellement branché n'est pas un champ de sélection du tableau des binds.

```text
Configuration Mega Drive
├── Sélections des connecteurs
│   ├── Port 1 = Mega Mouse
│   └── Port 2 = Manette 6 boutons
└── Binds
    ├── Port 1
    │   ├── Manette 3 boutons : A → Xbox A ; B → Xbox B ; C → Xbox RT
    │   ├── Mega Mouse : boutons/axes personnalisés si nécessaire
    │   └── Manette 6 boutons : A → Xbox A ; …
    └── Port 2
        └── Manette 6 boutons : …
```

- Changer de périphérique, désactiver J-Cart, retirer un multitap ou une extension ne détruit pas les profils de binds existants. Les périphériques inactifs ne participent pas aux conflits.
- Identifiants indépendants de l'ordre des sous-onglets, des ports connectés et des indices matériels. Les labels sont localisables et ne servent pas de clés persistantes.
- Distinguer une valeur par défaut implicite, une personnalisation explicite et une commande volontairement non affectée ; une valeur vide explicite ne doit pas être supprimée si elle annule un défaut.
- Les options de pointage/inversion sont propres au périphérique émulé dans la configuration ; calibration et seuils des appareils physiques restent globaux à RML.
- **Aucune migration des anciennes configurations/binds n'est demandée.** Ne pas en déduire une autorisation de supprimer des fichiers utilisateur ni de réinitialiser les autres paramètres de machine.

## 5. Éditeur de binds et valeurs par défaut

Le module d'émulation définit ce qui a un défaut et ce qui n'en a pas. En général : clavier invité → clavier hôte logique ; souris invitée → souris système (axes, boutons et molette selon capacités) ; manettes, joysticks, volants et joypads intégrés → aucun bind imposé ; touches spéciales sans équivalent hôte → non affectées. Ne pas inventer une manette physique ou une disposition choisie par l'utilisateur.

Toute commande numérique émulée peut être associée à une commande hôte compatible : touche clavier, bouton de souris, bouton/manette, commande de volant, télécommande IR exposée par le système, direction analogique avec seuil, etc. La prise en charge concrète dépend de ce que GameInput ou le mécanisme d'acquisition existant expose réellement ; ne pas inventer de support matériel.

| État | Tableau | Sélecteur d'ajout |
|---|---|---|
| Défaut valide, non personnalisé | Masqué | Oui |
| Sans affectation | Visible, sans erreur | Non |
| Personnalisé | Visible | Non |
| Conflit, y compris défaut | Visible avec indication | Non |

Le sélecteur contient uniquement les commandes non présentes au tableau. Ajouter une commande ne change pas immédiatement son affectation. Annuler une capture conserve sa valeur précédente. Effacer une commande et rétablir son défaut doivent rester distinguables (comportement détaillé des boutons à finaliser ; proposition : effacer laisse une ligne non affectée, rétablir masque si défaut valide). Préserver les associations physiques et combinaisons que le système actuel sait capturer ; ne pas ajouter de macros de sortie ou d'affectation volontaire d'un bouton hôte vers plusieurs boutons émulés dans ce lot.

### 5.1. Clavier logique

Conserver le chemin de traduction existant : disposition Windows active, caractères Unicode (`char`) associés aux touches hôtes dans `HostCharacters`, traduction dans le clavier invité. A AZERTY doit produire A sur un clavier invité QWERTY lorsque représentable. Les symboles doivent suivre leur identité logique et les modificateurs nécessaires à la machine invitée, pas la seule position physique.

Les binds personnalisés restent des commandes explicites : ne pas leur appliquer en plus la traduction logique concurrente. Préserver les modificateurs, raccourcis et touches non imprimables. Entrée principale et pavé numérique restent distincts à la capture si le système les distingue, mais peuvent aboutir à la même touche invitée sans erreur artificielle. Ne pas réécrire la gestion des dispositions ni injecter des codes Unicode bruts dans une matrice qui ne les accepte pas.

### 5.2. Axes, directions et pointage

- Par axe émulé, autoriser axe hôte complet, paire de directions numériques, ou les deux si souhaité. Les modes sont explicites ; aucun bind d'axe n'engendre automatiquement deux binds de directions, et inversement. Le choix de mode est indépendant pour chaque axe.
- Toute permutation d'axes analogiques est possible (X→Y, Z→X, etc.). Les axes analogiques hôtes peuvent également commander une direction numérique via un seuil, ou un bouton lorsque pertinent.
- Axe analogique + directions : si une seule direction numérique est active, elle impose la valeur maximale correspondante ; si les deux sont actives, valeur neutre ; si aucune n'est active, valeur analogique. Pas d'addition des sources ni de bascule au dernier périphérique utilisé. Les zones mortes et seuils hôtes sont appliqués en amont.
- Les mouvements de souris hôte sont **réservés aux périphériques émulés de pointage** (souris, trackball, pistolet, tablette, etc. selon capacités). Aucun mouvement X/Y de souris affecté à un joypad, volant ou joystick non pointeur. Les boutons et la molette restent utilisables comme sources numériques partout où compatibles.
- Ne pas capturer les mouvements de souris comme des binds ordinaires. Option explicite d'utilisation directe des axes souris système, activée par défaut pour les souris émulées. Les autres pointeurs suivent le défaut déclaré par le module.
- Permettre de désactiver cette utilisation directe et de réaffecter axes ou directions, sans double alimentation implicite. Sensibilité du pointeur, inversion X/Y indépendante, permutation X/Y ; conversion relative/absolue adaptée au matériel. Une souris non affectée ne doit pas alimenter le périphérique.
- Pas de sélection de souris ou clavier physique individuel dans ce lot : utiliser le clavier et le pointeur système agrégés. Ne pas supprimer sans raison les capacités d'acquisition existantes de GameInput ; ne pas les imposer dans l'interface. Manettes hôtes : conserver leur identité stable et leurs commandes détaillées.
- Calibration, zone morte, seuil et réglages physiques de vibration : globaux par périphérique hôte, pas dupliqués pour chaque machine. Améliorer ultérieurement la couverture de calibration de tous les appareils hôtes. Inversion des axes émulés : simple option modifiable à chaud. Sensibilité des pointeurs par périphérique émulé. Ne pas créer de courbes analogiques avancées dans ce lot.

### 5.3. Conflits

Comparer les affectations effectives (défauts inclus) des seuls périphériques actifs de la même configuration.

| Cas | Règle |
|---|---|
| Deux commandes distinctes du même joypad sur une source | Conflit signalé |
| Deux joypads/ports de jeu actifs sur la même source | Conflit signalé |
| ZQSD du clavier invité et directions du joypad | Autorisé |
| Deux sources distinctes vers la même touche invitée (ex. Entrée) | Pas de conflit artificiel |
| Raccourci RML et commande émulée | Conflit affiché, RML prioritaire |
| Deux profils dont un périphérique est inactif | Pas de conflit |

Une commande non affectée ne bloque jamais. Les conflits ordinaires sont signalés, sans crash ; la préférence exprimée est une commande hôte par bouton de jeu et pas de macros pour l'instant. **Point de politique à confirmer à l'implémentation :** le code actuel bloque l'enregistrement de `Conflict` et `Reserved`, alors que la discussion a initialement retenu un avertissement non bloquant. Proposition de référence : permettre l'enregistrement des conflits ordinaires signalés, garder RML prioritaire sur les sources réservées, et distinguer une syntaxe invalide d'un conflit. Ne pas masquer un conflit de défaut derrière le filtrage des lignes. Ne pas supprimer automatiquement des binds de l'utilisateur.

## 6. Capture, focus et HotSwap

Réutiliser l'éditeur et la capture actuels. Un seul moteur de capture dans App, sans mode legacy ; conserver la capture MIDI des raccourcis RML. Capture déclenchée volontairement, délai ramené de **15 à 5 secondes partout** ; attendre le relâchement des commandes comme aujourd'hui. Annulation, expiration ou perte d'activation : aucune modification des binds précédents (y compris vide). Ne pas capturer le clic qui ouvre/annule la capture ni un clic de navigation dans l'interface. Une zone/fenêtre dédiée est une option ergonomique à valider, pas une obligation de réécrire le moteur. La capture souris numérique doit rester possible ; le déplacement n'est pas un bind capturé.

- Le focus général suit l'onglet de machine active. Seule l'instance active reçoit les commandes. Dans les réglages, aucun bind de jeu ne doit parvenir à l'émulation ; neutraliser les anciennes commandes et ne pas reprendre une touche restée pressée pour valider un réglage.
- La capture du pointeur reste distincte du focus général : elle débute lors d'un clic dans l'écran émulé lorsque le périphérique la nécessite, selon les mécanismes existants ; ne pas capturer la souris en changeant simplement d'onglet.
- Préserver les raccourcis et les comportements OSD existants (dont les modes explicitement autorisés à transmettre des commandes au jeu), sauf incompatibilité démontrée avec le mode de réglage.
- À chaque modification de bind, publier une configuration effective actualisée, sans relire un fichier ni reconstruire les profils à chaque frame. Appliquer les changements de périphérique à chaud via le mécanisme de HotSwap du module ; relâcher les anciennes commandes et réinitialiser uniquement l'état du connecteur concerné. Ne pas imposer de redémarrage pour les périphériques actuellement gérés ; ne pas prétendre supporter le branchement à chaud d'une future carte interne qui ne le permet pas.
- Débrancher/éteindre un périphérique hôte : neutralisation de ses commandes, aucune perte de bind, aucune substitution automatique. Reconnexion : reprise automatique via l'identifiant stable/alias de connexion existant, non le nom seul. Les états d'exécution restent propres à chaque instance.

## 7. Visuels SVG

À terme, reproduire fidèlement tous les périphériques réels en SVG (proportions, inscriptions, boutons, axes et disposition). Ne pas réutiliser les photographies comme système définitif ; éviter les zones approximatives superposées. Les SVG sont des ressources graphiques, les identifiants de commandes et leur routage restent dans les contrats.

- Fenêtre flottante rattachée à RML et à l'onglet Périphériques, non modale, sans entrée de barre des tâches supplémentaire, redimensionnable avec proportions conservées.
- Position, taille et préférence d'ouverture mémorisées. Quitter Périphériques : masquer la fenêtre ; revenir : la rouvrir si elle était ouverte. Fermeture volontaire : rester fermée. Changement de sous-onglet/périphérique : actualiser le visuel correspondant. Gérer les positions hors écran après changement de moniteur.
- Éclairer les commandes émulées actives, y compris analogiques si représentables ; pas d'actualisation graphique lorsque masquée. Séparer moteur de visualisation et moteur de binds.
- Clic sur une commande SVG : sélectionner la ligne existante ou rendre visible la commande par défaut, **sans démarrer la capture**. L'utilisateur déclenche ensuite explicitement l'affectation. Un clic ailleurs ne devient jamais un bind par surprise.
- Sans SVG disponible : bouton d'ouverture masqué, éditeur fonctionnel. Créer toutes les ressources progressivement, ne pas bloquer le SDK sur leur disponibilité.
- Conserver les thèmes RML et leur localisation ; éviter une implémentation métier distincte par thème.

## 8. Références de code déjà repérées

Les chemins suivants sont des points de départ, pas une liste exhaustive des fichiers à modifier. Vérifier leurs noms et le contenu du HEAD `osd-support` avant toute modification ; plusieurs ont récemment été renommés au format avec points. Ne pas prendre la branche principale comme référence.

| Projet | Fichiers / fonctions à auditer et réutiliser |
|---|---|
| Emulation | `Contracts/EmulationInputSettings.cs`, `Contracts/EmulationControllerPort.cs`, `Contracts/EmulationControllerChoice.cs`, `Interfaces/IEmulationInputSettingsManager.cs` : contrats d'interface existants, actuellement clavier/souris uniques et liste de ports |
| Emulation | `Contracts/Emulation.Input.Snapshot.cs`, `Emulation.Controller.State.cs`, `Emulation.Pointer.State.cs`, `Emulation.Input.Axis.State.cs`, `Input.Binding.Definition.cs`, `Enums/Emulation.Input.Axis.Mode.cs` |
| Emulation | `Functions/Emulation.Input.Axis.Mapping.cs`, `Emulation.Input.Mapping.Functions.cs`, `Emulation.Keyboard.Binding.Functions.cs`, `Interfaces/IEmulation.Input.Processing.cs`, `Services/Emulation.Input.Processing.Service.cs` |
| Emulation | `Functions/Emulation.Host.Protocol.Functions.cs`, `Constants/Emulation.Host.Protocol.Constants.cs`, `Services/Emulation.Input.Accumulator.cs`, `Emulation.Input.Frame.Store.cs` : transport, accumulation et publication |
| App | `Controllers/Emulation/Input/EmulationInputSettingsController.cs`, `Input.Binding.Rows.cs`, `Input.Binding.Capture.cs`, `ViewModels/Input/Input.Binding.Row.cs` |
| App | `Theme/Base/Views/Controls/Emulation/Options/EmulationModuleSettingsSection.cs`, `ModuleSettings/EmulationModuleSettingsSection.Persistence.cs`, `Theme/Base/Functions/Views/Emulation/Settings/EmulationControllerSettingsLayout.cs` : visibilité, sauvegarde, reconstruction |
| App | `Theme/Base/Views/Controls/Emulation/Input/InputBindingEditor.xaml.cs`, `Input.Binding.Editor.Capture.Functions.cs`, éditeurs et thèmes correspondants |
| App | `Controllers/Emulation/Machine/Machine.Input.Controller.cs` : `RefreshBindings`, `RestoreFocus`, `RequestPointerCapture`, `Deactivate`, `PublishInput` |
| App | `Functions/Input/Keyboard/EmulationKeyMapper.HostCharacters.cs`, `Services/Input/GameInput/Reading/GameInput.Physical.Input.Reader.cs`, `Contracts/Input/GameInput/GameInput.Physical.State.cs`, `Input/Mouse/RelativeMouseCapture.cs` |
| App | `Controllers/Emulation/Machine/MachineControllerFeedbackController.cs`, `EmulationControllerOutputEditor` : vibrations existantes |
| Sega (phase 2) | `Common/Machines/Common/Functions/Sega.Input.Topology.cs`, `Sega.Input.Projection.cs`, `Input.Settings.cs`, `Input.Snapshot.cs`, `Common/Functions/Controller.Functions.cs`, `Common/Services/Machine.cs`, `Emulators/SegaEmu/Services/Managed.Core.Input*.cs` |
| Acorn (phase 2) | `Common/Services/Engine.cs`, `Common/Machines/Common/Functions/InputFunctions.Settings.cs`, `InputFunctions.Snapshot.cs`, claviers AcornEmu : réutiliser les capacités existantes |
| Sony (référence/phase 2) | descriptions de ports USB et multitaps, `InputFunctions.Settings.cs` et `InputFunctions.Usb.cs` ; préserver USB distinct des ports joystick |

Constatations du commit de référence : `Input.Binding.Rows.cs` considère actuellement `Conflict` et `Reserved` comme erreurs ; les gardes `HasErrors` empêchent l'application/sauvegarde. Le nouveau commit contient déjà les contrats d'axes, la projection Sega et des pointeurs physiques distincts. Les inspecter avant d'ajouter un équivalent. `Machine.Input.Controller.cs` gère déjà focus, capture au clic, OSD et neutralisation. Ne pas réécrire ces mécanismes sans nécessité.

## 9. Plan d'exécution

### Phase 1 — Emulation / SDK et App (ensemble)

- [ ] 1. Inventorier les contrats, propriétaires, consommateurs et tests de la branche courante ; relever les chemins réellement utilisés, y compris tous les thèmes. Recenser les consommateurs pour organiser les remplacements et suppressions dans les lots correspondants, sans adapter les modules familiaux en phase 1.
- [ ] 2. Arrêter le modèle commun de connecteurs/périphériques/commandes et les identifiants stables ; séparer les sélections et les profils de binds. Définir les contrats de description dynamique, persistance, changement à chaud et état résolu. Préserver le protocole interprocessus et ses tests ; versionner si nécessaire.
- [ ] 3. Adapter le résolveur commun : défauts, overrides explicites, axes complets/directions, priorité numérique, pointage et conflits. Préparer les profils hors du chemin courant, les remplacer lors des modifications ; éviter LINQ/dictionnaires/chaînes reconstruits à chaque polling lorsque évitable. Ne pas mélanger source physique et état invité.
- [ ] 4. Construire l'onglet unique Périphériques et les sous-onglets à plat hiérarchiques. Afficher tous les connecteurs et les choix du module ; reconstruire uniquement quand la topologie ou les définitions changent ; préserver le port sélectionné si encore disponible. Conserver les données de profils masqués.
- [ ] 5. Adapter l'éditeur existant au tableau filtré et au sélecteur de commandes. Détecter les conflits sur les affectations effectives avant filtrage ; rendre visibles les défauts conflictuels. Capture commune cinq secondes ; annulation sûre ; pas de double association implicite axe/directions. Réutiliser la syntaxe de binds actuelle lorsqu'elle suffit.
- [ ] 6. Ajouter les réglages de pointage/inversion et la sélection explicite des modes d'axes ; conserver le réglage physique global existant. Ne pas étendre le support GameInput aux appareils encore non gérés dans cette phase.
- [ ] 7. Raccorder sauvegarde et actualisation à chaud, changements de topologie, neutralisation, focus et reconnexion. Vérifier que les réglages n'envoient pas de commandes au jeu. Conserver les vibrations existantes.
- [ ] 8. Ajouter la fenêtre flottante SVG et un visuel de démonstration/test fidèle si nécessaire ; définir le contrat de ressources, pas la collection entière. Vérifier les thèmes, la localisation, la sélection par clic et la suspension de l'actualisation quand masquée.
- [ ] 9. Valider Phase 1 avec modules factices/fixtures de description et tests ciblés communs. Valider le SDK et les éléments App réalisables indépendamment des modules familiaux ; ne créer aucune compatibilité pour obtenir une compilation intermédiaire de ces modules. **Ne pas adapter Sega, Acorn ou les autres familles avant validation de cette phase.**

### Phase 2 — Adaptation des modules

- [ ] 10. Sega en premier : descriptions par modèle et cœur, commandes intégrées, ports standards, multitaps, J-Cart, Maple et périphériques spécialisés. Réutiliser les corrections du commit de référence. Supprimer les heuristiques/sources hôtes restantes du cœur après raccordement commun. Vérifier les collisions et topologies réelles ; pas de faux support Saturn ou d'autres ports non implémentés.
- [ ] 11. Acorn : clavier/souris dédiés ou intégrés, ports disponibles selon modèle et extensions, joysticks et commandes spécifiques. Préserver le clavier logique et la transmission correcte du pointeur.
- [ ] 12. Adapter progressivement les autres familles (dont Sony et ses ports USB), vérifier chacune selon ses propres capacités. Remplacer leurs anciens raccordements par le contrat unique et supprimer leur code devenu inutile.
- [ ] 13. Créer les SVG fidèles de tous les périphériques pris en charge, progressivement ; vérifier la correspondance des identifiants interactifs et des commandes. Ne pas déclarer un périphérique valide sur la seule présence d'un dessin.

### Hors périmètre / ultérieur

Macros de boutons émulés ; nouveaux périphériques imprimante/scanner/modem/MIDI ; retour de force et LED ; amélioration générale des zones mortes/calibrations GameInput ; audit CPU/dynarec ; problèmes vidéo/PCM/sauvegardes d'état non liés aux entrées ; migration des anciens binds. Ne pas ajouter une campagne de jeux complète.

## 10. Critères d'acceptation et tests ciblés

| Cas | Résultat attendu |
|---|---|
| Machine sans port manette, commandes intégrées | Sous-onglet intégré seul, aucune prise fictive |
| Port dédié clavier/souris | Présent et configurable sans choix inutile |
| Connecteur polyvalent vide | Visible, choix Aucun |
| Multitap 4 prises sur un port parmi deux | 1 parent adaptateur + 5 prises terminales, IDs stables |
| Retrait/réinstallation adaptateur ou extension | Sous-ports apparaissent/disparaissent, binds conservés |
| Manette 3 boutons → souris → manette 6 → manette 3 | Chaque profil récupère exactement ses propres binds |
| Défaut valide / défaut conflictuel / override / non affecté | Visibilité conforme à la section 5 |
| Conflits entre joypads et raccourcis | Avertissements corrects, RML prioritaire, ZQSD clavier/joypad autorisé |
| Capture réussie/annulée/expirée | 5 s, ancienne valeur conservée hors réussite, clic UI non capturé |
| Axe hôte complet / directions / combiné | Progressivité, priorité numérique, neutre si opposées, retour analogique |
| Axe souris sur pointeur / joypad | Direct autorisé pour pointeur, interdit pour joypad |
| Souris par défaut / override / inversion | Mouvement et sensibilité corrects, aucune source parasite |
| Clavier AZERTY vers QWERTY invité | Caractères représentables identiques, overrides et touches spéciales préservés |
| Focus machine A → B → réglages | Seule la machine active reçoit des commandes ; souris capturée seulement au clic |
| Modification bind et HotSwap | Mise à jour immédiate, aucune commande ancienne bloquée |
| Déconnexion/reconnexion hôte | Neutralisation puis reprise du même bind sans substitution |
| Fenêtre SVG | Position/taille/ouverture conservées, clic sélectionne sans capturer, pas de polling graphique caché |
| Absence de SVG | Interface de binds utilisable |
| Sauvegarde/rechargement configuration | Sélections et profils distincts, y compris profils inactifs |
| Protocole interprocessus et vibrations | Fonctionnement existant préservé |

Compiler en Debug et Release les projets ou cibles indépendantes concernés par le lot ; la compilation globale incluant les modules non adaptés n'est pas un critère intermédiaire de phase 1. Exécuter uniquement les tests unitaires/intégration ciblés et les tests UI pertinents (STA et thèmes concernés). Pour la projection commune, mesurer avant/après le coût par snapshot et les allocations, avec un protocole identique et court ; viser zéro allocation évitable, sans partager des états mutables entre instances. Pour chaque famille migrée, utiliser au besoin un test réel court représentatif avec BIOS réel lorsqu'il est nécessaire ; un test de protocole seul ne vaut pas preuve de gameplay. Une mesure FPS après chauffe par configuration suffit si une mesure machine est utile. Ne pas annoncer de médiane sur un seul passage. Ne pas rejouer toutes les validations déjà acquises ni approfondir des écarts PCM/vidéo/restauration hors périmètre.

## 11. Consignes de réalisation pour Codex

- Lire ce document et le HEAD `osd-support` avant d'écrire. Respecter les décisions fonctionnelles ; ne pas élargir le lot.
- Réutiliser les mécanismes existants ; fournir les chemins exacts, les méthodes et modifications complètes après audit. Pas de pseudo-code présenté comme code compilable. Conserver la nomenclature de fichiers avec points utilisée dans RML.
- Distinguer faits vérifiés, choix de conception et réserves. Ne jamais inventer un protocole matériel, une compatibilité ou une mesure. Corriger la cause d'un défaut, pas le masquer.
- Pas de campagne répétitive, ni de benchmarks CPU/vidéo annexes. Conserver les résultats acquis. Documenter les blocages non liés et poursuivre ce qui est testable.
- Critère d'arrêt : critères du lot courant satisfaits, contrôles ciblés réalisables passés, résultats consignés ; arrêter. Ne pas démarrer la phase suivante sans demande.
- Aucun commit sans autorisation explicite. Aucun changement destructif de configurations ou fichiers utilisateur sans accord. Nettoyer les temporaires créés par le lot et supprimer les fichiers, méthodes et références obsolètes explicitement remplacés par ce lot.

## 12. Points encore ouverts (non bloquants pour le plan)

- Libellé final des commandes intégrées (Intégré/Joypad/nom du périphérique) et noms techniques des nouveaux types.
- Règles exactes d'enregistrement des conflits (voir section 5.3) et détail des boutons effacer/rétablir ; confirmer sans reposer toutes les questions déjà tranchées.
- Présentation concrète de la capture souris numérique (zone dédiée ou interaction existante sécurisée).
- Vérification des capacités spécifiques de HotSwap et des connecteurs partagés à mesure de la migration ; ne pas inventer un matériel.
- Choix technique du moteur SVG et emplacement des ressources.

Ces points doivent être résolus au moment approprié, sans retarder la définition commune ni déclencher une refonte hors périmètre.

## 13. Découpage des lots de réalisation — correction 1.1

Les numéros ci-dessous correspondent aux lots techniques transmis dans la conversation, et non aux étapes fonctionnelles de la section 9.

| Lot | Périmètre | Remplacement / suppression associé |
|---|---|---|
| 1–5 | Contrats de ports, périphériques, configuration, topologie, service SDK | Retirer les anciens contrats de description et les méthodes qui en dépendent dans le lot de raccordement de la description commune, avec remplacement de leurs consommateurs SDK/App. |
| 6–11 | Axes, préparation, compilation, évaluation, projection, état et HotSwap | Retirer les anciens traitements de projection devenus redondants avec leur remplacement effectif ; conserver les primitives communes nécessaires au clavier logique, au protocole, aux entrées physiques et aux vibrations. |
| 12 | Validation commune des conflits | Remplacer la validation locale des périphériques dans le lot de raccordement de l'éditeur ; conserver les primitives de validation des raccourcis RML. |
| 13 / 13.1 | Capture commune | Supprimer les modes legacy/peripheralMode, capture de mouvement souris, qualification individuelle des souris, affectation automatique opposée, substitution par nom commercial. Conserver le MIDI des raccourcis RML. |
| 13.2 | Correction du plan | Annule la proposition précédente de suppression massive anticipée. Aucun fichier de production à supprimer dans ce lot documentaire. |
| 14 | Éditeur de binds filtré | Adapter l'éditeur existant et raccorder la validation commune ; supprimer les fonctions remplacées dans ce même lot. |
| Suivants (phase 1) | Éditeur d'axes indépendants, contrôleur de périphériques, onglet unique, persistance, focus/HotSwap, fenêtre SVG | Remplacer et supprimer les anciens composants correspondants au fur et à mesure, avec leurs références SDK/App ; pas de deuxième éditeur ou chemin legacy. |
| Phase 2 | Sega, Acorn, autres modules, SVG matériels | Adapter chaque famille au contrat définitif, retirer ses anciens raccordements. |

Les lots 1–12 ne sont pas à rejouer intégralement. Corriger les écarts identifiés au moment du remplacement concerné. Le lot 13.1 reste la correction de la capture. Les suppressions de code proposées dans l'ancien lot 13.2 sont reportées aux lots qui fournissent les remplacements complets : contrats et méthodes SDK, onglets et contrôleurs App, ancien sélecteur analogique et métadonnées directionnelles devenues inutiles. Si une suppression est déjà appliquée localement, en tenir compte dans le lot concerné sans recréer de compatibilité ni annuler des modifications utilisateur.

Chaque lot doit indiquer les chemins exacts, les blocs complets à créer/remplacer et les fichiers ou symboles à supprimer. Pas de demande à Codex d'inventer les raccordements manquants ou de réparer des consommateurs hors périmètre. Aucun commit automatique.
