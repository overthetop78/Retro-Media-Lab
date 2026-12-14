# **Correction complète de l'organisation Maple**

**Commit contrôlé :** [`bda652200`](https://github.com/overthetop78/Retro-Media-Lab/commit/bda652200dfa82b27b66ab0af7669520c7843a9b?utm_source=chatgpt.com) — « Supprimer les allocations manette et sécuriser les réponses Maple vides ».

J'ai repris l'arborescence et examiné le contenu des fichiers concernés.

Il faut distinguer cinq responsabilités :

- Le bus et le protocole Maple.
- Les périphériques physiques.
- Les états et traitements communs des entrées.
- Les adaptations arcade Naomi et Atomiswave.
- Les raccordements logiciels avec la machine et l'hôte.

**Atomiswave n'est pas un périphérique Maple.** Il ne faut donc pas créer un dossier `Devices/Atomiswave` comme je l'avais proposé précédemment. Ses variantes de manette et de pistolet doivent rejoindre leurs familles respectives.

Holly, JVS et RFID restent à leurs emplacements actuels. Aucun changement de leurs algorithmes.

## **1. Arborescence définitive**

Racine :

`src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Hardware/Maple/`

```
Maple/
├── Arcade/
│   ├── Constants/
│   ├── Contracts/
│   ├── Enums/
│   ├── Interfaces/
│   └── Services/
├── Constants/
├── Contracts/
├── Devices/
│   ├── Controller/
│   │   ├── Constants/
│   │   └── Services/
│   ├── FishingController/
│   │   └── Services/
│   ├── Keyboard/
│   │   └── Services/
│   ├── LightGun/
│   │   ├── Constants/
│   │   └── Services/
│   ├── Microphone/
│   │   └── Services/
│   ├── MIE/
│   │   ├── Constants/
│   │   └── Services/
│   │       ├── Commands/
│   │       ├── Configuration/
│   │       ├── Firmware/
│   │       ├── JVS/
│   │       └── State/
│   ├── Mouse/
│   │   └── Services/
│   ├── ParaPara/
│   │   └── Services/
│   ├── VibrationPack/
│   │   └── Services/
│   └── VMU/
│       └── Services/
├── Enums/
├── Input/
│   ├── Constants/
│   ├── Contracts/
│   ├── Enums/
│   └── Services/
├── Interfaces/
├── Link/
│   ├── Enums/
│   └── Services/
└── Services/
    ├── Configuration/
    ├── Control/
    ├── Devices/
    ├── Host/
    ├── Protocol/
    └── State/
```

Les dossiers `Arcade`, `Input` et `Link` contiennent les fonctionnalités partagées. Ils ne représentent pas des périphériques physiques.

## **2. Déplacement des constantes**

Les chemins sont relatifs à la racine `Hardware/Maple/`.

| Fichier actuel dans `Constants/` | Destination                                        |
| -------------------------------- | -------------------------------------------------- |
| `Maple.Atomiswave.Constants.cs`  | `Arcade/Constants/`                                |
| `Maple.Atomiswave.Mapping.cs`    | `Arcade/Constants/`                                |
| `Maple.Naomi.Constants.cs`       | `Arcade/Constants/`                                |
| `Maple.Joystick.Constants.cs`    | `Input/Constants/`                                 |
| `Maple.Mie.Constants.cs`         | `Devices/MIE/Constants/`                           |
| `Maple.Controller.Constants.cs`  | `Input/Constants/Maple.Input.Buttons.Constants.cs` |
| `Maple.Device.Identity.cs`       | À découper, voir section 6                         |
| `Maple.Frame.Diagnostics.cs`     | À découper, voir section 7                         |
| `Maple.Protocol.Constants.cs`    | À découper, voir section 8                         |
| `Maple.Base.Constants.cs`        | Inchangé                                           |
| `Maple.Bus.Constants.cs`         | Inchangé                                           |
| `Maple.Frame.Constants.cs`       | Inchangé                                           |
| `Maple.Message.Constants.cs`     | Inchangé                                           |

**Attention :** `Maple.Controller.Constants.cs` ne doit pas rejoindre exclusivement `Devices/Controller`, contrairement à ma précédente proposition.

Les masques `DpadUp`, `DpadDown`, `ButtonReload`, `ButtonA`, etc. sont aussi utilisés par `MapleLightGun`. Ils appartiennent donc aux entrées communes.

Même chose pour `PlainJoystickState`, utilisé par les manettes et les pistolets.

## **3. Déplacement des contrats, énumérations et interfaces**

### **Contrats**

| Fichier actuel dans `Contracts/` | Destination         |
| -------------------------------- | ------------------- |
| `Maple.Arcade.Axis.cs`           | `Arcade/Contracts/` |
| `Maple.Arcade.Button.cs`         | `Arcade/Contracts/` |
| `Maple.Arcade.Input.Profile.cs`  | `Arcade/Contracts/` |
| `Maple.Input.State.cs`           | `Input/Contracts/`  |
| `Maple.Joystick.State.cs`        | `Input/Contracts/`  |
| `Maple.Frame.Exception.cs`       | Inchangé            |
| `Maple.Message.cs`               | Inchangé            |
| `Maple.Peripheral.Command.cs`    | Inchangé            |
| `Maple.Peripheral.Frame.cs`      | Inchangé            |

### **Énumérations**

| Fichier actuel dans `Enums/` | Destination     |
| ---------------------------- | --------------- |
| `Maple.Arcade.Axis.Type.cs`  | `Arcade/Enums/` |
| `Maple.Atomiswave.Key.cs`    | `Arcade/Enums/` |
| `Maple.Dreamcast.Key.cs`     | `Input/Enums/`  |
| `Maple.Joystick.Axis.cs`     | `Input/Enums/`  |
| `Maple.Joystick.Trigger.cs`  | `Input/Enums/`  |
| `Maple.Link.Event.cs`        | `Link/Enums/`   |
| `Maple.Device.Type.cs`       | Inchangé        |

### **Interfaces**

| Fichier actuel dans `Interfaces/` | Destination          |
| --------------------------------- | -------------------- |
| `IMaple.Arcade.Devices.cs`        | `Arcade/Interfaces/` |
| `IMaple.Force.Feedback.cs`        | `Arcade/Interfaces/` |
| `IMaple.Bus.cs`                   | Inchangé             |
| `IMaple.Stateful.Peripheral.cs`   | Inchangé             |

L'interface de retour de force est liée aux cartes et équipements arcade. Elle ne doit pas être confondue avec le protocole du Vibration Pack Dreamcast.

## **4. Déplacement des services**

### **4.1. Services actuellement dans&#x20;**`Services/Devices/`

| Fichier                                 | Destination                    |
| --------------------------------------- | ------------------------------ |
| `Maple.Arcade.Devices.cs`               | `Arcade/Services/`             |
| `Maple.Atomiswave.Controller.cs`        | `Devices/Controller/Services/` |
| `Maple.Atomiswave.Light.Gun.cs`         | `Devices/LightGun/Services/`   |
| `Maple.Sega.Controller.cs`              | `Devices/Controller/Services/` |
| `Maple.Light.Gun.cs`                    | `Devices/LightGun/Services/`   |
| `Maple.Base.Dma.cs`                     | Inchangé                       |
| `Maple.Base.cs`                         | Inchangé                       |
| `Maple.Device.Factory.cs`               | Inchangé                       |
| `Maple.Device.cs`                       | Inchangé                       |
| `Maple.External.Peripheral.cs`          | Inchangé                       |
| `Maple.External.Raw.Peripheral.cs`      | Inchangé                       |
| `Maple.External.Stateful.Peripheral.cs` | Inchangé                       |
| `Maple.Hosted.Peripheral.cs`            | Inchangé                       |
| `Maple.Peripheral.Base.cs`              | Inchangé                       |

Les classes de base et la fabrique restent communes à l'ensemble des périphériques.

### **4.2. Services d'entrée**

Déplacer intégralement `Services/Input/` vers `Input/Services/`.

```
Input/Services/
├── Maple.Configuration.Map.cs
├── Maple.Input.Buttons.cs
├── Maple.Input.Joystick.Magnitude.cs
├── Maple.Input.Joystick.cs
├── Maple.Input.Pointer.cs
└── Maple.Machine.Input.cs
```

Aucune modification de leur contenu fonctionnel.

### **4.3. Services de liaison physique**

Déplacer intégralement `Services/Link/` vers `Link/Services/`.

```
Link/
├── Enums/
│   └── Maple.Link.Event.cs
└── Services/
    ├── Maple.Base.Link.Storage.cs
    ├── Maple.Base.Link.cs
    ├── Maple.Link.Events.cs
    ├── Maple.Link.Host.cs
    ├── Maple.Link.Registry.cs
    └── Maple.Link.cs
```

### **4.4. Services hôtes**

| Fichier actuel dans `Services/Host/` | Destination        |
| ------------------------------------ | ------------------ |
| `Maple.Haptics.cs`                   | `Arcade/Services/` |
| `Maple.Network.Output.cs`            | `Arcade/Services/` |
| `Maple.Host.Storage.cs`              | `Arcade/Services/` |
| `Maple.Machine.Binding.cs`           | Inchangé           |

Le stockage de `MapleHostStorage` concerne le stockage arcade, et non le protocole Maple générique.

### **4.5. Configuration et état**

Les fichiers suivants restent communs :

```
Services/Configuration/
├── Maple.Configuration.Atomiswave.cs
├── Maple.Configuration.Dreamcast.cs
├── Maple.Configuration.Naomi.cs
├── Maple.Configuration.Rfid.cs
├── Maple.Configuration.cs
├── Maple.Machine.Configuration.cs
└── Maple.Settings.cs

Services/Control/
├── Maple.Devices.Control.cs
├── Maple.Interface.cs
└── Maple.Machine.Control.cs

Services/State/
├── Maple.Devices.State.cs
├── Maple.Machine.State.cs
└── Maple.Vmu.Digest.cs
```

`Maple.Vmu.Digest.cs` doit rester ici malgré son nom : sa méthode parcourt **tous les périphériques du bus**, récupère leurs données persistantes et calcule une empreinte globale. Ce n'est pas une implémentation interne de la VMU.

## **5. Déplacement du MIE**

Déplacer tout le dossier `Services/MIE/` vers `Devices/MIE/Services/`, avec la répartition suivante :

| Fichier                            | Sous-dossier de destination                 |
| ---------------------------------- | ------------------------------------------- |
| `Maple.Mie.Base.cs`                | `Services/`                                 |
| `Maple.Mie.cs`                     | `Services/`                                 |
| `Maple.Mie.Implementation.cs`      | `Services/`                                 |
| `Maple.Mie.Base.Dma.cs`            | `Services/Commands/`                        |
| `Maple.Mie.Commands.cs`            | `Services/Commands/`                        |
| `Maple.Mie.Commands.Validation.cs` | `Services/Commands/`                        |
| `Maple.Mie.Base.Firmware.cs`       | `Services/Firmware/`                        |
| `Maple.Mie.Configuration.cs`       | `Services/Configuration/` — après découpage |
| `Maple.Mie.Eeprom.cs`              | `Services/Configuration/`                   |
| `Maple.Mie.Jvs.Send.cs`            | `Services/JVS/`                             |
| `Maple.Mie.Jvs.Receive.cs`         | `Services/JVS/`                             |
| `Maple.Mie.State.cs`               | `Services/State/`                           |

### **Découpage supplémentaire obligatoire**

`Maple.Mie.Configuration.cs` contient actuellement deux classes partielles différentes :

```
internal static partial class MapleDevices
```

Et :

```
internal sealed unsafe partial class MapleMieImpl
```

La première contient des traitements arcade partagés qui ne sont pas spécifiques au MIE.

Répartir exactement les membres suivants :

| Membre                        | Destination                                              |
| ----------------------------- | -------------------------------------------------------- |
| `Eeprom`                      | `Devices/MIE/Services/Configuration/Maple.Mie.Eeprom.cs` |
| `NaomiButtons`                | `Arcade/Constants/Maple.Naomi.Mapping.cs`                |
| `GetCurrentGameButtonName()`  | `Arcade/Services/Maple.Arcade.Input.Names.cs`            |
| `GetCurrentGameAxisName()`    | `Arcade/Services/Maple.Arcade.Input.Names.cs`            |
| Constructeur `MapleMieImpl()` | Reste dans `Maple.Mie.Configuration.cs`                  |

### **Nouveau fichier complet : Maple.Naomi.Mapping.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal static readonly uint[] NaomiButtons = new uint[32]
    {
        NAOMI_BTN2_KEY,
        NAOMI_BTN1_KEY,
        NAOMI_BTN0_KEY,
        NAOMI_START_KEY,
        NAOMI_UP_KEY,
        NAOMI_DOWN_KEY,
        NAOMI_LEFT_KEY,
        NAOMI_RIGHT_KEY,
        NAOMI_BTN5_KEY,
        NAOMI_BTN4_KEY,
        NAOMI_BTN3_KEY,
        NAOMI_COIN_KEY,
        NAOMI_SERVICE_KEY,
        NAOMI_TEST_KEY,
        NAOMI_BTN6_KEY,
        NAOMI_BTN7_KEY,
        NAOMI_RELOAD_KEY,
        NAOMI_BTN8_KEY,
        0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0
    };
}
```

### **Nouveau fichier complet : Maple.Arcade.Input.Names.cs**

```
using System.Numerics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal static string? GetCurrentGameButtonName(DreamcastKey key)
    {
        if (MapleArcadeDevices.Devices?.Inputs is not { } game
            || key == DreamcastKey.None
            || key > DreamcastKey.LastBitmapButton)
        {
            return null;
        }

        int position = BitOperations.TrailingZeroCount((uint)key);

        if (position >= NaomiButtons.Length)
            return null;

        uint arcadeKey = MapleSettings.Platform.IsNaomi
            ? NaomiButtons[position]
            : (MapleSettings.Input.LightGunGame
                ? MapleConfigMap.AtomiswaveLightGunButtons
                : MapleConfigMap.AtomiswaveButtons)[position];

        for (int i = 0; game.Buttons[i].Source != 0; i++)
        {
            if (game.Buttons[i].Source == arcadeKey)
                return game.Buttons[i].Name;
        }

        return null;
    }

    internal static string? GetCurrentGameAxisName(DreamcastKey axis)
    {
        if (MapleArcadeDevices.Devices?.Inputs is not { } game
            || axis == DreamcastKey.None)
        {
            return null;
        }

        for (int i = 0; game.Axes[i].Name is not null; i++)
        {
            switch (game.Axes[i].Axis)
            {
                case 0:
                    if (axis is not (DreamcastKey.AxisLeft or DreamcastKey.AxisRight))
                        continue;
                    break;

                case 1:
                    if (axis is not (DreamcastKey.AxisUp or DreamcastKey.AxisDown))
                        continue;
                    break;

                case 2:
                    if (axis is not (DreamcastKey.Axis2Left or DreamcastKey.Axis2Right))
                        continue;
                    break;

                case 3:
                    if (axis is not (DreamcastKey.Axis2Up or DreamcastKey.Axis2Down))
                        continue;
                    break;

                case 4:
                    if (axis != DreamcastKey.AxisRt)
                        continue;
                    break;

                case 5:
                    if (axis != DreamcastKey.AxisLt)
                        continue;
                    break;

                case 6:
                    if (axis != DreamcastKey.AxisRt2)
                        continue;
                    break;

                case 7:
                    if (axis != DreamcastKey.AxisLt2)
                        continue;
                    break;

                default:
                    continue;
            }

            return game.Axes[i].Name;
        }

        return null;
    }
}
```

Ajouter la déclaration suivante dans `Maple.Mie.Eeprom.cs`, en conservant son contenu existant :

```
internal static partial class MapleDevices
{
    internal static byte[]? Eeprom;
}
```

Les corps des méthodes et le constructeur MIE ne doivent pas être réécrits pendant ce déplacement.

## **6. Découpage de Maple.Device.Identity.cs**

Supprimer le fichier original après extraction de ses cinq constantes.

### **Devices/Controller/Constants/Maple.Controller.Identity.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal const string SegaControllerName = "Dreamcast Controller";
}
```

