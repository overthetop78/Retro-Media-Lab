# **1. Réorganisation de l'architecture Adaptec**

Le dossier actuel :

```
RetroMediaLab.Chips/Controllers/Adaptec/ACB4000/ACB4000/
```

doit disparaître après répartition de son contenu.

Architecture cible :

```
RetroMediaLab.Chips/
└── Controllers/
    └── Adaptec/
        ├── AIC010/
        │   ├── Constants/
        │   ├── Enums/
        │   ├── Interfaces/
        │   └── Services/
        ├── AIC250/
        │   ├── Constants/
        │   ├── Interfaces/
        │   └── Services/
        └── AIC300/
            ├── Constants/
            ├── Interfaces/
            └── Services/

RetroMediaLab.Emulation.Acorn/
└── Emulators/
    └── AcornEmu/
        └── Machines/
            └── BbcMicro/
                └── Common/
                    └── Hardware/
                        └── Winchester/
                            ├── Constants/
                            ├── Interfaces/
                            ├── Services/
                            ├── Scsi/
                            └── ACB4000/
                                ├── Constants/
                                ├── Enums/
                                ├── Interfaces/
                                └── Services/
```

Aucune puce ne doit dépendre d'AcornEmu, du firmware ACB4000 ou de la configuration du BBC Micro.

# **2. Adaptec AIC-010**

## **2.1. Architecture et déplacements**

```
Chips/Controllers/Adaptec/AIC010/
├── Constants/
│   ├── Aic010.Registers.Constants.cs
│   ├── Aic010.Sequencer.Constants.cs
│   ├── Aic010.Ecc.Constants.cs
│   └── Aic010.Clocks.Constants.cs
├── Enums/
│   └── Aic010.Sequencer.Branch.cs
├── Interfaces/
│   ├── IAic010.cs
│   └── IAic010.Sequencer.Bus.cs
└── Services/
    ├── Aic010.cs
    ├── Aic010.Clocks.cs
    ├── Aic010.Registers.cs
    ├── Aic010.Ecc.cs
    └── Aic010.Sequencer.cs
```

Depuis `Chips/Controllers/Adaptec/ACB4000/ACB4000/` :

| Fichier source                             | Destination dans AIC010                                |
| ------------------------------------------ | ------------------------------------------------------ |
| `Constants/Acb4000AicRegisterConstants.cs` | `Constants/Aic010.Registers.Constants.cs`              |
| `Constants/Acb4000SequencerConstants.cs`   | `Constants/Aic010.Sequencer.Constants.cs`              |
| `Constants/Acb4000EccRegisterConstants.cs` | `Constants/Aic010.Ecc.Constants.cs`                    |
| `Constants/Acb4000ClockConstants.cs`       | `Constants/Aic010.Clocks.Constants.cs`                 |
| `Enums/Acb4000SequencerBranch.cs`          | `Enums/Aic010.Sequencer.Branch.cs`                     |
| `Interfaces/IAcb4000SequencerBus.cs`       | `Interfaces/IAic010.Sequencer.Bus.cs`                  |
| `Services/Acb4000AicRegisters.cs`          | `Services/Aic010.cs` et `Services/Aic010.Registers.cs` |
| `Services/Acb4000AicRegisters.Clocks.cs`   | À scinder entre AIC010 et ACB4000                      |
| `Services/Acb4000EccRegisters.cs`          | `Services/Aic010.Ecc.cs`                               |
| `Services/Acb4000Sequencer.cs`             | `Services/Aic010.Sequencer.cs`                         |
| `Services/Acb4000Clocks.cs`                | `Services/Aic010.Clocks.cs`                            |

Les classes internes deviennent respectivement `Aic010Ecc`, `Aic010Sequencer` et `Aic010Clocks`. La classe principale devient `Aic010 : IAic010`.

## **2.2. Retirer l'initialisation du firmware de la puce**

