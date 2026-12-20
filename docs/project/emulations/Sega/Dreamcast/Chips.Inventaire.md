# Dreamcast — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Sh4 — Hitachi SH-4 | CPU, FPU, MMU, caches, DMA, timers et interruptions internes. |
| GPU | Holly — NEC / VideoLogic | PowerVR2, Tile Accelerator, bus système, DMA, interruptions et interfaces intégrées. |
| GPU | PowerVr2 — module graphique interne de Holly | Rasterisation, textures et traitement des commandes graphiques. |
| Audio | AICA — Yamaha | ARM7, DSP audio, synthèse PCM/ADPCM, timers et interruptions. |
| CPU | Arm7Di (module ARM7 intégré à AICA) | Cœur ARM7 interne à AICA, sous Modules/ARM/ARM7DI. |
| Controller | Chip3156137 — Sega 315-6137 | Interface d’accès aux registres du modem et signal de réinitialisation du modem. |
| Controller | GAPS — Sega, extension BBA | Pont G2 vers PCI ; fabricant du silicium non identifié. |
| Network | RTL8139 — Realtek, extension BBA | MAC Ethernet, DMA et registres PCI. |
| Network | R6785 — Rockwell, modem selon équipement | Contrôle du modem et interface de communication. |
| Memory | Flash — modèle générique de flash BIOS/configuration | Commandes flash et stockage non volatil ; référence dépendante de la carte. |

## Appartenance matérielle

Les modules ARM7DI et DSP appartiennent à AICA ; le module PowerVR2 appartient à Holly. Leurs consommateurs passent par les API des puces propriétaires. Les backends de rendu hôte ne représentent pas des circuits externes.

## Relecture des appartenances et raccordements

- `Audio/Yamaha/AICA/Services/Aica.Interface.State.cs`, `AicaRtc.cs` et `SoundGenerator/AicaSoundGenerator.Mixer.cs` accèdent encore à des types SH-4 pour la plateforme, le rollback et les diagnostics : fournir ces données par le raccordement machine.
- `Audio/Yamaha/SCSP/` ne concerne pas la Dreamcast : ne pas y déplacer le DSP AICA.
- `Controllers/NEC/Holly/Modules/PowerVR2/` contient encore des accès SH-4, et des consommateurs importent directement ce module. Le déplacement physique est fait ; l’encapsulation des appels par Holly et le routage machine restent à terminer.
- `Controllers/Sega/GAPS/Services/Gaps.cs` conserve un `IRtl8139` et appelle ses ports PCI : faire transiter ces opérations par le raccordement BBA de la machine, avec un contrat de bus du GAPS.
- `CPU/Hitachi/SH4/` contient encore des accès AICA/PowerVR2 et des services Dreamcast. Les transferts inter-puces et la politique de la carte doivent revenir au raccordement Dreamcast.
- La gestion des fichiers BIOS/NVRAM, les partitions firmware et les modèles mémoire associés appartiennent à `Machines/Dreamcast/Hardware/Firmware/`. Ces modèles logiciels ne constituent pas une identification du silicium flash monté sur une carte donnée.
- L’ARM7 est déplacé sous `Audio/Yamaha/AICA/Modules/ARM/ARM7DI/`. Les références source sont actualisées ; ce déplacement n’est pas une validation du frontend dynarec.

## Corrections effectuées

- Les entrées de compatibilité AICA sont fournies par la machine à partir des API publiques SH4 ; l’initialisation ne consulte plus Sh4Configuration ni Sh4DreamcastRuntime.

- Les six fichiers Dreamcast auparavant sous `Chips/Memory/Flash/` sont déplacés dans le matériel firmware de la machine, avec noms à points. Le code de stockage, les schémas de partitions et les formats d’état sont conservés. Les accès RTC et diagnostics passent par les API publiques des puces ; aucune référence à une classe interne SH-4/AICA n’est nécessaire à ces fichiers.

- ARM7 déplacé sous `Audio/Yamaha/AICA/Modules/ARM/ARM7DI/`, avec les namespaces et noms de fichiers actualisés.
- PowerVR2 déplacé sous `Controllers/NEC/Holly/Modules/PowerVR2/`. SegaEmu n’importe plus ce module : configuration, mémoire et cycle de vie passent par l’API de Holly. Les contrats de présentation graphique appartiennent à cette API.
- Les entrées machine utilisées par AICA sont fournies par `AicaHostInputs` ; AICA n’appelle plus les types SH-4 pour ces entrées ou ses diagnostics.
- GAPS utilise son contrat `IGapsPciBus`, implémenté par le montage BBA. Le pont ne possède plus de référence RTL8139.
- L’horloge audio est déplacée dans `Dreamcast.Audio.Clock.cs`, avec son calibrage dans les constantes machine. Les mises à jour ARM7/RTC passent par l’API AICA.
- Les mappings externes des zones vidéo, RAM et périphériques sont déplacés dans `Dreamcast.Memory.Areas.cs`. Les fautes sur les mémoires de périphériques et les transferts de store queue sont routés par `ISh4MemoryMap` et la machine vers Holly.
- Les accès du contexte graphique aux types de plateforme et d’ordonnancement SH-4 sont remplacés par des entrées publiques fournies par la machine. Aucun test ni build exécuté.
- Les diagnostics du module graphique passent par Holly, puis par les callbacks raccordés par Dreamcast. Les appels directs à `Sh4HostRuntime.Verify/Die` sont retirés ; les informations de provenance des diagnostics sont conservées et les callbacks sont détachés lors de la fermeture graphique.
- Le scheduler graphique passe par `IHollyClock`, fourni par Dreamcast avec le compteur de cycles. Le module graphique n’importe plus `Sh4Scheduler` pour enregistrer ses événements ou calculer ses échéances.
- La taille et le masque de mémoire vidéo ainsi que les capacités graphiques du montage sont fournis à Holly par `HollyGraphicsHardware`, avant les mappings. Les modules graphiques ne lisent plus la plateforme du SH-4 pour ces valeurs.
- Le contenu courant, l’avance rapide, les chemins de stockage, la traduction et les transitions d’arrondi hôte sont fournis par `HollyGraphicsHostInputs`. Les changements d’arrondi utilisent les opérations existantes du CPU via deux points d’entrée publics, raccordés par la machine. Aucun type SH-4 n’est désormais référencé dans les sources de Holly.

- Le helper `Sh4VirtualMemory` est interne. Les mappings, leur libération, les protections de pages et le retrait des tags passent par les points d’entrée de `Sh4Machine`, avec son contrat `MemoryMapping`. Le layout du contrat et les opérations de mémoire hôte sont conservés. Aucun build ni test exécuté.
- Le watcher RAM est interne au SH-4. La Dreamcast utilise les operations publiques de suivi RAM et les contrats `Sh4Machine.MemoryWatcher`/`MemoryWatchPage` pour les autres regions, sans importer le helper interne. Algorithmes de protection et de copie conserves ; aucun build ni test execute.

## Sources du montage


- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs`
- `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Aica.Machine.cs`
- `src/RetroMediaLab.Chips/Controllers/NEC/Holly/Services/Holly.cs`

