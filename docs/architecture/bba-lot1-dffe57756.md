# Sega BBA — premier lot architectural après dffe57756
- [x] 1. Conserver la référence et les validations avant déplacement.
  - [x] Créer `docs/architecture/bba-lot1-dffe57756.md` : demande originale intégrale, plan ordonné, résultats et limites.
  - [x] Créer `artifacts/bba-lot1/results` et `before/{Debug,Release}` : références binaires Chips actuelles et journaux de comparaison.
  - [x] Créer un banc temporaire `artifacts/bba-lot1/bench/Bba.Architecture.Bench.cs` et son projet : exercer les registres GAPS/RTL, DMA, trames RX/TX, EEPROM et sauvegarde/restauration via les API réelles ; conserver traces/états avant changement, puis supprimer le banc après validation.
- [x] 2. Extraire et découper le RTL8139 sans changer ses algorithmes.
  - [x] Créer les fichiers de constantes, contrats et fonctions sous `src/RetroMediaLab.Chips/Network/Realtek/RTL8139/{Constants,Contracts,Functions}` suivant la nomenclature fournie : répartir les déclarations existantes, conserver l’état EEPROM interne et l’ordre de sérialisation.
  - [x] Créer `Interfaces/IRtl8139.cs` et `IRtl8139.Bus.cs` : raccordements DMA, IRQ, trames, horloge/événements et état du scheduler ; aucune dépendance Sega/SH-4/Holly/modem dans la puce Realtek.
  - [x] Créer les classes partielles sous `Services/{Bus,Control,Configuration,Eeprom,Interrupts,Pci,Phy,Receive,Registers,State,Timing,Transmit}` : répartir les méthodes dans les fichiers exacts du document, renommer Rtl8139Controller en Rtl8139, remplacer uniquement les raccordements externes.
- [x] 3. Extraire le circuit GAPS.
  - [x] Créer `src/RetroMediaLab.Chips/Controllers/Sega/GAPS/{Constants,Interfaces,Services}` et les sous-fichiers Bus/Control/Dma/Interrupts/Memory/Pci/State indiqués : registres, RAM 32 Kio, DMA et interruption appartenant au pont ; aucune possession du transport réseau hôte.
- [x] 4. Déplacer l’assemblage et raccorder ses consommateurs.
  - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/Bba/Constants/Bba.Constants.cs` et `Services/Bba*.cs` selon le document : assemblage GAPS/RTL, transport, file RX, scheduler et contexte existants.
  - [x] Créer `src/RetroMediaLab.Chips/Controllers/Sega/Modem/Interfaces/IBba.Peripheral.cs` et `IBba.Host.cs` : contrat externe du périphérique et accès hôte aux événements, interruption PCI et transport emprunté ; modifier ModemBbaPort pour fournir ce raccordement sans référencer SegaEmu.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/Modem/ModemBbaPort.cs` et les appels HollyArea0/HollySystemBus : contrat de périphérique externe, sans dépendance de Chips vers SegaEmu.
  - [x] Modifier les raccordements DreamcastNetwork et le cycle de vie Dreamcast dans SegaEmu : lier le nouveau BBA, préserver initialisation/reset/arrêt et format de sauvegarde.
  - [x] Supprimer les quatre anciens fichiers sous `src/RetroMediaLab.Chips/Controllers/Sega/Bba` après correction de toutes les références.
- [x] 5. Valider puis nettoyer.
  - [x] Modifier les nouveaux fichiers GAPS/RTL/BBA : verifier les corps deplaces, corriger leur indentation, detacher le RTL du GAPS lors de Term(), et adapter le banc temporaire au nouveau peripherique et au binaire SegaEmu.
  - [x] Créer les journaux Debug/Release de compilation ciblée Chips/SegaEmu et comparer les mêmes traces/états/trames à la référence avant déplacement ; réutiliser les contrôles existants pertinents, sans campagne générale ni optimisation.
  - [x] Modifier ce rapport : bilan du découpage, indépendance des composants et formats d’états conservés, résultats chiffrés des comparaisons pertinentes, limites EEPROM reportées.
  - [x] Supprimer `artifacts/bba-lot1/bench` et les copies binaires temporaires après conservation des preuves et vérification des chemins ; conserver uniquement les résultats utiles.