Fichier source : [`Acb4000EccRegisters.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/osd-support/src/RetroMediaLab.Chips/Controllers/Adaptec/ACB4000/ACB4000/Services/Acb4000EccRegisters.cs?utm_source=chatgpt.com).

**Code actuel à retirer de l'AIC-010 :**

```
internal static Acb4000EccRegisters CreateFirmwareConfiguration()
{
    var result = new Acb4000EccRegisters();
    result.InitializeFirmware();
    return result;
}

internal void InitializeFirmware()
{
    Reset();
    var taps = Constants.Acb4000ErrorCheckConstants.Polynomial >> 1;

    for (var register = C.FirstPolynomialRegister;
         register <= C.LastPolynomialRegister;
         register++, taps >>= C.BitsPerByte)
        WritePolynomial(register, (byte)taps);

    WriteControl(C.Length32);
}
```

**Pourquoi :** le polynôme et la configuration initiale sont programmés par le firmware de la carte. Ils ne constituent pas une configuration intrinsèque de l'AIC-010.

**Destination :**

```
Winchester/ACB4000/Services/Acb4000.Firmware.Ecc.cs
```

**Nouveau code dans la carte :**

```
public sealed partial class Acb4000
{
    private void InitializeEcc()
    {
        _aic.Ecc.Reset();

        var taps = Acb4000ErrorCheckConstants.Polynomial >> 1;

        for (var register = Aic010EccConstants.FirstPolynomialRegister;
             register <= Aic010EccConstants.LastPolynomialRegister;
             register++, taps >>= Aic010EccConstants.BitsPerByte)
        {
            _aic.Ecc.WritePolynomial(register, (byte)taps);
        }

        _aic.Ecc.WriteControl(Aic010EccConstants.Length32);
    }
}
```

Dans `Acb4000.Firmware.cs`, remplacer :

```
_aic.Ecc.InitializeFirmware();
```

par :

```
InitializeEcc();
```

Les constantes nécessaires doivent être accessibles depuis le projet de la carte, sans exposer les champs internes mutables de la puce.

## **2.3. Supprimer la dépendance directe AIC-010 → AIC-300**

Dans `Acb4000AicRegisters.cs`, le constructeur contient :

```
clockedBuffer = buffer as Acb4000BufferController;
Sequencer = new(ecc, buffer);
ConnectBufferClockInputs();
```

Dans `Acb4000AicRegisters.Clocks.cs`, la puce possède également l'arbitrage des cycles du tampon :

```
private readonly Acb4000BufferController? clockedBuffer;
private bool peripheralAddressSampled;
private bool hostAddressSampled;
private uint peripheralAddressEpoch;
private uint hostAddressEpoch;
```

Ces champs et les méthodes suivantes doivent rejoindre la carte :

```
Winchester/ACB4000/Services/Acb4000.Wiring.Buffer.cs
```

| Méthode                             | Destination                                             |
| ----------------------------------- | ------------------------------------------------------- |
| `ConnectBufferClockInputs()`        | `Acb4000.Wiring.Buffer.cs`                              |
| `ReceivePeripheralCycle()`          | `Acb4000.Wiring.Buffer.cs`                              |
| `ReceiveHostCycle()`                | `Acb4000.Wiring.Buffer.cs`                              |
| `UpdateBufferClockRequest()`        | `Acb4000.Wiring.Buffer.cs`                              |
| `BufferClockFell()`                 | `Acb4000.Wiring.Buffer.cs`                              |
| `ConfigureClockedBufferTransfers()` | Scinder la configuration de la puce et celle du câblage |
| `AdvanceSystemHalfCycles()`         | `Aic010.Clocks.cs`                                      |
| `AdvanceReferenceHalfCycles()`      | `Aic010.Clocks.cs`                                      |
| `ClockReferenceCell()`              | `Acb4000.Wiring.Clocks.cs`                              |

**Nouveau constructeur AIC-010 :**

```
public Aic010(IAic010SequencerBus buffer)
{
    ArgumentNullException.ThrowIfNull(buffer);

    Ecc = new Aic010Ecc();
    Sequencer = new Aic010Sequencer(Ecc, buffer);
}
```

**Nouveau raccordement dans la carte :**

```
private void ConnectBufferClockInputs()
{
    _sequencerBuffer.PeripheralCycleChanged += ReceivePeripheralCycle;
    _sequencerBuffer.HostCycleChanged += ReceiveHostCycle;

    ReceivePeripheralCycle(
        _sequencerBuffer.PeripheralCyclePending,
        _sequencerBuffer.PeripheralCycleEpoch);

    ReceiveHostCycle(
        _sequencerBuffer.HostCyclePending,
        _sequencerBuffer.HostCycleEpoch);

    _aic.Clocks.BufferClockFell += BufferClockFell;
}
```

Les événements de sortie et méthodes d'entrée nécessaires deviennent accessibles au propriétaire de la puce. Les états d'arbitrage restent privés dans la carte.

# **3. Adaptec AIC-250**

## **3.1. Architecture et déplacements**

```
Chips/Controllers/Adaptec/AIC250/
├── Constants/
│   ├── Aic250.Mfm.Constants.cs
│   ├── Aic250.Read.Synchronizer.Constants.cs
│   └── Aic250.Write.Encoder.Constants.cs
├── Interfaces/
│   ├── IAic250.Read.Synchronizer.cs
│   └── IAic250.Write.Encoder.cs
└── Services/
    ├── Aic250.Read.Synchronizer.cs
    └── Aic250.Write.Encoder.cs
```

| Fichier source                          | Destination                                                  |
| --------------------------------------- | ------------------------------------------------------------ |
| `Constants/Acb4000ReadSyncConstants.cs` | `AIC250/Constants/Aic250.Read.Synchronizer.Constants.cs`     |
| `Constants/Acb4000MfmWriteConstants.cs` | `AIC250/Constants/Aic250.Write.Encoder.Constants.cs`         |
| `Constants/Acb4000MfmConstants.cs`      | Scinder les constantes physiques et celles du codec de piste |
| `Services/Acb4000ReadSynchronizer.cs`   | `AIC250/Services/Aic250.Read.Synchronizer.cs`                |
| `Services/Acb4000MfmWriteEncoder.cs`    | `AIC250/Services/Aic250.Write.Encoder.cs`                    |

**Ne pas déplacer intégralement&#x20;**`Acb4000ReadChannel.cs`**,&#x20;**`Acb4000WriteChannel.cs`**&#x20;ou&#x20;**`Acb4000FormatChannel.cs`**&#x20;dans AIC250.** Ces classes manipulent des champs disque, le microprogramme AIC-010 et les séquences du firmware de la carte.

## **3.2. Interfaces de la puce**

```
public interface IAic250ReadSynchronizer
{
    void Reset();
    bool ClockCell(bool cell, bool readGate);
}
```

```
public interface IAic250WriteEncoder
{
    void Reset();
    byte ClockBit(bool data, bool writeAddressMark);
}
```

Renommer les implémentations :

```
public sealed class Aic250ReadSynchronizer
    : IAic250ReadSynchronizer
```

```
public sealed class Aic250WriteEncoder
    : IAic250WriteEncoder
```

Les algorithmes existants restent identiques pendant le déplacement.

## **3.3. Extraire le pipeline physique de lecture**

Dans `Acb4000ReadChannel.cs` :

```
var delayedCell =
    (nativeReadPipeline & D.ReadDelayOutputMask) != 0;

nativeReadPipeline =
    (nativeReadPipeline << 1) | (cell ? 1u : 0u);

cell = delayedCell;
```

Ce pipeline ne doit être déplacé dans AIC250 qu'après confirmation qu'il représente effectivement le retard interne du circuit et non un retard du câblage de la carte.

Si cette attribution est confirmée, créer :

```
AIC250/Services/Aic250.Read.Pipeline.cs
```

```
public sealed class Aic250ReadPipeline
{
    private uint pipeline;

    public bool ClockCell(bool cell)
    {
        var output =
            (pipeline & Aic250ReadSynchronizerConstants
                .ReadDelayOutputMask) != 0;

        pipeline = (pipeline << 1) | (cell ? 1u : 0u);

        return output;
    }

    public void Reset() => pipeline = 0;
}
```

Remplacer dans le canal de lecture :

```
private uint nativeReadPipeline;
```

par :

```
private readonly Aic250ReadPipeline readPipeline = new();
```

Et remplacer le décalage manuel par :

```
cell = readPipeline.ClockCell(cell);
```

Les remises à zéro existantes doivent appeler `readPipeline.Reset()`.

# **4. Adaptec AIC-300**

## **4.1. Architecture et déplacements**

```
Chips/Controllers/Adaptec/AIC300/
├── Constants/
│   ├── Aic300.Registers.Constants.cs
│   ├── Aic300.Buffer.Constants.cs
│   └── Aic300.Host.Constants.cs
├── Interfaces/
│   ├── IAic300.cs
│   └── IAic300.Memory.cs
└── Services/
    ├── Aic300.cs
    ├── Aic300.Registers.cs
    ├── Aic300.Buffer.cs
    ├── Aic300.Buffer.Peripheral.cs
    ├── Aic300.Host.cs
    └── Aic300.Host.Cycles.cs
```

| Fichier source                             | Destination                                                                           |
| ------------------------------------------ | ------------------------------------------------------------------------------------- |
| `Acb4000BufferController.cs`               | `Aic300.cs`, `Aic300.Registers.cs`, `Aic300.Buffer.cs`, `Aic300.Buffer.Peripheral.cs` |
| `Acb4000BufferController.HostCycles.cs`    | `Aic300.Host.Cycles.cs`                                                               |
| `Acb4000BufferController.HostInterface.cs` | `Aic300.Host.cs`                                                                      |
| `Acb4000BufferConstants.cs`                | Répartir entre les trois fichiers de constantes                                       |

## **4.2. Découpage des méthodes**

Depuis `Acb4000BufferController.cs` :

| Méthodes                                                                  | Fichier cible                 |
| ------------------------------------------------------------------------- | ----------------------------- |
| Constructeur, propriétés générales                                        | `Aic300.cs`                   |
| `CanRead`, `CanWrite`, `TryRead`, `TryWrite`                              | `Aic300.Registers.cs`         |
| `Low`, `High`, `Next`, `ReadBuffer`, `WriteBuffer`                        | `Aic300.Buffer.cs`            |
| `ConfigureClockedTransfers`, `RequestBufferRead`, `TryCompleteBufferRead` | `Aic300.Buffer.Peripheral.cs` |
| `RequestBufferWrite`, `TryCompleteBufferWrite`, `CompletePeripheralCycle` | `Aic300.Buffer.Peripheral.cs` |
| `CancelBufferTransfers`, `TryTransferPeripheral`                          | `Aic300.Buffer.Peripheral.cs` |
| `TryBeginHostRead`, `TryBeginHostWrite`, `CompleteHostAcknowledgement`    | `Aic300.Host.Cycles.cs`       |
| `CancelHostTransfer`, `TryTransferHost`                                   | `Aic300.Host.Cycles.cs`       |

Les champs privés suivent les fonctionnalités auxquelles ils appartiennent.

## **4.3. Extraire les constantes spécifiques au firmware**

Dans `Acb4000BufferConstants.cs`, retirer les constantes suivantes de la future puce AIC300 :

```
internal const byte HostTargetControl =
    EnableInitiator | EnableTarget;

internal const byte HostReadPreparation =
    HostTargetControl | ReadPeripheral;

internal const byte HostReadControl =
    HostReadPreparation | ReadLatch;

internal const byte HostWriteControl =
    HostTargetControl | WriteLatch;

internal const byte FirmwareBufferSize = 0x03;
internal const byte FirmwareDmaControl = EnableInitiator;
```

**Destination :**

```
Winchester/ACB4000/Constants/
└── Acb4000.Firmware.Buffer.Constants.cs
```

**Nouveau code :**

```
internal static class Acb4000FirmwareBufferConstants
{
    internal const byte HostTargetControl =
        Aic300RegisterConstants.EnableInitiator |
        Aic300RegisterConstants.EnableTarget;

    internal const byte HostReadPreparation =
        HostTargetControl |
        Aic300RegisterConstants.ReadPeripheral;

    internal const byte HostReadControl =
        HostReadPreparation |
        Aic300RegisterConstants.ReadLatch;

    internal const byte HostWriteControl =
        HostTargetControl |
        Aic300RegisterConstants.WriteLatch;

    internal const byte FirmwareBufferSize = 0x03;

    internal const byte FirmwareDmaControl =
        Aic300RegisterConstants.EnableInitiator;
}
```

La puce conserve ses masques, registres, pointeurs et fonctionnalités DMA. La carte conserve les valeurs utilisées pour la programmer.

## **4.4. Découpler AIC300 du séquenceur AIC010**

Actuellement :

```
public sealed partial class Acb4000BufferController
    : IAcb4000SequencerBus
```

Remplacer par :

```
public sealed partial class Aic300 : IAic300
```

Créer dans la carte :

```
Winchester/ACB4000/Services/
└── Acb4000.Wiring.SequencerBus.cs
```

```
internal sealed class Acb4000SequencerBus(Aic300 buffer)
    : IAic010SequencerBus
{
    public byte ReadBuffer() =>
        buffer.ReadBuffer();

    public void WriteBuffer(byte value) =>
        buffer.WriteBuffer(value);

    public void ConfigureClockedTransfers(bool enabled) =>
        buffer.ConfigureClockedTransfers(enabled);

    public void RequestBufferRead() =>
        buffer.RequestBufferRead();

    public bool TryCompleteBufferRead(out byte value) =>
        buffer.TryCompleteBufferRead(out value);

    public void RequestBufferWrite(byte value) =>
        buffer.RequestBufferWrite(value);

    public bool TryCompleteBufferWrite() =>
        buffer.TryCompleteBufferWrite();

    public void CancelBufferTransfers() =>
        buffer.CancelBufferTransfers();
}
```

Ainsi, AIC300 ne dépend pas d'AIC010, et inversement.

## **4.5. Corriger l'instanciation dans ACB4000**

**Ancien code :**

```
_sequencerBuffer = new(_buffer);
_aic = new(new Acb4000EccRegisters(), _sequencerBuffer);
InitializeAic();
```

**Nouveau code :**

```
_sequencerBuffer = new Aic300(_buffer);

_aic = new Aic010(
    new Acb4000SequencerBus(_sequencerBuffer));

ConnectBufferClockInputs();
InitializeAic();
```

La RAM reste empruntée par la puce, sans copie supplémentaire et sans allocation par transfert.

# **5. Carte ACB4000**

## **5.1. Architecture complète proposée**

Destination : `AcornEmu/Machines/BbcMicro/Common/Hardware/Winchester/ACB4000/`

```
ACB4000/
├── Constants/
│   ├── Acb4000.Constants.cs
│   ├── Acb4000.Bus.Constants.cs
│   ├── Acb4000.Command.Options.Constants.cs
│   ├── Acb4000.Diagnostics.Constants.cs
│   ├── Acb4000.Memory.Constants.cs
│   ├── Acb4000.Firmware.Aic010.Constants.cs
│   ├── Acb4000.Firmware.Buffer.Constants.cs
│   ├── Acb4000.Firmware.Read.Constants.cs
│   ├── Acb4000.Firmware.Write.Constants.cs
│   ├── Acb4000.Firmware.Format.Constants.cs
│   ├── Acb4000.Field.Constants.cs
│   ├── Acb4000.Format.Constants.cs
│   ├── Acb4000.Format.Channel.Constants.cs
│   ├── Acb4000.Parameters.Constants.cs
│   ├── Acb4000.Parameters.Physical.Constants.cs
│   ├── Acb4000.Positioning.Constants.cs
│   ├── Acb4000.Search.Constants.cs
│   ├── Acb4000.Search.Data.Constants.cs
│   ├── Acb4000.Search.Timing.Constants.cs
│   ├── Acb4000.Translation.Constants.cs
│   └── Acb4000.ErrorCheck.Constants.cs
├── Enums/
│   ├── Acb4000.Stage.cs
│   ├── Acb4000.Bus.Phase.cs
│   ├── Acb4000.Command.Code.cs
│   ├── Acb4000.Field.Kind.cs
│   ├── Acb4000.Read.ErrorMode.cs
│   ├── Acb4000.Search.Wait.cs
│   ├── Acb4000.Positioning.Phase.cs
│   ├── Acb4000.Positioning.Purpose.cs
│   ├── Acb4000.Format.Channel.Phase.cs
│   └── Acb4000.Write.Channel.Phase.cs
├── Interfaces/
│   ├── IAcb4000.cs
│   ├── IAcb4000.Bus.cs
│   ├── IAcb4000.RegisterBus.cs
│   └── IAcb4000.Storage.cs
└── Services/
    ├── Acb4000.cs
    ├── Acb4000.Bus.cs
    ├── Acb4000.Commands.cs
    ├── Acb4000.Commands.Options.cs
    ├── Acb4000.Buffer.Dma.cs
    ├── Acb4000.Diagnostics.cs
    ├── Acb4000.Memory.cs
    ├── Acb4000.Firmware.cs
    ├── Acb4000.Firmware.Ecc.cs
    ├── Acb4000.Firmware.Read.cs
    ├── Acb4000.Firmware.Write.cs
    ├── Acb4000.Wiring.Clocks.cs
    ├── Acb4000.Wiring.Buffer.cs
    ├── Acb4000.Wiring.SequencerBus.cs
    ├── Acb4000.Drive.Outputs.cs
    ├── Acb4000.Drive.Parameters.cs
    ├── Acb4000.Drive.Parameters.Physical.cs
    ├── Acb4000.Field.Codec.cs
    ├── Acb4000.Field.Id.cs
    ├── Acb4000.Format.cs
    ├── Acb4000.Format.Channel.cs
    ├── Acb4000.Format.Channel.Sequencer.cs
    ├── Acb4000.Format.Defects.cs
    ├── Acb4000.Format.Geometry.cs
    ├── Acb4000.Format.Request.cs
    ├── Acb4000.Parameters.cs
    ├── Acb4000.Parameters.Channel.cs
    ├── Acb4000.Positioning.cs
    ├── Acb4000.Positioning.Controller.cs
    ├── Acb4000.Read.cs
    ├── Acb4000.Read.Channel.cs
    ├── Acb4000.Write.Channel.cs
    ├── Acb4000.Search.Data.cs
    ├── Acb4000.Search.Budget.cs
    ├── Acb4000.Search.Deadline.cs
    ├── Acb4000.Search.Timing.cs
    ├── Acb4000.Statistics.cs
    ├── Acb4000.Track.Layout.cs
    ├── Acb4000.Transfers.cs
    ├── Acb4000.Translation.cs
    ├── Acb4000.ErrorCheck.cs
    ├── Acb4000.ErrorCorrection.cs
    └── Acb4000.Mfm.Encoding.cs
```

## **5.2. Déplacements des services de la carte**

Tous les fichiers sources ci-dessous proviennent de l'ancien dossier `Chips/Controllers/Adaptec/ACB4000/ACB4000/Services/`.

| Source                              | Destination dans `ACB4000/Services/`         |
| ----------------------------------- | -------------------------------------------- |
| `Acb4000.cs`                        | `Acb4000.cs`                                 |
| `Acb4000.Aic.cs`                    | Scinder dans `Firmware.*` et `Wiring.Clocks` |
| `Acb4000Bus.cs`                     | `Acb4000.Bus.cs`                             |
| `Acb4000.Commands.cs`               | `Acb4000.Commands.cs`                        |
| `Acb4000.CommandOptions.cs`         | `Acb4000.Commands.Options.cs`                |
| `Acb4000.BufferDma.cs`              | `Acb4000.Buffer.Dma.cs`                      |
| `Acb4000.Diagnostics.cs`            | `Acb4000.Diagnostics.cs`                     |
| `Acb4000.Memory.cs`                 | `Acb4000.Memory.cs`                          |
| `Acb4000.DriveOutputs.cs`           | `Acb4000.Drive.Outputs.cs`                   |
| `Acb4000DriveParameters.cs`         | `Acb4000.Drive.Parameters.cs`                |
| `Acb4000PhysicalParameters.cs`      | `Acb4000.Drive.Parameters.Physical.cs`       |
| `Acb4000FieldCodec.cs`              | `Acb4000.Field.Codec.cs`                     |
| `Acb4000IdField.cs`                 | `Acb4000.Field.Id.cs`                        |
| `Acb4000.Formatting.cs`             | `Acb4000.Format.cs`                          |
| `Acb4000FormatChannel.cs`           | `Acb4000.Format.Channel.cs`                  |
| `Acb4000FormatChannel.Sequencer.cs` | `Acb4000.Format.Channel.Sequencer.cs`        |
| `Acb4000FormatDefects.cs`           | `Acb4000.Format.Defects.cs`                  |
| `Acb4000FormatGeometry.cs`          | `Acb4000.Format.Geometry.cs`                 |
| `Acb4000FormatRequest.cs`           | `Acb4000.Format.Request.cs`                  |
| `Acb4000.Parameters.cs`             | `Acb4000.Parameters.cs`                      |
| `Acb4000ParameterChannel.cs`        | `Acb4000.Parameters.Channel.cs`              |
| `Acb4000.Positioning.cs`            | `Acb4000.Positioning.cs`                     |
| `Acb4000Positioning.cs`             | `Acb4000.Positioning.Controller.cs`          |
| `Acb4000.ReadChannel.cs`            | `Acb4000.Read.cs`                            |
| `Acb4000ReadChannel.cs`             | `Acb4000.Read.Channel.cs`                    |
| `Acb4000WriteChannel.cs`            | `Acb4000.Write.Channel.cs`                   |
| `Acb4000.SearchData.cs`             | `Acb4000.Search.Data.cs`                     |
| `Acb4000SearchBudget.cs`            | `Acb4000.Search.Budget.cs`                   |
| `Acb4000SearchDeadline.cs`          | `Acb4000.Search.Deadline.cs`                 |
| `Acb4000.SearchTiming.cs`           | `Acb4000.Search.Timing.cs`                   |
| `Acb4000.Statistics.cs`             | `Acb4000.Statistics.cs`                      |
| `Acb4000TrackLayout.cs`             | `Acb4000.Track.Layout.cs`                    |
| `Acb4000.Transfers.cs`              | `Acb4000.Transfers.cs`                       |
| `Acb4000.Translation.cs`            | `Acb4000.Translation.cs`                     |
| `Acb4000ErrorCheck.cs`              | `Acb4000.ErrorCheck.cs`                      |
| `Acb4000ErrorCorrection.cs`         | `Acb4000.ErrorCorrection.cs`                 |
| `Acb4000MfmEncoding.cs`             | `Acb4000.Mfm.Encoding.cs`                    |

Les codecs MFM et ECC utilisés pour construire les pistes restent des fonctions de la carte ou des codecs génériques. Ils ne doivent pas être assimilés automatiquement au fonctionnement physique des ASIC.

## **5.3. Découpage de&#x20;**`Acb4000.Aic.cs`

| Méthode                       | Fichier cible               |
| ----------------------------- | --------------------------- |
| `AdvanceIdleTicks()`          | `Acb4000.Wiring.Clocks.cs`  |
| `TickAicSystemClock()`        | `Acb4000.Wiring.Clocks.cs`  |
| `InitializeAic()`             | `Acb4000.Firmware.cs`       |
| `BeginNativeReadBuffer()`     | `Acb4000.Firmware.Read.cs`  |
| `MaintainNativeReadCounter()` | `Acb4000.Firmware.Read.cs`  |
| `BeginNativeDataRead()`       | `Acb4000.Firmware.Read.cs`  |
| `EndNativeRead()`             | `Acb4000.Firmware.Read.cs`  |
| `BeginNativeWrite()`          | `Acb4000.Firmware.Write.cs` |

## **5.4. Constantes à déplacer dans le firmware**

| Source                               | Destination                            |
| ------------------------------------ | -------------------------------------- |
| `Acb4000AicFirmwareConstants.cs`     | `Acb4000.Firmware.Aic010.Constants.cs` |
| `Acb4000ReadSequencerConstants.cs`   | `Acb4000.Firmware.Read.Constants.cs`   |
| `Acb4000WriteSequencerConstants.cs`  | `Acb4000.Firmware.Write.Constants.cs`  |
| `Acb4000FormatSequencerConstants.cs` | `Acb4000.Firmware.Format.Constants.cs` |

Aucune table du microprogramme ACB4000 ne doit rester dans AIC010.

# **6. Corrections des puces**

## **6.1. AIC010 : supprimer la dépendance au polynôme du firmware**

Fichier source : `Acb4000EccRegisters.cs`.

Actuellement, la puce appelle une fonction du codec de la carte :

```
_syndrome = Acb4000ErrorCheck.AdvanceByte(
    _syndrome, value, Polynomial);
```

Après déplacement, cette dépendance devient interdite.

Créer :

```
AIC010/Services/Aic010.Ecc.Byte.cs
```

Premier remplacement, fonctionnel et indépendant :

```
private uint AdvanceByte32(uint syndrome, byte value)
{
    syndrome ^= (uint)value << 24;

    for (var bit = 0; bit < 8; bit++)
    {
        syndrome = (syndrome << 1) ^
            ((syndrome & 0x80000000u) != 0
                ? Polynomial
                : 0u);
    }

    return syndrome;
}
```

Puis remplacer l'appel par :

```
_syndrome = AdvanceByte32(_syndrome, value);
```

Cette version constitue une référence de validation. Elle ne doit pas être conservée comme version finale si elle régresse face à la table existante.

## **6.2. AIC010 : indépendance des constantes MFM**

Dans `Acb4000Clocks.cs` :

```
private int referenceDivider =
    M.BitsPerByte / R.TwoCyclesPerByte;
```

L'horloge de l'AIC010 ne doit pas importer les constantes de la carte ou de l'AIC250 pour connaître la taille d'un octet.

Remplacer par :

```
private int referenceDivider =
    Aic010ClockConstants.BitsPerByte /
    Aic010RegisterConstants.TwoCyclesPerByte;
```

Ajouter dans `Aic010.Clocks.Constants.cs` :

```
internal const int BitsPerByte = 8;
```

Appliquer également cette correction dans `WriteControl()`.

## **6.3. AIC010 : décodage de la mémoire de carte**

Dans `Acb4000.Memory.cs`, le décodage de la page mémoire utilise :

```
E.RegisterPage
```

La page mémoire de l'ASIC dépend de son raccordement au processeur de la carte.

Déplacer cette constante vers :

```
ACB4000/Constants/Acb4000.Memory.Constants.cs
```

Remplacer les références correspondantes par :

```
M.RegisterPage
```

Les numéros de registres internes restent dans AIC010. L'adresse absolue sur le bus de l'8085 appartient à l'ACB4000.

# **7. Optimisations des véritables puces**

Les optimisations suivantes sont des candidats à mesurer, pas des gains déjà démontrés.

## **7.1. AIC010 — ECC programmable avec table précalculée**

**Fichier :** `Aic010.Ecc.Byte.cs`

**Problème :** l'ancien chemin rapide dépend d'un polynôme particulier du firmware ACB4000. Les autres polynômes utilisent huit itérations par octet.

Utiliser une table propre à chaque instance, recalculée seulement lorsque le polynôme change.

```
private readonly uint[] _byteTable = new uint[256];
private uint _tablePolynomial;
private bool _byteTableValid;

private void EnsureByteTable()
{
    var polynomial = Polynomial;

    if (_byteTableValid &&
        _tablePolynomial == polynomial)
        return;

    for (var value = 0; value < _byteTable.Length; value++)
    {
        var residue = (uint)value << 24;

        for (var bit = 0; bit < 8; bit++)
        {
            residue = (residue << 1) ^
                ((residue & 0x80000000u) != 0
                    ? polynomial
                    : 0u);
        }

        _byteTable[value] = residue;
    }

    _tablePolynomial = polynomial;
    _byteTableValid = true;
}

private uint AdvanceByte32(uint syndrome, byte value)
{
    EnsureByteTable();

    return (syndrome << 8) ^
        _byteTable[(byte)((syndrome >> 24) ^ value)];
}
```

Ne pas utiliser ce chemin pour les modes 16/24 bits, CLEAR ou feedback désactivé sans validation spécifique.

## **7.2. AIC300 — mettre en cache le masque des pointeurs**

**Fichier :** `Aic300.Buffer.cs`

**Code actuel :**

```
private int PointerMask =>
    (size << C.HighByteShift) | C.PointerLowMask;

private ushort Next(ushort pointer) =>
    (ushort)((pointer + 1) & PointerMask);
```

Le masque ne change que lors des écritures de taille ou du RESET.

**Nouveau code :**

```
private int _pointerMask = C.PointerLowMask;

private void SetBufferSize(byte value)
{
    size = value;

    _pointerMask =
        (value << C.HighByteShift) |
        C.PointerLowMask;
}

private ushort Next(ushort pointer) =>
    (ushort)((pointer + 1) & _pointerMask);
```

Dans `Aic300.Registers.cs`, remplacer :

```
case C.BufferSize:
    size = value;
    break;
```

par :

```
case C.BufferSize:
    SetBufferSize(value);
    break;
```

Et lors du RESET, remplacer :

```
dmaControl = size = 0;
```

par :

```
dmaControl = 0;
SetBufferSize(0);
```

Valider les débordements de pointeurs pour toutes les tailles programmables.

## **7.3. AIC250 — simplifier l'encodage MFM**

**Fichier :** `Aic250.Write.Encoder.cs`

**Code actuel :**

```
var clock =
    !previousData && !data && !suppressNextClock;

var pair = (uint)(
    (clock ? 1 << C.ClockCellShift : 0) |
    (data ? 1 : 0));
```

**Version candidate :**

```
var pair = data
    ? 1u
    : previousData || suppressNextClock
        ? 0u
        : 1u << C.ClockCellShift;
```

Comparer le code machine généré et les performances réelles. Conserver la version actuelle si le JIT produit déjà un meilleur résultat.

Ne modifier ni le retard de trois bits, ni le comportement WAM, ni la précompensation.

# **8. Réorganisation des tests**

```
RetroMediaLab.Chips.Tests/
└── Controllers/Adaptec/
    ├── AIC010/
    │   ├── Aic010.Registers.Tests.cs
    │   ├── Aic010.Ecc.Tests.cs
    │   └── Aic010.Sequencer.Tests.cs
    ├── AIC250/
    │   ├── Aic250.Read.Synchronizer.Tests.cs
    │   └── Aic250.Write.Encoder.Tests.cs
    └── AIC300/
        ├── Aic300.Buffer.Tests.cs
        └── Aic300.Host.Tests.cs
```

| Tests actuels                     | Destination                                           |
| --------------------------------- | ----------------------------------------------------- |
| `Acb4000AicRegisterTests.cs`      | AIC010                                                |
| `Acb4000EccRegisterTests.cs`      | AIC010                                                |
| `Acb4000SequencerTests.cs`        | AIC010                                                |
| `Acb4000ReadSynchronizerTests.cs` | AIC250                                                |
| `Acb4000MfmWriteEncoderTests.cs`  | AIC250                                                |
| `Acb4000BufferControllerTests.cs` | AIC300                                                |
| `Acb4000HostInterfaceTests.cs`    | AIC300 pour les tests intrinsèques                    |
| `Acb4000ClockedBufferTests.cs`    | Scinder entre les puces et les tests de câblage Acorn |
| `Acb4000CommandTests.*.cs`        | LocalEmulationTests, ACB4000                          |
| `Acb4000ReadChannelTests.cs`      | LocalEmulationTests, ACB4000                          |
| `Acb4000WriteChannelTests.cs`     | LocalEmulationTests, ACB4000                          |
| `Acb4000FormatChannelTests.cs`    | LocalEmulationTests, ACB4000                          |
| `Acb4000ParameterChannelTests.cs` | LocalEmulationTests, ACB4000                          |
| `Acb4000PositioningTests.cs`      | LocalEmulationTests, ACB4000                          |
| `Acb4000SearchBudgetTests.cs`     | LocalEmulationTests, ACB4000                          |
| `Acb4000SearchDeadlineTests.cs`   | LocalEmulationTests, ACB4000                          |
| `Acb4000FieldCodecTests.cs`       | LocalEmulationTests, ACB4000                          |
| `Acb4000ErrorCheckTests.cs`       | LocalEmulationTests, ACB4000                          |

# **9. Documentation**

```
docs/
├── chips/Controllers/Adaptec/
│   ├── AIC010.md
│   ├── AIC250.md
│   └── AIC300.md
└── machines/Acorn/Winchester/
    ├── ACB4000.md
    ├── ACB4000.Wiring.Buffer.md
    └── ACB4000.Profile.md
```

Répartir le contenu actuel de `AdaptecAcb4000.md` entre les trois fiches des puces et celle de la carte, sans perdre les références constructeurs ni les résultats historiques.

# **10. Ordre d'exécution**

| Étape | Travail                                           |
| ----- | ------------------------------------------------- |
| 1     | Mesures de référence des trois ASIC               |
| 2     | Extraction et renommage AIC010                    |
| 3     | Extraction et renommage AIC250                    |
| 4     | Extraction et renommage AIC300                    |
| 5     | Déplacement de l'ACB4000 vers AcornEmu            |
| 6     | Correction des dépendances et du câblage          |
| 7     | Déplacement des tests et documents                |
| 8     | Validation Debug/Release                          |
| 9     | Mesures après réorganisation                      |
| 10    | Corrections intrinsèques des ASIC                 |
| 11    | Optimisations individuelles des ASIC              |
| 12    | Comparaisons avant/après en ns, µs et pourcentage |

**Ne pas entreprendre maintenant les optimisations de la carte ACB4000, du firmware, du Winchester ou d'AcornEmu.**

Réserve de l'audit : les principales sources ont été relues directement sur `osd-support`, mais l'inventaire secondaire provient de l'index GitHub de la branche par défaut. Les propositions de code n'ont pas été compilées ni mesurées. L'audit fonctionnel exhaustif des trois ASIC reste à compléter à partir de leurs fiches techniques respectives.