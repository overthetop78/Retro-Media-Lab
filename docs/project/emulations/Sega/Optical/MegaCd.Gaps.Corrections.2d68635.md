# Mega-CD et GAPS — suite de la revue 2d68635

## Plan concret

- [x] 1. Mutualiser les traitements optiques (points 2 et 7)
  - [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.Playback.cs` : localisation LBA, caches de lecture, extraction XA et décodage CDDA/pregap à partir des lectures existantes, sans lecteur de conteneur supplémentaire.
  - [x] Modifier `src/RetroMediaLab.Emulation/Interfaces/IEmulation.Optical.Disc.cs` et `Services/Emulation.Media.Processing.Service.Optical.cs` : exposer ces opérations via le contrat et le service optiques existants.
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/Media.Engine.Disc.cs` : conserver seulement le raccordement Mega-CD et déléguer les traitements génériques au SDK.
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.cs` : libérer les références aux caches de lecture lors de Dispose.
- [x] 2. Corriger Dot RAM MCE (point 3)
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/Mce.Dot.Ram.Write.cs` : opérations partagées, masque de quartet, adresse calculée une fois, selon le code fourni.
- [x] 3. Corriger le reset GAPS (point 4)
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/GAPS/Services/Control/Gaps.Control.Reset.cs` : cohérence du décalage DMA et de la sortie IRQ ; conserver la RAM, documenter la réserve de la ligne PCI entrante.
- [x] 4. Évaluer le calcul DMA CDC (point 5)
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sanyo/LC8951/Services/Dma/Lc8951.Dma.Update.cs` avec le calcul 32 bits proposé ; ne le conserver qu’après gain reproductible sur calcul isolé et DMA complet Debug/Release.
- [x] 5. Séparer le raccordement CDC (point 6)
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sanyo/LC8951/Interfaces/ILc8951.Bus.cs` et les services LC8951 concernés : contrat matériel générique, registres internes et signaux séparés du câblage Sega.
  - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cdc.Binding.cs` et modifier `Scd.cs` : conserver le décodage Sega, destinations DMA, réveils et IRQ côté machine ; adapter les consommateurs concernés.
  - [x] Modifier puis renommer `SegaEmu/Buses/SegaBoard.ChipWiring.cs` en `SegaBoard.Chip.Wiring.cs` : raccorder les lectures hôte au matériel Sega déplacé.
  - [x] Compléter ce document avec les différences LC8951/LC89515 réellement documentées ; ne pas inventer de profil différentiel.
- [x] 6. Validation ciblée et mesures finales
  - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Media/Optical.Disc.Playback.Tests.cs` : données XA et sous-canaux enregistrés, cache et PCM endian/pregap sur sources en mémoire.
  - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Scd.Cdc.Binding.Tests.cs` : contrôler le vrai raccordement Scd, les destinations, les lectures hôte et les identifiants de contexte, sans jeu ni fichier externe.
  - [x] Modifier les tests autonomes existants CDD/MCE/GAPS/CDC et créer uniquement les contrôles optiques manquants dans les tests des composants concernés : XA, audio endian/pregap, caches, toutes les données d’octet/priorités/banques Dot RAM, reset et équivalence des contextes.
  - [x] Créer `artifacts/megacd-gaps-2d68635-check/` pour les sources de référence et les bancs temporaires ; écrire les résultats avant/après Debug/Release dans ce document et `artifacts/megacd-gaps-2d68635-results/`, sans aucun ajout forcé à Git.
  - [x] Supprimer `artifacts/megacd-gaps-2d68635-check/` après conservation des résultats ; conserver les tests de non-régression autonomes utiles.

## Correction nécessaire révélée par le contrôle XA

- [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.Raw.cs` : prendre les 2 336 octets depuis leur début dans les modes Mode2Data2336/Mode2FormMixData2336 ; l’offset utile de huit octets ne doit pas être ajouté à une copie du secteur stocké entier.
- [x] Reprendre le seul contrôle XA concerné puis terminer les validations Release et les mesures prévues.
- [x] Modifier `Optical.Disc.Session.Playback.cs` pour utiliser les descripteurs internes directement et supprimer le double contrôle de validité sur la recherche LBA, puis remesurer uniquement le chemin optique concerné.

## Revue fournie
J'ai vérifié le commit [`2d68635`](https://github.com/overthetop78/Retro-Media-Lab/commit/2d68635c61aa2d70b47abea8fd9f5ae048b8d909?utm_source=chatgpt.com) — **Réorganiser le Mega-CD et fiabiliser les accès GAPS**.

## **1. Architecture**

| Composant     | Nouvel emplacement                    | Validation |
| ------------- | ------------------------------------- | ---------- |
| LC8951        | `Controllers/Sanyo/LC8951`            | Correct    |
| MCE           | `Controllers/Fujitsu/MCE`                | Correct    |
| GAPS          | `Controllers/Sega/GAPS`               | Correct    |
| CDD           | `SegaEmu/Machines/MegaCd/Hardware/CD` | Correct    |
| CdTrack       | SegaEmu                               | Correct    |
| ICdDriveMedia | SegaEmu                               | Correct    |

Les déplacements et les renommages des types sont effectivement réalisés.

**Cependant, je ne considère pas encore le chantier comme terminé.** J'ai retrouvé du traitement de données optiques dans SegaEmu et plusieurs corrections fonctionnelles restent nécessaires.

## **2. MediaEngine — Responsabilités encore mal réparties**

Fichier :

`src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/Media.Engine.Disc.cs`

Ce fichier contient encore :

- La localisation des pistes par LBA.
- Un cache de secteurs bruts.
- Un cache de secteurs audio.
- Un cache de secteurs de données.
- L'extraction des sous-en-têtes XA.
- L'extraction des données utiles.
- La conversion des échantillons CDDA selon leur endianness.
- La gestion des secteurs audio de pregap.

Il ne s'agit pas d'un lecteur de fichiers dupliqué, mais ce sont bien des traitements génériques de médias optiques.

Ils doivent être mutualisés dans MediaEngine, accessibles via les contrats d'Emulation. SegaEmu doit seulement conserver l'adaptation aux besoins du lecteur Mega-CD, sa position de lecture et son fonctionnement matériel.

## **3. MCE — Erreur d'écriture Dot RAM**

Fichier :

`src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/Mce.Dot.Ram.Write.cs`

Dans les méthodes `dot_ram_0_write8()` et `dot_ram_1_write8()`, le quartet haut n'est pas masqué avant son décalage :

```
data = (prev & 15u) | (data << 4);
```

Une donnée supérieure à `0x0F` peut donc fausser l'index de la table de priorité, voire dépasser ses limites.

Il faut également mutualiser les opérations sur les deux banques et calculer l'adresse une seule fois.

### **Nouveau fichier complet**

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class MceGraphics
{
    public void WriteDot0Byte(uint address, uint data)
        => WriteDotByte(0, address, data);

    public void WriteDot1Byte(uint address, uint data)
        => WriteDotByte(1, address, data);

    public void WriteDot0Word(uint address, uint data)
        => WriteDotWord(0, address, data);

    public void WriteDot1Word(uint address, uint data)
        => WriteDotWord(1, address, data);

    private void WriteDotByte(
        int bank,
        uint address,
        uint data)
    {
        int offset =
            (int)(((address >> 1) & 0x1FFFF) ^ 1);

        Span<byte> ram = _bus.WordRam[bank].Span;

        int previous = ram[offset];

        int pixel = (int)(data & 0x0F);

        int value = (address & 1) != 0
            ? (previous & 0xF0) | pixel
            : (previous & 0x0F) | (pixel << 4);

        int priority =
            (scd_regs[1].Word >> 3) & 3;

        int index =
            (priority << 16) |
            (previous << 8) |
            value;

        ram[offset] = gfx.lut_prio[index];
    }

    private void WriteDotWord(
        int bank,
        uint address,
        uint data)
    {
        int offset =
            (int)(((address >> 1) & 0x1FFFF) ^ 1);

        Span<byte> ram = _bus.WordRam[bank].Span;

        int previous = ram[offset];

        int value = (int)(
            (data & 0x0F) |
            ((data >> 4) & 0xF0));

        int priority =
            (scd_regs[1].Word >> 3) & 3;

        int index =
            (priority << 16) |
            (previous << 8) |
            value;

        ram[offset] = gfx.lut_prio[index];
    }
}
```

Tester les quatre modes de priorité, les deux banques et toutes les valeurs possibles d'un octet.

## **4. GAPS — Réinitialisation incomplète**

Fichier :

`Controllers/Sega/GAPS/Services/Control/Gaps.Control.Reset.cs`

La méthode `Reset()` efface les registres, mais conserve `_dmaOffset` et `_interruptPending`.

Le registre DMA et sa valeur interne peuvent donc diverger.

### **Nouveau fichier complet proposé**

```
namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void Reset()
    {
        Array.Clear(Registers);

        "GAPSPCI_BRIDGE_2\0"u8.CopyTo(Registers);

        "SEGA"u8.CopyTo(
            Registers.AsSpan(ManufacturerOffset));

        _dmaOffset = 0;
        _interruptPending = false;

        SetInterrupt();
    }
}
```

Je ne réinitialise pas la RAM DMA, puisque son effacement lors d'un reset matériel reste à confirmer. Il faut également vérifier si le signal PCI entrant doit rester actif lors d'un reset isolé du pont.

## **5. LC8951 — Simplifier le calcul DMA**

Le surcoût mesuré est de 6,82 % en Debug et 3,04 % en Release.

Dans `Lc8951.Dma.Update.cs`, le calcul utilise désormais un entier 64 bits :

```
int dmaBytes = (int)(
    (((long)elapsed + 15) / 16) & ~7L);
```

Une fois `elapsed <= 0` rejeté, le calcul peut être effectué sur 32 bits non signés, sans risque de débordement.

Remplacer par :

```
int dmaBytes = (int)(
    ((unchecked((uint)elapsed) + 15u) >> 4)
    & ~7u);
```

La granularité DMA reste strictement identique.

Mesurer uniquement ce calcul et le transfert DMA complet. Ne conserver l'optimisation que si elle apporte un bénéfice reproductible.

## **6. LC8951 — Découplage matériel encore incomplet**

L'interface `ILc8951Bus` contient toujours :

```
Register16[] Registers { get; }

byte HardwareType { get; }

byte PendingInterrupts { get; set; }

int SubCycles { get; set; }

uint SubStopped { get; set; }

void DmaPcm(uint length);
void DmaProgramRam(uint length);
void DmaWordRam0(uint length);
void DmaWordRam1(uint length);
void DmaWordRam2M(uint length);
```

Cela correspond au câblage du Mega-CD, et non uniquement aux broches du LC8951.

Le LC8951 reste donc indépendant d'Emulation au niveau des dépendances de projets, mais pas encore totalement indépendant du fonctionnement particulier du Mega-CD.

Il faut séparer :

- Les registres internes Sanyo.
- Les signaux d'interruption et DMA.
- Le décodage des destinations DMA, propre au matériel Sega.
- Les profils matériels LC8951 et LC89515.

Ne pas créer une seconde implémentation complète pour le LC89515. Il faut d'abord identifier précisément les différences matérielles documentées.

## **7. MediaEngine — Raccordement à compléter**

J'ai également vérifié les deux fichiers :

```
RetroMediaLab.Emulation/
├── Interfaces/
│   └── IEmulation.Optical.Disc.cs
└── Services/
    └── Emulation.Media.Processing.Service.Optical.cs
```

Les services existants exposent déjà la lecture des secteurs bruts, utiles, stockés et des sous-canaux.

Il faut donc compléter ces services existants pour la lecture CDDA décodée et l'extraction XA, plutôt que créer une nouvelle interface optique concurrente.

La chaîne reste impérativement :

```
SegaEmu
    ├── Chips
    └── Emulation
            └── MediaEngine
```

Aucune dépendance entre Chips et MediaEngine.

## **8. Bilan du commit**

| Élément                           | État                         |
| --------------------------------- | ---------------------------- |
| Déplacements                      | Validés                      |
| Nommage                           | Validé                       |
| DMA Word RAM vectorisé            | Validé à la lecture du code  |
| Accès RAM GAPS                    | Validés à la lecture du code |
| Montage CDD                       | Corrigé                      |
| Dot RAM MCE                       | Correction nécessaire        |
| Reset GAPS                        | Correction nécessaire        |
| LC8951/LC89515                    | À compléter                  |
| Traitements optiques dans SegaEmu | À mutualiser                 |

Les 77 contrôles réussis et les performances sont bien consignés dans le document du commit. Je n'ai pas réexécuté ces tests indépendamment.

**Il reste donc du travail avant de clôturer définitivement le Mega-CD et GAPS.** Il n'est toutefois pas nécessaire de recommencer les optimisations DMA Word RAM, qui sont correctement réalisées.
## Résultats intermédiaires

Calcul DMA 32 bits conservé : transfert complet 21,127 → 18,733 ns/8 octets en Debug (+11,33 %), 5,197 → 4,898 ns en Release (+5,75 %), confirmation Release 5,392 → 4,812 ns (+10,75 %), contexte et octets identiques, aucune allocation. Le calcul isolé est dominé par les appels du banc : première mesure Release 2,382 → 3,027 ns, seconde 2,473 → 2,515 ns. Le JIT produit 29 octets/8 opérations arithmétiques pour le calcul signé 64 bits, 12 octets/4 opérations pour le calcul proposé. La régression isolée initiale ne se reproduit pas à la même amplitude ; le bénéfice du chemin complet se reproduit. Les rapports et le code natif restent locaux dans artifacts.

Dot RAM, données valides : Debug octet 141,479 → 31,897 ns (+77,45 %), mot 117,234 → 23,526 ns (+79,93 %) ; Release octet 7,488 → 6,514 ns (+13,01 %), mot 7,530 → 5,135 ns (+31,80 %). La correction des valeurs >15 est fonctionnelle et sera contrôlée par oracle, sans demander une identité avec le résultat erroné antérieur.

Les opérations optiques synchrones de lecture playback sont exposées dans le contrat existant : elles conservent les Span du contrôleur et évitent une allocation/copie intermédiaire par appel. Elles utilisent les lecteurs asynchrones existants et leur protocole, comme l’ancien adaptateur ; aucun second lecteur de conteneur. Les accès playback à une session sont sérialisés par leur propriétaire, comme auparavant.

## Extension LC89515 demandée

Objectif confirmé : moteur commun LC8951/LC89515, différences documentées, CTRL2, FIFO, interface série et signaux associés ; raccordement SegaEmu, contextes/IRQ/timings et mesures Debug/Release. Aucun comportement non documenté ni coût spécifique au LC89515 sur les chemins rapides LC8951.

- [x] 7. Profils et interfaces documentées
  - [x] Créer `LC8951/Enums/Lc8951.Profile.cs` et `Services/Lc8951.Profile.cs` : choix explicite de la référence matérielle, moteur commun, validation à la construction.
  - [x] Créer `LC8951/Services/Host/Lc8951.Host.Fifo.cs` et `Services/Host/Lc8951.Host.Pins.cs` : commande/statut, CTRL2 et signaux définis par Sanyo, sans comportement de débordement inventé.
  - [x] Créer `LC8951/Services/Serial/Lc8951.Serial.Input.cs` et `Contracts/Lc8951.Serial.State.cs` : acquisition série suivant CSEL/LMSEL/BCKSL, signal de synchronisation et arrêt différé DLAEN, avec voie secteur conservée.
  - [x] Modifier `LC8951/Contracts/Lc8951.State.cs`, les registres et les services de contexte : état de CTRL2, FIFO et acquisition intermédiaire, contexte contrôlé et profils distincts.
  - [x] Modifier `SegaEmu/Boards/SegaBoard.cs`, `MegaCd/Hardware/Scd.cs`, `Scd.Cdc.Binding.cs` et `Scd.Context.cs` : choisir la variante selon le modèle documenté et raccorder les signaux utiles ; préserver les accès rapides et le lecteur sectoriel.
- [x] 8. Validation de l’extension et clôture
  - [x] Compléter `Lc8951.Dma.Tests.cs` et `Scd.Cdc.Binding.Tests.cs` avec profils, FIFO, CTRL2, trames série, IRQ et restauration intermédiaire ; ajouter un fichier autonome ciblé uniquement si la séparation des responsabilités le justifie.
  - [x] Compléter ce document et les résultats locaux avec les preuves matérielles, contrôles et mesures finales Debug/Release ; supprimer les outils temporaires sans les ajouter à Git.
### Précisions des fichiers de l’extension

- [x] Créer `LC8951/Contracts/Lc8951.Host.State.cs`, `Services/State/Lc8951.Context.Extended.cs` et modifier `Lc8951.Constants.cs` : FIFO/broches/CTRL2 et format de contexte versionné validé avant mutation, sans allocation des fonctions inutilisées sur LC8951.
- [x] Modifier puis renommer `SegaEmu/Contracts/SystemConfiguration.cs` en `System.Configuration.cs`, `Factories/BoardFactory.cs` en `Board.Factory.cs`, `Machines/MegaCd/MegaCdMachine.cs` en `MegaCd.Machine.cs` : sélectionner LC89515 sur Mega-CD II selon le manuel Sega, conserver LC8951 sur le premier modèle et ne pas assimiler HardwareType à cette variante.
- [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sanyo/LC8951/Lc8951.Host.Serial.Tests.cs` : tests autonomes du nouveau domaine FIFO/broches/série/contextes sur les deux profils.

- [x] Modifier `Lc8951.Decoder.cs` : éviter une seconde assertion d’IRQ si DECI est déjà active au même cycle, en conservant une nouvelle assertion après expiration de la durée documentée par le raccordement existant ; contrôler les deux cas dans le test série.
- [x] Compléter la sélection de profil à partir des révisions matérielles réellement disponibles, sans déduire une variante Sanyo du seul masque HardwareType.

### Sélection des révisions — demande de vérification finale

- [x] Créer `Common/Machines/Common/Constants/MegaCd.Hardware.Revisions.cs` : références documentées Mega-CD LC8951, Mega-CD II FUNAI LC89515 et Mega-CD II SONY LC89515 ; aucune assimilation du type BIOS à la puce.
- [x] Modifier puis renommer `Common/Machines/Common/Constants/SettingsConstants.cs` → `Settings.Constants.cs`, `Contracts/ConfigurationContracts.cs` → `Configuration.Contracts.cs` et `Functions/SettingsFunctions.cs` → `Settings.Description.Functions.cs` : sélection de la référence matérielle pour SegaEmu, libellé déjà traduit réutilisé et valeurs matérielles invariantes.
- [x] Modifier puis renommer `SegaEmu/Services/ManagedCore.Options.cs` → `Managed.Core.Options.cs` : transmettre le profil résolu ; modifier `MegaCd.Machine.cs` et `Board.Factory.cs` pour conserver ce choix lors de l’assemblage.
- [x] Compléter `Scd.Cdc.Binding.Tests.cs` : contrôler les révisions disponibles et la sélection du composant, ainsi que le rejet de contextes d’un profil différent.
### Diagnostics et localisation — règle permanente demandée

- [x] Modifier `AGENTS.md` : constantes pour textes techniques et identifiants, erreurs génériques mutualisées, noms officiels invariants ; aucun service de traduction dans Chips, localisation existante dans la couche d’affichage seulement.
- [x] Créer `Chips/Common/Diagnostics/Enums/Chip.Error.cs`, `Constants/Chip.Error.Identifiers.cs`, `Contracts/Chip.Error.Exception.cs` et `LC8951/Constants/Lc8951.Diagnostics.cs` : identifiants partagés et paramètres, aucun message d’affichage ni allocation sur le chemin normal.
- [x] Modifier les erreurs LC8951, leurs tests et les nouveaux diagnostics optiques : identifiants et constantes dans les dossiers appropriés, sans ajouter un système de localisation.
- [x] Créer `SegaEmu/Constants/MegaCd.Media.Diagnostics.cs`, compléter `MediaEngine/Constants/Optical.Sector.Constants.cs` et `MegaCd.Hardware.Revisions.cs` : constantes techniques ; réutiliser le message localisé existant pour une option de révision invalide.
- [x] Modifier puis renommer `Common/Machines/Common/Constants/SettingsDescriptionTextConstants.cs` → `Settings.Description.Text.Constants.cs` : clé commune du libellé de révision réutilisée par les sélecteurs existants.

### Dernières vérifications de l’extension

- [x] Compléter `tests/RetroMediaLab.Chips.Tests/Controllers/Sanyo/LC8951/Lc8951.Host.Serial.Tests.cs` : restauration au milieu d’un bloc série et d’une lecture de statut, deux indicateurs C2 et nouvelle IRQ après expiration.
- [x] Modifier `Common/Machines/Common/Functions/Settings.Description.Functions.cs` : présenter la révision du lecteur également lorsqu’une extension Mega-CD est activée sur Mega Drive.
- [x] Modifier `artifacts/megacd-gaps-2d68635-check/Bench/Chip.Bench.cs` : comparer le préfixe de contexte historique et mesurer séparément les profils, les interfaces actives et inactives, sans relancer Word RAM ni les autres composants inchangés.
- [x] Compléter ce document avec les validations Debug/Release, les références matérielles, les résultats finaux et les limites ; supprimer le banc temporaire après conservation des résultats.

### Complément demandé — constantes et traductions effectives

- [x] Compléter les fichiers `Constants` du lot LC8951/LC89515 et remplacer dans les services modifiés les textes techniques et nombres fixes identifiables par leurs constantes nommées ; conserver les valeurs et les opérations.
- [x] Modifier le traitement existant des erreurs dans la couche supérieure pour convertir les identifiants génériques de Chips en messages localisés avec leurs paramètres ; compléter les ressources de localisation existantes dans toutes les langues avec Argos, sans traduire les noms matériels ni les protocoles.
- [x] Compléter ce document avec les clés effectivement raccordées, les langues et les contrôles ciblés ; vérifier le diff et l’absence de traduction dans Chips.

Ordre rectifié à la demande : terminer ce complément avant toute nouvelle exécution de tests.

- [x] Créer `LC8951/Constants/Lc8951.Hardware.Constants.cs` et `Lc8951.Context.Constants.cs` ; modifier les services et contrats LC8951 concernés pour nommer les capacités, registres, masques, formats et offsets fixes.
- [x] Compléter `SegaEmu/Constants/MegaCd.Cdc.Constants.cs` et `MediaEngine/Constants/Optical.Sector.Constants.cs` ; remplacer les valeurs matérielles fixes du nouveau raccordement et du playback par ces constantes.
- [x] Renommer `App/Constants/Localization/ErrorDescriptionResourceKeys.cs` en `Error.Description.Resource.Keys.cs` et `App/Functions/Localization/ExceptionDescriptionFunctions.cs` en `Exception.Description.Functions.cs` ; y raccorder les neuf identifiants génériques de `ChipError` et leurs paramètres avec `LocExtension`.
- [x] Compléter uniquement les dix clés correspondantes dans `App/Resources/00-Base/Errors.resx`, `en-US/Errors.resx` et les 28 cultures existantes via les fonctions Argos du script existant ; conserver noms de puces et valeurs hors des traductions.
- [x] Supprimer tout script temporaire de préparation après génération ; consigner les vérifications et reprendre ensuite les validations finales prévues.

- [x] Renommer `tests/RetroMediaLab.Tests/Interface/Localization/LocalizationTests.cs` en `Localization.Tests.cs` et y ajouter un contrôle utilisant le vrai formateur de l’application : neuf erreurs génériques, paramètres et nom matériel préservés dans toutes les cultures, avec restitution des cultures en `finally`.

- [x] Modifier `LC8951/Services/Lc8951.cs` : vérifier l’inlining du coordinateur `UpdateDecoder`, désormais plus long à cause de DLAEN ; supprimer le coût d’appel supplémentaire si les mesures ciblées confirment sa cause, sans changer le décodage.
- [x] Modifier `LC8951/Services/Serial/Lc8951.Serial.Input.cs` : vérifier l’inlining du choix entre secteur reçu et bus sectoriel, responsable possible du surcoût du décodage actif ; conserver seulement le changement mesuré favorable et documenter le résultat.
- [x] Modifier `LC8951/Services/Lc8951.cs`, `Interfaces/ILc8951.Bus.cs` et `Services/Decoder/Lc8951.Decoder.cs` : relever à l’initialisation le délai de décodeur fixe fourni par l’assemblage, pour ne pas rappeler sa propriété d’interface à chaque secteur ; conserver les mêmes échéances.
- [x] Modifier `LC8951/Services/Serial/Lc8951.Serial.Input.cs` : séparer la copie d’un bloc série reçu du sélecteur sectoriel fréquent ; conserver le sélecteur court et inliné et éviter d’intégrer les copies série dans chaque branche du décodeur, conformément au désassemblage JIT.
- [x] Créer `LC8951/Services/Decoder/Lc8951.Decoder.Source.cs` et modifier `Lc8951.Decoder.cs`, `Lc8951.cs`, `Lc8951.Serial.Input.cs` : spécialiser le même algorithme sur une source secteur ou série de type valeur, afin que le JIT retire entièrement le test de source série du chemin sectoriel ; comparer les deux builds et contrôler les trames/contextes avant conservation.
- [x] Créer uniquement dans `artifacts/megacd-gaps-2d68635-check/Bench/BeforeExtended/` une copie de référence du moteur complété avec l’ancien choix de source, puis modifier le banc temporaire pour comparer la spécialisation à fonctionnalités identiques ; conserver les résultats et supprimer cette copie avec le banc.

## Bilan final du lot

### Fonctions et raccordements

Les opérations optiques communes (LBA, caches, XA, CDDA/endian/pregap et sous-canaux) sont dans la session MediaEngine existante. Le SDK relaie ces opérations ; SegaEmu ne contient plus leur seconde implémentation. Le correctif Mode 2/2336 conserve les 2 336 octets stockés à partir de leur début et ne décale pas une seconde fois les données. Les secteurs enregistrés conservent leurs sous-en-têtes et EDC/ECC.

La Dot RAM masque les données d’octet à quatre bits et partage le traitement des deux banques. Le reset GAPS efface décalage DMA et demande IRQ interne, actualise la sortie et conserve la RAM.

Le moteur CDC commun possède deux profils explicites. Les registres Sega, les destinations DMA, les réveils CPU et le câblage IRQ appartiennent maintenant à Scd ; Chips dépend uniquement du contrat de bus matériel. Le délai fixe de décodeur est fourni à la construction par l’assemblage. Le masque d’adressage particulier du BIOS Sega reste distinct du choix de la puce.

Le FIFO de commande contient huit octets ; l’octet arrivant alors qu’il est plein est ignoré selon le manuel. Le statut LC8951 est un registre d’un octet ; LC89515 dispose de douze octets. CTRL2 commande STENCTL/STENTRG, DLAEN et BCKSL. Les broches DEN/HWR/HRD et les niveaux INT/DTEN/STEN/EOP sont exposés. Le dernier octet et les phases descendante/montante de lecture sont distingués. Les trois formats CSEL/LMSEL, C2, la synchronisation, le descrambling et l’arrêt différé sont raccordés au même décodeur. L’entrée par secteurs reste disponible et n’impose aucune simulation bit par bit à SegaEmu.

Les révisions sélectionnables documentées sont Mega-CD/Sega CD original (LC8951), Mega-CD II/Sega CD II FUNAI et SONY (LC89515). La sélection est exposée dans les réglages natifs, y compris pour l’extension activée sur Mega Drive. Les variantes combinées non identifiées dans les sources ne sont pas assimilées arbitrairement à l’un des fabricants.

Le contexte CDC passe de 18 769 à 21 559 octets : préfixe historique conservé, extension signée CDC2/version 1 avec profil, FIFO, broches et acquisition série intermédiaire. Les états antérieurs sans extension et les états d’un autre profil sont refusés avant mutation. Scd vérifie son contexte CDC avant de restaurer les registres de la machine. Les numéros des destinations DMA restent identiques. Les fonctions inutilisées ne créent pas leurs buffers ; les transferts ordinaires, après initialisation des interfaces utilisées, n’allouent pas.

### Constantes et traductions

Les capacités, adresses, masques, bits de registre, dimensions de secteur, offsets de contexte, signatures et textes techniques ajoutés au lot sont nommés dans les dossiers Constants. Les constantes MCE et les dimensions audio/optiques ont également été utilisées dans les chemins modifiés. Les nombres de contrôle de boucle, incréments et valeurs zéro restent des opérations arithmétiques ordinaires.

Chips expose neuf identifiants génériques partagés et les paramètres : InvalidConfiguration, InvalidRegister, InvalidDmaAddress, FifoOverflow, InvalidContext, BufferTooSmall, OperationInProgress, UnsupportedFormat, CrcMismatch. Aucune traduction ni construction de chaîne n’intervient dans le DMA, les FIFO, la série ou le décodeur. Les exceptions ne sont construites que sur erreur.

Le formateur existant ExceptionDescriptionFunctions de l’application reconnaît ChipException et utilise LocExtension. Dix clés `Error.Description.Chip.*` ont été ajoutées dans le catalogue Errors existant (neuf messages et un format de paramètres), en base, anglais et dans les 28 autres cultures. Argos a généré les traductions ; la terminologie française a été revue. Les noms de puces, protocoles et paramètres techniques restent hors traduction. Les autres diagnostics ArgumentException/InvalidDataException/NotSupportedException continuent à utiliser les descriptions localisées déjà présentes. Aucun second service de localisation n’a été créé.

### Contrôles effectués

| Domaine | Contrôle réel | Debug | Release |
|---|---|---:|---:|
| CDC hôte/série | 7 contrôles : commandes/statuts, CTRL2, lectures FIFO intermédiaires, C2, trois formats et inversion BCK, reprise d’un mot et d’un bloc, descrambling, DLAEN, IRQ et décodeur désactivé | 7/7 | 7/7 |
| CDC DMA | Fin de transfert, taille, ordre et interruptions existants | 2/2 | 2/2 |
| Raccordement Scd | Sept routes/contextes, prélecture et flags hôte, trois références matérielles et rejet interprofil | 3/3 | 3/3 |
| Optique | Quatre contrôles autonomes : XA2352/2336, Form1/Form2, EDC/ECC stockés, caches, sous-canaux, PCM/endian/pregap et fermeture | 4/4 | 4/4 |
| Dot RAM | Oracle indépendant : deux banques, quatre priorités, tous les octets et parités ; mots | acquis | acquis |
| GAPS reset | Décalage/IRQ effacés, RAM conservée | acquis | acquis |
| Localisation | Un contrôle du vrai formateur : neuf erreurs dans les 29 cultures, identifiants matériels et paramètres conservés | réussi | sans nouvelle exécution |

Le contrôle XA a initialement révélé la copie décalée de 8 octets du secteur 2336 : le lecteur brut a été corrigé, sans changer l’attendu du test. Le contrôle série a révélé une seconde assertion d’IRQ alors que DECI était encore active au même cycle : le calcul conserve maintenant l’état actif et réarme après expiration. L’oracle n’a pas été modifié pour masquer ces défauts.

Les compilations ciblées Chips, SDK/MediaEngine et SegaEmu réussissent en Debug et Release ; l’application avec les ressources et le formateur réussit en Debug. Les avertissements préexistants hors lot n’ont pas été transformés en chantiers. Les contrôles CDD et Word RAM inchangés déjà acquis n’ont pas été relancés. Aucun benchmark de jeu/FPS supplémentaire ni profilage AMD n’était nécessaire pour ces corrections locales.

### Protocole des mesures

Même processus et données, chauffe du JIT, tiering désactivé, cinq paires A/B alternées, médiane et min/max conservés. DMA : transfert complet de 2 048 octets, exprimé par groupe de huit octets, avec réarmement par contexte amorti ; octets et préfixe de contexte historique comparés. Optique : même session SDK/MediaEngine et sources en mémoire des deux côtés, données XA et PCM non nul vérifiés avant mesure. Ces mesures n’incluent pas les accès disque physiques.

Les fonctionnalités FIFO/série nouvellement ajoutées n’ont pas d’ancien moteur équivalent : leurs colonnes sont des coûts LC8951/LC89515, pas des gains historiques inventés. Le profil LC89515 n’existait pas auparavant ; les comparaisons au moteur historique utilisent son chemin commun, pas une ancienne implémentation complète de ce profil.

### Résultats avant/après du lot

| Chemin | Debug avant → après | Gain | Release avant → après | Gain |
|---|---:|---:|---:|---:|
| DMA LC8951, ns/8 octets | 20,007 → 17,323 | +13,41 % | 5,133 → 4,594 | +10,51 % |
| DMA profil LC89515 vs ancien chemin commun, ns/8 octets | 20,379 → 16,906 | +17,04 % | 5,146 → 4,635 | +9,93 % |
| Dot RAM octet, ns | 122,198 → 26,892 | +77,99 % | 6,967 → 6,500 | +6,70 % |
| Dot RAM mot, ns | 120,408 → 23,949 | +80,11 % | 6,815 → 5,109 | +25,03 % |
| XA en cache, ns/secteur | 137,276 → 129,280 | +5,82 % | 39,041 → 33,121 | +15,16 % |
| CDDA en cache, ns/128 trames stéréo | 4901,060 → 4891,236 | +0,20 % | 201,480 → 188,692 | +6,35 % |

Zéro octet alloué par opération dans ces mesures. Le CDDA Debug est considéré neutre. Le premier essai XA régressait de 39,46 % ; l’accès direct aux descripteurs internes, au lieu du wrapper public répété, a supprimé ce surcoût. Les valeurs intermédiaires antérieures restent ci-dessus pour traçabilité.

### Séparation du chemin série occasionnel

Le décodeur désactivé est filtré avant son appel. Le traitement DLAEN ne demande aucune interface lorsque désactivé. L’essai AggressiveInlining seul sur UpdateDecoder n’apportait pas de résultat suffisant et a été retiré. Le premier sélecteur série/secteur inlinait les copies série dans le décodeur : 2 331 octets natifs contre 1 743 dans l’ancien moteur. La simple extraction NoInlining ramenait la taille à 1 769 octets mais ne suffisait pas à démontrer un gain.

La version conservée spécialise le même algorithme avec deux sources de type valeur. Le chemin BusSectorSource est compilé sans test de SerialState, sans traitement série, sans boxing ni appel à un sélecteur indirect. Le traitement série utilise SerialSectorSource et ReadSerialSector dédié NoInlining. Le code natif du décodeur sectoriel tombe à 1 648 octets ; seules les lectures matérielles du bus et la notification IRQ autorisée y subsistent. Ni résolution de traduction, ni string.Format/StringBuilder, ni construction de chaîne. Aucun dynarec de contrôleur n’a été ajouté : il s’agit seulement du JIT .NET.

Comparaison isolée ci-dessous : moteur déjà complété avec choix de source à l’exécution → même moteur avec source spécialisée. Toutes les fonctions et le contexte complet sont identiques ; le banc vérifie l’identité binaire après les passages. Cela distingue l’intérêt de cette optimisation du coût de l’ensemble des nouvelles fonctions.

#### Debug — optimisation isolée

| Chemin | Avant médiane [min ; max], ns | Après médiane [min ; max], ns | Gain |
|---|---:|---:|---:|
| Lc8951 inactive decoder specialization | 5,119 [5,075 ; 5,556] | 5,109 [5,038 ; 5,179] | +0.21 % |
| Lc8951 active decoder specialization / sector | 452,103 [448,666 ; 464,764] | 461,676 [458,658 ; 473,747] | -2.12 % |
| Lc89515 inactive decoder specialization | 5,004 [4,947 ; 6,128] | 5,186 [5,064 ; 6,166] | -3.64 % |
| Lc89515 active decoder specialization / sector | 462,694 [454,692 ; 467,592] | 463,948 [460,834 ; 490,564] | -0.27 % |

#### Release — optimisation isolée

| Chemin | Avant médiane [min ; max], ns | Après médiane [min ; max], ns | Gain |
|---|---:|---:|---:|
| Lc8951 inactive decoder specialization | 3,607 [2,861 ; 4,346] | 2,901 [2,402 ; 3,725] | +19.57 % |
| Lc8951 active decoder specialization / sector | 35,982 [35,016 ; 45,916] | 32,749 [32,353 ; 33,871] | +8.98 % |
| Lc89515 inactive decoder specialization | 2,221 [2,207 ; 2,439] | 2,676 [2,402 ; 3,101] | -20.50 % |
| Lc89515 active decoder specialization / sector | 35,134 [34,838 ; 36,036] | 33,340 [32,866 ; 33,597] | +5.11 % |

Le gain de la spécialisation sur le secteur actif est démontré en Release (+8,98 % et +5,11 %). Le Debug est proche de l’équivalence (−2,12 % et −0,27 % dans ce passage), avec dispersion ; aucun gain Debug spécifique n’est revendiqué. Le chemin inactif reste de l’ordre de 5 ns en Debug et 2–3 ns en Release, sans allocation ni appel aux fonctionnalités série. Le surcoût relatif apparent du profil LC89515 inactif dans le dernier passage Release correspond à 0,455 ns ; il est conservé explicitement dans le tableau, sans l’attribuer à un traitement série inexistant dans le code natif.

Par rapport au moteur historique entier, le dernier banc de décodeur actif mesure : LC8951 Debug 507,635 → 427,965 ns (+15,69 %), Release 33,372 → 33,387 ns (−0,04 %, neutre) ; profil LC89515 Debug 503,484 → 468,039 ns (+7,04 %), Release 29,813 → 34,550 ns (−15,89 %). Ce dernier écart est une réserve de performance sur la comparaison globale au moteur historique ; il n’est pas présenté comme un gain ni comme la preuve d’une régression due à la seule spécialisation. Aucun autre composant n’a été modifié pour le compenser.

### Coût des nouvelles interfaces après initialisation

| Opération | Debug LC8951 / LC89515, ns | Release LC8951 / LC89515, ns |
|---|---:|---:|
| Commande écrite puis lue | 60,834 / 60,450 | 11,245 / 11,158 |
| Statut écrit puis lu | 80,085 / 79,842 | 18,771 / 20,046 |
| Statut par octet : registre simple / FIFO de 12 déclenché par CTRL2 | 77,512 / 84,243 | 15,192 / 17,914 |
| Mot série 16 bits : horloge standard / BCKSL activé | 688,995 / 902,377 | 155,199 / 166,898 |

Zéro allocation mesurée dans chaque cas. Les buffers sont alloués une fois lors de la première utilisation effective. Ces coûts ne sont pas exécutés lorsque l’hôte utilise seulement le chemin sectoriel.

### Sources et réserves matérielles

- [Manuel Sanyo LC8950/LC8951](https://ftpmirror.your.org/pub/misc/bitsavers/pdf/sony/cdrom/CDU535-88_SLCD/LC8950_LC8951_Design_Manual.pdf) : formats CSEL/LMSEL et C2, §11.3 pour DTEN/STEN/IFSTAT, §12.1 pour commande et FIFO plein, §12.2 pour SBOUT et lecture HRD.
- [Fiche Sanyo LC89515 EN4272C](https://dtsheet.com/doc/309863/sanyo-lc89515k) : FIFO de statut 12 octets, CTRL2 (STENCTL/STENTRG, DLAEN, BCKSL), compatibilité des interfaces.
- [Supplément Sega Mega-CD II](https://gendev.spritesmind.net/files/md/tech/Mega%20CD%202%20Additional%20Infromation%20A4.pdf) : première génération LC8951 et variantes FUNAI/SONY de seconde génération LC89515.
- [ECMA-130, annexe B](https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf) : descrambler x^15+x+1, graine 1, après le sync, bits faibles d’abord.
- [Raccordement GAPS Flycast](https://raw.githubusercontent.com/flyinghead/flycast/master/core/hw/bba/bba.cpp) : référence logicielle uniquement ; le reset RTL complet ne prouve pas le niveau PCI après un reset isolé du pont. La réserve est conservée.

L’API de statut refuse les écritures sans place disponible ; aucun flag ni politique d’écrasement LC89515 non documentés n’a été inventé. La couche série fournit les erreurs C2 et les flags d’en-tête ; le lot ne prétend pas ajouter un nouveau moteur complet de correction ECC au décodeur historique. La liste de révisions couvre les références documentées, pas toutes les cartes combinées ou révisions PCB possibles. Les traductions non françaises ont été produites par Argos et validées pour leurs clés/paramètres, sans prétendre à une revue linguistique humaine des 28 langues.

Les rapports JSON, journaux utiles et désassemblages restent locaux et ignorés sous `artifacts/megacd-gaps-2d68635-results/`. Les tableaux et décisions ci-dessus sont autonomes dans la documentation versionnée ; les tests permanents n’utilisent ni ces fichiers ni un jeu, une application ou une DLL externe. Aucun ajout forcé à Git, aucune campagne générale, aucun commit créé.

Le projet WPF temporaire homonyme préexistait à ce lot et est suivi par Git : il reste conservé à l’identique. Aucune suppression de ce fichier n’est retenue.

Clôture : le banc temporaire, ses snapshots et ses binaires ont été supprimés ; rapports utiles conservés localement. Diff sans erreur d’espace. L’indépendance de Chips et l’absence de traduction dans ses chemins concernés ont été contrôlées ; aucun fichier artifacts suivi par Git.
