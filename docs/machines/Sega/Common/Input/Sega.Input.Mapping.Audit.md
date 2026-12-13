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

