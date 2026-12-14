# **Audit du commit&#x20;**`ae54dc7f9`

[Consulter le commit GitHub](https://github.com/overthetop78/Retro-Media-Lab/commit/ae54dc7f9c766a0b281bd242e5dd5e68a479b81e?utm_source=chatgpt.com)

J'ai récupéré le diff et relu les principaux fichiers modifiés. **Il reste plusieurs défauts importants malgré les nombreuses heures de validation**, notamment dans la gestion des ports supplémentaires.

## **1. Les identifiants des ports multijoueurs ne sont pas stables**

**Priorité haute.**

Fichier : `Common/Machines/Common/Functions/Sega.Input.Topology.cs`

Code actuel :

```
int index = ports.Count;
```

Cette méthode est utilisée pour attribuer les identifiants des prises des multitaps et du J-Cart.

Conséquence :

| Port              | Sans Team Player | Avec Team Player sur A |
| ----------------- | ---------------- | ---------------------- |
| Console A         | 0                | 0                      |
| Console B         | 1                | 1                      |
| Team Player A1–A4 | —                | 2–5                    |
| J-Cart 1          | 2                | 6                      |
| J-Cart 2          | 3                | 7                      |

Les affectations précédemment enregistrées pour J-Cart peuvent donc être réutilisées par le Team Player.

Il faut distinguer trois notions :

- Identifiant permanent du port configurable.
- Position du port dans l'affichage.
- Indice matériel dans SegaEmu.

Ces trois valeurs ne doivent pas être confondues.

## **2. Désactiver J-Cart peut effacer ses affectations**

**Priorité haute.**

Fichier : `Common/Machines/Common/Functions/Input.Settings.cs`

Code actuel :

```
var controllers = settings.ControllerPorts.Select(port =>
    new ControllerBinding(
        port.Number - 1,
        ControllerCatalog.Normalize(
            model,
            Enum.TryParse<PeripheralCategory>(
                port.SelectedControllerId, true, out var type)
                ? type
                : PeripheralCategory.None),
        port.PhysicalDeviceId,
        EmulationSdk.InputProcessing.CopyNonEmptyBindings(
            port.Bindings.Values),
        port.VisualId,
        OutputBindings: port.OutputBindings,
        DeadZonePercent: port.DeadZonePercent)
).ToArray();
```

Puis :

```
Controllers = controllers
```

La liste enregistrée est entièrement remplacée par les ports actuellement affichés.

Si J-Cart est désactivé et que l'utilisateur enregistre ensuite ses réglages de manettes, ses deux affectations peuvent disparaître.

Il faut fusionner les ports modifiés avec les associations existantes des ports temporairement masqués, après avoir corrigé leurs identifiants permanents.

Cela concerne également les multitaps.

## **3. J-Cart et Team Player peuvent utiliser les mêmes emplacements matériels**

**Priorité critique.**

Fichier : `Hardware/Input/Services/Control/Sega.Input.Initialize.cs`

L'initialisation du Team Player sur B utilise les emplacements matériels 4 à 7.

Mais l'initialisation J-Cart utilise ensuite :

```
if (_deviceConfiguration.AdditionalPads)
{
    for (i = 5; i < 7; i++)
```

Les emplacements 5 et 6 sont donc communs aux deux systèmes.

Par ailleurs, dans `Managed.Core.Options.cs` :

```
for (int player = 0;
    player < Math.Min(players.Length, settings.PadTypes.Length);
    player++)
```

Le nombre de joueurs est silencieusement tronqué à la capacité du tableau.

**Il ne faut jamais écraser silencieusement des périphériques.**

Tant que le fonctionnement simultané de ces adaptateurs n'est pas confirmé et correctement implémenté, il faut empêcher les configurations matériellement conflictuelles. Il ne faut pas inventer une capacité de dix joueurs.

## **4. Les mouvements de souris restent partagés**

**Priorité haute.**

Fichier : `Services/Managed.Core.Input.cs`

La méthode `PollInputs()` contient toujours :

```
for (int port = 0; port < _pointerX.Length; port++)
{
    // ...

    _relativePointerX[port] = ScaleRelativePointer(
        _polledInput.Pointer.DeltaX,
        sensitivity,
        ref _relativeRemainderX[port]);

    _relativePointerY[port] = ScaleRelativePointer(
        _polledInput.Pointer.DeltaY,
        sensitivity,
        ref _relativeRemainderY[port]);
}
```

Tous les ports reçoivent les mouvements du même pointeur.

Même problème dans la nouvelle méthode `SetDreamcastLightGunPosition()` : elle reçoit `input.Pointer`, commun à tous les ports.

Les tests ajoutés démontrent l'indépendance des axes associés à des touches distinctes, mais pas celle de plusieurs pointeurs physiques.

La résolution des mouvements doit être effectuée en amont, selon les affectations du périphérique émulé. SegaEmu ne devrait pas décider lui-même si l'entrée provient d'une souris ou d'une manette.

## **5. Les axes relatifs de la Mega Mouse sont mal dimensionnés**

Fichier : `Services/Managed.Core.Input.Commands.cs`

Les commandes analogiques sont converties vers un intervalle de −32 767 à +32 767, puis limitées à −255/+255 pour la souris.

Cela signifie qu'un mouvement analogique d'environ **0,78 % atteint déjà la vitesse maximale**.

**Ancien code :**

```
short Axis(string command, int axis, bool relative = false) =>
    controls.TryGetValue(prefix + command, out float value)
        ? (short)Math.Clamp(
            (int)Math.Round(value * short.MaxValue),
            -short.MaxValue, short.MaxValue)
        : relative
            ? axis == 0
                ? _relativePointerX[player]
                : _relativePointerY[player]
            : ReadPointingAxis(player, (uint)axis);
```

**Nouveau code :**

```
short Axis(string command, int axis, bool relative = false)
{
    if (controls.TryGetValue(prefix + command, out float value))
    {
        int maximum = relative
            ? SegaInputCommandValues.ByteMaximum
            : short.MaxValue;

        return (short)Math.Round(
            Math.Clamp(value, -1f, 1f) * maximum);
    }

    return relative
        ? axis == 0
            ? _relativePointerX[player]
            : _relativePointerY[player]
        : ReadPointingAxis(player, (uint)axis);
}
```

Cela corrige l'écrasement de la plage analogique, indépendamment du problème de partage des pointeurs.

## **6. Allocations inutiles dans le traitement courant des entrées**

Fichier : `Input.Snapshot.cs`

`ProjectPlayers()` reconstruit régulièrement la topologie, les associations et la configuration :

```
return input with
{
    Controllers = players.Select((player, index) =>
        (input.Controllers?.FirstOrDefault(
            binding => binding.Port == player.Index)
            ?? new ControllerBinding(
                player.Index, player.Peripheral))
        with
        {
            Port = index,
            Peripheral = player.Peripheral
        }).ToArray()
};
```

Cette projection est appelée depuis `IEmulatorInputMapper.MapInput()`.

La topologie ne change pourtant pas à chaque image.

Il faut calculer et conserver cette projection lors du chargement ou de la modification de la configuration de l'instance, puis la réutiliser.

Le même problème existe dans `MapDeviceControls()` avec la création systématique de dictionnaires pour les périphériques spécialisés.

## **7. Le multitap Saturn reste absent**

Le catalogue Saturn expose huit catégories de périphériques, mais aucun multitap. De plus, `SegaInputTopology.Applies()` exclut explicitement Saturn.

Il ne faut donc pas considérer le multijoueur Sega comme entièrement terminé. Le multitap Saturn reste à raccorder au SDK.

## **8. Corrections précédentes vérifiées**

| Correction                     | Résultat de l'audit |
| ------------------------------ | ------------------- |
| Comparaison 8 bits YM6046      | Correcte            |
| Adresses miroirs G2 Holly      | Correction présente |
| Modulo négatif des Light Gun   | Corrigé             |
| Activator et ses 16 zones      | Raccordés           |
| Smash et ses 9 zones           | Raccordés           |
| Pico intégré                   | Exposé dans le SDK  |
| Twin Stick Dreamcast           | Raccordé            |
| Maracas Dreamcast              | Raccordées          |
| Axe Z de la canne à pêche      | Raccordé            |
| Stick arcade Dreamcast C/Z     | Raccordés           |
| Ports J-Cart sans média chargé | Implémentés         |
| Persistance des ports masqués  | Incomplète          |
| Indépendance des pointeurs     | Incomplète          |

## **9. Périmètre des corrections à donner à Codex**

**Surtout, ne pas refaire les six heures de tests.**

Les corrections doivent se limiter aux défauts identifiés, avec des tests ciblés :

- Activation/désactivation des adaptateurs sans perte d'affectations.
- Absence de collision entre ports J-Cart et multitaps.
- Indépendance des pointeurs.
- Progressivité des axes de la Mega Mouse.
- Mesure du coût de projection des entrées avant/après optimisation.

Ne pas relancer tous les jeux, les comparaisons PCM, les restaurations, les benchmarks CPU ou les validations vidéo déjà effectuées.

**Mon verdict : le commit améliore considérablement les entrées Sega, mais la gestion de la topologie multijoueur n'est pas suffisamment robuste.** C'est le principal point à corriger.

L'audit est statique : aucun fichier modifié, aucun test exécuté. La correction complète des identifiants permanents nécessite encore de vérifier les consommateurs du contrat de ports dans le SDK et l'application ; je préfère ne pas te fournir un raccordement incomplet ou inventé.
## Complément utilisateur — indépendance des sources hôtes

Aucun périphérique émulé ne doit imposer un type de périphérique hôte. Les mouvements et boutons d'une Mega Mouse peuvent être affectés à une souris, un clavier, un stick analogique ou un trackball. Les affectations appartiennent à chaque instance et chaque port. Une souris hôte non affectée ne doit produire aucun mouvement. Distinguer mouvements relatifs, positions absolues et axes analogiques ; effectuer leur conversion avant SegaEmu. Supprimer notamment la sélection automatique _pointingUsesMouse.

```mermaid
flowchart TD
  A[App / Infrastructure — acquisition physique] --> B[Emulation / SDK — affectations utilisateur, par instance et port]
  B --> C[SegaEmu — commandes émulées : axes, boutons, directions, positions]
  C --> D[Chips — signaux et protocoles matériels]
```

## Plan de réalisation

- [x] 1. Identités et persistance des ports
  - [x] Modifier Sega.Input.Topology.Constants.cs et Sega.Input.Topology.cs pour attribuer des identifiants fixes aux prises ; modifier Input.Settings.cs et Controller.Functions.cs pour distinguer numéro permanent et ordre affiché via le contrat SDK existant Number/DisplayNumber.
  - [x] Modifier Input.Settings.cs pour fusionner les associations visibles avec celles des prises masquées ; conserver boutons, axes, périphérique hôte et sorties.
- [x] 2. Conflits matériels
  - [x] Modifier Sega.Input.Topology.cs, Storage.Functions.cs et Managed.Core.Options.cs pour refuser les associations J-Cart/adaptateur non prises en charge et toute capacité excédentaire, avant changement du matériel ; supprimer la troncature silencieuse.
- [x] 3. Commandes de pointage indépendantes
  - [x] Compléter les contrats et fonctions existants du SDK dans src/RetroMediaLab.Emulation pour résoudre les axes relatifs/absolus/analogiques selon les seules affectations ; conserver l'état de conversion par instance et port.
  - [x] Modifier Input.Settings.cs, Input.Snapshot.cs et les consommateurs Managed.Core.Input*.cs / Managed.Core.Dreamcast.Input*.cs pour transmettre des commandes émulées par port, sans préférence automatique pour une source hôte ; corriger la plage progressive Mega Mouse.
- [x] 4. Projection réutilisable
  - [x] Modifier Input.Snapshot.cs et le raccordement du mappeur pour calculer la topologie à chaque nouvelle configuration, réutiliser cette projection et éviter les dictionnaires vides/reconstructions inutiles dans le traitement courant.
- [x] 5. Multitap Saturn
  - [x] Compléter Controller.Enums.cs, Controller.Catalog.cs, Sega.Input.Topology.cs et le raccordement Saturn existant dans Managed.Core.cs pour exposer le multitap au SDK sans dupliquer son protocole ; utiliser les traductions communes existantes et constantes invariantes.
- [x] 6. Validation ciblée et bilan
  - [x] Compléter Sega.Input.Host.Route.Tests.cs pour les identifiants, persistance, rejets de conflits, indépendance du pointage, plage Mega Mouse et multitap ; exécuter uniquement ces contrôles Debug/Release.
  - [x] Réutiliser le banc de projection sous artifacts/Tests_Machines/Sega pour mesurer la projection avant/après, puis consigner les résultats dans ce document et supprimer les sources/résultats temporaires de cette mesure ; aucun jeu, PCM, contexte ou benchmark CPU à relancer.

Identifiants configurables retenus : consoles 0/1 ; adaptateur A 2–5 ; adaptateur B 6–9 ; J-Cart 10/11 ; second Justifier 12/13. DisplayNumber conserve l'ordre visible ; l'indice matériel reste déterminé par les emplacements du moteur existant. Les identifiants historiques instables ne sont pas migrés arbitrairement : les anciennes associations ambiguës ne peuvent pas être attribuées à un autre périphérique par supposition.

Actions complémentaires nécessaires au pointage, à exécuter avant ses consommateurs :
- [x] Modifier les contrats existants EmulationPointerState.cs / EmulationInputSnapshot.cs / EmulationControllerState.cs pour distinguer pointeurs physiques identifiés et commande de pointeur résolue par port ; compléter EmulationInputAccumulator.cs et Freeze pour préserver les déplacements de chaque source.
- [x] Modifier puis renommer GameInputPhysicalInputReader.cs, GameInputPhysicalState.cs et MachineInputController.cs avec des points pour transmettre les souris GameInput séparément en respectant la capture et l'OSD ; compléter le sélecteur d'affectation existant pour les mouvements, sans ajouter de second système d'acquisition.
Pointage SDK — fichiers concrets supplémentaires :
- [x] Créer Contracts/Emulation.Input.Axis.State.cs et Enums/Emulation.Input.Axis.Mode.cs ; compléter IEmulationInputProcessing.cs et EmulationInputProcessingService.cs, créer Functions/Emulation.Input.Axis.Mapping.cs et Constants/Emulation.Pointer.Commands.cs pour résoudre les expressions existantes, intégrer seulement les mouvements relatifs explicitement affectés et conserver leur résidu dans un état appartenant à la session.
- [x] Créer Common/Machines/Common/Functions/Sega.Input.Projection.cs et raccorder son instance à Common/Services/Machine.cs ; la projection de configuration est réutilisable, les positions restent propres à chaque session et chaque identifiant de prise.
- [x] Compléter EmulationHostProtocolFunctions.cs pour transmettre les commandes de pointeur résolues dans les processus de cœur ; compléter les accumulateurs pour ne perdre aucun déplacement entre deux frames.
- [x] Modifier Saturn.Peripheral.cs avec une entrée de position absolue, ses constantes dans Hardware/Input/Constants/Saturn.Input.Constants.cs et PollSaturnInput dans Managed.Core.cs pour consommer le pointage déjà résolu, sans conversion de source hôte.

Nommage final et consommateurs :
- [x] Renommer les fichiers SDK et App modifiés selon Composant.Fonction.cs (types et namespaces conservés), actualiser les inclusions explicites des projets de tests ; consigner le routage interprocessus et la limite de douze entrées SDK nécessaire aux deux multitaps Saturn, sans augmenter la capacité Mega Drive.
- [x] Mettre à jour uniquement les anciens tests qui fournissaient implicitement le pointeur hôte global, pour fournir des affectations explicites ou des commandes émulées par port ; conserver les résultats matériels attendus. Mettre les fixtures J-Cart/Justifier à leurs nouvelles identités permanentes.
- [x] Compléter la résolution clavier SDK pour qu'une table d'affectations explicite n'injecte pas les touches hôtes non affectées ; retirer le contournement Dreamcast qui reprenait les touches brutes et exposer ses touches logiques dans les réglages existants.
- [x] Compléter la capture des boutons/molette de souris dans Input.Binding.Capture.cs et Input.Binding.Editor.Capture.Functions.cs pour conserver l'identité GameInput lorsqu'elle est identifiable, comme pour les mouvements ; ajouter le contrôle autonome de qualification dans Sega.Input.Mapping.Tests.cs.

- [x] Compléter Functions/Emulation.Input.Mapping.Functions.cs pour que IsMappedInputPressed résolve également les boutons de souris identifiés ; étendre le contrôle MouseButtonCapturePreservesTheIdentifiedPhysicalSource dans Sega.Input.Mapping.Tests.cs.

## Bilan réalisé

Référence avant : `ae54dc7f9`. Après : worktree issu de cette référence, non committé.

Les prises possèdent des identifiants permanents distincts de leur ordre affiché et de leur emplacement matériel. Les affectations des prises masquées sont conservées. Les associations J-Cart/adaptateur non prises en charge sont rejetées avant mutation ; aucune troncature silencieuse de la capacité.

GameInput fournit les souris identifiées à l'application. Le SDK résout les expressions choisies, y compris les boutons de souris identifiés, les touches et les axes de manette. Les modes relatifs, absolus et analogiques sont explicites ; les résidus et positions appartiennent à chaque session et chaque port. SegaEmu reçoit les commandes résolues, sans sélection automatique selon l'activité physique. Une souris non affectée ne produit aucun mouvement. Les boutons et mouvements se configurent indépendamment. Les tables de clavier explicites ne transmettent que les commandes affectées.

La capture existante des affectations conserve l'identifiant GameInput des mouvements et des boutons lorsque la source est identifiable. Le protocole interprocessus et les accumulateurs conservent les commandes de pointeur par port. Sa limite passe à douze contrôleurs pour les deux multitaps Saturn ; la capacité matérielle Mega Drive reste inchangée. Aucun nouveau système de localisation : symboles et noms officiels invariants réutilisés.

Le multitap Saturn réutilise l'encodeur existant, avec six prises et les emplacements vides conservés. Sa validation concerne les paquets et le routage SDK, pas une nouvelle validation dans les jeux. Les noms des fichiers SDK/App modifiés suivent la convention à points ; les types et espaces de noms publics sont conservés.

### Vérifications ciblées

- SDK, SegaEmu et App : compilation ciblée Debug et Release, zéro erreur et zéro avertissement. Ce n'est pas une nouvelle compilation globale de tous les modules.
- Routage : 140/140 contrôles réussis en Debug et Release. Le dernier complément de résolution des boutons de souris identifiés est également contrôlé séparément en Release.
- Couverture : prises permanentes, conservation des affectations masquées, conflits matériels, sources de souris indépendantes et non affectées, axes relatifs progressifs, positions isolées par session/port, affectations clavier, capture des identifiants, accumulateurs, transport interprocessus et multitap Saturn.
- Les fixtures concernées fournissent désormais des affectations explicites ou des commandes émulées par port ; les résultats matériels attendus sont conservés. Aucun jeu, test PCM, restauration de machine ou benchmark CPU relancé.
- Le projet de tests présente des avertissements préexistants étrangers à ce lot ; aucun diagnostic n'a été désactivé.
- Les anciennes configurations aux indices ambigus ne sont pas migrées par supposition : leurs affectations nécessitent une reconfiguration.

### Coût de projection

Mesure intrinsèque, aucun FPS déduit. Cinq passages alternés avant/après, 1 000 appels de chauffe, 10 000 appels par passage, tiering désactivé dans le seul processus de mesure. Configuration TeamPlayer A et quatre pads avec affectation Keyboard:A. Même SDK courant et mêmes contextes de chargement pour les deux modules ; la comparaison isole la projection du module, pas deux distributions SDK complètes. Appels par réflexion identiques des deux côtés. Les boutons logiques sont comparés avant mesure. Apply conserve les entrées, ApplyChanging alterne une touche et l'état vide pour empêcher la réutilisation du résultat inchangé. Les résultats incluent le coût de réflexion et ne constituent pas une mesure de toutes les configurations de périphériques.

#### Debug

Empreintes SHA-256 module : avant `FF70F88D6C4618942F730D38DFD039022F53C8319CD60009AFBA548BAA3A383A` ; après `2BC2440E6533AF751F528CC93569D1132611557DE5D52EFF680E1AFD5632A8B2`.

| Opération | Médiane avant → après (ns/appel) | Réduction du coût | Octets/appel avant → après |
|---|---:|---:|---:|
| ProjectPlayers | 4997.34 → 31.61 | 99.37 % | 6088 → 0 |
| Apply | 10767.25 → 261.98 | 97.57 % | 9488.18 → 0 |
| ApplyChanging | 11008.07 → 5895.32 | 46.45 % | 9436.47 → 4371.51 |

| Opération | Avant min / moyenne / max (ns) | Après min / moyenne / max (ns) |
|---|---:|---:|
| ProjectPlayers | 4860.01 / 5342.04 / 6228.29 | 31.26 / 35.63 / 41.98 |
| Apply | 10387.34 / 10759.99 / 10999.83 | 253.54 / 264.25 / 278.19 |
| ApplyChanging | 10446.39 / 10838.06 / 11137.28 | 5558.46 / 6138.13 / 7404.05 |

#### Release

Empreintes SHA-256 module : avant `2D7CDB37F6D32D115004C75A9E2E91508425B79952A5B4FFD00EDCAE7CDD7ED1` ; après `3575E7683AFE582A2BBE5A8720A94C6262FCA6B87E6070932618EA0820729594`.

| Opération | Médiane avant → après (ns/appel) | Réduction du coût | Octets/appel avant → après |
|---|---:|---:|---:|
| ProjectPlayers | 2402.69 → 25.55 | 98.94 % | 5664 → 0 |
| Apply | 5020.51 → 137.82 | 97.25 % | 9063.89 → 0 |
| ApplyChanging | 5025.35 → 2761.1 | 45.06 % | 9012.18 → 4371.51 |

| Opération | Avant min / moyenne / max (ns) | Après min / moyenne / max (ns) |
|---|---:|---:|
| ProjectPlayers | 2338.93 / 2565.09 / 3329.9 | 24.96 / 27.73 / 37.35 |
| Apply | 4927.09 / 5120.59 / 5527 | 137.3 / 138.89 / 144.14 |
| ApplyChanging | 4947.82 / 5045.29 / 5187.5 | 2711.05 / 2790.7 / 2913.11 |

La topologie réutilisée et l'entrée inchangée n'allouent plus ; le chemin changeant alloue encore environ 4 372 octets/appel. Aucun gain global en jeu revendiqué. Les sources du banc, ses DLL de référence, sorties et résultats temporaires sont supprimés après cette consolidation ; les tests autonomes permanents sont conservés.

## Problèmes d'interface signalés — 14 décembre 2026

Constats utilisateur à traiter ; causes non diagnostiquées et absence de nouvelle validation visuelle :

- Présentation des manettes insatisfaisante, éléments mal placés et éléments jugés inutiles.
- Liste des touches clavier incomplète.
- Affichage des touches pressées pendant l'émulation lent et incorrect.

L'utilisateur demande uniquement leur consignation à ce stade. Aucune inspection automatisée de l'interface ni correction graphique n'est effectuée pour ce signalement.

## Classification et seuils de prévisualisation — points 17.85 à 17.94

Référence du worktree : `1a0018801`, avec les protections SDK des points 17.76–17.84 encore non commitées. Source utilisateur : bloc joint « 17.85 — Corriger le seuil d'activation du visualiseur » et complément 17.91–17.94.

La prévisualisation classe les commandes depuis leurs associations et les capacités matérielles, sans liste de marques. Les boutons, touches et commutateurs non sensibles à la pression utilisent `IsMappedInputPressed()` et publient zéro ou un. Les axes et commandes sensibles à la pression conservent `MappedInputMagnitude()` et la zone morte propre au port. Une association absente, non résolue ou mixte n'est pas déclarée numérique ; les surfaces tactiles et capteurs conservent leur chemin existant. Les commandes GameCube LHalf/RHalf restent analogiques.

Le cache contient les identifiants numériques dans un `HashSet` ordinal. Il est reconstruit uniquement lorsque la référence de la définition matérielle ou celle des associations change ; la publication de `SvgState` ne l'invalide pas. Les consommateurs concernés remplacent leurs collections d'associations. La modification sur place d'une collection ou d'une définition reste hors de ce contrat d'invalidation. `Dispose()` vide le cache et libère ses références avant l'arrêt de la prévisualisation. Aucun timer supplémentaire ni acquisition supplémentaire n'est ajouté.

Le rendu PNG des gâchettes unipolaires accepte désormais toute pression finie strictement positive après la zone morte. Le seuil graphique de 1 % ne supprime plus une pression de 0,5 %. Le remplissage reste proportionnel et découpé par la géométrie ; zéro, les valeurs négatives et non finies restent inactifs. Les autres interactions conservent leur seuil et les directions de stick leur suppression de surbrillance.

### Validation ciblée

App compile en Debug et Release avec zéro erreur et zéro avertissement. Les 81 cas fonctionnels des classes `PeripheralPreviewPressureTests` et `PeripheralBitmapAnalogTests` passent dans chaque configuration. Ils couvrent notamment les types numériques/analogiques, les boutons sensibles à la pression, les associations mixtes ou introuvables, le remplacement indépendant des associations et de la définition, la disparition de celle-ci, la conservation du cache lors d'une publication d'état, sa libération, les seuils SDK déjà validés et le dessin effectif d'une gâchette à 0,5 %. Une collection instrumentée vérifie l'absence de nouveau parcours lorsque les références restent identiques. L'avertissement CS0649 préexistant du projet de tests reste inchangé. Aucun jeu ni appareil physique n'est retesté.

### Coût intrinsèque du cache

Comparaison dans la même assembly entre la méthode de parcours fournie au point 17.86 et `EnsureCommandClassification()` suivi des recherches dans le cache du point 17.91. Ce n'est pas une comparaison de FPS ni du coût complet de `Update()`. Jeu identique de 19 commandes de la définition Xbox Series existante, dont 13 numériques ; égalité des classifications vérifiée. Délégués liés aux méthodes réelles avant mesure, objets et cache préparés hors mesure, 20 000 actualisations de chauffe, huit échantillons de 20 000 actualisations par chemin, ordre A/B/B/A répété, `DOTNET_TieredCompilation=0` dans les processus de mesure uniquement. Une actualisation classe les 19 commandes. Allocations relevées sur le thread courant. Le premier relevé Debug, perturbé par une compilation Release simultanée, n'est pas retenu ; le relevé ci-dessous est exécuté sans compilation concurrente.

| Configuration | Médiane avant → après (ns/actualisation) | Réduction du coût | Octets/actualisation avant → après |
|---|---:|---:|---:|
| Debug | 6 729,13 → 260,26 | 96,13 % | 1 368 → 0 |
| Release | 3 972,76 → 181,37 | 95,43 % | 1 368 → 0 |

| Configuration | Avant min / moyenne / max (ns) | Après min / moyenne / max (ns) |
|---|---:|---:|
| Debug | 6 635,82 / 6 761,66 / 6 944,31 | 259,19 / 261,48 / 266,06 |
| Release | 3 938,78 / 3 983,67 / 4 063,03 | 175,59 / 184,11 / 204,26 |

Le zéro allocation concerne l'entretien et la consultation du cache déjà construit, pas sa reconstruction ni la création des états graphiques. Le contrôle temporaire de mesure, ajouté dans la classe existante, a été retiré après consolidation ; aucun projet ni banc supplémentaire n'est conservé. Aucun gain du rendu complet n'est revendiqué.

## Projection préparée et appuis numériques invalides — points 17.81 à 17.84

La surcharge numérique `IsControllerSourcePressed(source, controller, value)` rejette désormais les valeurs non finies avant toute comparaison. Les règles de seuil existantes restent inchangées pour les boutons, axes génériques et axes natifs. Aucun nouveau contrat ou allocation explicite n'est ajouté.

Les trois cas fournis de projection sont ajoutés au projet LocalEmulationTests existant : ils passent réellement par `Prepare()`, la création de l'état de frame et `Project()` avec NaN ou les deux infinis dans un axe de contrôleur, puis contrôlent la neutralité sur les deux ports. Les trois cas numériques fournis vérifient les API de pression/appui et le mapping numérique. Ils contrôlent aussi directement la surcharge recevant la valeur, sur une gâchette, un bouton, un axe générique et un axe natif : les protections déjà ajoutées au lecteur de pression ne peuvent ainsi masquer une absence de garde dans la nouvelle surcharge.

Six contrôles de limites valides complètent la validation : seuil strict de 0,5 pour un bouton et un axe générique, seuil natif de 14 000 pour un stick. Les valeurs égales au seuil restent inactives ; celles immédiatement supérieures restent actives. Les résultats attendus existants ne sont pas modifiés.

Validation Debug et Release : le SDK compile avec zéro erreur et zéro avertissement. Les 54 cas ciblés de pressions/prévisualisation et les dix cas de projection préparée passent dans chaque configuration (Debug : pressions en groupes 48 + 6). Les tests permanents sont ajoutés aux deux fichiers existants, sans nouveau projet, banc ou dépendance. Les avertissements préexistants des projets de tests restent inchangés. Aucun essai de jeu ni nouveau profil matériel n'est ajouté. Aucune nouvelle mesure de performance n'est revendiquée pour cette garde numérique ; les mesures des trois fonctions de pression précédentes restent consignées ci-dessous.

## Pressions SDK non finies — points 17.76 à 17.80

Référence avant modification : `1a0018801`. Le SDK neutralise désormais les pressions non finies dans `ControllerControlPressure()`, les valeurs d'axes et résultats de calcul non finis dans `PreparedControllerPressure()`, ainsi que les entrées non finies de la surcharge flottante `ApplyDeadZone()`. Les valeurs valides conservent leurs plages et la zone morte reste un seuil sans remise à l'échelle.

Le test fourni pour `+∞` a révélé une cause supplémentaire en amont : `ControllerControlValue()` appliquait déjà `Math.Clamp()` aux gâchettes et aux directions d'axes génériques, transformant l'infini positif en pression de 100 % avant la garde ajoutée à la fonction appelante. Ces trois branches contrôlent donc également la finitude de la valeur brute avant leur transformation. L'attente du test reste 0 ; elle n'est pas modifiée pour accepter une activation invalide. Aucun nouveau contrat ni allocation explicite n'est ajouté.

### Validation

Le SDK compile en Debug et Release avec zéro erreur et zéro avertissement. Les 45 contrôles ciblés réussissent dans chaque configuration : les dix cas fournis, douze cas d'axes précompilés couvrant NaN et les deux infinis dans les deux sens et les deux conventions d'axe, cinq cas de pressions finies/débordement calculé, trois cas supplémentaires d'axes génériques directs et les quinze cas de prévisualisation déjà présents. Le débordement de la formule d'un axe générique précompilé est également neutralisé. L'avertissement CS0649 préexistant du projet de tests reste inchangé. Aucune campagne de jeux n'est lancée.

### Coût intrinsèque avant/après

Même banc temporaire avant puis après modification, dans le projet de tests existant, sans réimplémentation des fonctions mesurées : appels directs aux trois méthodes réelles. Environnement `DOTNET_TieredCompilation=0` limité aux processus de mesure, 20 000 appels de chauffe, neuf passages de 200 000 opérations par fonction, même jeu cyclique de valeurs finies (0,05, 0,10, 0,35, 1). La première fonction lit `LeftTrigger`, la deuxième un axe générique positif `Axis0`, la troisième applique une zone morte de 10 %. Les données et objets sont préparés hors mesure ; chaque appel passe par le même délégué avant/après et les résultats sont consommés. Les allocations sont relevées par `GC.GetAllocatedBytesForCurrentThread()`. Il s'agit de mesures locales, sans conversion en impact FPS.

| Configuration | Fonction | Médiane avant → après (ns/appel) | Hausse observée |
|---|---|---:|---:|
| Debug | ControllerControlPressure | 71,82 → 100,63 ; contrôle supplémentaire 83,01 | +40,11 % ; +15,58 % |
| Debug | PreparedControllerPressure | 106,35 → 110,26 ; contrôle supplémentaire 108,90 | +3,68 % ; +2,40 % |
| Debug | ApplyDeadZone(float) | 6,01 → 8,04 ; contrôle supplémentaire 8,14 | +33,78 % ; +35,44 % |
| Release | ControllerControlPressure | 40,89 → 41,11 | +0,54 % |
| Release | PreparedControllerPressure | 82,62 → 83,73 | +1,34 % |
| Release | ApplyDeadZone(float) | 2,05 → 2,19 | +6,83 % |

| Configuration/fonction | Avant min / moyenne / max (ns) | Après min / moyenne / max (ns) |
|---|---:|---:|
| Debug/direct | 71,03 / 72,00 / 73,35 | 77,56 / 95,58 / 115,09 |
| Debug/précompilé | 105,36 / 107,70 / 115,56 | 107,58 / 110,06 / 114,33 |
| Debug/zone morte | 5,97 / 6,21 / 7,10 | 7,98 / 8,16 / 8,65 |
| Release/direct | 39,16 / 41,55 / 44,44 | 39,48 / 41,48 / 46,45 |
| Release/précompilé | 82,08 / 83,11 / 85,03 | 83,40 / 85,25 / 90,73 |
| Release/zone morte | 2,05 / 2,06 / 2,08 | 2,05 / 2,16 / 2,35 |

Contrôle supplémentaire Debug, motivé uniquement par la forte dispersion du premier relevé direct : min/moyenne/max de 77,80/84,54/99,56 ns pour la pression directe, 106,11/108,67/112,12 ns pour le chemin précompilé et 8,10/8,23/8,81 ns pour la zone morte. Les deux relevés après correction sont conservés : aucun n'est écarté pour améliorer le résultat annoncé. Les hausses de temps restent des observations sur ce banc ; la dispersion du chemin direct Debug et les faibles écarts Release ne permettent pas d'attribuer précisément chaque variation aux gardes. La protection est conservée pour son effet fonctionnel démontré.

Tous les passages avant/après relèvent 0 octet alloué par appel pour les trois méthodes. Le fichier du banc temporaire est supprimé après consolidation ; les tests de non-régression restent dans le fichier permanent existant. Aucun changement de production n'est ajouté pour mesurer les fonctions.

## Zone morte du port dans la prévisualisation — points 17.72 à 17.73

La prévisualisation utilise maintenant les méthodes communes du SDK : `ResolveController()`, `ResolveSourceController()` puis `MappedInputMagnitude()`. La zone morte est consultée à chaque actualisation, limitée à 0–100 %, et appliquée avant la normalisation de la pression publiée. L'ancienne variable locale de souris n'est plus nécessaire ; l'instantané complet conserve ses souris individuelles. Aucun calcul de zone morte n'est réimplémenté dans App et le SDK n'est pas modifié.

`EmulationControllerPortEditor` transmet des fonctions lisant `DeadZonePercent` et `PhysicalDeviceId`, ainsi que l'indice de port `Number - 1`. Les changements sont donc pris en compte sans remplacer ni redémarrer le timer. Les autres consommateurs, notamment les prévisualisations de souris, conservent les paramètres facultatifs (0 %, aucune sélection explicite, indice -1). La zone morte du port reste distincte de la calibration matérielle globale, qui n'est pas modifiée.

Validation : App compile en Debug et Release avec zéro erreur et zéro avertissement. Les 33 contrôles ciblés passent dans les deux configurations (Debug en groupes 32 + 1). Les cinq cas fournis vérifient 5 %/10 % → 0, 10 %/10 % → 0, 15 %/10 % → 15 %, 50 %/20 % → 50 % et 100 %/20 % → 100 % : aucune remise à l'échelle au-dessus du seuil. Les états de contrôleurs sources restent inchangés.

Les contrôles supplémentaires vérifient les commandes clavier et boutons numériques selon les règles SDK, la résolution d'identifiants logiques USB synthétiques contenant plusieurs séparateurs, le repli par indice de port, la priorité d'une source explicitement affectée et la neutralité d'un périphérique explicite absent. Deux éditeurs de ports vérifient l'indépendance et la lecture dynamique des paramètres sans recréation du timer. Les tests existants de persistance des affectations et de présentation des quatre thèmes restent réussis. Ces contrôles utilisent des instantanés synthétiques et vérifient le raccordement des fonctions ; ils ne constituent pas un nouvel essai de matériel USB physique ni une capture en direct. L'avertissement CS0649 préexistant du projet de tests reste inchangé.

La réserve sur l'absence de zone morte mentionnée au point 17.71 ci-dessous est levée par ce raccordement. Aucun nouveau texte utilisateur, traduction, mécanisme d'acquisition, modification de calibration globale, PNG ou module d'émulation n'est ajouté. Aucun gain de performances n'est annoncé.

## Nintendo 64/GameCube et publication des pressions — points 17.44 à 17.71

Le profil Nintendo 64 devient `Nintendo.64.Pad.cs`. Les quatre petites ellipses du stick sont remplacées par leur enveloppe commune fournie (45,9, 47,7, 10,9, 15 %), sous forme de zones `JoystickDirection`. Les quatre boutons C gardent leurs ellipses originales. Les profils GameCube et WaveBird deviennent `Nintendo.GameCube.Pad.cs` et `Nintendo.GameCube.WaveBird.cs` : chacun possède deux ensembles de zones analogiques, construits par le helper commun `Nintendo.GameCube.Stick.Zones.cs`. Leurs rectangles reprennent les enveloppes fournies ; aucun PNG n'est modifié. Le bouton Z WaveBird conserve ses coordonnées mais utilise le nouvel identifiant graphique `ZButton`, ajouté en fin d'énumération sans renuméroter les anciens membres.

Le module Nintendo publie les 18 associations matérielles Nintendo 64 pour ses quatre ports et les 22 associations GameCube pour ses deux profils. Les commandes existantes des moteurs et les affectations enregistrées restent inchangées. Les boutons C Nintendo 64 restent numériques et indépendants ; le stick C GameCube utilise les directions du second stick. Les commandes `Half` de GameCube ne sont pas assimilées aux contacts de fin de course : `PeripheralControlBinding.Scale`, égal à 1 par défaut, pondère ces deux contributions par 0,5. La pression de gâchette résultante est le maximum des contributions finies et limitées à 0–1, jamais leur somme. Le rendu progressif lit cette valeur résolue avant de dessiner, en modes physique et émulé.

Le catalogue Nintendo ajoute les définitions distinctes GameCube et WaveBird : deux sticks sans clics, deux gâchettes analogiques, deux contacts numériques de fin de course et Z numérique. La description ne prétend pas raccorder ces contacts, ni l'acquisition USB. Les noms officiels restent dans les constantes ; les deux nouveaux libellés de contacts utilisent les ressources existantes, traduites avec Argos dans toutes les langues. Le fichier de constantes Nintendo modifié est renommé `Input.Settings.Functions.Constants.cs` sans changement de type.

Les huit associations directionnelles GameInput et leurs associations graphiques utilisent désormais les identifiants des axes (`LeftStickX/Y`, `RightStickX/Y`) plutôt que les identifiants de groupes. Les tests vérifient que chaque contrôle et chaque position référencés existent réellement dans le catalogue, qu'il n'y a pas de doublon et que les plages normalisées/capacités sont cohérentes. Les identités et capacités inconnues des répliques USB restent indépendantes des modèles originaux.

La prévisualisation conserve son acquisition par `InputSourcePressure()` et son timer existant. Une modification de bind efface immédiatement son ancien `SvgState`, puis réévalue le monitoring. Le contrôleur s'abonne à `BindingsChanged` à la construction et s'en désabonne dans `Dispose()`. Chaque pression publiée est limitée à 0–1 et les valeurs non finies sont neutralisées ; les axes signés sont reconstruits ensuite. Le stockage existant par contrôleur et variante graphique n'est pas modifié.

### Validation Debug et Release

SDK, Infrastructure, App et module Nintendo compilent sans erreur ni avertissement. Les 155 contrôles généraux concernés et les 18 contrôles Nintendo 64/GameCube réussissent dans chaque configuration (en Debug, validation générale en groupes 151 + 4). Ils conservent les tests Nintendo de commandes visibles, clavier, valeurs analogiques intermédiaires et annulation des directions opposées. Les ajouts fournis vérifient les 18 associations Nintendo 64, les boutons C, l'absence de clic, les pressions pondérées, les axes et leur neutralisation, la sélection sans surbrillance, les véritables identifiants et les capacités du catalogue. Deux cas supplémentaires vérifient les 22 associations GameCube/WaveBird et leurs coefficients sur chaque port. Le contrôle de rendu vérifie que la pression `Half` seule atteint effectivement la valeur utilisée pour dessiner une gâchette. Les tests de prévisualisation vérifient la conservation de 35 %, les valeurs invalides, l'effacement après édition et le détachement après destruction.

Trois contrôles temporaires inclus dans ces totaux chargent les PNG réels : un stick sans clic pour Nintendo 64, deux sans clics pour GameCube et WaveBird ; ils vérifient aussi la conservation des zones C et des coordonnées Z WaveBird. Leur fichier est supprimé après utilisation. Les tests permanents restent dans les projets existants. Les avertissements préexistants des projets de tests (CS0649 et diagnostics locaux déjà signalés) restent distincts des compilations de production. Aucune campagne FPS ni nouvelle mesure de performance n'est revendiquée pour ce lot de corrections fonctionnelles ; les mesures intrinsèques de bordures précédentes restent consignées ci-dessous.

### Limites conservées

- Les contacts numériques L/R GameCube sont déclarés mais ne sont pas associés à des commandes inventées. Les pressions `Half` gardent leur rôle analogique.
- Les zones L/R GameCube/WaveBird et Z arrière Nintendo 64/GameCube restent à fournir. Les coordonnées de ces commandes ne sont pas déduites arbitrairement.
- Les vibrations GameCube, absentes matériellement de WaveBird, restent à déclarer ; aucun nouveau moteur de sortie n'est ajouté ici.
- La prévisualisation n'applique toujours pas explicitement la zone morte du port. La mutualisation avec le chemin d'émulation reste un travail ultérieur, conformément au point 17.71.
- Aucune association USB propre aux répliques, validation d'appareil physique ou campagne de gameplay supplémentaire n'est revendiquée.

## Analogique Sega, sélection et catalogue Nintendo — points 17.30 à 17.43

Le catalogue ajoute Dreamcast, Saturn et Saturn 3D avec leurs commandes propres : Dreamcast et Saturn 3D ont deux axes bipolaires regroupés et deux gâchettes unipolaires, sans clic de stick. Saturn classique conserve des boutons numériques L/R et aucun axe analogique. SegaEmu associe les quatre commandes de stick déjà présentes dans le SDK aux positions des deux axes pour Dreamcast/Saturn 3D ; Saturn classique et Virtua Stick ne reçoivent pas ces associations. Aucune nouvelle commande émulée ni affectation enregistrée n'est créée.

`PeripheralAnalogValueResolver` reconstruit génériquement un axe bipolaire depuis les directions négative et positive du catalogue : chaque pression est limitée à 0–1, les valeurs non finies sont neutralisées et le résultat est la différence positive moins négative. Les pressions opposées s'annulent. Les autres commandes utilisent leur association directe. Le constructeur de représentation consulte les groupes et capacités réellement déclarés ; il ne crée un stick que si ses deux axes et sa zone existent, et ne lui ajoute un clic que si le matériel le déclare. La généralisation au-delà des groupes gauche/droit reste à fournir.

Les quatre zones directionnelles du stick restent présentes pour le hit-testing et la sélection. `SuppressActiveHighlight` empêche uniquement leur surbrillance d'activation, en modes physique et émulé ; leur survol reste visible et les géométries SVG existantes gardent cette propriété à faux. Les clics physiques continuent d'être représentés par l'indicateur mobile. Les vrais `ControlId` et `PositionId` sont maintenant transmis par le constructeur des géométries émulées lorsqu'une association est unique. Une association ambiguë ne choisit pas arbitrairement un contrôle. L'ancien contournement de résolution dans le test de capacité des gâchettes est donc retiré.

Le profil `Saturn3D.cs` devient `Saturn.3D.cs` ; son ancien rectangle de stick (12, 25, 25, 23 %) sert aux quatre zones de sélection. Dreamcast reçoit les zones fournies (18,5, 21, 13, 13 %), dont le centre historique est (25, 27,5 %). Le diamètre est l'approximation explicitement proposée et reste à contrôler visuellement. Les deux profils produisent un seul stick sans clic. Les zones de gâchettes et le sélecteur numérique/analogique Saturn 3D restent à fournir.

Nintendo 64 possède une définition de 13 commandes : dix boutons numériques (A/B, L/R/Z, START et quatre boutons C), une croix et deux axes de Control Stick. Aucun second stick, clic de stick ou gâchette analogique n'est déclaré. La lecture de `Nintendo64Pad.cs` confirme que croix, stick et boutons C y sont séparés. Les quatre zones actuelles de stick sont toutefois de petites ellipses distinctes, pas un rectangle `JoystickDirection` ; elles ne sont pas transformées en nouvelle zone arbitraire. Le nouveau constructeur ne crée donc pas encore de représentation mobile pour ce profil. Les associations USB des répliques restent non renseignées.

Les identifiants, noms officiels et libellés invariants restent dans les constantes. Les deux nouveaux libellés généraux d'axes analogiques sont ajoutés aux ressources existantes et traduits avec Argos dans toutes les langues ; leurs termes français sont contrôlés. Le catalogue n'effectue aucune traduction lui-même.

### Validation

SDK, Infrastructure, App et SegaEmu compilent en Debug et Release avec zéro erreur et zéro avertissement. Les 96 cas graphiques/catalogue et les quatre cas SegaEmu concernés réussissent dans chaque configuration (en Debug, validation graphique en groupes 90 + 5 + 1). Ils couvrent la reconstruction des axes, les directions opposées, les entrées partielles et non finies, les capacités Sega/Nintendo, les identifiants uniques/ambigus, les zones et les comportements SVG existants. Un contrôle de rendu vérifie explicitement : activation sans surbrillance, hit-testing conservé, survol visible et retour de la surbrillance numérique quand la propriété est fausse. Les tests SegaEmu contrôlent les associations analogiques Dreamcast/Saturn 3D et leur absence sur Saturn classique/Virtua Stick.

Cinq cas temporaires inclus dans ces totaux ont contrôlé les quatre PNG réels (Dreamcast, Saturn 3D, Saturn, Nintendo 64), leur nombre de sticks et l'absence de clic inventé, ainsi que l'identité, l'épaisseur et les allocations des bordures mises en cache. Leur fichier est supprimé après utilisation. Les avertissements préexistants des projets de tests (CS0649 dans le projet général, et diagnostics locaux Acorn/Sony/Dreamcast/xUnit) n'ont pas été masqués ou traités hors périmètre.

### Mesure intrinsèque des bordures

Référence : expression de création du `Pen` dans `a4bde0ce4`, reproduite dans le contrôle temporaire. Après : appel de la méthode réelle `EnsureInteractionPens()`. Même brosse, même échelle constante et même épaisseur, 2 000 appels de chauffe, cinq séquences A/B/B/A de 10 000 opérations par passage, temps mesuré sur le même thread WPF et allocations par `GC.GetAllocatedBytesForCurrentThread()`. Ce banc compare uniquement la construction d'une bordure à son entretien mis en cache ; il ne mesure ni le rendu complet ni les FPS. Le cache est recréé uniquement au changement d'échelle, et ses deux crayons sont figés.

| Configuration | Médiane avant → après (ns/opération) | Réduction du coût | Octets/opération relevés avant → après |
|---|---:|---:|---:|
| Debug | 460,33 → 3,06 | 99,34 % | 160 → 0 |
| Release | 449,17 → 4,48 | 99,00 % | 162 → 0 |

| Configuration | Avant min / moyenne / max (ns) | Après min / moyenne / max (ns) |
|---|---:|---:|
| Debug | 433,40 / 500,39 / 789,03 | 3,05 / 3,16 / 3,64 |
| Release | 390,67 / 609,29 / 1 505,42 | 3,63 / 4,62 / 7,24 |

La dispersion temporelle de la référence et les allocations moyennées du premier passage sont conservées dans ces résultats. L'absence d'allocation dans la méthode d'entretien à échelle constante est vérifiée sur chaque passage ; aucune absence d'allocation du rendu complet n'est revendiquée. Aucun PNG n'est modifié et aucune validation matérielle ou de jeu complète n'est annoncée.

## Représentation analogique PNG et définitions matérielles — points 17.19 à 17.29

Le PNG reste statique. Un élément mobile dessiné au-dessus représente chaque stick à partir de ses deux axes signés ; les valeurs directionnelles configurables ne déterminent pas sa position. Le clic est facultatif et modifie sa couleur indépendamment du déplacement. Les valeurs non finies sont neutralisées et les axes limités à leur plage normalisée. Les zones de sticks et de clic sont exclues des surbrillances physiques pour éviter un double dessin, mais restent sélectionnables en mode émulé. Les représentations sont reconstruites au chargement du PNG et vidées à son déchargement. Les crayons figés sont initialisés dans un détenteur statique différé : l'initialisation directe proposée dépendait de l'ordre des champs de deux partials et produisait des avertissements de nullité.

Les mêmes états `PeripheralSvgState` et associations `PeripheralControlBinding` servent aux modes physique et émulé. Les gâchettes analogiques reçoivent un remplissage vertical proportionnel, découpé par leur géométrie. La capacité est lue dans `PeripheralHardwareDefinition.Controls` (`Axis` et `Unipolar`) ; aucune liste de modèles analogiques n'est ajoutée à App. Sur autorisation explicite de l'utilisateur, l'identifiant matériel des géométries émulées est résolu via leurs associations existantes : les noms de l'ancienne énumération, tels que `LeftTrigger`, ne correspondent pas aux identifiants matériels tels que `left-trigger`.

Le catalogue déclare les commandes standard, les axes bipolaires regroupés, leurs directions, les gâchettes unipolaires et les capacités Sony/PDP. Les identifiants GameInput restent communs mais les libellés Sony sont propres au matériel : Croix/Rond/Carré/Triangle, Options, Share/Create, PS, L1/R1, L2/R2 et L3/R3. La surface tactile multipoint (deux contacts) et son clic mécanique sont distincts ; DualSense ajoute la coupure du microphone. Ces commandes supplémentaires sont déclarées sans acquisition HID inventée. `ControlsDocumented` reste faux. Les commandes standard sont au nombre de 18 pour Xbox 360/One, 19 pour Xbox Series/PDP, 20 pour DualShock 4 et 21 pour DualSense.

Les noms officiels invariants restent dans les constantes. Les axes et directions réutilisent les traductions existantes ; huit nouveaux libellés généraux/Sony sont ajoutés aux ressources existantes et traduits avec Argos dans toutes les langues. Les termes français ambigus issus de la traduction automatique sont corrigés dans leur contexte matériel. Aucune résolution de traduction n'est exécutée dans le rendu analogique.

Validation Debug et Release : SDK, Infrastructure et App compilent avec zéro erreur et zéro avertissement. Les 63 contrôles ciblés passent dans chaque configuration (en Debug, 55 puis les huit cas ajoutés). Les tests permanents contrôlent les axes dans les deux modes, leur limitation, les valeurs non finies, les diagonales, l'indépendance du clic et de sa couleur, le relâchement, le redimensionnement proportionnel, le remplissage et le découpage des gâchettes, les capacités et associations émulées, les exclusions géométriques et les définitions du catalogue. Six contrôles temporaires inclus dans ce total chargent les PNG réels, vérifient leurs deux représentations analogiques, les 15 géométries physiques restantes (16 pour Xbox Series) et leur libération ; leur fichier est supprimé après utilisation. Les 57 contrôles permanents restent dans le projet existant. L'avertissement CS0649 préexistant du projet de tests reste inchangé. Aucun résultat de performance n'est revendiqué : ces validations portent sur la géométrie et les comportements, sans benchmark de rendu ni essai de nouveaux appareils physiques.

La lecture du code Sega confirme que les associations actuelles publient des directions de stick mais aucun identifiant de commande d'axe signé. Conformément à la réponse explicite de l'utilisateur, le raccordement des définitions et des profils analogiques Sega (Dreamcast, Saturn 3D notamment) reste en attente des blocs suivants ; aucun module d'émulation n'est modifié. La construction automatique des animations depuis `Controls`, les acquisitions HID Sony spécifiques, les commandes supplémentaires PDP et les capteurs de mouvement restent également à fournir. Aucun PNG n'est modifié.

## Lecture GameInput et publication asynchrone — points 17.16 à 17.18

`ReadDetailed()`, utilisé dans les options, réutilise désormais `GameInputGamepadStateMapper` lorsque l'état standard direct manque, qu'un mapper existe et que des commandes brutes ont été lues. L'état direct reste prioritaire ; sans mapper ou sans données brutes, aucun état standard n'est fabriqué. La libération de la lecture dans le `finally` existant reste préservée.

Chaque appel à `SelectDevice()` incrémente une version de sélection. Le changement de modèle passe déjà par `ApplyDevices(..., force: true)` puis `SelectDevice()` : il invalide donc également la lecture en cours, même lorsque l'identifiant physique reste le même. La publication asynchrone vérifie à la fois cette version et l'identifiant. Une exception issue d'une ancienne sélection ne modifie ni le statut ni le visualiseur de la nouvelle sélection ; le verrou de lecture est toujours rétabli dans `finally`. Le diagnostic technique existant est placé dans `Controller.State.Diagnostics.cs`, sans ajout de texte utilisateur ni de traduction.

Validation : Infrastructure et App compilent en Debug et Release avec zéro erreur et zéro avertissement. Les 27 tests ciblés passent dans chaque configuration. Quatre nouveaux cas du lecteur couvrent la priorité de l'état direct, le repli via le mapper, l'absence de mapper et l'absence de données brutes, en contrôlant également la libération de la lecture. Quatre cas asynchrones bloquent une acquisition, changent réellement de périphérique ou de modèle, puis libèrent un résultat ou une erreur devenus obsolètes : ils vérifient leur rejet, l'absence de diagnostic tardif et la réussite d'une acquisition suivante. Les tâches sont débloquées et attendues dans `finally`, et les vues déchargées. Les tests existants de sélection, de lecture et des options restent réussis. L'avertissement CS0649 préexistant du projet de tests reste inchangé.

Aucun PNG, association HID, module d'émulation ou mécanisme d'acquisition supplémentaire n'est ajouté. Aucun gain de performances n'est annoncé ; les tests utilisent des dépendances simulées, sans revendication de nouvel essai matériel.

## Profils physiques et partage des images — points 17.5 à 17.15

Les coordonnées fournies remplacent les profils vides. Les centres ont été confrontés à `Controller.Visualizer.Artwork.Xbox.And.PlayStation.cs` dans `ea3c2b5d7`, puis convertis en rectangles par soustraction de la demi-largeur et de la demi-hauteur. Après confirmation explicite de l'utilisateur, les nouveaux profils Sony du point 17.5 remplacent leurs anciens profils : les deux anciennes déclarations et leurs fichiers devenus sans consommateurs sont supprimés pour éviter tout double enregistrement. Xbox 360, Xbox One, PDP Rematch Core, DualShock 4 et DualSense ont 25 zones ; Xbox Series en possède 26 avec Share. Les PNG restent inchangés.

Les associations GameInput standard sont mutualisées dans `Peripheral.Hardware.Catalog.GameInput.Mappings.cs`. Chaque modèle possède 29 sources physiques (boutons, quatre axes signés, huit directions de sticks, gâchettes et Guide), Xbox Series 30 avec Share. Les axes complets restent inchangés ; leurs directions sont projetées indépendamment dans l'intervalle positif. Le mapper transmet les boutons système déjà acquis, sans modifier l'acquisition. Share est ajouté en fin de l'énumération graphique afin de préserver les valeurs existantes et reste distinct de Menu, View et Guide.

Les options transmettent désormais les associations des zones PNG au visualiseur physique et les effacent lorsque la sélection disparaît. Xbox One possède une définition manuellement sélectionnable dans Infrastructure, avec son nom et son association machine invariants, sans nouvelle identité USB non vérifiée. Le résolveur PNG suit `LayoutId` avec un ensemble des identifiants visités pour arrêter les références circulaires. Les répliques Mega Drive et Nintendo 64 partagent l'image et les zones originales sans perdre leur propre identité matérielle ; leurs associations physiques restent non renseignées.

### Validation Debug et Release

- SDK, Infrastructure et App compilent avec zéro erreur et zéro avertissement.
- 55 contrôles ciblés ont réussi dans chaque configuration (en Debug, 53 puis les deux contrôles ajoutés). Ils couvrent les mappings des six modèles, les axes signés et leurs huit directions, Guide/Share et leur relâchement, les thèmes, les géométries et la prévisualisation sans image.
- Neuf contrôles temporaires inclus dans ce total vérifient les six PNG réels : nombre de zones, conversion des centres de A, géométries physiques complètes et changement effectif des pixels sous surbrillance ; ils vérifient aussi le partage des images des deux répliques, la conservation de leur identité, ainsi que la sélection et l'effacement des mappings dans les options. Le fichier temporaire est supprimé après utilisation. Les tests autonomes du mapper et du catalogue restent dans le projet existant.
- L'avertissement CS0649 préexistant du projet de tests reste inchangé. Aucun test attendu n'est abaissé : le test d'état GameInput vide attend maintenant explicitement les deux sources système à zéro, conformément au nouveau contrat du mapper.

La polarité utilisée est vérifiée sur des états GameInput signés injectés (Y positif vers le haut) ; aucune nouvelle validation d'appareil physique n'est revendiquée. Les centres correspondent à l'historique, mais les dimensions adaptées des zones nécessitent encore un contrôle visuel précis. Le pavé tactile et les commandes supplémentaires propres aux modèles Sony, les animations progressives et les index physiques des répliques restent hors des blocs fournis. Aucun gain de performances ou validation matérielle complète n'est annoncé.

## Associations physiques et profils PNG — points 17.2 à 17.4

Le moteur PNG possède désormais un mapping physique distinct du mapping émulé. `BuildPhysical()` conserve les véritables `ControlId`, `PositionId` et `CommandId` fournis. Le changement de mode reconstruit les géométries ; une reconstruction efface la cible survolée et le curseur. Les quatre thèmes transmettent `BitmapPhysicalBindings` et l'effacent lors de leur destruction. Le rendu et la surbrillance partagés restent inchangés.

Infrastructure enregistre les 20 sources GameInput fournies pour Xbox 360 et Xbox Series : boutons, positions de la croix, quatre axes de sticks et deux gâchettes. Les indices des boutons proviennent des bits de `GameInputGamepadButtons`. Guide et Share restent exclus. Aucune association HID propriétaire ou de réplique USB n'est inventée.

Les quatre profils Xbox 360 noire, Xbox One, Xbox Series et PDP Rematch Core sont ajoutés au catalogue PNG avec des zones vides, conformément au point 17.4. Contrairement à l'hypothèse du document fourni, DualShock 4 et DualSense étaient déjà enregistrés dans `Sony.Profile.Registry.cs` avec des zones. La déclaration supplémentaire provoquait une exception de clé dupliquée à l'initialisation du catalogue. Après confirmation explicite de l'utilisateur, les profils Sony existants et leurs zones sont conservés sans réenregistrement ni remplacement. Le PNG Xbox 360 blanc n'est pas associé à un nouvel identifiant non fourni.

Validation Debug et Release : App et Infrastructure compilent avec zéro erreur et zéro avertissement. Les 43 contrôles ciblés passent dans chaque configuration : 36 contrôles permanents couvrent géométries, conservation des identifiants physiques, mappings du catalogue, projection physique et transmission/nettoyage dans les quatre thèmes ; sept contrôles temporaires vérifient le chargement effectif des six images et l'indépendance des modes dans le visualiseur. Le fichier temporaire est supprimé après utilisation. L'avertissement CS0649 préexistant du projet de tests reste inchangé. Aucun PNG ni module d'émulation n'est modifié et aucun gain de performances n'est annoncé.

Le chantier physique n'est pas clôturé : les quatre nouveaux profils n'ont pas encore leurs coordonnées interactives ; les définitions matérielles et la transmission des associations graphiques depuis les options restent à compléter. Les autres mappings matériels annoncés comme non fournis restent en attente. L'enregistrement des sources GameInput ne constitue donc pas une validation de surbrillance physique de bout en bout pour ces modèles.

## Directions PNG spécialisées — point 17.1

Référence : `a4bde0ce4`. La vérification utilisateur demande de reconnaître les directions des sticks gauche/droit et des boutons C Nintendo 64, jusque-là ignorées par `CreateDirection()`. Les 16 identifiants utilisent désormais les quatre triangles directionnels fournis, sans modifier les images ni leurs coordonnées. Le fichier SDK est renommé `Emulation.Controller.Visual.Control.cs` ; le type et les valeurs de l'énumération restent inchangés.

Validation : App compile en Debug et Release avec zéro erreur et zéro avertissement. Les 18 tests géométriques passent dans chaque configuration. Ils couvrent les 16 directions, chacune pour les formes DirectionalPad et JoystickDirection, les points intérieurs/extérieurs des triangles, la géométrie elliptique et l'exclusion des zones non affectées ou vides. L'avertissement CS0649 préexistant du projet de tests reste inchangé. Aucun benchmark global n'est relancé et aucun gain n'est annoncé.

Le raccordement physique 17.2 reste à fournir, comme indiqué dans le document utilisateur : aucune association par modèle n'est inventée. Les limites directionnelles du bilan historique du lot 16 ci-dessous sont levées pour ces 16 identifiants.

## Raccordement PNG au visualiseur commun — lot 16

Référence avant modification : `88a277d93`. Bloc utilisateur : « 16 — Raccordement des PNG au nouveau moteur graphique ».

Le résolveur commun accepte les SVG et les profils PNG existants. Le visualiseur privilégie le SVG chargé ; à défaut, il réutilise le PNG du catalogue graphique, sans dupliquer les images ni recalculer les profils. Les coordonnées historiques sont des rectangles en pourcentage (origine en haut à gauche, largeur et hauteur), confirmés dans l'ancien visualiseur de `ea3c2b5d7`.

Les zones PNG alimentent les mêmes géométries de sélection et de surbrillance que les SVG, uniquement pour les commandes présentes dans `VisualCommandIds`. L'image conserve ses proportions et les coordonnées suivent son rectangle centré. La prévisualisation statique, les ports, la souris et les quatre thèmes Orbit/Windows31/Windows95/WindowsXP transmettent ce mapping. Les fichiers concernés suivent la nomenclature à points ; les vues de thèmes se nomment désormais `Peripheral.Artwork.View.cs`. Aucun PNG, profil graphique ou module d'émulation n'est supprimé ou modifié.

### Validation

- App : compilation ciblée Debug et Release, zéro erreur et zéro avertissement.
- 53 tests permanents concernés réussissent en Debug et Release : géométries PNG, géométries/animations SVG, sélection sans capture, persistance des affectations, prévisualisation sans image et thèmes. Les assertions de transmission de `BitmapCommands` dans les quatre thèmes ont également été vérifiées dans les deux configurations.
- Un contrôle temporaire supplémentaire réussit en Debug et Release avec le véritable PNG Mega Drive 6 boutons : disponibilité, prévisualisation statique, rendu non vide, transformation des coordonnées, sélection de A, changement des pixels sous surbrillance et libération de l'image du visualiseur. Ce contrôle est supprimé après utilisation ; les tests géométriques autonomes restent dans le projet existant.
- Le projet de tests présente toujours son avertissement préexistant CS0649 sur `MemoryVideoProfileFiles.FailWrite`. Aucun diagnostic n'a été masqué.

Aucun gain de performances n'est annoncé. Ce lot ne modifie pas les chemins d'exécution des machines.

### Limites conservées

Les quatre directions simples sont traitées par les triangles du bloc fourni. Les zones directionnelles spécialisées restent à compléter. Le raccordement des valeurs physiques aux PNG reste également à réaliser. Cette validation ne prétend pas couvrir individuellement tous les profils du catalogue. Les animations vectorielles restent propres aux SVG. Le plan de refonte n'est pas modifié.