### **Devices/LightGun/Constants/Maple.Light.Gun.Identity.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal const string SegaLightGunName = "Dreamcast Gun";
}
```

### **Devices/Dreameye/Constants/Maple.Dreameye.Identity.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal const string SegaDreameyeName1 =
        "Dreamcast Camera Flash  Device";

    internal const string SegaDreameyeName2 =
        "Dreamcast Camera Flash LDevice";
}
```

Ce dernier dossier ne contient actuellement que les identifiants de la caméra. Il ne faut pas inventer d'implémentation Dreameye.

### **Constants/Maple.Device.Brand.Constants.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal const string SegaBrand =
        "Produced By or Under License From SEGA ENTERPRISES,LTD.";
}
```

La marque Sega reste commune.

## **7. Découpage de Maple.Frame.Diagnostics.cs**

Ce fichier mélange actuellement les diagnostics génériques des trames et ceux du MIE/JVS.

Conserver le même type `MapleFrameDiagnostics`, mais le rendre `partial` pour éviter toute modification des consommateurs.

### **Nouveau fichier complet : Constants/Maple.Frame.Diagnostics.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleFrameDiagnostics
{
    internal const string MapleDataMustContainAtLeastOneWord =
        "Maple data must contain at least one word.";

    internal const string InvalidExternalPeripheralResponseLength =
        "Invalid external peripheral response length.";

    internal const string InvalidStatefulPeripheralResponseLength =
        "Invalid stateful peripheral response length.";

    internal const string MapleInputBufferOverflow =
        "Maple input buffer overflow.";

    internal const string MapleOutputBufferOverflow =
        "Maple output buffer overflow.";

    internal const string MapleStringExceedsItsFieldLength =
        "Maple string exceeds its field length.";
}
```

