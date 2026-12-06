# **Audit et réorganisation de&#x20;**`Common`

Je conserverais `RetroMediaLab.Chips/Common`, car ce dossier ne contient pas uniquement des composants de recompilation dynamique. En revanche, je remplacerais `Compilation` par `Dynarec`, dont le rôle est plus explicite.

L'objectif est de disposer d'une infrastructure native commune à tous les CPU émulés, indépendante de la machine, du système d'exploitation et de l'interface graphique de RML.

## **1. Nouvelle architecture**

```
RetroMediaLab.Chips/
└── Common/
    ├── Dynarec/
    │   ├── Contracts/
    │   ├── Interfaces/
    │   ├── Enums/
    │   ├── Models/
    │   ├── Services/
    │   ├── X86/
    │   │   ├── Enums/
    │   │   ├── Constants/
    │   │   └── Services/
    │   ├── X64/
    │   │   ├── Enums/
    │   │   ├── Constants/
    │   │   └── Services/
    │   ├── Arm64/
    │   │   ├── Enums/
    │   │   ├── Constants/
    │   │   └── Services/
    │   └── Platforms/
    │       ├── Windows/
    │       └── Linux/
    ├── Memory/
    │   ├── ArrayPointer.cs
    │   └── BytePageMap.cs
    ├── Registers/
    │   └── Register16.cs
    └── Runtime/
        └── NativeLiteralAccessor.cs
```

Les dynarecs spécifiques aux CPU restent dans leurs dossiers respectifs. `Common/Dynarec` contient uniquement les mécanismes génériques réutilisables.

## **2. Infrastructure Dynarec à créer**

Séparer réellement les trois responsabilités : génération des instructions, gestion de la mémoire exécutable et conventions d'appel.

```
Dynarec/
├── Enums/
│   ├── NativeArchitecture.cs
│   └── NativeCallingConvention.cs
├── Interfaces/
│   ├── INativeCodeBuffer.cs
│   └── IExecutableMemory.cs
├── Services/
│   ├── NativeCodeBuffer.cs
│   └── NativePlatform.cs
├── X86/
│   ├── Enums/
│   └── Services/
│       ├── X86Emitter.cs
│       ├── X86Emitter.Arithmetic.cs
│       ├── X86Emitter.Memory.cs
│       ├── X86Emitter.Control.cs
│       └── X86Emitter.Simd.cs
├── X64/
│   ├── Enums/
│   └── Services/
│       ├── X64Emitter.cs
│       ├── X64Emitter.Arithmetic.cs
│       ├── X64Emitter.Memory.cs
│       ├── X64Emitter.Control.cs
│       └── X64Emitter.Simd.cs
├── Arm64/
│   ├── Enums/
│   └── Services/
│       ├── Arm64Emitter.cs
│       ├── Arm64Emitter.Arithmetic.cs
│       ├── Arm64Emitter.Memory.cs
│       ├── Arm64Emitter.Control.cs
│       └── Arm64Emitter.Simd.cs
└── Platforms/
    ├── Windows/
    │   ├── WindowsExecutableMemory.cs
    │   ├── WindowsX86Abi.cs
    │   ├── WindowsX64Abi.cs
    │   ├── WindowsArm64Abi.cs
    │   └── WindowsUnwind.cs
    └── Linux/
        ├── LinuxExecutableMemory.cs
        ├── LinuxX86Abi.cs
        ├── LinuxX64Abi.cs
        ├── LinuxArm64Abi.cs
        └── LinuxUnwind.cs
```

Les instructions communes aux architectures x86 et x64 pourront partager leurs mécanismes d'encodage lorsqu'ils sont réellement identiques.

### **Architectures cibles**

| Architecture | Windows                 | Linux                    |
| ------------ | ----------------------- | ------------------------ |
| x86 32 bits  | À implémenter           | Préparation uniquement\* |
| x64          | Existant, à réorganiser | À implémenter            |
| ARM64        | À implémenter           | À implémenter            |

\* Microsoft ne fournit pas actuellement de runtime .NET 10 officiel pour Linux x86 32 bits. Le générateur pourra être prévu sans prétendre que RML y est exécutable.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://learn.microsoft.com\&sz=32)

Microsoft Learn+1



## **3. Correction et optimisation des fichiers existants**

### `X64CodeBuffer.cs`

Actuellement entièrement dépendant de Windows.

- Déplacer les appels `VirtualAlloc`, `VirtualProtect`, `VirtualFree` et `FlushInstructionCache` dans `WindowsExecutableMemory`.
- Implémenter l'équivalent Linux avec `mmap`, `mprotect`, `munmap` et synchronisation du cache d'instructions lorsque nécessaire.
- Mutualiser la gestion de durée de vie des blocs exécutables.
- Séparer la gestion des tables de déroulement de pile (unwind).
- Étudier le regroupement des allocations exécutables pour éviter une allocation système par bloc compilé.
- Préserver les protections mémoire RW → RX et la sécurité des blocs en cours d'exécution.

