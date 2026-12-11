# SN76489A — exécution de l’audit utilisateur du 4 décembre 2026

Périmètre exclusif : implémentation TI sous SN764xx, raccordements nécessaires au renommage et tests correspondants. Aucun autre PSG, CPU ou composant d’horloge commun modifié. Aucun agent local.

## Ordre impératif et suivi

- [x] 1. Mesurer la référence avant toute modification de production.
  - [x] Créer ce document avec l’audit utilisateur intégral et la liste ordonnée.
  - [x] Ajouter au banc existant ou, si nécessaire, au projet de tests existant un contrôle temporaire de coût de cette seule puce et de la machine BBC complète sur Crazee Rider ou Elite ; consigner ici protocole, médias, réglages, FPS et contrôles audio/état. Préserver la référence initiale pour les comparaisons ; aucun renommage avant cette mesure.
- [x] 2. Renommer exclusivement cette implémentation et ses consommateurs.
  - [x] Déplacer SN764xx/SN76489 vers SN764xx/SN76489A ; renommer Sn76489, ISn76489, Sn76489Constants, Sn76489State et les fichiers/tests correspondants ; adapter uniquement les références exactes à ce namespace dans AcornEmu, ses contrats et ses tests.
- [x] 3. Découper sans changement algorithmique.
  - [x] Modifier Services/Sn76489A.cs pour conserver champs, construction et initialisation ; créer Registers, Timing, Tone, Noise et Audio avec les méthodes déplacées ; conserver Pins, ClockSource et State dans leurs responsabilités actuelles. Aucun nouvel objet alloué pendant l’émulation.
- [x] 4. Vérifier les points matériels avant correction.
  - [x] Inscrire ici les références TI et mesures physiques vérifiées pour période zéro, bruit lié au ton 3, CE/WE/READY, écriture maintenue et initialisation ; distinguer faits établis et cas sans preuve. Ne pas modifier le modèle sur la seule foi d’un autre émulateur.
- [x] 5. Corriger uniquement les défauts démontrés.
  - [x] Modifier Pins/Registers/Timing/State et le contrat de contexte : distinguer attente de WE après CE et transfert de 32 clocks ; sérialiser cette attente. Modifier le test de bus erroné conformément au rapport TI page 7, sans changer les autres attentes.
  - [x] Modifier State pour refuser une amplitude absente des seize niveaux et une période de bruit incohérente ; conserver les compteurs en cours. Ajouter les cas invalides autonomes dans StateTests.cs.
  - [x] Modifier ClockSource pour arrêter l’ancienne source lorsqu’un callback Reset la détache ; ajouter sa reproduction dans ClockSourceTests.cs. Conserver les réactions de bus autorisées aux callbacks.
  - [x] Modifier le commentaire Reset dans Services/Sn76489A.cs pour présenter l’état initial comme convention déterministe, sans changer ses valeurs.
  - [x] Modifier les seuls fichiers concernés par les conclusions du point 4 ; rendre explicite la convention déterministe d’initialisation dans Sn76489A.cs. Valider les niveaux d’atténuation et la cohérence du contexte dans State, et vérifier le raccordement de l’horloge propriétaire sans changer RationalClockInput.
- [x] 6. Valider les corrections matérielles.
  - [x] Compléter uniquement les tests SN76489A manquants (phase, broches, état et réentrance) ; inscrire ici les résultats ciblés et l’intégration audio BBC, sans campagne générale RML.
- [x] 7. Profiler la référence matériellement corrigée.
  - [x] Consigner le coût des voies Tick/AdvanceClocks/horloge rationnelle, des notifications et du mixage dans le contrôle temporaire ; conserver les transitions datées, le PCM et l’état comme références.
- [x] 8. Appliquer et mesurer les candidats dans l’ordre 7.1 à 7.7 de l’audit.
  - [x] Modifier Timing/ClockSource pour le regroupement des fronts stables ; mesurer avant de conserver ou de retirer.
  - [x] Modifier Tone/Registers/State pour le cache dérivé des périodes ; mesurer séparément.
  - [x] Modifier Constants pour la table d’atténuation statique seulement après comparaison exacte des 16 valeurs ; mesurer séparément.
  - [x] Modifier Tone pour le déroulement des trois canaux ; mesurer séparément en Debug et Release.
  - [x] Modifier Audio et les appelants pour le recalcul conditionnel ; mesurer séparément.
  - [x] Inscrire ici si le profil justifie les sauts de canaux silencieux/LFSR ; ne les implémenter que dans ce cas. Consigner le coût rationnel après 7.1 sans toucher l’infrastructure commune.
- [x] 9. Retirer les candidats sans bénéfice reproductible.
  - [x] Rétablir uniquement les fragments expérimentaux concernés, conserver les corrections matérielles et inscrire ici la décision par candidat.
- [x] 10. Validation finale et clôture.
  - [x] Exécuter uniquement les tests SN76489A/BBC audio concernés ; construire Debug avec les modules via le script standard et vérifier exe/24 modules. Consigner résultats et limites.
  - [x] Supprimer les seules sources de contrôle temporaires ajoutées, leurs références et artefacts temporaires ; reconstruire les DLL de tests concernées sans relancer leurs suites. Conserver les résultats utiles ici.

Les actions concrètes de correction seront précisées dans ce suivi avant exécution à partir du code et des preuves matérielles, sans réécrire l’audit original ci-dessous.

## Audit utilisateur original

### Protocole initial retenu avant renommage

Référence de production : commit `281004de8`. Ajouter uniquement `tests/RetroMediaLab.LocalEmulationTests/Sn76489AAuditTemporaryTests.cs` : coût concret AdvanceClocks (4 millions de clocks, chauffe puis cinq passages, silence/ton/bruit/mélange) ; BBC B 32 Kio standard avec MOS 1.2, BASIC II, DFS 0.9h et caractères déjà présents dans le dossier firmware utilisateur. Disquette Crazee Rider originale SSD ouverte en lecture seule par le service média existant. Shift-Break au démarrage puis relâchement ; capture réelle et contrôle du PSG actif avant de qualifier la scène. Mesure machine : 20 images de chauffe puis 100 images, cinq fenêtres de 20, vidéo et drainage PCM actifs, sans interface ni limiteur. Relevés des transitions PSG datées, PCM, cycles, vidéo et état complet. Aucun réglage utilisateur modifié.

Conserver la scène et la capture de référence sous `artifacts/TestsChips/Sn76489A/BbcMicroModelB/CrazeeRider/{states,images}` pour éviter les démarrages répétés pendant cet audit. Le test et ses copies de référence de code éventuelles sont temporaires et seront supprimés après utilisation ; la scène de référence sert aux comparaisons prescrites. Le propriétaire de la carte, l’image disque et les callbacks seront libérés/détachés dans finally. Aucun projet ou banc parallèle créé.

Premier état préparé : écran de sélection standard/enhanced de Crazee Rider, avec PCM nul et aucune transition PSG durant la fenêtre. Le contrôle a correctement rejeté cette scène comme référence audio ; ses FPS ne sont pas un résultat de jeu sonore. Le snapshot `initial.state` est conservé comme point de reprise de chargement, pas comme référence validée. Modifier le seul contrôle temporaire pour charger ce snapshot, maintenir la touche 1 cinq images, avancer 200 images et n’enregistrer `sound-scene.state` que si le contrôle confirme une activité PSG et du PCM non nul. Aucune source de production modifiée.