### **Nouveau fichier complet : Devices/MIE/Constants/Maple.Mie.Diagnostics.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleFrameDiagnostics
{
    internal const string InvalidMIEFirmwareAddress =
        "Invalid MIE firmware address.";

    internal const string InvalidJVSReceiveChannel =
        "Invalid JVS receive channel.";

    internal const string InvalidJVSReceiveLength =
        "Invalid JVS receive length.";

    internal const string InvalidJVSChannel =
        "Invalid JVS channel.";

    internal const string InvalidJVSCommandLength =
        "Invalid JVS command length.";

    internal const string InvalidJVSResponseLength =
        "Invalid JVS response length.";

    internal const string InvalidJVSMessage =
        "Invalid JVS message.";

    internal const string CombinedJVSCommandExceedsCapacity =
        "Combined JVS command exceeds capacity.";

    internal const string InvalidMIEJVSCommand =
        "Invalid MIE JVS command.";

    internal const string JVSINFormat = "JVS IN: ";
    internal const string JVSOUTFormat = "JVS OUT: ";
    internal const string JVSRSResetFormat = "JVS: RS422 reset";
    internal const string HexByteFormatPart0 = " ";

    internal const string BusJVSGetIdFormatPart0 = "bus[";
    internal const string BusJVSGetIdFormatPart1 = "] JVS Get Id";

    internal const string BaseMIEUnknownMapleCommandFormatPart0 =
        "BaseMIE: Unknown Maple command ";

    internal const string JVSFirmwareHashFormatPart0 =
        "JVS Firmware hash ";

    internal const string ZfwbinFormatPart0 = "z80_fw_";
    internal const string ZfwbinFormatPart1 = ".bin";

    internal const string SavingJVSFirmwareToFormatPart0 =
        "Saving JVS firmware to ";

    internal const string BaseMIEUnhandledJVSCommandXSubcodeFormatPart0 =
        "BaseMIE: Unhandled JVS command (0x86) subcode ";

    internal const string JVSNodeStoringCmdBytesFormatPart0 =
        "JVS node ";

    internal const string JVSNodeStoringCmdBytesFormatPart1 =
        ": Storing ";

    internal const string JVSNodeStoringCmdBytesFormatPart2 =
        " cmd bytes";

    internal const string EEpromWriteFormatPart0 =
        "EEprom write ";

    internal const string SavedEEPROMToFormatPart0 =
        "Saved EEPROM to ";

    internal const string EEPROMSAVEFAILEDToFormatPart0 =
        "EEPROM SAVE FAILED to ";

    internal const string JVSRSSendFormatPart0 =
        "JVS: RS422 send ";

    internal const string JVSRSReceiveBytesFormatPart0 =
        "JVS: RS422 receive ";

    internal const string JVSRSReceiveBytesFormatPart1 =
        " bytes";

    internal const string JVSUnknownXSubcommandFormatPart0 =
        "JVS: Unknown 0x86 sub-command ";
}
```

Aucun diagnostic n'est supprimé.

## **8. Découpage de Maple.Protocol.Constants.cs**

Les commandes spécifiques au MIE ne doivent pas être mélangées aux commandes génériques du protocole.

### **Nouveau fichier complet : Constants/Maple.Protocol.Constants.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleProtocol
{
    public const uint MFID_0_Input = 0x01000000;
    public const uint MFID_1_Storage = 0x02000000;
    public const uint MFID_2_LCD = 0x04000000;
    public const uint MFID_3_Clock = 0x08000000;
    public const uint MFID_4_Mic = 0x10000000;
    public const uint MFID_5_ARGun = 0x20000000;
    public const uint MFID_6_Keyboard = 0x40000000;
    public const uint MFID_7_LightGun = 0x80000000;
    public const uint MFID_8_Vibration = 0x00010000;
    public const uint MFID_9_Mouse = 0x00020000;
    public const uint MFID_10_StorageExt = 0x00040000;
    public const uint MFID_11_Camera = 0x00080000;

    public const byte MDC_DeviceRequest = 0x01;
    public const byte MDC_AllStatusReq = 0x02;
    public const byte MDC_DeviceReset = 0x03;
    public const byte MDC_DeviceKill = 0x04;
    public const byte MDC_DeviceStatus = 0x05;
    public const byte MDC_DeviceAllStatus = 0x06;

    public const byte MDCF_GetCondition = 0x09;
    public const byte MDCF_GetMediaInfo = 0x0A;
    public const byte MDCF_BlockRead = 0x0B;
    public const byte MDCF_BlockWrite = 0x0C;
    public const byte MDCF_GetLastError = 0x0D;
    public const byte MDCF_SetCondition = 0x0E;
    public const byte MDCF_MICControl = 0x0F;
    public const byte MDCF_ARGunControl = 0x10;

    public const byte MDRS_JVSNone = 0x00;
    public const byte MDRS_DeviceStatus = 0x05;
    public const byte MDRS_DeviceStatusAll = 0x06;
    public const byte MDRS_DeviceReply = 0x07;
    public const byte MDRS_DataTransfer = 0x08;

    public const byte MDRE_UnknownFunction = 0xFE;
    public const byte MDRE_UnknownCmd = 0xFD;
    public const byte MDRE_TransmitAgain = 0xFC;
    public const byte MDRE_FileError = 0xFB;
    public const byte MDRE_LCDError = 0xFA;
    public const byte MDRE_ARGunError = 0xF9;
}
```

