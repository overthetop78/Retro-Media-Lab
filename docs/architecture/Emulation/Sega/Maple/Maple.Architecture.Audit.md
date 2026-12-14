## **1. Identification matérielle du Maple**

**Maple n'est pas une puce indépendante.** C'est un bus de communication dont le contrôleur matériel est intégré à l'ASIC **Holly (CLX)** de la Dreamcast.

Il gère notamment :

- Les registres matériels Maple.
- Les transferts DMA.
- Les déclenchements logiciels et matériels.
- Les interruptions.
- La communication avec les périphériques.

Le pilote Linux Dreamcast confirme notamment les registres DMA situés à partir de `0xA05F6C00`.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.portthepast.com\&sz=32)

REFORGE+1



Il faut donc distinguer le **contrôleur matériel Maple**, qui appartient bien à `RetroMediaLab.Chips`, des périphériques qui communiquent avec lui.

## **2. Vérification du dépôt RML**

J'ai retrouvé le dépôt et la bonne branche :

- [Retro-Media-Lab — osd-support](https://github.com/overthetop78/Retro-Media-Lab/tree/osd-support?utm_source=chatgpt.com)
- Commit : `9e0a3490194f3d42ac4c8c57c1667c95c5f7bea0`
- Dossier Maple : **26 fichiers C#**.

Et il y a une particularité importante : **le véritable contrôleur DMA Maple est déjà correctement placé dans Holly !**

```
Controllers/Sega/Holly/
├── Constants/
│   └── Holly.Maple.Constants.cs
├── Enums/
│   └── Holly.Maple.Pattern.cs
└── Services/Maple/
    ├── Holly.Maple.Dma.Context.cs
    ├── Holly.Maple.Dma.Control.cs
    ├── Holly.Maple.Dma.State.cs
    ├── Holly.Maple.Dma.Timing.cs
    └── Holly.Maple.Dma.Transfer.cs
```

Ces sept fichiers ne sont pas à déplacer.

En revanche, le dossier `Controllers/Sega/Maple` mélange le protocole de communication, les périphériques, la configuration des machines, le JVS, le RFID et les interfaces avec l'hôte.

Le plus gros problème de classement est `MapleJvs.cs` : **86 897 octets, plus de 2 200 lignes**, avec de nombreuses classes représentant des cartes électroniques différentes.

## **3. Organisation cible**

Je conserverais le protocole Maple dans `Chips`, car il est partagé entre Dreamcast, Naomi et Atomiswave et utilisé directement par Holly.

En revanche, la configuration des machines et les implémentations spécifiques aux périphériques doivent rejoindre `SegaEmu`.

### **A. Partie commune — Chips**

```
RetroMediaLab.Chips/
└── Controllers/Sega/Maple/
    ├── Constants/
    ├── Contracts/
    ├── Enums/
    ├── Interfaces/
    └── Services/
        ├── Bus/
        ├── Devices/
        └── Protocol/
```

Déplacements et renommages :

| Fichier actuel             | Destination relative à Maple              |
| -------------------------- | ----------------------------------------- |
| `MapleProtocol.cs`         | `Constants/Maple.Protocol.Constants.cs`   |
| `MapleDeviceType.cs`       | `Enums/Maple.Device.Type.cs`              |
| `Interfaces/IMaple.Bus.cs` | Inchangé                                  |
| `MapleDevice.cs`           | `Services/Devices/Maple.Device.Helper.cs` |
| `MapleDevice.Contracts.cs` | Fusionner avec le précédent               |
| `Maple.Devices.Common.cs`  | À découper                                |

Dans `Maple.Devices.Common.cs` :

- `PortCount` → `Constants/Maple.Bus.Constants.cs`
- `Swap32()` → `Services/Protocol/Maple.Protocol.Endianness.cs`
- `LimitJoystickMagnitude()` → partie périphériques de SegaEmu.

### **B. Découpage de&#x20;**`Maple.Devices.Contracts.cs`

Ce fichier contient beaucoup plus que des contrats.

| Classe ou contenu actuel                          | Nouveau fichier                         |
| ------------------------------------------------- | --------------------------------------- |
| `MapleMessage`                                    | `Contracts/Maple.Message.cs`            |
| `MapleDevice`                                     | `Services/Devices/Maple.Device.cs`      |
| `MapleBase` — champs et méthodes principales      | `Services/Devices/Maple.Base.cs`        |
| `W8`, `W16`, `W32`, `WBytes`, `WString`           | `Services/Protocol/Maple.Base.Write.cs` |
| `R8`, `R16`, `R32`, `RBytes`, `Skip`, `ReadCount` | `Services/Protocol/Maple.Base.Read.cs`  |
| `Dma`, `RawDma`                                   | `Services/Devices/Maple.Base.Dma.cs`    |
| `MapleBaseMie`                                    | À déplacer avec MIE                     |
| `MapleMie`                                        | À déplacer avec MIE                     |
| `MapleRfidReaderWriter`                           | À déplacer avec RFID                    |

Attention : `MapleDevice` contient actuellement une dépendance vers `MapleConfigMap`. Il faudra traiter cette dépendance avant de séparer les projets, sans introduire de référence circulaire.

## **4. Partie spécifique aux machines**

Dossier cible proposé :

```
RetroMediaLab.Emulation.Sega/
└── Emulators/SegaEmu/
    └── Hardware/
        └── Maple/
            ├── Constants/
            ├── Contracts/
            ├── Enums/
            ├── Interfaces/
            └── Services/
                ├── Configuration/
                ├── Control/
                ├── Devices/
                ├── Host/
                ├── Input/
                ├── Link/
                └── State/
```

Cet emplacement permet de partager les implémentations entre Dreamcast, Naomi et Atomiswave.

### **A. Énumérations et constantes**

| Ancien fichier                          | Nouveau fichier                           |
| --------------------------------------- | ----------------------------------------- |
| `AtomiswaveKey.cs`                      | `Enums/Maple.Atomiswave.Key.cs`           |
| `DreamcastKey.cs`                       | `Enums/Maple.Dreamcast.Key.cs`            |
| `PlainJoystickAxis.cs`                  | `Enums/Maple.Joystick.Axis.cs`            |
| `PlainJoystickTrigger.cs`               | `Enums/Maple.Joystick.Trigger.cs`         |
| `Maple.Devices.Atomiswave.Constants.cs` | `Constants/Maple.Atomiswave.Constants.cs` |
| `Maple.Devices.Naomi.Constants.cs`      | `Constants/Maple.Naomi.Constants.cs`      |

### **B. Découpage de&#x20;**`Maple.Configuration.Contracts.cs`

| Type actuel          | Nouveau fichier                             |
| -------------------- | ------------------------------------------- |
| `PlainJoystickState` | `Contracts/Maple.Joystick.State.cs`         |
| `MapleInputState`    | `Contracts/Maple.Input.State.cs`            |
| `MapleConfigMap`     | `Services/Input/Maple.Configuration.Map.cs` |

Les structures de coordonnées internes à `MapleInputState` restent dans le même fichier.

### **C. Découpage de&#x20;**`Maple.Configuration.cs`

14 341 octets actuellement.

| Nouveau fichier                                            | Méthodes à extraire                              |
| ---------------------------------------------------------- | ------------------------------------------------ |
| `Services/Input/Maple.Configuration.Map.cs`                | `PlayerNumber`, `GetBtFromSgn`                   |
| `Services/Input/Maple.Input.Joystick.cs`                   | `GetInput`                                       |
| `Services/Input/Maple.Input.Pointer.cs`                    | `GetAbsCoordinates`, `GetMouseInput`             |
| `Constants/Maple.Atomiswave.Mapping.cs`                    | `AtomiswaveButtons`, `AtomiswaveLightGunButtons` |
| `Services/Configuration/Maple.Configuration.cs`            | `GetPortCount`, `InputState`                     |
| `Services/Configuration/Maple.Configuration.Dreamcast.cs`  | `CreateDreamcastDevices`                         |
| `Services/Configuration/Maple.Configuration.Naomi.cs`      | `CreateNaomiDevices`, `GetMieDevice`             |
| `Services/Configuration/Maple.Configuration.Atomiswave.cs` | `CreateAtomiswaveDevices`, `AtomiswaveCoinChute` |
| `Services/Control/Maple.Devices.Control.cs`                | `Create`, `CreateDevices`, `DestroyDevices`      |
| `Services/State/Maple.Devices.State.cs`                    | `SerializeDevices`, `DeserializeDevices`         |
| `Services/State/Maple.Vmu.Digest.cs`                       | `VmuDigest`                                      |

### **D. Découpage de&#x20;**`Maple.Devices.cs`

| Contenu actuel                 | Nouveau fichier                                                             |
| ------------------------------ | --------------------------------------------------------------------------- |
| Identifiants et noms Sega      | `Constants/Maple.Device.Identity.cs`                                        |
| Masques des boutons            | `Constants/Maple.Controller.Constants.cs`                                   |
| `MutualExclusion`              | `Services/Input/Maple.Input.Buttons.cs`                                     |
| `MapleDevice.Setup`, `Dispose` | Partie commune `Maple.Device.cs`, après résolution de sa dépendance         |
| `MapleBase.RelayMapleLink`     | `Services/Link/Maple.Base.Link.cs`, emplacement définitif selon dépendances |
| `MapleSegaController`          | `Services/Devices/Maple.Sega.Controller.cs`                                 |
| `MapleAtomiswaveController`    | `Services/Devices/Maple.Atomiswave.Controller.cs`                           |
| `MapleLightGun`                | `Services/Devices/Maple.Light.Gun.cs`                                       |
| `MapleAtomiswaveLightGun`      | `Services/Devices/Maple.Atomiswave.Light.Gun.cs`                            |
| `MapleDevices.Create`          | `Services/Devices/Maple.Device.Factory.cs`                                  |

### **E. Découpage de&#x20;**`Maple.Machine.cs`

| Nouveau fichier                                          | Contenu                                 |
| -------------------------------------------------------- | --------------------------------------- |
| `Contracts/Maple.Peripheral.Command.cs`                  | `MaplePeripheralCommand`                |
| `Contracts/Maple.Peripheral.Frame.cs`                    | `MaplePeripheralFrame`                  |
| `Interfaces/IMaple.Stateful.Peripheral.cs`               | `IMapleStatefulPeripheral`              |
| `Services/Devices/Maple.Hosted.Peripheral.cs`            | `MapleHostedPeripheral`                 |
| `Services/Devices/Maple.External.Peripheral.cs`          | `MapleExternalPeripheral`               |
| `Services/Devices/Maple.External.Raw.Peripheral.cs`      | `MapleExternalRawPeripheral`            |
| `Services/Devices/Maple.External.Stateful.Peripheral.cs` | `MapleExternalStatefulPeripheral`       |
| `Services/Maple.Machine.cs`                              | Déclaration principale                  |
| `Services/Host/Maple.Machine.Binding.cs`                 | Méthodes `Bind*` et résolveurs          |
| `Services/Input/Maple.Machine.Input.cs`                  | Lecture et écriture des entrées         |
| `Services/Configuration/Maple.Machine.Configuration.cs`  | Configuration des ports et du stockage  |
| `Services/Control/Maple.Machine.Control.cs`              | Création, destruction, notifications    |
| `Services/State/Maple.Machine.State.cs`                  | Sérialisation, désérialisation, digests |

### **F. Autres fichiers**

| Ancien fichier                 | Destination                                   |
| ------------------------------ | --------------------------------------------- |
| `Maple.Bus.cs`                 | `Services/Maple.Bus.cs` — raccordement du bus |
| `Maple.Interface.cs`           | `Services/Control/Maple.Interface.cs`         |
| `Maple.Interface.Contracts.cs` | Fusionner avec `Maple.Interface.cs`           |
| `MapleSettings.cs`             | `Services/Configuration/Maple.Settings.cs`    |
| `MapleHostStorage.cs`          | `Services/Host/Maple.Host.Storage.cs`         |

Pour `MapleHostPeripherals.cs`, séparer les trois types :

```
Interfaces/IMaple.Force.Feedback.cs
Services/Host/Maple.Haptics.cs
Services/Host/Maple.Network.Output.cs
```

Pour `MapleArcadeDevices.cs` :

```
Enums/Maple.Arcade.Axis.Type.cs
Contracts/Maple.Arcade.Axis.cs
Contracts/Maple.Arcade.Button.cs
Contracts/Maple.Arcade.Input.Profile.cs
Interfaces/IMaple.Arcade.Devices.cs
Services/Devices/Maple.Arcade.Devices.cs
```

Pour `MapleLink.cs` et `MapleLink.Contracts.cs` :

```
Enums/Maple.Link.Event.cs
Services/Link/Maple.Link.cs
Services/Link/Maple.Link.Registry.cs
Services/Link/Maple.Link.Host.cs
Services/Link/Maple.Link.Events.cs
Services/Link/Maple.Base.Link.cs
Services/Link/Maple.Base.Link.Storage.cs
```

## **5. Découpage de MapleJvs.cs**

C'est le chantier principal. JVS est un standard de communication arcade, et non une puce unique.

Les cartes JVS ne doivent pas être regroupées dans un fichier Maple de 2 200 lignes.

Je propose trois dossiers distincts :

```
SegaEmu/Hardware/
├── Maple/
├── JVS/
└── RFID/
```

### **A. MIE — interface Maple vers JVS**

Extraire les classes `MapleBaseMie`, `MapleMie` et `MapleMieImpl`.

```
Maple/Services/MIE/
├── Maple.Mie.Base.cs
├── Maple.Mie.Base.Dma.cs
├── Maple.Mie.Base.Firmware.cs
├── Maple.Mie.cs
├── Maple.Mie.Implementation.cs
├── Maple.Mie.Configuration.cs
├── Maple.Mie.Jvs.Send.cs
├── Maple.Mie.Jvs.Receive.cs
├── Maple.Mie.Commands.cs
├── Maple.Mie.Eeprom.cs
└── Maple.Mie.State.cs
```

| Méthodes existantes                                           | Destination                  |
| ------------------------------------------------------------- | ---------------------------- |
| `Reply`, `RawDma`, `Dma`                                      | `Maple.Mie.Base.Dma.cs`      |
| `_firmwareRam`, `JvsId` et traitement du firmware             | `Maple.Mie.Base.Firmware.cs` |
| `Create`, constructeur `MapleMieImpl` et sélection des cartes | `Maple.Mie.Configuration.cs` |
| `SendJvsMessage`, `SendJvsMessages`                           | `Maple.Mie.Jvs.Send.cs`      |
| `ReceiveJvsMessages`, `SenseLine`                             | `Maple.Mie.Jvs.Receive.cs`   |
| `Handle86Subcommand`                                          | `Maple.Mie.Commands.cs`      |
| `GetEepromPath`                                               | `Maple.Mie.Eeprom.cs`        |
| `Serialize`, `Deserialize`                                    | `Maple.Mie.State.cs`         |

Les méthodes mixtes telles que `RawDma`, le constructeur et `Handle86Subcommand` doivent initialement rester entières. Leur découpage interne détaillé doit être contrôlé séparément.

### **B. Protocole JVS commun**

La classe `JvsIoBoard` se trouve actuellement en deux parties dans `MapleJvs.cs`, aux lignes 73 et 1554.

```
JVS/Services/
├── Jvs.Io.Board.cs
├── Jvs.Io.Board.Mapping.cs
├── Jvs.Io.Board.Digital.cs
├── Jvs.Io.Board.Analog.cs
├── Jvs.Io.Board.Light.Gun.cs
├── Jvs.Io.Board.Encoder.cs
├── Jvs.Io.Board.Commands.cs
└── Jvs.Io.Board.State.cs
```

| Méthode                            | Fichier                     |
| ---------------------------------- | --------------------------- |
| Constructeur, champs, `Id`         | `Jvs.Io.Board.cs`           |
| `InitMappings`                     | `Jvs.Io.Board.Mapping.cs`   |
| `ReadDigitalIn`, `WriteDigitalOut` | `Jvs.Io.Board.Digital.cs`   |
| `ReadAnalogAxis`                   | `Jvs.Io.Board.Analog.cs`    |
| `ReadLightGun`                     | `Jvs.Io.Board.Light.Gun.cs` |
| `ReadRotaryEncoders`               | `Jvs.Io.Board.Encoder.cs`   |
| `HandleJvsMessage`                 | `Jvs.Io.Board.Commands.cs`  |
| `Serialize`, `Deserialize`         | `Jvs.Io.Board.State.cs`     |

### **C. Cartes électroniques JVS**

Chaque classe existante doit avoir son propre fichier, regroupé par référence matérielle.

```
JVS/Boards/
├── Sega/
│   ├── 83713551/
│   │   └── Services/
│   │       ├── Jvs.83713551.cs
│   │       ├── Jvs.83713551.No.Analog.cs
│   │       ├── Jvs.83713551.Four.Player.cs
│   │       └── Jvs.83713551.Mushiking.cs
│   ├── 83713938/
│   │   └── Services/
│   │       ├── Jvs.83713938.cs
│   │       ├── Jvs.83713938.Shootout.cs
│   │       ├── Jvs.83713938.Kick4Cash.cs
│   │       └── Jvs.83713938.CrackinDj.cs
│   └── 83713844/
│       └── Services/
│           ├── Jvs.83713844.cs
│           ├── Jvs.83713844.Encoders.cs
│           ├── Jvs.83713844.Touch.cs
│           ├── Jvs.83713844.Motor.Board.cs
│           ├── Jvs.83713844.Wave.Runner.cs
│           ├── Jvs.83713844.Racing.cs
│           ├── Jvs.83713844.Eighteen.Wheeler.cs
│           └── Jvs.83713844.Samba.cs
└── Namco/
    ├── JYU/Services/Jvs.Namco.Jyu.cs
    ├── FCB/Services/Jvs.Namco.Fcb.cs
    ├── FCA/Services/Jvs.Namco.Fca.cs
    └── V226/
        └── Services/
            ├── Jvs.Namco.V226.cs
            └── Jvs.Namco.V226.Pcb.cs
```

Cela représente **21 classes de cartes et variantes** actuellement mélangées dans `MapleJvs.cs`.

### **D. RFID**

```
RFID/
├── Constants/
│   └── Rfid.Card.Constants.cs
└── Services/
    ├── Rfid.Reader.Writer.cs
    ├── Rfid.Reader.Writer.Control.cs
    ├── Rfid.Reader.Writer.Dma.cs
    ├── Rfid.Reader.Writer.Commands.cs
    ├── Rfid.Reader.Writer.Storage.cs
    ├── Rfid.Reader.Writer.Card.cs
    └── Rfid.Reader.Writer.State.cs
```

| Contenu actuel                                         | Destination   |
| ------------------------------------------------------ | ------------- |
| `MushikingChipData`, `Vf4CardData`                     | Constants     |
| `MapleRfidReaderWriter`, `MapleRfidReaderWriterImpl`   | Reader.Writer |
| `Create`, `OnSetup`, `GetStatus`                       | Control       |
| `RawDma`                                               | Dma           |
| `Dma`                                                  | Commands      |
| `GetCardPath`, `LoadCard`, `SaveCard`, `Rand`, `Srand` | Storage       |
| `InsertCard`, `GetCardData`, `SetCardData`             | Card          |
| `Serialize`, `Deserialize`                             | State         |

Les trois méthodes RFID de `MapleConfiguration` rejoignent `Maple.Configuration.Rfid.cs`.

## **6. Périphériques Dreamcast déjà présents dans SegaEmu**

J'ai également identifié dix fichiers à la racine de `Machines/Dreamcast` qui pourraient rejoindre cette organisation.

```
Hardware/Maple/Devices/
├── Controller/Services/Dreamcast.Maple.Controller.cs
├── FishingController/Services/Dreamcast.Maple.Fishing.Controller.cs
├── Keyboard/Services/Dreamcast.Maple.Keyboard.cs
├── LightGun/Services/Dreamcast.Maple.Light.Gun.cs
├── Microphone/Services/Dreamcast.Maple.Microphone.cs
├── Mouse/Services/Dreamcast.Maple.Mouse.cs
├── ParaPara/Services/Dreamcast.Maple.Para.Para.cs
├── VibrationPack/Services/Dreamcast.Maple.Vibration.Pack.cs
└── VMU/
    └── Services/
        ├── Dreamcast.Maple.Vmu.cs
        └── Dreamcast.Maple.Vmu.Audio.cs
```

Je ne modifierais pas encore leurs implémentations.

## **7. Contraintes impératives pour cette restructuration**

- Nommage des fichiers avec des points, conformément aux autres puces.
- Conservation des signatures et des comportements.
- Aucun changement des valeurs numériques des énumérations.
- Conservation exacte des formats de sauvegarde.
- Aucune référence circulaire entre `Chips` et `Emulation.Sega`.
- Aucun changement de GameInput, des interfaces graphiques ou des affectations.
- Compilation Debug/Release et exécution des tests Holly/Maple existants.
- Aucune optimisation fonctionnelle à ce stade.
- Aucun commit automatique.

**État du travail :** les 26 fichiers Maple ont été inventoriés et les principales classes et méthodes examinées. Le plan de découpage ci-dessus est une proposition fondée sur le dépôt réel, mais la séparation des dépendances interprojets reste à finaliser avant application. Je n'ai encore déplacé aucun fichier, ni fourni les fichiers C# complets résultants, ni compilé cette restructuration.