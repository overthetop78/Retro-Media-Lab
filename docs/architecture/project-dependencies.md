# Graphe des dépendances de RML

Graphe fourni par l’utilisateur pour `osd-support`, archivé dans une version Mermaid modifiable. État de référence : [`09f9ff1`](https://github.com/overthetop78/Retro-Media-Lab/commit/09f9ff1b8545c93c036fbf30e0ea73e56903abe5), **avant les corrections de dépendances en cours**.

Les flèches indiquent quel projet référence quel autre projet. Les 22 modules ordinaires sont regroupés sous `Emulation.xxx` ; Acorn et Sega sont détaillés. Le graphe représente les références directes, pas les dépendances transitives.

```mermaid
flowchart TB
    Launcher["Launcher"]
    App["App"]
    Updater["Updater"]
    Sega["Emulation.Sega"]
    Modules["Emulation.xxx — 22 modules"]
    VideoPresentation["VideoPresentation"]
    Updates["Updates"]
    Acorn["Emulation.Acorn"]
    Infrastructure["Infrastructure"]
    SDK["Emulation (SDK)"]
    AudioPresentation["AudioPresentation"]
    MediaEngine["MediaEngine"]
    Network["Network"]
    Chips["Chips"]
    AudioContracts["Audio.Contracts"]
    MediaFileSystems["MediaFileSystems"]
    MediaAnalysis["MediaAnalysis"]
    App --> Infrastructure
    App --> MediaEngine
    App --> SDK
    App --> VideoPresentation
    App --> AudioPresentation
    App --> Updates
    VideoPresentation --> SDK
    AudioPresentation --> AudioContracts
    Infrastructure --> MediaEngine
    Updates --> SDK
    Updater --> Updates
    SDK --> AudioContracts
    SDK --> Chips
    SDK --> MediaEngine
    SDK --> Network
    Acorn --> SDK
    Acorn --> Chips
    Sega --> SDK
    Sega --> Network
    Sega --> Chips
    Sega --> MediaEngine
    Modules --> SDK
    MediaEngine --> AudioContracts
    MediaEngine --> MediaFileSystems
    MediaFileSystems --> MediaAnalysis
    classDef independent fill:#ccebd8,stroke:#39d86b,color:#14532d
    classDef media fill:#cfdefa,stroke:#6890ff,color:#173eaa
    classDef executable fill:#e8dcf8,stroke:#bc74ff,color:#6526a8
    classDef ordinary fill:#eeeeee,stroke:#cbd5e1,color:#444444
    class Launcher,Network,Chips,AudioContracts,MediaAnalysis independent
    class SDK,MediaEngine,MediaFileSystems media
    class App,Updater executable
    class Sega,Acorn,Modules,VideoPresentation,Updates,Infrastructure,AudioPresentation ordinary
    linkStyle 20 stroke:#ff3333,stroke-width:3px
```

- **Vert** : projets indépendants.
- **Bleu** : SDK et moteurs de gestion des médias.
- **Violet** : applications exécutables, hors Launcher.
- **Flèche rouge** : dépendance directe Sega → MediaEngine à retirer au profit du SDK.

## Règle à respecter

```mermaid
flowchart TB
    Modules["Emulation.xxx"] --> SDK["Emulation (SDK)"]
    SDK --> Chips
    SDK --> MediaEngine
    SDK --> Network
    SDK --> AudioContracts["Audio.Contracts"]
```

Chips et MediaEngine restent indépendants l’un de l’autre. Emulation raccorde les contrôleurs matériels et les médias. Les modules passent par le SDK pour les opérations MediaEngine ; les accès directs historiques de Sega sont l’exception à corriger.