### **Nouveau fichier complet : Devices/MIE/Constants/Maple.Mie.Protocol.Constants.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleProtocol
{
    public const byte MDC_JVSUploadFirmware = 0x80;
    public const byte MDC_JVSGetId = 0x82;
    public const byte MDC_JVSSelfTest = 0x84;
    public const byte MDC_JVSCommand = 0x86;

    public const byte MDRS_JVSGetIdReply = 0x83;
    public const byte MDRS_JVSSelfTestReply = 0x85;
    public const byte MDRS_JVSReply = 0x87;
}
```

J'ai volontairement conservé `MDRS_JVSNone` dans les constantes communes : cette valeur est également utilisée par `Dreamcast.Maple.Vmu.cs`. Son nom est discutable, mais son renommage ne fait pas partie de cette restructuration.

## **9. Découpage des périphériques Dreamcast**

Il reste un problème dans `Devices/Controller/Services/Dreamcast.Maple.Controller.cs`.

Ce fichier de 8 721 octets représente **huit variantes de contrôleurs différents**.

La logique commune doit rester partagée, mais les points d'entrée spécifiques doivent rejoindre les périphériques concernés.

### **Nouvelle répartition**

| Méthode actuelle                                             | Destination                                                              |
| ------------------------------------------------------------ | ------------------------------------------------------------------------ |
| `Reply()` publique interne                                   | `Devices/Controller/Services/Dreamcast.Maple.Controller.cs`              |
| `ReplyTwinStick()`                                           | `Devices/TwinStick/Services/Dreamcast.Maple.Twin.Stick.cs`               |
| `ReplyAsciiStick()`                                          | `Devices/AsciiStick/Services/Dreamcast.Maple.Ascii.Stick.cs`             |
| `ReplyMaracas()`                                             | `Devices/Maracas/Services/Dreamcast.Maple.Maracas.cs`                    |
| `ReplyPopnMusic()`                                           | `Devices/PopnMusic/Services/Dreamcast.Maple.Popn.Music.cs`               |
| `ReplyRacing()`                                              | `Devices/RacingController/Services/Dreamcast.Maple.Racing.Controller.cs` |
| `ReplyDensha()`                                              | `Devices/DenshaDeGo/Services/Dreamcast.Maple.Densha.De.Go.cs`            |
| `ReplyPanther()`                                             | `Devices/PantherDC/Services/Dreamcast.Maple.Panther.DC.cs`               |
| `Reply()` privée commune                                     | `Devices/Controller/Services/Dreamcast.Maple.Controller.Commands.cs`     |
| `ReplyStatus()`                                              | `Devices/Controller/Services/Dreamcast.Maple.Controller.Status.cs`       |
| `EncodeAxis()`, `WriteStick()`, `RejectOppositeDirections()` | `Devices/Controller/Services/Dreamcast.Maple.Controller.Input.cs`        |
| `ControllerKind`                                             | `Devices/Controller/Enums/Dreamcast.Maple.Controller.Kind.cs`            |
| Constantes et `Version`                                      | `Devices/Controller/Constants/Dreamcast.Maple.Controller.Constants.cs`   |

Transformer :

```
internal static class DreamcastMapleController
```

En :

```
internal static partial class DreamcastMapleController
```

Dans tous les nouveaux fichiers.

### **Fichier complet : Dreamcast.Maple.Controller.Constants.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    private const uint Capabilities = 0xfe060f00;

    private const uint VerticalDirections = 0x30;
    private const uint HorizontalDirections = 0xc0;

    private const uint SecondaryVerticalDirections = 0x3000;
    private const uint SecondaryHorizontalDirections = 0xc000;

    private const uint UnusedButtons = 0xf901;

    private const int StickCenter = 128;
    private const int StatusSize = 112;
    private const int ConditionSize = 12;

    private static ReadOnlySpan<byte> Version =>
        "Version 1.010,1998/09/28,315-6211-AB   ,Analog Module : The 4th Edition.5/8  +DF"u8;
}
```

