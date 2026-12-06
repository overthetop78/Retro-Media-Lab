# **Audit —&#x20;**`Controllers/Acorn`

J'ai examiné les composants présents sur `osd-support`. Il y a **six ensembles matériels**, mais aucun ne représente une puce individuelle à proprement parler.

## **1. Est-ce que ce sont réellement des chips ?**

| Dossier                   | Matériel représenté                              | Nature                  |
| ------------------------- | ------------------------------------------------ | ----------------------- |
| `SystemClock`             | Oscillateur 24 MHz et trois SN74S163             | Circuit d'horloge       |
| `SystemCpuClock`          | SN74LS74 et portes logiques                      | Circuit de contrôle CPU |
| `SystemKeyboard`          | Encodeur ASCII, AKD, strobe et répétition        | Circuit clavier         |
| `SystemTape`              | Compteurs, bascules, comparateur et modulation   | Interface cassette      |
| `Vdu80CharacterGenerator` | SN74LS374, SN74LS165, MM52116 et circuit curseur | Circuit vidéo           |
| `Winchester/Scsi`         | Adaptateur hôte SCSI Acorn                       | Carte contrôleur        |

Les véritables puces, comme le SN74S163 ou le SN74LS165, sont déjà implémentées séparément dans Chips.

Ces classes représentent leur **assemblage électrique et logique**, propre aux machines Acorn.

Je conserverais ces circuits dans `Controllers/Acorn`, car ils représentent du matériel réutilisable entre machines. En revanche, les interfaces de stockage ou les fonctionnalités purement logicielles doivent être examinées pour vérifier qu'elles appartiennent réellement à Chips.

## **2. Interpréteur et dynarec**

Contrairement aux CPU, ces contrôleurs n'exécutent pas de programme composé d'instructions.

Il n'y a donc pas lieu de leur ajouter artificiellement des dynarecs x86, x64 ou ARM64.

Ils possèdent déjà deux approches d'exécution :

| Approche                  | Fonctionnement                                                 |
| ------------------------- | -------------------------------------------------------------- |
| Simulation par fronts     | Exécute chaque transition électrique                           |
| Simulation par périodes   | Regroupe les intervalles dont le comportement est déterminable |
| Simulation événementielle | Avance directement jusqu'au prochain changement matériel       |

C'est particulièrement important pour `SystemClock` et `Vdu80CharacterGenerator` : simuler individuellement des millions de fronts par seconde est beaucoup plus coûteux que représenter mathématiquement les périodes équivalentes.

Il faut vérifier la fidélité et optimiser ces chemins existants, plutôt que créer un dynarec sans instruction à recompiler.

## **3. Architecture à mettre en place**

Les fichiers sont déjà partiellement organisés, mais il faut uniformiser les noms et séparer les responsabilités des gros fichiers.

```
Controllers/Acorn/
├── SystemClock/
│   ├── Constants/
│   │   └── SystemClock.Constants.cs
│   ├── Interfaces/
│   └── Services/
│       ├── SystemClock.cs
│       ├── SystemClock.Inputs.cs
│       ├── SystemClock.Outputs.cs
│       ├── SystemClock.Clock.cs
│       ├── SystemClock.Clock.Periodic.cs
│       ├── SystemClock.Clock.Stable.cs
│       ├── SystemClock.Clock.Deferred.cs
│       └── SystemClock.Clock.Pattern.cs
├── SystemCpuClock/
│   ├── Constants/
│   ├── Interfaces/
│   └── Services/
│       ├── SystemCpuClock.cs
│       ├── SystemCpuClock.Inputs.cs
│       └── SystemCpuClock.Clock.cs
├── SystemKeyboard/
│   ├── Constants/
│   ├── Interfaces/
│   └── Services/
│       ├── SystemKeyboard.Output.cs
│       ├── SystemKeyboard.Output.Timing.cs
│       ├── SystemKeyboard.Repeat.cs
│       └── SystemKeyboard.Repeat.Timing.cs
├── SystemTape/
│   ├── Constants/
│   ├── Interfaces/
│   └── Services/
│       ├── SystemTape.cs
│       ├── SystemTape.Inputs.cs
│       ├── SystemTape.Outputs.cs
│       ├── SystemTape.Counters.cs
│       └── SystemTape.Timing.cs
├── Vdu80CharacterGenerator/
│   ├── Constants/
│   ├── Interfaces/
│   └── Services/
│       ├── Vdu80.cs
│       ├── Vdu80.Inputs.cs
│       ├── Vdu80.Outputs.cs
│       ├── Vdu80.Clock.cs
│       ├── Vdu80.Clock.Stable.cs
│       ├── Vdu80.Character.cs
│       ├── Vdu80.Character.Settled.cs
│       └── Vdu80.Cursor.cs
└── Winchester/
    └── Scsi/
        ├── Constants/
        ├── Enums/
        ├── Interfaces/
        └── Services/
            ├── ScsiHostAdapter.cs
            ├── ScsiHostAdapter.Registers.cs
            ├── ScsiHostAdapter.Signals.cs
            └── ScsiHostAdapter.Interrupts.cs
```

Les noms des types publics peuvent être conservés pour éviter de modifier inutilement les raccordements. Il s'agit avant tout d'appliquer la convention de nommage des fichiers.

## **4. Défauts et optimisations identifiés dans le code**

### **SystemClock**

Fichiers concernés : `SystemClockGenerator.cs`, `.StableClock.cs`, `.PeriodicClock.cs`, `.DeferredClock.cs`.

**Corrections :**

- `Clock12MHzCanGroup` ne vérifie pas `RequireReceiverBoundary()`, contrairement aux autres propriétés de configuration. Une modification pendant un intervalle préavancé peut invalider les hypothèses du regroupement.
- Vérifier que les avances différées sont résolues avant chaque lecture nécessitant l'état réel des compteurs.
- Vérifier la réentrance des callbacks et la cohérence des compteurs en cas d'exception.