## Demande originale

# **Audit architectural — Sega BBA**

Référence : commit [`dffe57756`](https://github.com/overthetop78/Retro-Media-Lab/commit/dffe577568f8deba169cb04bd478e4c998996ab0?utm_source=chatgpt.com).

## **1. Emplacement et nom : incorrects**

Le dossier actuel contient quatre fichiers :

| Fichier                          | Taille     |
| -------------------------------- | ---------- |
| `BroadbandAdapter.cs`            | 12,9 Ko    |
| `BroadbandAdapter.Contracts.cs`  | 677 octets |
| `Rtl8139Controller.cs`           | 55,5 Ko    |
| `Rtl8139Controller.Contracts.cs` | 2,7 Ko     |

Il mélange plusieurs éléments matériels différents.

| Élément     | Fabricant    | Nature                         |
| ----------- | ------------ | ------------------------------ |
| BBA         | Sega         | Adaptateur réseau complet      |
| GAPS        | Sega         | Pont matériel vers PCI         |
| RTL8139     | Realtek      | Contrôleur Ethernet            |
| EEPROM 9346 | À déterminer | Mémoire série de configuration |

**BBA n'est pas une puce.** C'est un assemblage matériel, comme les cartes Acorn que nous avons précédemment sorties de `Chips`.

Le RTL8139 n'est pas non plus une puce Sega : il appartient à Realtek.

Il existe déjà une catégorie `RetroMediaLab.Chips/Network`, utilisée notamment par le Motorola MC6854. C'est donc là que doit être placé le RTL8139.

Les références matérielles confirment que le BBA HIT-0400 contient un **Realtek RTL8139C** et un circuit Sega **GAPS**, assurant la liaison G2/PCI.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://dreamcast.wiki\&sz=32)

dreamcast.wiki+1



## **2. Emplacements cibles**

```
src/RetroMediaLab.Chips/
├── Network/
│   └── Realtek/
│       └── RTL8139/
└── Controllers/
    └── Sega/
        └── GAPS/

src/RetroMediaLab.Emulation.Sega/
└── Emulators/
    └── SegaEmu/
        └── Machines/
            └── Dreamcast/
                └── Hardware/
                    └── Bba/
```

Le pont GAPS reste dans `Chips`, puisqu'il représente un véritable circuit intégré. L'assemblage BBA, lui, rejoint SegaEmu.

Le RTL8139 ne doit plus dépendre directement du BBA, du SH-4, de Holly ou du modem Sega.

## **3. Découpage complet du RTL8139**

Le fichier actuel `Rtl8139Controller.cs` contient **1 467 lignes**. Il faut le transformer en classe partielle et répartir ses responsabilités.

Je supprimerais le suffixe `Controller` : la référence `Rtl8139` suffit à identifier la puce.

```
Network/Realtek/RTL8139/
├── Constants/
│   ├── Rtl8139.Constants.cs
│   ├── Rtl8139.Register.Constants.cs
│   ├── Rtl8139.Command.Constants.cs
│   ├── Rtl8139.Configuration.Constants.cs
│   ├── Rtl8139.Interrupt.Constants.cs
│   ├── Rtl8139.Receive.Constants.cs
│   ├── Rtl8139.Transmit.Constants.cs
│   ├── Rtl8139.Eeprom.Constants.cs
│   ├── Rtl8139.Pci.Constants.cs
│   ├── Rtl8139.Phy.Constants.cs
│   ├── Rtl8139.Revision.Constants.cs
│   └── Rtl8139.Timing.Constants.cs
├── Contracts/
│   ├── Rtl8139.State.cs
│   ├── Rtl8139.Eeprom.State.cs
│   ├── Rtl8139.Nic.Configuration.cs
│   ├── Rtl8139.Pci.Device.cs
│   ├── Rtl8139.Pci.Region.cs
│   └── Rtl8139.Memory.Region.cs
├── Interfaces/
│   ├── IRtl8139.cs
│   └── IRtl8139.Bus.cs
├── Functions/
│   ├── Rtl8139.Bit.Functions.cs
│   └── Rtl8139.Crc.Functions.cs
└── Services/
    ├── Rtl8139.cs
    ├── Bus/
    │   ├── Rtl8139.Bus.Read.cs
    │   └── Rtl8139.Bus.Write.cs
    ├── Control/
    │   ├── Rtl8139.Control.Reset.cs
    │   └── Rtl8139.Control.Command.cs
    ├── Configuration/
    │   └── Rtl8139.Configuration.cs
    ├── Eeprom/
    │   ├── Rtl8139.Eeprom.Command.cs
    │   ├── Rtl8139.Eeprom.Clock.cs
    │   └── Rtl8139.Eeprom.Signals.cs
    ├── Interrupts/
    │   ├── Rtl8139.Interrupt.cs
    │   ├── Rtl8139.Interrupt.Mask.cs
    │   └── Rtl8139.Interrupt.Status.cs
    ├── Pci/
    │   ├── Rtl8139.Pci.Configuration.cs
    │   └── Rtl8139.Pci.Bar.cs
    ├── Phy/
    │   ├── Rtl8139.Phy.Reset.cs
    │   ├── Rtl8139.Phy.Control.cs
    │   ├── Rtl8139.Phy.Status.cs
    │   └── Rtl8139.Phy.Link.cs
    ├── Receive/
    │   ├── Rtl8139.Receive.cs
    │   ├── Rtl8139.Receive.Buffer.cs
    │   ├── Rtl8139.Receive.Ring.cs
    │   └── Rtl8139.Receive.Configuration.cs
    ├── Registers/
    │   ├── Rtl8139.Register.Read.Byte.cs
    │   ├── Rtl8139.Register.Read.Word.cs
    │   ├── Rtl8139.Register.Read.Dword.cs
    │   ├── Rtl8139.Register.Write.Byte.cs
    │   ├── Rtl8139.Register.Write.Word.cs
    │   └── Rtl8139.Register.Write.Dword.cs
    ├── State/
    │   ├── Rtl8139.Context.Capture.cs
    │   └── Rtl8139.Context.Restore.cs
    ├── Timing/
    │   └── Rtl8139.Timing.Timer.cs
    └── Transmit/
        ├── Rtl8139.Transmit.cs
        ├── Rtl8139.Transmit.Frame.cs
        ├── Rtl8139.Transmit.Descriptor.cs
        ├── Rtl8139.Transmit.Register.cs
        └── Rtl8139.Transmit.Configuration.cs
```

### **Répartition des méthodes existantes**

| Méthodes actuelles                                                                         | Fichier de destination                 |
| ------------------------------------------------------------------------------------------ | -------------------------------------- |
| `Init`, `Realize`, `Destroy`, `Unrealize`                                                  | `Rtl8139.cs`                           |
| `DecodeEepromCommand`                                                                      | `Rtl8139.Eeprom.Command.cs`            |
| `ShiftEepromClock`                                                                         | `Rtl8139.Eeprom.Clock.cs`              |
| `GetEepromWire`, `SetEepromWire`                                                           | `Rtl8139.Eeprom.Signals.cs`            |
| `UpdateIrq`                                                                                | `Rtl8139.Interrupt.cs`                 |
| `CanReceive`, `Receive`, `DoReceive`                                                       | `Rtl8139.Receive.cs`                   |
| `WriteReceiveBuffer`                                                                       | `Rtl8139.Receive.Buffer.cs`            |
| `ResetReceiveRing`, `RxWrap`, `IsReceiveBufferEmpty`                                       | `Rtl8139.Receive.Ring.cs`              |
| `ResetPhy`                                                                                 | `Rtl8139.Phy.Reset.cs`                 |
| `Reset`                                                                                    | `Rtl8139.Control.Reset.cs`             |
| `ReadChipCommand`, `WriteChipCommand`                                                      | `Rtl8139.Control.Command.cs`           |
| `ConfigWritable`, `ReadConfig*`, `WriteConfig*`, `ReadCfg9346`, `WriteCfg9346`             | `Rtl8139.Configuration.cs`             |
| `ReadBasicModeControl`, `WriteBasicModeControl`                                            | `Rtl8139.Phy.Control.cs`               |
| `ReadBasicModeStatus`, `WriteBasicModeStatus`, `ReadCscr`                                  | `Rtl8139.Phy.Status.cs`                |
| `ScheduledLinkChange`                                                                      | `Rtl8139.Phy.Link.cs`                  |
| `ReadTxConfig`, `WriteTxConfig`, `WriteTxConfigByte`                                       | `Rtl8139.Transmit.Configuration.cs`    |
| `ReadRxConfig`, `WriteRxConfig`                                                            | `Rtl8139.Receive.Configuration.cs`     |
| `TransferFrame`                                                                            | `Rtl8139.Transmit.Frame.cs`            |
| `Transmit`, `TransmitterEnabled`                                                           | `Rtl8139.Transmit.cs`                  |
| `TransmitOne`                                                                              | `Rtl8139.Transmit.Descriptor.cs`       |
| `ReadTxRegister`, `ReadTxSummary`, `WriteTxStatus`, `ReadTxAddress`, `WriteTxAddress`      | `Rtl8139.Transmit.Register.cs`         |
| `ReadRxBuffer*`, `WriteRxBuffer*`                                                          | `Rtl8139.Receive.Buffer.cs`            |
| `ReadInterruptMask`, `WriteInterruptMask`                                                  | `Rtl8139.Interrupt.Mask.cs`            |
| `ReadInterruptStatus`, `WriteInterruptStatus`, `ReadMultiInterrupt`, `WriteMultiInterrupt` | `Rtl8139.Interrupt.Status.cs`          |
| `ReadByte`, `ReadWord`, `ReadDword`                                                        | Fichiers Register.Read correspondants  |
| `WriteByte`, `WriteWord`, `WriteDword`                                                     | Fichiers Register.Write correspondants |
| `ReadPort`                                                                                 | `Rtl8139.Bus.Read.cs`                  |
| `WritePort`                                                                                | `Rtl8139.Bus.Write.cs`                 |
| `SetNextTimer`, `TimerExpired`                                                             | `Rtl8139.Timing.Timer.cs`              |
| `Serialize`                                                                                | `Rtl8139.Context.Capture.cs`           |
| `Deserialize`                                                                              | `Rtl8139.Context.Restore.cs`           |

## **4. Découpage du circuit Sega GAPS**

Extraire les fonctions matérielles actuellement présentes dans `BroadbandAdapter.cs`.

```
Controllers/Sega/GAPS/
├── Constants/
│   ├── Gaps.Constants.cs
│   ├── Gaps.Memory.Constants.cs
│   └── Gaps.Register.Constants.cs
├── Interfaces/
│   └── IGaps.cs
└── Services/
    ├── Gaps.cs
    ├── Bus/
    │   ├── Gaps.Bus.Read.cs
    │   └── Gaps.Bus.Write.cs
    ├── Control/
    │   └── Gaps.Control.Reset.cs
    ├── Dma/
    │   ├── Gaps.Dma.Read.cs
    │   └── Gaps.Dma.Write.cs
    ├── Interrupts/
    │   └── Gaps.Interrupt.cs
    ├── Memory/
    │   ├── Gaps.Memory.Read.cs
    │   └── Gaps.Memory.Write.cs
    ├── Pci/
    │   └── Gaps.Pci.Configuration.cs
    └── State/
        ├── Gaps.Context.Capture.cs
        └── Gaps.Context.Restore.cs
```

Le GAPS doit posséder ses registres, sa RAM de 32 Kio et sa gestion DMA. Il ne doit pas posséder directement le transport réseau hôte.

## **5. Assemblage BBA dans SegaEmu**

```
RetroMediaLab.Emulation.Sega/
└── Emulators/SegaEmu/Machines/Dreamcast/
    └── Hardware/Bba/
        ├── Constants/
        │   └── Bba.Constants.cs
        └── Services/
            ├── Bba.cs
            ├── Bba.Control.cs
            ├── Bba.Network.cs
            ├── Bba.Network.Receive.cs
            ├── Bba.Network.Transmit.cs
            ├── Bba.Interrupt.cs
            ├── Bba.Timing.cs
            └── Bba.Context.cs
```

Cet assemblage raccorde les différents composants.

Dreamcast — bus G2 / Holly

**Sega BBA — HIT-0400**

Assemblage dans SegaEmu

**Sega GAPS**

Pont G2/PCI et RAM

**Realtek RTL8139C**

Contrôleur Ethernet

Transport réseau hôte

## **6. Dépendances incorrectes à supprimer**

Le RTL8139 appelle actuellement directement :

```
BroadbandAdapter.SetPciIrq(...)
BroadbandAdapter.WritePciDma(...)
BroadbandAdapter.ReadPciDma(...)
BroadbandAdapter.SendPacket(...)
BroadbandAdapter.NetCrc32(...)
BroadbandAdapter.RegisterPciBar(...)

Sh4DreamcastRuntime.Scheduler
```

Ce sont des dépendances inappropriées pour une puce générique Realtek.

Il faut définir des contrats de raccordement pour le DMA, les interruptions, les trames Ethernet et l'horloge.

**Attention :** déplacer le BBA dans SegaEmu nécessite aussi de remplacer ses appels depuis Chips par un contrat de périphérique externe, sans créer de dépendance circulaire entre projets.

## **7. Travail à effectuer pour ce premier lot**

- Déplacer, découper et renommer les fichiers.
- Supprimer les dépendances directes du RTL8139 vers Sega et Hitachi.
- Séparer l'assemblage BBA du circuit GAPS.
- Conserver les formats de sauvegarde existants.
- Compiler Chips et SegaEmu en Debug et Release.
- Comparer les états et les échanges réseau avant/après.

L'EEPROM 9346 devra être examinée séparément pour déterminer sa référence exacte et si elle mérite sa propre implémentation dans `Memory`.

**Ne pas commencer les optimisations pour le moment.** Cette architecture cible résulte de la lecture des quatre fichiers existants. Aucun fichier n'a été modifié.

## Préparation de la référence
- [x] Modifier `artifacts/bba-lot1/bench/Bba.Architecture.Bench.cs` : réserver et initialiser les mappings du contexte SH-4 avant son scheduler, puis libérer cet espace acquis dans finally ; le premier essai échouait avant accès BBA sur SchedulerNext non lié. Conserver le journal initial, ne modifier aucune production.

- [x] Modifier `artifacts/bba-lot1/bench/Bba.Architecture.Bench.csproj` : déclarer la même dépendance System.IO.Hashing 10.0.0 que Chips ; une référence binaire de bibliothèque seule ne copie pas ses packages transitifs. Rejouer le même banc, aucun changement de production.

- [x] Modifier `artifacts/bba-lot1/bench/Bba.Architecture.Bench.cs` : vérifier explicitement les octets de la trame TX capturée et la copie DMA RX, puis relever aussi les registres Word/Dword avant déplacement ; conserver ces seules références finales Debug/Release.

Référence finale obtenue avant tout changement de production : **289 relevés identiques Debug/Release**, un paquet TX de 96 octets strictement identique au DMA source, un paquet RX dont l’en-tête et les 96 octets en RAM sont vérifiés, accès RAM avec rebouclage/offset, registres Byte/Word/Dword, état EEPROM et trois restaurations binaires strictes. État de **34506 octets**, SHA-256 41E33560EE4C835B945CE7420D98E33334B458FF7756DFF030D7256A668E3608. Journaux reference-{Debug,Release}.jsonl. Le callback RX réel est appelé par le banc après injection dans la file ; ce contrôle n’est pas présenté comme un test de transport réseau réel ni de délais du scheduler. Initialisation et libération de l’espace SH-4 dans finally, transport factice sans socket/thread, chaque exécution terminée code 0. Premiers échecs uniquement dans la préparation du banc (contexte non lié puis dépendance de package non copiée), journaux conservés. Référence enregistrée avant modification du code de production.

## Résultat du premier lot

- BBA déplacé dans `Emulation.Sega/.../Dreamcast/Hardware/Bba` : transport emprunté, file RX, MAC, événements et assemblage GAPS/RTL8139.
- RTL8139 déplacé dans `Chips/Network/Realtek/RTL8139`, renommé `Rtl8139` et réparti par responsabilité. Les 82 méthodes originales sont conservées ; les accès externes passent par `IRtl8139Bus`. Aucune référence Sega, SH-4, Holly ou modem dans cette puce.
- GAPS extrait dans `Chips/Controllers/Sega/GAPS` : registres, RAM de 32 Kio, DMA, fenêtre PCI et interruption. Le reset du périphérique est notifié à l’assemblage, sans accès au transport.
- `IBbaPeripheral` et `IBbaHost` raccordent Holly et le BBA externe. Chips ne référence pas SegaEmu. L’ordre d’enregistrement des événements reste RTL puis RX.
- L’arrêt libère les événements dans les blocs finally, vide la file et détache le contrôleur du GAPS. Le transport appartient toujours à son hôte.

### Validation avant/après

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation Chips et SegaEmu | OK, 0 erreur | OK, 0 erreur |
| Relevés identiques | 289/289 | 289/289 |
| Trame TX | 96 octets identiques | 96 octets identiques |
| Trame RX et en-tête DMA | Identiques | Identiques |
| Taille de contexte | 34 506 → 34 506 octets | 34 506 → 34 506 octets |
| Restaurations successives | 3/3 strictement identiques | 3/3 strictement identiques |

SHA-256 du contexte avant/après dans les deux builds :
`41E33560EE4C835B945CE7420D98E33334B458FF7756DFF030D7256A668E3608`.

Les accès RAM avec rebouclage et offset, les registres Byte/Word/Dword, la trame transmise, les données DMA reçues et l’état EEPROM sont comparés. Les champs et l’ordre du format binaire sont conservés. Les traces finales sont strictement égales aux références, y compris les appels Start/Stop du transport factice.

Preuves conservées dans `artifacts/bba-lot1/results/` : `reference-{Debug,Release}.jsonl`, `final-{Debug,Release}.jsonl`, `build-final-{Debug,Release}.log` et les journaux intermédiaires de préparation. Aucun test permanent ajouté.

Aucune optimisation ni mesure FPS demandée pour ce lot : aucun gain de performances revendiqué. Aucun jeu ni transport réseau réel validé ici. Le callback RX réel est déclenché par le banc ; cela ne vérifie pas le délai des événements en machine complète. La référence exacte de l’EEPROM 9346 reste reportée. Les avertissements hors périmètre ne sont pas traités dans ce lot ; aucun avertissement ne vise les nouveaux fichiers RTL8139/GAPS/BBA.