### **Fichier complet : Dreamcast.Maple.Controller.Kind.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    private enum ControllerKind
    {
        Standard,
        TwinStick,
        AsciiStick,
        Maracas,
        PopnMusic,
        Racing,
        Densha,
        Panther
    }
}
```

### **Fichier complet : Dreamcast.Maple.Controller.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte Reply(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "Dreamcast Controller"u8,
            Capabilities, UnusedButtons,
            0x01ae, 0x01f4,
            ControllerKind.Standard);
}
```

### **Fichier complet : Dreamcast.Maple.Twin.Stick.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyTwinStick(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "Twin Stick"u8,
            0xfefe0000, 0x0101,
            0x00dc, 0x012c,
            ControllerKind.TwinStick);
}
```

### **Fichier complet : Dreamcast.Maple.Ascii.Stick.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyAsciiStick(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "ASCII STICK"u8,
            0xff070000, 0xf800,
            0x010e, 0x0172,
            ControllerKind.AsciiStick);
}
```

### **Fichier complet : Dreamcast.Maple.Maracas.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyMaracas(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "Maracas Controller"u8,
            0x0f093c00, 0xf6f0,
            0x044c, 0x0546,
            ControllerKind.Maracas);
}
```

### **Fichier complet : Dreamcast.Maple.Popn.Music.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyPopnMusic(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "pop'n music controller"u8,
            0xff060000, 0xf100,
            0x00aa, 0x012c,
            ControllerKind.PopnMusic);
}
```