**Optimisations :**

- Réduire les appels redondants à `ResolveDeferredClockNetwork()` dans `AdvanceClocks()`, `ClockPeriod()` et `RisingClock()`.
- Étudier une avance arithmétique directe lorsque aucun récepteur n'observe les fronts intermédiaires.
- Mesurer le coût des trois appels `CaptureRisingClock()` puis des trois `ResolveClock()`.
- Conserver impérativement la capture simultanée des trois compteurs avant résolution.

### **SystemCpuClock**

Le composant utilise effectivement le SN74LS74 de Chips.

**Optimisations :**

- `SetMemoryReady()` transmet systématiquement la valeur au SN74LS74, même si elle est inchangée. Mesurer l'intérêt d'un retour anticipé.
- Examiner `AdvanceRepresentedClockPeriods()` pour réduire les appels et vérifications redondants.
- Préserver les comportements WAIT, READY, BUSREQ et l'ordre des fronts PH0.

### **SystemKeyboard**

Deux composants : sortie clavier et répétition.

**Défaut potentiel :** `Strobe` expose un état logique actif, alors que `StrobeChanged` transmet son inverse électrique (`!active`). Cette différence doit être clairement définie et vérifiée dans les raccordements.

**Optimisations :**

- Éviter les notifications intermédiaires redondantes de changement d'échéance.
- Regrouper mathématiquement les périodes de répétition lorsque aucun observateur ne nécessite chaque transition.
- Vérifier la cohérence des temporisations lors du relâchement des touches et du rollover.

### **SystemTape**

Le composant utilise déjà une simulation événementielle avec calcul arithmétique des compteurs.

**Corrections :**

- `UpdateNextEvent()` effectue plusieurs calculs temporels non contrôlés contre les débordements.
- Un débordement pourrait produire une échéance antérieure à l'horloge actuelle et bloquer la boucle d'`AdvanceTo()`.

**Optimisations :**

- Réutiliser les quotients et restes calculés à partir de `_clock - _origin`.
- Réduire les divisions répétées dans `AdvanceCounters()`, `ReceiveClocks()` et `UpdateNextEvent()`.
- Examiner l'avance directe lorsqu'aucun callback ne nécessite les transitions intermédiaires.

### **Vdu80CharacterGenerator**

**C'est probablement le composant le plus intéressant à optimiser avec SystemClock**, compte tenu de sa fréquence de fonctionnement.

**Corrections :**

- `AdvanceLocalTime()` utilise `long.MaxValue` comme sentinelle d'absence d'événement. Si `target` atteint cette valeur, sa boucle peut ne jamais terminer.
- Vérifier la cohérence des états du latch, de la ROM et du registre à décalage entre les chemins scalaires et regroupés.
- Vérifier les transitions inconnues (`bool?`), les événements ROM, curseur et Display Enable.

**Optimisations :**

- `DotPeriodsBefore()` utilise une recherche dichotomique. Le nombre maximal de périodes peut être calculé directement à partir de l'accumulation rationnelle, avec contrôle des débordements.
- Éviter les recalculs redondants de `_nextDeadline`.
- Réduire les appels de publication vidéo intermédiaires lorsque leur résultat est garanti identique.
- Étendre les regroupements de caractères stables uniquement lorsque leur équivalence est démontrée.

### **Winchester/Scsi**

`ScsiHostAdapter` représente bien l'adaptateur matériel Acorn, pas le disque lui-même.

**Corrections et optimisations :**

- Dans `Read()`, le strobe ACK est publié avant la récupération de la donnée. Un callback synchrone de la cible peut modifier les données ou les signaux avant leur lecture effective. Vérifier la chronologie matérielle et, si nécessaire, capturer la donnée avant le strobe.
- Examiner la réentrance des notifications IRQ et SCSI.
- Mesurer le coût de la comparaison du tuple `_publishedOutputs`, éventuellement remplaçable par un état compact.
- Vérifier où `IScsiStorage` est utilisé : il s'agit d'une abstraction du support de stockage, non d'une puce.

## **5. Tests à effectuer**

Les tests existants sont déjà nombreux dans `tests/RetroMediaLab.Chips.Tests/Controllers/Acorn`.

| Composant      | Validation                            | Mesure                 |
| -------------- | ------------------------------------- | ---------------------- |
| SystemClock    | Fronts et compteurs identiques        | ns/période             |
| SystemCpuClock | WAIT, READY, BUSREQ                   | ns/cycle               |
| SystemKeyboard | Codes, strobe, rollover, répétition   | ns/événement           |
| SystemTape     | CASIN, CASOUT, NHITONE                | ns/événement           |
| Vdu80          | Pixels, ROM, latch, curseur, horloges | ns/caractère et ns/dot |
| SCSI           | Données, ACK, REQ, IRQ, RESET         | ns/transaction         |

Pour les tests en machine complète, identifier les modèles Acorn qui utilisent effectivement chaque contrôleur, puis choisir une scène représentative par profil matériel distinct.

Mesurer les FPS avant/après en Debug et Release, avec les différents moteurs CPU réellement disponibles dans AcornEmu. Comparer les images, le PCM, les cycles et les états matériels.

**Périmètre : uniquement&#x20;**`Controllers/Acorn`**.** Les puces TTL, ROM, CPU et autres composants utilisés par ces contrôleurs feront l'objet de leurs propres audits.

Je n'ai pas modifié le dépôt : cette revue est une analyse statique. Les optimisations proposées doivent encore être mesurées, et les défauts de chronologie matérielle confrontés aux schémas Acorn.