La seconde capture confirme le chargement de la version standard puis l’invite réelle « PRESS SPACE TO PLAY ». Modifier le même contrôle pour attendre 400 images après le choix, appuyer sur Espace dix images, relâcher puis avancer 80 images avant la chauffe. Les passages silencieux restent exclus des références de performances sonores ; conserver les assertions d’activité, sans modifier la puce pour les faire réussir.
La troisième capture confirme une course au départ, à vitesse nulle : aucune activité PSG, donc toujours aucune référence sonore validée. Modifier le contrôle temporaire pour attendre le départ puis maintenir le contact accélérateur `Quote` (matrice BBC 0x48, touche :/*). La [notice originale transcrite](https://www.acornelectron.co.uk/info/electron/superior_acornsoft/Crazee-Rider.html) indique * pour accélérer et impose d’attendre le feu vert. Conserver cette entrée pendant la mesure et dans l’état sauvegardé ; ne pas changer la puce pour produire artificiellement du son.

# **Audit complet — Texas Instruments SN76489A**

**Projet :** RetroMediaLab C#\
**Branche :** `osd-support`\
**Périmètre :** `Chips/Audio/TexasInstruments/SN764xx/SN76489`

Objectifs : fidélité matérielle, organisation du code, suppression des éventuelles incohérences, optimisation des performances et validation.

Les références prioritaires sont les documents Texas Instruments et les analyses du véritable matériel, pas MAME.

## **1. Identification et nomenclature**

L'implémentation actuelle représente spécifiquement le **SN76489A**, commercialisé notamment sous la référence SN76489AN.

Le suffixe N identifiant le boîtier physique, il est préférable de nommer l'implémentation `SN76489A`.

| Élément    | Modification                             |
| ---------- | ---------------------------------------- |
| Dossier    | `SN76489` → `SN76489A`                   |
| Classe     | `Sn76489` → `Sn76489A`                   |
| Interface  | `ISn76489` → `ISn76489A`                 |
| Constantes | `Sn76489Constants` → `Sn76489AConstants` |
| État       | `Sn76489State` → `Sn76489AState`         |
| Namespaces | Adapter                                  |
| Tests      | Adapter                                  |

### **Variantes de la famille**

| Variante | Particularité                         |
| -------- | ------------------------------------- |
| SN76489  | Première version                      |
| SN76489A | Révision du circuit                   |
| SN76494  | Division d'horloge différente         |
| SN76496  | Autre variante de la famille          |
| SN94624  | Variante à fréquence d'entrée réduite |
| Sega PSG | Dérivé matériel intégré               |

Il ne faut pas créer immédiatement toutes ces variantes, mais conserver une architecture permettant de les ajouter ultérieurement.

Les mesures matérielles disponibles distinguent notamment les générateurs de bruit TI utilisés dans le BBC Micro, la ColecoVision et la SG-1000 des versions intégrées dans les consoles Sega.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.smspower.org\&sz=32)

SMS Power!+1



## **2. Organisation des fichiers**

L'implémentation actuelle comprend sept fichiers. Le fichier principal `Sn76489.cs` concentre encore trop de responsabilités.

Organisation proposée :

&#x20;**TexasInstruments/SN764xx/SN76489A/**

Constants/

Sn76489AConstants.cs

Contracts/

Sn76489AState.cs

Interfaces/

ISn76489A.cs

Services/

Sn76489A.cs

Sn76489A.Registers.cs

Sn76489A.Timing.cs

Sn76489A.Tone.cs

Sn76489A.Noise.cs

Sn76489A.Audio.cs

Sn76489A.Pins.cs

Sn76489A.ClockSource.cs

Sn76489A.State.cs

En vert : nouveaux fichiers issus du découpage.

| Fichier          | Responsabilité                             |
| ---------------- | ------------------------------------------ |
| `Sn76489A.cs`    | Construction, initialisation, état interne |
| `Registers.cs`   | Décodage des commandes, latch, écriture    |
| `Timing.cs`      | Diviseur, progression temporelle           |
| `Tone.cs`        | Trois générateurs de tonalité              |
| `Noise.cs`       | LFSR et générateur de bruit                |
| `Audio.cs`       | Atténuation, sommation, sortie             |
| `Pins.cs`        | CE, WE, READY, bus                         |
| `ClockSource.cs` | Horloge rationnelle externe                |
| `State.cs`       | Sauvegarde et restauration                 |

Le découpage ne doit introduire aucun changement de comportement ni d'allocation supplémentaire durant l'émulation.

## **3. Implémentations concurrentes dans RML**

Le dépôt contient actuellement trois implémentations apparentées :

| Implémentation                        | Utilisation                                |
| ------------------------------------- | ------------------------------------------ |
| `SN764xx/SN76489/Services/Sn76489.cs` | AcornEmu                                   |
| `SN76489/Instruction/Sn76489.cs`      | PSG Sega, variantes Discrete et Integrated |
| `GenesisPlusGXCS/Sound/Psg.cs`        | PSG interne à GenesisPlusGXCS              |

La deuxième implémentation mélange notamment génération sonore, rééchantillonnage, panoramique stéréo et réglages audio.

À terme, il faudra distinguer les véritables modèles matériels et éviter de dupliquer leur émulation.

**Mais ne pas modifier ces deux autres implémentations pendant ce chantier.** Seuls les raccordements nécessaires au renommage du SN76489A sont autorisés.

## **4. Audit de la fidélité matérielle**

### **4.1. Constantes matérielles**

Comparaison avec la documentation Texas Instruments et les analyses matérielles disponibles.

| Caractéristique             | Code actuel                              | Verdict                                                 |
| --------------------------- | ---------------------------------------- | ------------------------------------------------------- |
| Canaux de tonalité          | 3                                        | Correct                                                 |
| Canaux de bruit             | 1                                        | Correct                                                 |
| Registres                   | 8                                        | Correct                                                 |
| Période des tonalités       | 10 bits                                  | Correct                                                 |
| Atténuation                 | 4 bits, 2 dB par niveau                  | Correct                                                 |
| Diviseur d'entrée           | 16                                       | Correct                                                 |
| Fréquence maximale nominale | 4 MHz                                    | Conforme au matériel                                    |
| Période zéro                | 1024                                     | À confirmer sur matériel                                |
| Transfert de données        | 32 clocks                                | Conforme dans son principe                              |
| CE → READY typique          | 90 ns                                    | Correct                                                 |
| CE → READY maximal          | 150 ns                                   | Correct                                                 |
| Générateur de bruit         | 15 étages + 2 étages de sortie modélisés | Compatible avec les séquences connues, phase à vérifier |
| Sortie                      | Mono                                     | Correct                                                 |

[image](https://www.google.com/s2/favicons?domain=https://www.jelora.fr\&sz=32)

jelora.fr+3

### **4.2. Génération des tonalités**

Le code actuel décrémente les compteurs à chaque front d'horloge divisée et inverse leur niveau lorsqu'ils expirent.

La fréquence résultante est :

\\[ f=\frac{f\_{\text{clock}}}{32N} \\]

Pour une horloge BBC Micro de 4 MHz :

| Période N                | Fréquence  |
| ------------------------ | ---------- |
| 1                        | 125 000 Hz |
| 10                       | 12 500 Hz  |
| 100                      | 1 250 Hz   |
| 284                      | 440,14 Hz  |
| 1023                     | 122,19 Hz  |
| 0 (si traité comme 1024) | 122,07 Hz  |

Le principe est conforme à la documentation matérielle.

Il reste à vérifier précisément les cas limites : période zéro, modification d'un registre pendant un décompte et moment exact de rechargement du compteur.

Ne pas réinitialiser artificiellement les compteurs lors d'un changement de fréquence.

### **4.3. Générateur de bruit**

Le code actuel utilise :

```
public const int NoiseSeed = 0x10000;
public const int NoiseFeedbackTap = 4;
public const int WhiteNoiseFeedbackTap = 8;
```

Il représente un générateur de 15 bits avec deux étages supplémentaires dans sa représentation logicielle.

Les relevés matériels du BBC Micro, de la ColecoVision et de la SG-1000 indiquent une rétroaction sur les bits 0 et 1 d'un générateur de 15 bits.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.smspower.org\&sz=32)

SMS Power!



Les tests présents dans RML vérifient déjà :

- Les huit modes de bruit.
- Une séquence périodique de 15 étapes.
- Une séquence pseudo-aléatoire de 32 767 étapes.
- La réinitialisation du LFSR après écriture.
- La modification du bruit dépendant du troisième générateur de tonalité.

Les deux étages supplémentaires ne doivent pas être supprimés simplement pour réduire la taille du registre. Leur rôle exact doit être vérifié à partir du circuit physique.

**Point important : bruit synchronisé sur la troisième tonalité.**

Actuellement, la période du bruit est calculée indépendamment :

```
_noisePeriod = 2 * Period(2);
```

Or la documentation TI désigne directement la sortie du troisième générateur comme source d'horloge de ce mode.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://map.grauw.nl\&sz=32)

map.grauw\.nl



Un compteur indépendant peut reproduire la bonne fréquence sans reproduire exactement la phase.

Il faut donc vérifier :

- L'entrée dans ce mode pendant une tonalité déjà active.
- Les changements de fréquence de la troisième tonalité.
- La conservation de la phase.
- Le front exact déclenchant le LFSR.

Si le circuit confirme une synchronisation directe, raccorder le générateur de bruit au front correspondant du troisième canal plutôt que maintenir un compteur indépendant.

Ne pas effectuer cette correction sans preuve matérielle.

### **4.4. Broches CE, WE et READY**

C'est l'un des points les plus importants à contrôler.

Le rapport d'application de Texas Instruments indique que CE déclenche l'activation de READY, tandis que le transfert nominal dure 32 périodes à partir de l'activation de WE.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://prof-80.fr\&sz=32)

prof-80.fr



Le code actuel déclenche le compteur dans `SetBus()` :

```
if (chipSelected &&
    (!_chipSelected || writeEnabled && !_writeEnabled))
{
    _transferClocks = Sn76489Constants.TransferClocks;
}
```

Il permet donc également l'expiration du compteur avec CE actif mais WE inactif.

Un test existant valide même explicitement ce comportement :

```
ChipSelectAssertsReadyEvenWithoutAWriteAndOnlyInputClocksReleaseIt
```

**Ce test ne constitue pas une preuve matérielle.** Il faut vérifier si READY peut réellement se relâcher sans activation de WE.

Il faut distinguer, si les analyses matérielles le confirment :

- Sélection du composant.
- Activation du signal READY.
- Début du transfert.
- Capture des données.
- Fin du transfert.
- Relâchement de READY.

Autre comportement à vérifier dans `ClockDivided()` :

```
if (_chipSelected && _writeEnabled)
    ApplyData(_busData);
```

Cela provoque une nouvelle application de la commande toutes les 16 périodes lorsque CE et WE restent actifs.

Pour le bruit, cela peut réinitialiser continuellement le LFSR.

Ce fonctionnement doit être confirmé par les analyses du circuit ou des relevés d'oscilloscope, et non par les seuls tests actuels.

### **4.5. État initial**

Le code initialise systématiquement les volumes au maximum :

```
Array.Fill(_amplitudes,
    Sn76489Constants.Amplitudes[0]);
```

Il initialise également les compteurs, les phases et les registres à des valeurs déterminées.

Le SN76489A ne possède pas de broche RESET externe. Les analyses du circuit signalent que l'état initial peut être indéterminé.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.tinytapeout.com\&sz=32)

tinytapeout.com



Il est raisonnable de conserver un état initial déterministe pour l'émulation, mais il faut le documenter comme **convention d'initialisation**, et non comme état matériel garanti.

Ne surtout pas introduire de valeurs aléatoires qui rendraient les tests et les sauvegardes non reproductibles.

### **4.6. Sortie audio**

L'architecture actuelle est correcte dans son principe :

```
var output =
    (_levels[0] ? _amplitudes[0] : 0)
    + (_levels[1] ? _amplitudes[1] : 0)
    + (_levels[2] ? _amplitudes[2] : 0)
    + ((_shift & 1) != 0 ? _amplitudes[3] : 0);
```

La documentation TI confirme la sommation des quatre générateurs par un amplificateur interne.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://map.grauw.nl\&sz=32)

map.grauw\.nl



Le modèle doit conserver la génération mono brute.

| Fonction                                | Emplacement                  |
| --------------------------------------- | ---------------------------- |
| Atténuation matérielle                  | SN76489A                     |
| Sommation des quatre canaux             | SN76489A                     |
| Couplage analogique propre à la machine | Emulation                    |
| Rééchantillonnage                       | Infrastructure audio commune |
| Égaliseur utilisateur                   | AudioPresentation            |
| Volume utilisateur                      | AudioPresentation            |
| WASAPI et périphériques audio           | AudioPresentation            |

Il ne faut pas intégrer de traitement audio utilisateur dans cette puce.

L'amplitude PCM actuelle est une normalisation numérique. Elle ne constitue pas une modélisation complète des caractéristiques électriques et analogiques du circuit.

## **5. Sauvegarde et restauration**

Le fichier `Sn76489.State.cs` conserve actuellement les registres, compteurs, phases, états des broches et échéances READY.

Plusieurs points doivent être contrôlés.

### **5.1. Source d'horloge rationnelle**

La restauration contient :

```
_hasClockSource = false;
```

La source est donc volontairement déconnectée lors de la restauration.

Il faut vérifier que le propriétaire de l'horloge restaure correctement sa phase et reconnecte la puce avant de reprendre l'émulation.

Ne pas sauvegarder deux fois une même horloge.

### **5.2. Validation des états**

Actuellement, les amplitudes sont validées uniquement par leur intervalle :

```
state.Amplitudes.Any(value => value is < 0 or > 8192)
```

Cela autorise des valeurs impossibles à programmer dans les registres physiques.

Deux solutions sont possibles :

- Vérifier que chaque amplitude appartient aux 16 niveaux autorisés.
- Sauvegarder les quatre valeurs d'atténuation sur 4 bits et reconstruire les amplitudes à la restauration.

La seconde solution représente plus fidèlement les registres matériels.

Vérifier également la cohérence de `_noisePeriod` avec les registres de contrôle et de tonalité.

### **5.3. Réentrance**

Les callbacks sont partiellement protégés par `_publishing` et `_advancingClockSource`.

Cependant, `Reset()` peut actuellement modifier l'état de la puce pendant une notification.

Il faut vérifier les scénarios suivants :

- Réinitialisation pendant `OutputChanged`.
- Réinitialisation pendant `ReadyChanged`.
- Écriture pendant une notification READY.
- Modification du bus à la même date.
- Remplacement de la source d'horloge.
- Restauration pendant une notification.

Ne pas interdire indistinctement tous les callbacks récursifs : certaines réactions du bus à READY sont parfaitement légitimes.

## **6. Interpréteur et dynarec**

**Aucun moteur d'interprétation ou de recompilation dynamique n'est nécessaire.**

Les mécanismes existants sont adaptés :

| Méthode                | Fonction                           |
| ---------------------- | ---------------------------------- |
| `Tick()`               | Avancement d'une période           |
| `AdvanceClocks()`      | Avancement groupé                  |
| `AdvanceTo()`          | Avancement temporel daté           |
| `ReceiveClock()`       | Réception d'un front physique      |
| `ReceiveClockSource()` | Réception d'une horloge périodique |

Il faut conserver ces différents mécanismes et optimiser leur implémentation commune.

## **7. Optimisations des performances**

Toutes les optimisations doivent être mesurées individuellement. Aucun changement ne doit être conservé uniquement parce qu'il paraît théoriquement plus rapide.

### **7.1. Avancement jusqu'au prochain événement matériel**

Priorité haute

Actuellement, `ClocksUntilNextEvent` retourne systématiquement une échéance située à 16 périodes maximum, même si aucun générateur ne change d'état.

À 4 MHz, cela représente jusqu'à **250 000 échéances de division par seconde**.

Il est possible de calculer directement la prochaine expiration d'un compteur.

```
private int DividedClocksUntilEvent()
{
    if (_chipSelected && _writeEnabled)
        return 1;

    int distance = Math.Min(
        Math.Min(_counts[0], _counts[1]),
        Math.Min(_counts[2], _counts[3]));

    return Math.Max(1, distance);
}
```

Puis calculer le nombre de périodes d'entrée correspondantes :

```
private int InputClocksUntilEvent()
{
    int distance =
        DividedClocksUntilEvent()
        * Sn76489AConstants.ClockDivider
        - _divider;

    if (_transferClocks > 0)
        distance = Math.Min(distance, _transferClocks);

    return distance;
}
```

Les fronts divisés intermédiaires peuvent être regroupés :

```
private void SkipStableDividedClocks(int count)
{
    _counts[0] -= count;
    _counts[1] -= count;
    _counts[2] -= count;
    _counts[3] -= count;
}
```

Cette méthode doit uniquement traiter les fronts précédant la prochaine expiration. Le front d'expiration reste traité normalement.

Intégrer cette optimisation dans `AdvanceClocks()` et `AdvancePeriodicClockTo()`, tout en conservant les dates exactes des événements READY et audio.

**Attention :** ne pas modifier la signification publique de `ClocksUntilNextEvent` sans vérifier ses consommateurs. Une méthode interne distincte peut être nécessaire.

### **7.2. Optimisation des calculs de tonalité**

Actuellement, chaque rechargement passe par :

```
private int Period(int channel) =>
    _periods[channel] == 0
        ? Sn76489Constants.ZeroPeriod
        : _periods[channel];
```

Il est possible de mettre en cache les périodes effectives :

```
private readonly int[] _effectivePeriods = new int[3];

private void UpdateTonePeriod(int channel)
{
    int period = _periods[channel];

    _effectivePeriods[channel] = period == 0
        ? Sn76489AConstants.ZeroPeriod
        : period;
}
```

Le cache ne serait actualisé que lors d'une écriture de registre, d'une initialisation ou d'une restauration.

Lors du rechargement :

```
_counts[channel] = _effectivePeriods[channel];
```

Ne pas sérialiser ce cache : il est entièrement reconstructible.

Gain potentiellement faible, à mesurer.

### **7.3. Table d'atténuation**

La table actuelle utilise LINQ, `Math.Pow()` et une collection en lecture seule.

Elle peut être remplacée par une table statique :

```
public static ReadOnlySpan<int> Amplitudes =>
[
    8192, 6507, 5169, 4106,
    3261, 2590, 2058, 1634,
    1298, 1031, 819, 651,
    517, 411, 326, 0
];
```

Les valeurs devront impérativement être comparées aux 16 valeurs générées actuellement avant remplacement.

Le bénéfice concerne principalement l'initialisation et l'accès à la table. Il ne faut pas en attendre un gain FPS important.

### **7.4. Déroulement des trois générateurs**

La boucle actuelle traite les trois tonalités :

```
for (var channel = 0; channel < 3; channel++)
{
    if (--_counts[channel] > 0)
        continue;

    _levels[channel] = !_levels[channel];
    _counts[channel] = Period(channel);
}
```

Tester une version déroulée, susceptible de faciliter les optimisations du JIT et d'éviter certaines vérifications d'indices :

```
private void ClockTones()
{
    if (--_counts[0] <= 0)
    {
        _levels[0] = !_levels[0];
        _counts[0] = Period(0);
    }

    if (--_counts[1] <= 0)
    {
        _levels[1] = !_levels[1];
        _counts[1] = Period(1);
    }

    if (--_counts[2] <= 0)
    {
        _levels[2] = !_levels[2];
        _counts[2] = Period(2);
    }
}
```

Tester particulièrement en Debug normal, mais également en Release.

Ne pas conserver cette duplication si elle ne présente aucun bénéfice mesurable.

### **7.5. Éviter les recalculs audio inutiles**

Actuellement, `UpdateOutput()` est appelé à chaque front divisé, même lorsqu'aucun niveau ni registre ne change.

Il serait possible de ne recalculer la sortie que lorsqu'un événement susceptible de modifier celle-ci se produit :

- Inversion d'une tonalité audible.
- Changement du bit de sortie du bruit audible.
- Modification d'un atténuateur.
- Réinitialisation.

Le contrôle existant doit néanmoins être conservé :

```
if (_output == output)
    return;
```

Cela évite les notifications inutiles lorsque plusieurs changements simultanés se compensent.

### **7.6. Générateurs silencieux**

Un canal silencieux doit continuer à évoluer matériellement.

Pour les tonalités silencieuses, il est possible d'étudier un avancement arithmétique des compteurs et des phases, sans traiter individuellement chaque inversion.

Pour le bruit silencieux, un saut de plusieurs étapes du LFSR est également envisageable.

**Uniquement si le profilage justifie cette complexité.** Le troisième générateur doit notamment continuer à fournir correctement l'horloge du bruit lorsqu'il est utilisé comme source.

### **7.7. Horloge rationnelle**

`AdvancePeriodicClockTo()` utilise plusieurs opérations de calcul temporel :

```
_clockInput.TimeAfterEdges(...)
_clockInput.EdgesBefore(...)
_clockInput.Advance(...)
```

Il faut mesurer leur coût dans le profilage.

L'optimisation 7.1 pourrait réduire considérablement le nombre de ces appels lorsque les générateurs sont stables.

Ne pas modifier `RationalClockInput` ni les composants d'horloge communs dans le cadre de cet audit.

### **Récapitulatif des optimisations**

| Optimisation                     | Priorité | Gain potentiel                 |
| -------------------------------- | -------- | ------------------------------ |
| Regroupement des fronts stables  | Haute    | Important selon les fréquences |
| Réduction des calculs d'horloge  | Haute    | À mesurer                      |
| Recalcul audio conditionnel      | Moyenne  | Modéré                         |
| Cache des périodes               | Moyenne  | Faible                         |
| Déroulement des canaux           | Moyenne  | À mesurer                      |
| Table d'atténuation statique     | Basse    | Faible                         |
| Avancement des canaux silencieux | Basse    | Dépend du profilage            |
| Saut d'étapes du LFSR            | Basse    | Dépend du profilage            |

## **8. Tests et validation**

Le dépôt contient déjà neuf fichiers de tests dédiés à cette implémentation. Il faut les conserver et compléter uniquement les cas manquants.

| Test                  | Vérification                          |
| --------------------- | ------------------------------------- |
| Registres             | Toutes les commandes et continuations |
| Tonalités             | Périodes, phases et rechargements     |
| Bruit                 | Séquences et synchronisation          |
| Atténuation           | Les 16 valeurs                        |
| CE/WE/READY           | Chronologie matérielle                |
| Horloge               | Fronts individuels et regroupés       |
| Réentrance            | Réactions aux callbacks               |
| Sauvegarde            | Reprise exacte                        |
| Intégration BBC Micro | Audio et synchronisation              |

### **Protocole de performances**

Prendre un jeu BBC Micro utilisant réellement le SN76489A, par exemple *Crazee Rider* ou *Elite*.

Effectuer une mesure initiale, puis comparer chaque optimisation dans des conditions strictement identiques.

Contrôler le temps d'exécution de la puce, les FPS de la machine complète, les transitions audio horodatées, le PCM et l'état matériel final.

Les corrections matérielles peuvent légitimement modifier le PCM. En revanche, une optimisation pure doit conserver exactement le comportement de la version corrigée.

Inutile de relancer l'ensemble des tests RML à chaque mesure.

## **9. Ordre des travaux à imposer à Codex**

1. Mesurer les performances initiales.
2. Renommer l'implémentation en `SN76489A`.
3. Réorganiser les fichiers sans modifier les algorithmes.
4. Vérifier la fidélité à partir des sources matérielles.
5. Corriger les défauts réellement démontrés.
6. Valider les corrections matérielles.
7. Profiler la puce.
8. Tester les optimisations une par une.
9. Retirer celles qui n'apportent aucun bénéfice reproductible.
10. Effectuer une validation finale ciblée et documenter les résultats.

**Restrictions impératives :**

- Ne pas modifier les autres puces.
- Ne pas modifier les autres implémentations PSG.
- Ne pas optimiser les CPU.
- Ne pas modifier les composants communs.
- Ne pas utiliser d'agent IA local.
- Ne pas inventer de comportements matériels.
- Ne pas multiplier inutilement les campagnes de tests.
- Ne pas conserver d'optimisations inefficaces.

## **10. Sources matérielles de référence**

| Source                                                                                                                                                   | Utilité                                                                          |
| -------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------- |
| [Texas Instruments — Datasheet SN76489AN](https://map.grauw.nl/resources/sound/texas_instruments_sn76489an.pdf?utm_source=chatgpt.com)                   | Registres, fréquences, timings, architecture                                     |
| [Texas Instruments — Applications Report](https://prof-80.fr/images/ChromaTrs/ChromaTrs/SN76489A_ApplicationsReport.pdf?utm_source=chatgpt.com)          | Fonctionnement du bus et READY                                                   |
| [Photographies du silicium SN76489AN](https://siliconpr0n.org/map/ti/sn76489an/?utm_source=chatgpt.com)                                                  | Analyse du circuit physique                                                      |
| [SMS Power — SN76489](https://www.smspower.org/Development/SN76489?utm_source=chatgpt.com)                                                               | Mesures matérielles et différences entre variantes                               |
| [Relevés d'oscilloscope sur SN76489](https://scarybeastsecurity.blogspot.com/2020/06/sampled-sound-1980s-style-from-sn76489.html?utm_source=chatgpt.com) | Comportement audio réel                                                          |
| [Rétro-ingénierie du SN76489](https://github.com/rejunity/tt05-psg-sn76489?utm_source=chatgpt.com)                                                       | Analyse du silicium et reconstruction logique, avec simplifications à identifier |

## **Conclusion**

L'implémentation actuelle est déjà relativement aboutie. Les principaux axes de travail sont la nomenclature, le découpage, la vérification des timings du bus, la synchronisation du bruit et l'optimisation de l'avancement temporel.

Les anomalies de fidélité signalées nécessitent encore une confirmation matérielle. Les propositions de code sont issues de l'audit statique ; elles n'ont pas été compilées ni mesurées.

**Le chantier doit rester exclusivement consacré au SN76489A.**

## Référence initiale validée — point 1

Debug normal, BBC B complet, Crazee Rider standard en course, accélérateur maintenu : 49,191 / 49,839 / 51,128 FPS (min/moy/max), 3 993 602 cycles pour 100 images. PCM FNV64 10926415567869709272 ; transitions 2 865 ; trace datée FNV64 9426132471106424700 ; état SHA256 B3C9EF749EFF0777A4BE2BB9831BD3FBC7F1BCD220615D2304652BE6F3E260C7. AdvanceClocks médian : silence 1,9303 ; ton 1,8299 ; bruit 2,0412 ; mélange 2,0091 ns/clock. Mesures du composant et de la machine distinguées ; aucune présentation WPF/native ni dynarec dans ce contrôle BBC. Source : artifacts/sn76489a-initial-debug.log. Capture de course contrôlée ; sound-scene.state conservé.

## Points 2–3 — renommage et découpage

61 tests dédiés réussis. La scène sauvegardée retrouve exactement PCM, transitions datées, cycles et SHA256 de l’état initial. Passage après découpage : 47,389 / 48,485 / 50,268 FPS. Aucun gain annoncé sur ce passage. Le séquencement ClockDivided reste dans Timing, avec ses boucles d’origine : aucune nouvelle indirection dans le chemin critique. Tone et Noise conservent leurs calculs propres. L’enum public HardwareAudioCapability.Sn76489 reste inchangé pour préserver son contrat ; seule l’implémentation TI A est renommée. Aucun autre PSG modifié. Documents TI téléchargés pour lecture, à supprimer avec leurs rendus temporaires en clôture.
## Point 4 — conclusions matérielles

- [Fiche TI](https://map.grauw.nl/resources/sound/texas_instruments_sn76489an.pdf), pages 2–4 et 7 : décrément /16, rechargement au borrow, atténuation 2 dB et extinction 15, sommation, sélection CE, délai READY 90/150 ns. Aucun changement de ces constantes.
- [Rapport TI](https://prof-80.fr/images/ChromaTrs/ChromaTrs/SN76489A_ApplicationsReport.pdf), page imprimée 7 : CE abaisse READY ; les 32 clocks se comptent depuis WE. Défaut confirmé : le compteur actuel peut finir avant la première activation de WE. Corriger cette distinction ; conserver le transfert nominal, sans inventer des glitches analogiques.
- [Expériences BBC et discussion matérielle](https://stardot.org.uk/forums/viewtopic.php?t=17537), 29 juillet 2019 : zéro correspond au borrow après 1024 pas ; WE maintenu recharge les données et peut garder le bruit réinitialisé. Les tests existants de période zéro et de WE maintenu restent applicables. Aucune nouvelle hypothèse de délai de capture.
- [Mesures de John Kortink](https://www.zeridajh.org/articles/me_sn76489_sound_chip_details/index.html) : les périodes 15/32767 et le synchronisme ton 3/bruit sont observés. TI désigne la sortie du ton 3 comme horloge ; le sens exact du front et les deux étages de sortie actuels ne sont pas caractérisés par ces relevés. Le [RTL publié](https://github.com/rejunity/tt05-psg-sn76489/blob/main/src/noise.v) emploie un front montant, mais simplifie bus, reset et sortie. Il ne prouve pas à lui seul la phase du TI A. Ne pas remplacer le compteur indépendant sur cette seule base ; limite matérielle explicitement ouverte, sans prétendre l’avoir corrigée.
- Les [oscillogrammes de Chris Evans](https://scarybeastsecurity.blogspot.com/2020/06/sampled-sound-1980s-style-from-sn76489.html) concernent la sortie analogique aux très hautes fréquences, pas une justification pour figer artificiellement le compteur numérique à N=1.
- Absence de RESET matériel : conserver une initialisation déterministe, mais retirer l’affirmation de volumes de démarrage matériellement garantis.
- Contexte : les seize atténuations et la période dérivée constituent des invariants vérifiables sans conjecture matérielle. L’horloge externe reste possédée/reconnectée par l’appelant après restauration.

CE/WE corrigé selon le rapport TI : attente explicite WaitingForWrite jusqu’à WE, puis 32 clocks. Contexte passé en version 3 dans Constants pour éviter une restauration ambiguë d’anciens transferts en attente. L’ancien état de référence reste conservé. Créer une copie sound-scene-v3.state du seul point de référence stable (transfert terminé, CE actif et WE inactif), en ajoutant WaitingForWrite=false et FormatVersion=3 dans Machine/Audio/Chip ; aucun autre champ ni entrée modifié. Modifier le chemin du contrôle temporaire pour utiliser cette copie durant les comparaisons corrigées.

Réentrance reproduite avant correction : les deux cas Reset depuis Output/READY poursuivaient des clocks de la source détachée (dont 34 clocks après Reset depuis Output). Correction limitée à ClockSource : vérifier son attachement après chaque notification et avant l’itération suivante. Les modifications du bus à date égale restent permises. Validation de contexte : niveaux hors table et période dérivée incohérente refusés avant mutation ; aucune limitation artificielle du compteur déjà chargé.

## Point 6 — validation corrigée

65 tests SN76489A réussis. Groupe BBC lancé : 24 réussites, 3 échecs hors PSG (deux StartupRestoresInsertedMediaSilentlyAndKeepsLaterPhysicalActions et DriveVolumeIsAHotOptionAndMechanicalPlaybackDoesNotAlterChipPcm). Ces trois tests concernent les services de restitution mécanique, non initialisés dans ce groupe ; aucune assertion affaiblie, aucun code mécanique modifié. Les tests de fréquence, bus VIA, PCM et restauration BBC ont réussi. La scène Crazee Rider conserve exactement ses 2 865 transitions, sa trace, son PCM et ses 3 993 602 cycles. Debug : 48,147 / 49,782 / 50,571 FPS. SHA256 corrigé DF820D26D0A1998BC8AF8FA1A856538CC1CDEFCCD8EB48DE90499709E0F95D00 (contexte PSG v3 ajouté, différence attendue). Journaux : sn76489a-hardware-tests.log et sn76489a-hardware-bbc.log. Aucune conclusion de gain sur ces passages isolés.

Action du point 7 : modifier uniquement le contrôle temporaire pour comparer Tick, AdvanceClocks par lots de 16 et 80 000 clocks, et horloge rationnelle, sans puis avec notification. Même programme de canaux et même total de clocks ; médiane de cinq passages après chauffe. Ne pas instrumenter les CPU ni le code de production. Conserver ces résultats ici.

## Point 7 — profil des chemins corrigés (Debug)

| Chemin | Sans callback, ns/clock | Avec callback, ns/clock |
|---|---:|---:|
| Tick scalaire | 11,9439 | 12,0686 |
| AdvanceClocks, lots de 16 | 3,0312 | 2,7346 |
| AdvanceClocks, lots de 80 000 | 2,1960 | 2,6646 |
| Source rationnelle | 10,1863 | 9,3712 |

Chaque cellule est la médiane de cinq passages après chauffe ; quatre millions de clocks par passage. 28 156 notifications dans chaque chemin avec callback. Les petites différences signées entre les deux colonnes relèvent du bruit de mesure, pas d’un callback accélérateur. Le regroupement des fronts et la cadence des calculs rationnels sont les premiers candidats justifiés. Le BBC consomme ClocksUntilNextEvent pour intégrer le PCM : conserver ce contrat public à chaque front /16, et n’utiliser la distance stable qu’en interne à la puce. Le profil ne justifie pas encore un saut matriciel complexe du LFSR.

### Actions exactes du candidat 7.1

- [x] Conserver sous artifacts/.tmp-sn76489a la DLL corrigée, ses symboles et les sources Timing/ClockSource de référence, pour A/B/B/A et retrait exact ; supprimer ces copies en clôture.
- [x] Modifier Timing pour sauter les fronts /16 sans expiration de compteur, sans saut sous WE actif, en matérialisant tous les compteurs ; conserver la propriété publique et ses consommateurs BBC. Modifier ClockSource pour employer cette seule distance interne.
- [x] Compléter le test de regroupement existant avec des transitions horodatées et une taille 4096 ; exécuter les seuls tests SN76489A, puis le même contrôle puce/BBC en A/B/B/A sans recompilation des autres modules entre passages. Consigner et conserver seulement un bénéfice reproductible.
## Candidat 7.1 — retenu pour les chemins groupés

A/B/B/A Debug : grands lots 1,9393 / 0,1674 / 0,1939 / 2,0335 ns/clock ; rationnel 10,4090 / 0,5294 / 0,7581 / 9,4748 ns/clock. Petits lots : 2,5248 / 2,3960 / 2,6736 / 2,5256, écarts de signes opposés. Machine : 45,616 / 47,709 / 46,871 / 47,787 FPS ; pas de gain BBC démontré, conservation des signatures PCM/trace/cycles/état dans les quatre passages. Le contrat public reste inchangé pour préserver l’intégrateur BBC. Le premier prototype imposant une division et une boucle supplémentaire aux petits lots a été remplacé par leur boucle d’origine avant conservation. Référence corrigée vs candidat vérifiée, pas une comparaison entre scènes différentes.

### Actions exactes du candidat 7.2

- [x] Copier uniquement les fichiers du candidat 7.1 et sa DLL dans le dossier temporaire de comparaison ; modifier Sn76489A.cs, Tone, Registers et State pour le cache dérivé des trois périodes, initialisé au reset et restauré depuis les registres, jamais sérialisé.
- [x] Mesurer le même contrôle A/B/B/A ; conserver seulement un bénéfice reproductible, sinon restaurer exactement ces fichiers de référence.
## Candidat 7.2 — retiré

A/B/B/A : Tick 12,5751 / 13,0434 / 12,0750 / 13,2754 ns/clock ; petits lots 2,6869 / 2,5856 / 2,9314 / 2,7542. Machine 45,276 / 43,408 / 47,522 / 46,033 FPS. Effets de signes opposés, aucun bénéfice reproductible ; PCM/trace/cycles/état identiques. Cache et allocation associée retirés intégralement, sans retrait du regroupement 7.1 ni des corrections matérielles.

### Actions exactes du candidat 7.3

- [x] Modifier le contrôle temporaire pour mesurer les écritures d’atténuation, chemin réellement concerné par l’indexation de table ; vérifier les seize valeurs contre la formule actuelle avant remplacement.
- [x] Modifier Constants uniquement pour la table statique ReadOnlySpan indiquée dans l’audit ; mesurer A/B/B/A, puis conserver ou rétablir la table actuelle selon le résultat.
## Candidat 7.3 — retiré

Les seize valeurs correspondent exactement à la formule initiale. Écritures A/B/B/A : 47,3697 / 134,9191 / 133,6855 / 44,8941 ns/écriture. La variante ReadOnlySpan ralentit de manière nette ce chemin en Debug. Les FPS BBC (46,695 / 49,063 / 49,415 / 47,328) n’isolent pas cet effet, le programme ayant peu d’écritures par rapport au CPU. Retrait de la variante ; table et formule antérieures restaurées. Aucun gain attribué à cette différence de FPS, toutes les signatures concordent.

### Actions exactes du candidat 7.4

- [x] Créer uniquement tests/RetroMediaLab.Chips.Tests/Audio/TexasInstruments/SN764xx/SN76489A/Sn76489APerformanceTemporaryTests.cs pour le coût scalaire Debug/Release, sans carte ni fichiers externes ; supprimer ce benchmark en clôture.
- [x] Copier Timing corrigé en référence temporaire ; dérouler exclusivement les trois canaux dans ClockDivided, sans changer l’ordre du bruit et du bus. Mesurer le composant en Debug/Release et le même BBC Debug A/B/B/A ; ne conserver qu’un bénéfice reproductible.
## Candidat 7.4 — retenu pour le coût de la puce

Déroulement des trois canaux dans ClockDivided (actuellement orchestration de Timing), ordre inchangé. Tick A/B/B/A Debug : 12,1491 / 10,9395 / 11,2129 / 11,5906 ns/clock ; Release : 4,3631 / 3,3808 / 3,3373 / 4,1449. État SHA256 identique A1BC62060006199247FE5EE8E83DAD09D1E1AFD45C239F02E593A479DE85E755. Le gain scalaire est répété dans les deux builds. Machine BBC Debug : 46,991 / 45,320 / 47,112 / 47,698 FPS ; dispersion et recouvrement, aucun gain global démontré. PCM, trace, cycles et état final de la scène identiques ; ne pas annoncer un gain FPS sur cette base.

### Actions exactes du candidat 7.5

- [x] Copier Timing comme référence temporaire ; le modifier pour que ClockDivided signale les changements possibles de sortie (bascule d’un ton, bit de bruit, commande tenue), et ne recalculer la somme qu’alors. Ne pas modifier le décodage des commandes ni les notifications à dates égales.
- [x] Mesurer A/B/B/A avec le même contrôle puce/BBC ; conserver ou retirer selon le bénéfice reproductible et l’identité des signatures.
## Candidats 7.5 à 7.7 et retrait des expériences

7.5 retenu. Tick A/B/B/A Debug : 11,2433 / 10,5043 / 11,1540 / 12,4826 ns/clock ; petits lots 2,4769 / 1,8635 / 1,9648 / 2,5768. Le contrôle porte sur les changements potentiels de sortie, sans omettre les commandes présentées sous WE. Machine : 44,053 / 48,084 / 45,347 / 47,562 FPS ; pas de gain FPS reproductible établi. PCM/trace/cycles/état identiques dans les quatre passages.

7.6 étudié, non implémenté : le regroupement ramène déjà les grands lots vers 0,17–0,20 ns/clock. Aucun profil ne justifie la complexité supplémentaire d’un saut matriciel LFSR ou d’une reconstruction différée des canaux silencieux ; toutes les phases matérielles restent matérialisées. Il ne s’agit pas d’une optimisation promise sans validation.

7.7 traité par le regroupement : réduction mesurée du coût rationnel (10,4090/9,4748 vers 0,5294/0,7581 ns/clock dans le comparatif 7.1). Aucun composant d’horloge partagé modifié, aucune sérialisation en double de l’horloge propriétaire.

Bilan de retrait : cache des périodes et table ReadOnlySpan retirés ; premier prototype de regroupement pénalisant les petits appels remplacé avant conservation. Seuls regroupement interne, déroulement des tons et recalcul conditionnel restent comme optimisations, en plus des corrections fonctionnelles distinctes.
## Tableau récapitulatif des mesures machine

BBC Micro Model B complet dans AcornEmu, 6502 interprété, Debug normal ; rendu interne actif, sans présentation hôte ni limiteur. Même sauvegarde sonore, même accélérateur maintenu, 20 images de chauffe et 100 mesurées en cinq fenêtres de 20. Chaque cellule = **minimum / moyenne / maximum FPS**. Ordre A/B/B/A.

| Candidat | Avant 1 | Candidat 1 | Candidat 2 | Avant 2 | Décision |
|---|---:|---:|---:|---:|---|
| Regroupement | 43,585 / 45,616 / 47,724 | 44,733 / 47,709 / 51,593 | 43,521 / 46,871 / 49,159 | 42,229 / 47,787 / 50,541 | Retenu, gain composant ; pas de gain FPS établi |
| Cache des périodes | 43,567 / 45,276 / 47,168 | 38,622 / 43,408 / 47,677 | 43,783 / 47,522 / 49,992 | 42,492 / 46,033 / 48,275 | Retiré |
| Table ReadOnlySpan | 43,157 / 46,695 / 51,492 | 47,876 / 49,063 / 50,609 | 46,136 / 49,415 / 51,296 | 44,298 / 47,328 / 51,187 | Retirée : écritures Debug ralenties |
| Déroulement des tons | 41,270 / 46,991 / 50,072 | 43,021 / 45,320 / 47,504 | 41,649 / 47,112 / 51,244 | 42,469 / 47,698 / 49,840 | Retenu, gain scalaire Debug/Release |
| Recalcul conditionnel | 39,672 / 44,053 / 50,932 | 43,878 / 48,084 / 51,068 | 42,874 / 45,347 / 50,344 | 45,509 / 47,562 / 49,100 | Retenu, gain sur petits lots |

Les signatures PCM, événements datés, cycles et état final concordent dans les vingt passages. Les résultats du composant sont détaillés par candidat plus haut : ils ne sont pas assimilables à des FPS de machine. Les journaux temporaires utilisés pour produire ce tableau seront supprimés en clôture, leurs données utiles étant intégrées à ce document.

Validation finale avant nettoyage : 66 tests dédiés réussis en Debug et 66 en Release, puis 10 contrôles BBC/mesure réussis. Crazee Rider final : 41,288 / 46,452 / 50,509 FPS ; même PCM/trace/cycles/état corrigé. Les trois échecs mécaniques signalés au point 6 restent hors de ce lot et ne sont pas présentés comme réparés. La phase matérielle exacte du mode bruit lié au ton 3 reste non établie : aucun changement conjectural.

Build final : scripts/local-building.cmd --building=debug --modules=A terminé avec code 0. Exécutable build/Debug/Retro Media Lab/retromedialab.exe présent ; 24 manifestes et leurs 24 DLL d’entrée vérifiés. Les avertissements de compilation n’ont pas été transformés en corrections hors de ce périmètre.

Clôture demandée : ne pas rechercher d’autres optimisations. Supprimer les deux sources de benchmarks temporaires, les copies de DLL/sources sous artifacts/.tmp-sn76489a et les journaux/PDF/rendus sn76489a-* de cet audit, après intégration des résultats ci-dessus. Conserver les scènes de référence et les captures de jeu sous artifacts/TestsChips/Sn76489A. Reconstruire uniquement les assemblies de tests ayant embarqué ces contrôles, sans relancer leurs suites.
Clôture : sources des deux benchmarks et copies temporaires supprimées ; assemblies de tests reconstruites avec code 0, sans relancer les suites. Les scènes et captures de référence sont conservées. Les journaux bruts ont été supprimés avant la consigne de conservation ; ils ne sont pas présentés comme encore disponibles. Les mesures détaillées, protocoles et signatures ci-dessus en conservent les résultats. Aucun autre chantier engagé.

## Finalisation structurelle demandée

- [x] Terminer les responsabilités des fichiers sans modifier les calculs.
  - [x] Modifier Timing et Tone : extraire les trois tonalités déroulées dans ClockTones, avec AggressiveInlining.
  - [x] Modifier Timing et Noise : extraire le LFSR dans ClockNoise, avec AggressiveInlining ; conserver l’ordre tons, bruit, bus et le recalcul conditionnel.
  - [x] Déplacer SetBus(byte, bool, bool) de Registers vers Pins avec ses commentaires, sans changer son corps.
  - [x] Supprimer les imports inutilisés dans ces fichiers ; remplacer le commentaire MAME de NoiseSeed par une convention de représentation du modèle. Reporter les constantes AcornEmu sans les modifier.
  - [x] Compiler le projet de tests Chips et exécuter uniquement les tests SN76489A ; consigner le résultat, sans build global.

Les constantes dupliquées dans AcornEmu sont reportées à son audit ; aucune modification de ces constantes dans ce lot. ClockDivided conserve le séquencement et combine les deux indicateurs sans court-circuit. Les trois tonalités restent déroulées ; les deux méthodes extraites portent AggressiveInlining (indication au JIT, pas une garantie universelle en Debug). Aucun nouveau cache ni allocation.

Validation structurelle : compilation ciblée réussie et 66 tests SN76489A Debug réussis, zéro échec/ignoré. Aucun benchmark ni build global relancé. Journal conservé : artifacts/sn76489a-structure-cleanup.log. Les imports explicites de Constants, déjà fourni par GlobalUsings.cs, ont également été retirés. Les derniers changements après cette validation concernent uniquement ces imports redondants et le commentaire de la graine.

## Mesure du seul coût du dernier découpage

- [x] Comparer la puce immédiatement avant/après, sans machine ni FPS.
  - [x] Créer sous tests/RetroMediaLab.Chips.Tests/Temporary/SnStructure les sources de référence du commit 06c508ffe dans un namespace de test et un contrôle temporaire mesurant Tick, petits/grands lots et horloge rationnelle, en A/B/B/A Debug et Release.
  - [x] Inscrire les temps et variations dans ce document ; conserver les journaux artifacts/sn76489a-structure-performance-*.log.
  - [x] Supprimer uniquement ces sources temporaires et reconstruire leurs assemblies de tests, sans relancer les suites.

Mesure exclusive de la puce : même code de référence 06c508ffe compilé dans un namespace temporaire, contre le découpage actuel. Chaque valeur est la moyenne des deux médianes de cinq passages (A/B/B/A), huit millions de clocks par passage après chauffe. Aucune machine, aucun FPS. Temps en ns par horloge ; écart positif = plus lent.

| Build | Chemin | Avant | Après | Écart du temps |
|---|---|---:|---:|---:|
| Debug | Tick | 11.5391 | 11.3301 | -1.81 % |
| Debug | Lots de 16 | 1.9586 | 2.2022 | +12.44 % |
| Debug | Lots de 80 000 | 0.1828 | 0.1936 | +5.92 % |
| Debug | Horloge rationnelle | 0.5464 | 0.5623 | +2.92 % |
| Release | Tick | 2.3415 | 2.4363 | +4.05 % |
| Release | Lots de 16 | 0.2689 | 0.2639 | -1.87 % |
| Release | Lots de 80 000 | 0.1994 | 0.2036 | +2.08 % |
| Release | Horloge rationnelle | 0.3283 | 0.3406 | +3.75 % |

Interprétation : les petits lots Debug ralentissent dans les deux passages candidats (2,1890/2,2154 contre 1,9572/1,9601 ns/clock), et Tick Release également (2,4508/2,4218 contre 2,3385/2,3445). Les autres écarts ne permettent pas de conclure, notamment Tick Debug dont les deux références divergent fortement. Le dernier découpage ne peut donc pas être présenté comme neutre en performances. Aucun correctif supplémentaire appliqué pendant cette mesure. Sources temporaires supprimées, assemblies de tests reconstruites sans relancer les suites ; journaux conservés.

## Correction ciblée des régressions du découpage

- [x] Corriger uniquement les pertes mesurées, en conservant la séparation Tone/Noise/Pins.
  - [x] Créer AGENTS.md avec la méthodologie de validation demandée : objectif précis par test, tests ciblés, mesures avant/après des chemins modifiés, résultats et écarts, distinction fidélité/performance, pas de build global inutile.
  - [x] Créer un contrôle temporaire sous tests/RetroMediaLab.Chips.Tests/Temporary/SnStructureFix : référence 06c508ffe et code courant ; examiner leur désassemblage JIT, uniquement petits lots Debug et Tick Release. Conserver les journaux sous artifacts/sn76489a-fix-*.
  - [x] Modifier seulement les méthodes extraites responsables d’un surcoût démontré par le code JIT, sans changer l’algorithme, les horloges ni le découpage ; inscrire le diagnostic et la modification exacte ici avant application.
  - [x] Refaire exclusivement les deux comparaisons concernées, en A/B/B/A, puis consigner temps et écarts.
  - [x] Supprimer les seules sources temporaires de ce contrôle et reconstruire leurs assemblies, sans relancer les suites ni le build global. Conserver les journaux.

Diagnostic JIT avant correction : Debug MinOpts conserve les appels ClockTones et ClockNoise. ClockDivided possède 64 octets de frame, 189 octets de code et plusieurs temporaires de retour booléen ; ClockTones = 813 octets, ClockNoise = 414. AggressiveInlining n’est donc pas une preuve d’inlining. Release observé en Tier0 conserve aussi les appels. La nouvelle comparaison Release donne A1=2,660837, B1=2,493362, B2=2,442238, A2=2,597900 ns/clock : la perte antérieure n’est pas reproduite, ne pas la déclarer certaine.

Correction ciblée à appliquer dans Timing, Tone et Noise : conserver le booléen local de ClockDivided mais le transmettre par référence aux deux méthodes extraites, qui retournent void. Ces méthodes ne mettent le drapeau à true que lorsqu’elles l’auraient fait dans l’ancien corps fusionné ; elles ne le réinitialisent pas. Cela retire les deux retours booléens, leur combinaison et leurs temporaires JIT, sans changer l’ordre tons/bruit/bus, les compteurs, le regroupement ou le découpage. Ne pas modifier les options Debug ni forcer l’optimisation de méthodes en Debug.

Le premier essai de passage du drapeau par référence n’a pas récupéré les petits lots Debug (A1=2,024538 ; B1=2,186700 ; B2=2,496325 ; A2=2,072862 ns/clock). Il est retiré. La dernière consigne restreint la suite aux petits lots Debug ; aucune nouvelle mesure/correction dédiée Release.

Correction de la frontière d’extraction : Timing décrémente les quatre compteurs et détermine les échéances. ClockTones dans Tone ne bascule/recharge que les tonalités arrivées à échéance, avec les trois blocs déroulés conservés ; l’appeler uniquement lorsqu’un ton expire. ClockNoise dans Noise conserve le LFSR et son rechargement ; l’appeler uniquement lorsque le compteur de bruit expire. Le chemin sans expiration ne traverse plus les deux méthodes extraites. Ordre architectural inchangé : tons puis bruit puis commande tenue, avant résolution READY et publication audio. Aucun changement de période ou de fréquence de travail, aucune optimisation des générateurs eux-mêmes. La correction retire du chemin courant les appels ajoutés par le découpage.

Résultat final, périmètre réduit aux petits lots Debug conformément à la dernière consigne : A1=1,800212 ; B1=1,708900 ; B2=1,731675 ; A2=2,016488 ns/clock. Moyenne des deux médianes de référence 1,908350 contre 1,720288 corrigé, soit -9,86 % de temps dans cette comparaison. Les deux valeurs corrigées sont sous les deux références de ce passage et sous les 1,959 ns/clock historiques. État intégral et trace de sortie datée identiques après les passages et le contrôle de reprise (trace 1063189623518266103). Le JIT est conservé dans artifacts/sn76489a-fix-final-Debug-jit.log et les mesures dans artifacts/sn76489a-fix-final-Debug.log. Aucun benchmark BBC/FPS, aucun build global, aucune recherche de problème supplémentaire. Le Release n’a pas été remesuré après cette correction : sa régression antérieure n’était pas reproduite, conformément à la restriction utilisateur.

Nettoyage effectué : référence et contrôle temporaires retirés, assemblies de tests reconstruites sans relancer les suites. Tous les journaux de diagnostic et de mesure sont conservés. Méthodologie demandée ajoutée dans AGENTS.md. Aucun commit ni push effectué pour ce lot.