### **Fichier complet : Dreamcast.Maple.Racing.Controller.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyRacing(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "Racing Controller"u8,
            0xfe000700, 0xff01,
            0x01b8, 0x0226,
            ControllerKind.Racing);
}
```

### **Fichier complet : Dreamcast.Maple.Densha.De.Go.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyDensha(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "TAITO 001 Controller"u8,
            0xff0f3f00, 0xf000,
            0x00dc, 0x01f4,
            ControllerKind.Densha);
}
```

### **Fichier complet : Dreamcast.Maple.Panther.DC.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyPanther(
        int player,
        byte command,
        Span<byte> response,
        out int length)
        => Reply(
            player, command, response, out length,
            "Dreamcast PantherDC Controller"u8,
            0xffff3f00, 0,
            0x01ae, 0x01f4,
            ControllerKind.Panther);
}
```

### **Fichier complet : Dreamcast.Maple.Controller.Commands.cs**

```
using System.Buffers.Binary;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    private static byte Reply(
        int player,
        byte command,
        Span<byte> response,
        out int length,
        ReadOnlySpan<byte> name,
        uint capabilities,
        uint unusedButtons,
        ushort current,
        ushort maximumCurrent,
        ControllerKind kind)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                return ReplyStatus(
                    command, response, out length,
                    name, capabilities,
                    current, maximumCurrent);

            case MDCF_GetCondition:
                length = ConditionSize;

                var (keys, x, y, leftTrigger, rightTrigger) =
                    MapleMachine.ReadControllerInput(player);

                if (kind == ControllerKind.Racing)
                {
                    byte steering = EncodeAxis(x);

                    if (steering < 0x40)
                        keys &= ~(1u << 6);
                    else if (steering > 0xbe)
                        keys &= ~(1u << 7);
                }

                if (kind is not (
                    ControllerKind.Maracas
                    or ControllerKind.PopnMusic
                    or ControllerKind.Densha))
                {
                    RejectOppositeDirections(
                        ref keys, VerticalDirections);

                    RejectOppositeDirections(
                        ref keys, HorizontalDirections);
                }

                if (kind is ControllerKind.TwinStick
                    or ControllerKind.Panther)
                {
                    RejectOppositeDirections(
                        ref keys, SecondaryVerticalDirections);

                    RejectOppositeDirections(
                        ref keys, SecondaryHorizontalDirections);
                }

                BinaryPrimitives.WriteUInt32LittleEndian(
                    response, MFID_0_Input);

                BinaryPrimitives.WriteUInt16LittleEndian(
                    response[4..], (ushort)(keys | unusedButtons));

                if (kind == ControllerKind.Maracas)
                {
                    var (secondX, secondY) =
                        MapleMachine.ReadSecondaryStick(player);

                    response[6] = response[7] = 0;

                    response[8] = EncodeAxis(x);
                    response[9] = EncodeAxis(y);
                    response[10] = EncodeAxis(secondX);
                    response[11] = EncodeAxis(secondY);

                    return MDRS_DataTransfer;
                }

                response[6..ConditionSize].Fill(StickCenter);

                switch (kind)
                {
                    case ControllerKind.PopnMusic:
                        response[6..8].Clear();
                        break;

                    case ControllerKind.Densha:
                        response[6..ConditionSize].Fill(byte.MaxValue);
                        response[8..10].Clear();
                        break;

                    case ControllerKind.Racing:
                        response[6] = (byte)(rightTrigger >> 8);
                        response[7] = (byte)(leftTrigger >> 8);
                        response[8] = EncodeAxis(x);
                        break;

                    case ControllerKind.Standard:
                    case ControllerKind.Panther:
                        response[6] = (byte)(rightTrigger >> 8);
                        response[7] = (byte)(leftTrigger >> 8);

                        WriteStick(response[8..], x, y);

                        if (kind == ControllerKind.Panther)
                        {
                            var (secondX, secondY) =
                                MapleMachine.ReadSecondaryStick(player);

                            WriteStick(response[10..], secondX, secondY);
                        }

                        break;
                }

                return MDRS_DataTransfer;

            default:
                length = 0;

                return command is MDC_DeviceReset or MDC_DeviceKill
                    ? MDRS_DeviceReply
                    : MDRE_UnknownCmd;
        }
    }
}
```

### **Fichier complet : Dreamcast.Maple.Controller.Status.cs**

```
using System.Buffers.Binary;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    internal static byte ReplyStatus(
        byte command,
        Span<byte> response,
        out int length,
        ReadOnlySpan<byte> name,
        uint capabilities,
        ushort current,
        ushort maximumCurrent)
    {
        length = StatusSize;

        response[..length].Clear();

        BinaryPrimitives.WriteUInt32LittleEndian(
            response, MFID_0_Input);

        BinaryPrimitives.WriteUInt32LittleEndian(
            response[4..], capabilities);

        response[16] = byte.MaxValue;

        response.Slice(18, 90).Fill((byte)' ');

        name.CopyTo(response[18..]);

        "Produced By or Under License From SEGA ENTERPRISES,LTD."u8
            .CopyTo(response[48..]);

        BinaryPrimitives.WriteUInt16LittleEndian(
            response[108..], current);

        BinaryPrimitives.WriteUInt16LittleEndian(
            response[110..], maximumCurrent);

        if (command == MDC_DeviceRequest)
            return MDRS_DeviceStatus;

        Version.CopyTo(response[StatusSize..]);

        length += Version.Length;

        return MDRS_DeviceStatusAll;
    }
}
```

### **Fichier complet : Dreamcast.Maple.Controller.Input.cs**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    private static byte EncodeAxis(short value)
        => (byte)((value >> 8) + StickCenter);

    private static void WriteStick(
        Span<byte> response,
        short x,
        short y)
    {
        var stickX = (sbyte)(x >> 8);
        var stickY = (sbyte)(y >> 8);

        float magnitudeSquared =
            stickX * stickX + stickY * stickY;

        if (magnitudeSquared > StickCenter * StickCenter)
        {
            float scale =
                MathF.Sqrt(magnitudeSquared) / StickCenter;

            stickX = unchecked((sbyte)MathF.Round(
                stickX / scale,
                MidpointRounding.AwayFromZero));

            stickY = unchecked((sbyte)MathF.Round(
                stickY / scale,
                MidpointRounding.AwayFromZero));
        }

        response[0] = (byte)(stickX + StickCenter);
        response[1] = (byte)(stickY + StickCenter);
    }

    private static void RejectOppositeDirections(
        ref uint keys,
        uint directions)
    {
        if ((keys & directions) == 0)
            keys |= directions;
    }
}
```