### `X64Emitter.cs`

Actuellement, ce fichier mélange encodage, énumérations, exceptions et paramètres de compilation propres aux CPU.

Déplacer les sept énumérations dans `Enums/` :

- `X64Register`
- `X64Width`
- `X64Arithmetic`
- `X64Shift`
- `X64Unary`
- `X64Bit`
- `X64Condition`

Les propriétés suivantes doivent être examinées et déplacées vers les contextes de compilation appropriés :

```
CacheExecutionState
CachePrefetch
CacheGuestRegisters
ObserveInstructionFetches
ReadOnlyDataBase
StackBytes
```

Optimisations à mesurer :

| Code actuel                       | Piste d'amélioration                                    |
| --------------------------------- | ------------------------------------------------------- |
| `List<byte>`                      | Buffer extensible spécialisé                            |
| `Integer()` écrit octet par octet | Écritures directes 16/32/64 bits                        |
| `Append()` utilise `foreach`      | Copie directe par Span                                  |
| `ToArray()`                       | Éviter les copies intermédiaires                        |
| Encodage mémoire                  | Utiliser les déplacements les plus courts possibles     |
| Sauts                             | Optimiser les déplacements et les résolutions de labels |

## **4. Création des générateurs X86 et ARM64**

Les nouveaux générateurs doivent être fonctionnels et testés, pas simplement constitués de fichiers vides.

| Fonctionnalité        | X86 | X64 | ARM64 |
| --------------------- | --- | --- | ----- |
| Registres généraux    | Oui | Oui | Oui   |
| Arithmétique entière  | Oui | Oui | Oui   |
| Opérations binaires   | Oui | Oui | Oui   |
| Accès mémoire         | Oui | Oui | Oui   |
| Conditions et sauts   | Oui | Oui | Oui   |
| Appels et retours     | Oui | Oui | Oui   |
| Gestion de pile       | Oui | Oui | Oui   |
| Virgule flottante     | Oui | Oui | Oui   |
| SIMD                  | SSE | SSE | NEON  |
| Conventions d'appel   | Oui | Oui | Oui   |
| Labels et relocations | Oui | Oui | Oui   |

Les ABI Windows et Linux doivent notamment gérer les registres volatils, les registres préservés, l'alignement de pile et le passage des arguments.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://learn.microsoft.com\&sz=32)

Microsoft Learn+1



## **5. Les autres fichiers de Common**

| Fichier                    | Travail demandé                                                                                                                                          |
| -------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `ArrayPointer.cs`          | Audit complet des performances, copies de structure, indexeurs, conversions, arithmétique, vérifications de limites et sécurité des références managées. |
| `BytePageMap.cs`           | Vérifier les modifications directes de `Pages` contournant les notifications de changement de mappage. Optimiser les accès.                              |
| `Register16.cs`            | Déplacer dans `Registers/`. Vérifier les accès High/Low, la taille et la représentation binaire.                                                         |
| `NativeLiteralAccessor.cs` | Déterminer si la génération dynamique d'IL est encore nécessaire ou si les tables statiques permettent de supprimer ce mécanisme.                        |

## **6. Mutualisation des infrastructures existantes**

Examiner les générateurs natifs déjà présents pour éviter de recréer inutilement des fonctions existantes.

| CPU            | Infrastructure actuelle            |
| -------------- | ---------------------------------- |
| Motorola 68000 | X64 commun                         |
| Zilog Z80      | X64 commun                         |
| Hitachi SH-2   | Encodeur spécifique, buffer commun |
| Hitachi SH-4   | Infrastructure spécifique          |
| ARM7           | Infrastructure spécifique          |

Identifier les parties génériques transférables dans `Common/Dynarec`, sans modifier les algorithmes d'émulation des CPU à ce stade.

## **7. Tests et validation**

| Test                  | Validation                                    |
| --------------------- | --------------------------------------------- |
| Encodeurs natifs      | Exactitude des instructions générées          |
| Mémoire exécutable    | Allocation, protection, exécution, libération |
| ABI                   | Paramètres, registres, pile, callbacks        |
| Compilation           | Temps de génération et taille des blocs       |
| Exécution native      | Performances du code généré                   |
| ArrayPointer          | Exactitude et coût des opérations             |
| BytePageMap           | Mappage et invalidation                       |
| Register16            | Cohérence des registres                       |
| NativeLiteralAccessor | Exactitude et coût Debug                      |

Pour les tests en machine complète, utiliser une référence par famille concernée : SG-1000, Master System, Game Gear, Mega Drive, Mega-CD et 32X.

Mesures avant/après en Debug et Release, interpréteur et dynarec, avec conservation des FPS, PCM, images, cycles et états.

**Le périmètre de cet audit reste Common : réorganisation, fiabilisation, optimisation et création de l'infrastructure multiplateforme.** L'implémentation des nouveaux backends x86 et ARM64 propres à chaque CPU sera réalisée lors de leurs audits respectifs.