Tous les identifiants, masques, capacités, consommations électriques et comportements restent identiques au dernier commit.

## **10. Cas particulier de la VMU**

`Dreamcast.Maple.Vmu.cs` contient deux implémentations distinctes :

- `DreamcastMapleVmu` : VMU émulée.
- `DreamcastMapleLinkVmu` : VMU raccordée physiquement.

Elles doivent être séparées.

```
Devices/VMU/
└── Services/
    ├── Dreamcast.Maple.Vmu.cs
    ├── Dreamcast.Maple.Vmu.Audio.cs
    └── Dreamcast.Maple.Vmu.Link.cs
```

Extraire intégralement la classe :

```
internal sealed unsafe class DreamcastMapleLinkVmu
```

Vers `Dreamcast.Maple.Vmu.Link.cs`, en conservant son constructeur primaire, sa classe de base et l'ensemble de ses membres.

Ne pas modifier les opérations Flash, LCD, RTC, audio ou de sérialisation durant ce déplacement.

## **11. Correction des namespaces et imports**

**Ne pas créer un namespace différent pour chaque dossier dans ce lot.**

Conserver :

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
```

La raison est technique : plusieurs types partiels sont répartis entre les périphériques et les services communs. Changer leur namespace les transformerait en types distincts.

En revanche, supprimer les imports inutilisés dans l'ensemble du dossier Maple. Le découpage initial a propagé inutilement ces imports dans de nombreux fichiers :

```
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;
using System.Diagnostics;
```

Ils doivent être conservés uniquement lorsqu'ils sont réellement nécessaires.

Ne pas les supprimer aveuglément : utiliser l'analyse sémantique du compilateur.

## **12. Dossiers finaux des périphériques**

```
Maple/Devices/
├── AsciiStick/
├── Controller/
├── DenshaDeGo/
├── Dreameye/
├── FishingController/
├── Keyboard/
├── LightGun/
├── Maracas/
├── Microphone/
├── MIE/
├── Mouse/
├── PantherDC/
├── ParaPara/
├── PopnMusic/
├── RacingController/
├── TwinStick/
├── VibrationPack/
└── VMU/
```

Les dossiers devenus vides doivent disparaître :

```
Maple/Services/Input/
Maple/Services/Link/
Maple/Services/MIE/
```

Ne pas conserver de fichiers de compatibilité, de doublons ou de classes de redirection.

## **13. Validation obligatoire**

Il s'agit exclusivement d'un chantier architectural.

| Contrôle                          | Résultat exigé             |
| --------------------------------- | -------------------------- |
| Compilation Chips Debug/Release   | 0 erreur                   |
| Compilation SegaEmu Debug/Release | 0 erreur                   |
| Tests Holly                       | 59/59 minimum              |
| Tests Maple                       | 194/194 minimum            |
| Holly mode strict                 | Identique                  |
| Sérialisation                     | Format inchangé            |
| Valeurs des énumérations          | Inchangées                 |
| Réponses des périphériques        | Identiques octet par octet |
| Allocations lecture manette       | 0 octet/appel              |
| Dépendances Holly vers SegaEmu    | Aucune                     |
| Modification SH-4                 | Aucune                     |
| Modification GameInput            | Aucune                     |

### **Références de performances à conserver**

| Opération               | Debug     | Release  |
| ----------------------- | --------- | -------- |
| Lecture état manette    | 329,97 ns | 68,97 ns |
| DMA Holly quatre trames | 4,155 µs  | 0,563 µs |
| Lecture 512 octets      | 65,02 ns  | 16,02 ns |
| Allocation manette      | 0 octet   | 0 octet  |

Ne pas reconstruire l'ancienne référence. Mesurer uniquement la version restructurée et comparer aux résultats documentés.

**Périmètre et limites :** les destinations et les extractions ci-dessus sont fondées sur le commit réel. J'ai inspecté les principaux types concernés, mais le contrôle exhaustif automatisé de tous leurs consommateurs a atteint la limite d'appels GitHub. Les déplacements et découpages sont donc fournis sans prétendre avoir compilé ou validé leur application.

Aucun commit créé. Aucun algorithme précédemment optimisé ne doit être modifié dans ce lot.