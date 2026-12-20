# BBC Master Turbo

Configuration : Master 128, MOS 3.20 et BASIC IV, WD1770, carte ADC06 avec 65C102 à 4 MHz et 64 Kio. ROM d’origine Acorn Master Turbo 65C102.rom (2048 octets).

Logiciel : Elite 1986 [h5], image locale déjà utilisée pour le Master 128. Son chargeur sélectionne TubeElt lorsqu’un second processeur est présent, avant la branche Master 128. Démarrage *DISC puis *EXEC !BOOT, choix N, lancement et vue gauche.

## Constat initial : sauvegarde absente

Avant correction, le contexte BBC excluait les configurations Tube (`_tube is null` dans StateType). L’état Master 128 ne couvrait ni le parasite ni l’ULA. Les premiers passages rejouaient le même démarrage interprété puis sélectionnaient les deux moteurs avant 10 s de chauffe et 30 s de mesure. Les résultats conservaient les empreintes initiales et les compteurs d’activité des deux CPU.

Correction réalisée ensuite : états ULA, carte Turbo, RAM parasite, ROM déconnectable, reset, échéance et CPU 65C102 intégrés au contexte machine. Les codes avant/après et les résultats de reprise figurent ci-dessous.

La capture PrepareScene montre le vol en vue gauche avec l’édition Tube. CPU parasite actif pendant le démarrage (188 817 422 cycles).

### Mesures initiales par démarrage rejoué

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 29,615 | 2,907 |
| DebugOptimized | — | — |
| Release | 188,046 | 14,828 |

## Coût du dynarec du parasite

Release : 35 539 290 entrées natives parasite pour 35 622 902 cycles (0,998 entrée/cycle), en plus de 335 943 entrées hôte. `TurboBoard.RunHostCycle()` appelle `_cpu.Clock()` jusqu’à son échéance. Le natif est donc sollicité à une granularité de cycle sur ce raccordement. Le débit mesuré est inférieur de 92,11 % à l’interpréteur. Même vidéo initiale et mêmes contextes CPU initiaux dans les deux passages.

Pistes : exécution du parasite par instructions/blocs jusqu’à une échéance Tube observable, réduction des transitions hôte/natif et synchronisations d’état. Préserver IRQ/NMI, reset et échanges Tube ; la part exacte de chaque coût n’est pas isolée par ces seuls FPS. Aucun correctif de production dans la campagne. Charge hôte non isolée.

## Correction appliquée : contexte complet Turbo

L’ULA conserve les deux sens de FIFO, les derniers octets lus, le contrôle, les niveaux publiés et les transactions de bus suspendues. La carte conserve RAM, état CPU complet, mapping ROM, reset et cible de cycles. Les callbacks existants restent attachés ; la restauration remet directement les états sans publier de front ni exécuter de cycle. Le contexte machine passe en version 2 ; les états existants des machines sans Tube restent lisibles. Master 512 et Compact ne sont pas déclarés sauvegardables par ce raccordement.

### `src\RetroMediaLab.Chips\IO\Acorn\Tube\ULA\Constants\TubeConstants.cs`

Code à remplacer :

```csharp
namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants;

public static class TubeConstants
{
    public const int Channels = 4;
    public const int RegisterMask = 7;
    public const int ChannelOneCapacity = 24;
    public const int LatchCapacity = 1;
    public const int SingleByteTransfer = 1;
    public const int TwoByteTransfer = 2;
    public const int DataRegisterMask = 1;
    public const int ChannelThree = 2;
    public const int ChannelThreeCapacity = 2;
    public const int ChannelFour = 3;
    public const byte Available = 0x80;
    public const byte Space = 0x40;
    public const byte HostInterrupt = 0x01;
    public const byte ParasiteInterruptOne = 0x02;
    public const byte ParasiteInterruptFour = 0x04;
    public const byte ParasiteNmi = 0x08;
    public const byte TwoByteTransfers = 0x10;
    public const byte ParasiteReset = 0x20;
    public const byte ResetRegisters = 0x40;
    public const byte SetFlags = 0x80;
    public const byte ControlMask = 0x3f;
    public const byte WritableControlMask = ControlMask | ResetRegisters;
    public const int DmaDataRegister = 5;
    public const int TurboRamBytes = 65536;
    public const int TurboRomBytes = 2048;
    public const int TurboRomStart = 0xf000;
    public const int TurboRegisters = 0xfef8;
    public const int TurboCyclesPerHostCycle = 2;
    public const int Master512CyclesPerHostCycle = 5;
    public const int Master512RamBytes = 524288;
    public const int Master512RomBytes = 16384;
    public const int X86AddressMask = 0xfffff;
    public const int X86RomStart = 0xc0000;
    public const int X86RamMirrorStart = 0x80000;
    public const int X86RamMirrorOffset = 0x40000;
    public const int X86TubePort = 0x80;
}
```

Nouveau code complet :

```csharp
namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants;

public static class TubeConstants
{
    public const int StateVersion = 1;
    public const int TurboStateVersion = 1;
    public const int Channels = 4;
    public const int RegisterMask = 7;
    public const int ChannelOneCapacity = 24;
    public const int LatchCapacity = 1;
    public const int SingleByteTransfer = 1;
    public const int TwoByteTransfer = 2;
    public const int DataRegisterMask = 1;
    public const int ChannelThree = 2;
    public const int ChannelThreeCapacity = 2;
    public const int ChannelFour = 3;
    public const byte Available = 0x80;
    public const byte Space = 0x40;
    public const byte HostInterrupt = 0x01;
    public const byte ParasiteInterruptOne = 0x02;
    public const byte ParasiteInterruptFour = 0x04;
    public const byte ParasiteNmi = 0x08;
    public const byte TwoByteTransfers = 0x10;
    public const byte ParasiteReset = 0x20;
    public const byte ResetRegisters = 0x40;
    public const byte SetFlags = 0x80;
    public const byte ControlMask = 0x3f;
    public const byte WritableControlMask = ControlMask | ResetRegisters;
    public const int DmaDataRegister = 5;
    public const int TurboRamBytes = 65536;
    public const int TurboRomBytes = 2048;
    public const int TurboRomStart = 0xf000;
    public const int TurboRegisters = 0xfef8;
    public const int TurboCyclesPerHostCycle = 2;
    public const int Master512CyclesPerHostCycle = 5;
    public const int Master512RamBytes = 524288;
    public const int Master512RomBytes = 16384;
    public const int X86AddressMask = 0xfffff;
    public const int X86RomStart = 0xc0000;
    public const int X86RamMirrorStart = 0x80000;
    public const int X86RamMirrorOffset = 0x40000;
    public const int X86TubePort = 0x80;
}
```

### `src\RetroMediaLab.Chips\IO\Acorn\Tube\ULA\Contracts\Tube.Ula.State.cs`

Créer le fichier.

Nouveau code complet :

```csharp
namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Contracts;

/// <summary>État des files, niveaux et transactions de bus du Tube ; aucun raccordement logiciel.</summary>
public sealed record TubeUlaState
{
    public required int Version { get; init; }
    public required byte[][] ToHost { get; init; }
    public required byte[][] ToParasite { get; init; }
    public required byte[] LastHost { get; init; }
    public required byte[] LastParasite { get; init; }
    public required byte Control { get; init; }
    public required bool HostReset { get; init; }
    public required bool ResetHeld { get; init; }
    public required bool HostIrq { get; init; }
    public required bool ParasiteIrq { get; init; }
    public required bool ParasiteNmi { get; init; }
    public required bool HostThreeAvailable { get; init; }
    public required bool ParasiteThreeAvailable { get; init; }
    public required bool HostThreeSpace { get; init; }
    public required bool ParasiteThreeSpace { get; init; }
    public required bool HostPhase2High { get; init; }
    public required bool HostTransferActive { get; init; }
    public required bool HostReading { get; init; }
    public required int HostRegister { get; init; }
    public required byte HostWriteData { get; init; }
    public required byte HostData { get; init; }
    public required bool ParasiteReadStrobeHigh { get; init; }
    public required bool ParasiteWriteStrobeHigh { get; init; }
    public required bool ParasiteSelected { get; init; }
    public required bool ParasiteDmaAcknowledged { get; init; }
    public required bool ParasiteReading { get; init; }
    public required bool ParasiteWriting { get; init; }
    public required bool ParasiteReadDma { get; init; }
    public required bool ParasiteWriteDma { get; init; }
    public required int ParasiteReadRegister { get; init; }
    public required int ParasiteWriteRegister { get; init; }
    public required byte ParasiteWriteData { get; init; }
    public required byte ParasiteData { get; init; }
}
```

### `src\RetroMediaLab.Chips\IO\Acorn\Tube\ULA\Services\Tube.Ula.State.cs`

Créer le fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Contracts;
using C = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;

namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Services;

public sealed partial class TubeUla
{
    public TubeUlaState CaptureState() => new()
    {
        Version = C.StateVersion,
        ToHost = _toHost.Select(queue => queue.ToArray()).ToArray(),
        ToParasite = _toParasite.Select(queue => queue.ToArray()).ToArray(),
        LastHost = (byte[])_lastHost.Clone(),
        LastParasite = (byte[])_lastParasite.Clone(),
        Control = _control,
        HostReset = _hostReset,
        ResetHeld = _resetHeld,
        HostIrq = _hostIrq,
        ParasiteIrq = _parasiteIrq,
        ParasiteNmi = _parasiteNmi,
        HostThreeAvailable = _hostThreeAvailable,
        ParasiteThreeAvailable = _parasiteThreeAvailable,
        HostThreeSpace = _hostThreeSpace,
        ParasiteThreeSpace = _parasiteThreeSpace,
        HostPhase2High = _hostPhase2High,
        HostTransferActive = _hostTransferActive,
        HostReading = _hostReading,
        HostRegister = _hostRegister,
        HostWriteData = _hostWriteData,
        HostData = _hostData,
        ParasiteReadStrobeHigh = _parasiteReadStrobeHigh,
        ParasiteWriteStrobeHigh = _parasiteWriteStrobeHigh,
        ParasiteSelected = _parasiteSelected,
        ParasiteDmaAcknowledged = _parasiteDmaAcknowledged,
        ParasiteReading = _parasiteReading,
        ParasiteWriting = _parasiteWriting,
        ParasiteReadDma = _parasiteReadDma,
        ParasiteWriteDma = _parasiteWriteDma,
        ParasiteReadRegister = _parasiteReadRegister,
        ParasiteWriteRegister = _parasiteWriteRegister,
        ParasiteWriteData = _parasiteWriteData,
        ParasiteData = _parasiteData,
    };

    /// <summary>Restaure sans transaction ni notification ; le propriétaire restaure les CPU au même instant.</summary>
    public void RestoreState(TubeUlaState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.StateVersion || state.ToHost?.Length != C.Channels
            || state.ToParasite?.Length != C.Channels || state.LastHost?.Length != C.Channels
            || state.LastParasite?.Length != C.Channels
            || (uint)state.HostRegister > C.RegisterMask
            || (uint)state.ParasiteReadRegister > C.RegisterMask
            || (uint)state.ParasiteWriteRegister > C.RegisterMask)
            throw new ArgumentException(nameof(state));
        for (int channel = 0; channel < C.Channels; channel++)
        {
            if (state.ToHost[channel] is not { } host || host.Length > Capacity(false, channel)
                || state.ToParasite[channel] is not { } parasite || parasite.Length > Capacity(true, channel))
                throw new ArgumentException(nameof(state));
        }
        for (int channel = 0; channel < C.Channels; channel++)
        {
            _toHost[channel].Clear();
            foreach (byte value in state.ToHost[channel]) _toHost[channel].Enqueue(value);
            _toParasite[channel].Clear();
            foreach (byte value in state.ToParasite[channel]) _toParasite[channel].Enqueue(value);
        }
        state.LastHost.CopyTo(_lastHost, 0);
        state.LastParasite.CopyTo(_lastParasite, 0);
        _control = state.Control;
        _hostReset = state.HostReset;
        _resetHeld = state.ResetHeld;
        _hostIrq = state.HostIrq;
        _parasiteIrq = state.ParasiteIrq;
        _parasiteNmi = state.ParasiteNmi;
        _hostThreeAvailable = state.HostThreeAvailable;
        _parasiteThreeAvailable = state.ParasiteThreeAvailable;
        _hostThreeSpace = state.HostThreeSpace;
        _parasiteThreeSpace = state.ParasiteThreeSpace;
        _hostPhase2High = state.HostPhase2High;
        _hostTransferActive = state.HostTransferActive;
        _hostReading = state.HostReading;
        _hostRegister = state.HostRegister;
        _hostWriteData = state.HostWriteData;
        _hostData = state.HostData;
        _parasiteReadStrobeHigh = state.ParasiteReadStrobeHigh;
        _parasiteWriteStrobeHigh = state.ParasiteWriteStrobeHigh;
        _parasiteSelected = state.ParasiteSelected;
        _parasiteDmaAcknowledged = state.ParasiteDmaAcknowledged;
        _parasiteReading = state.ParasiteReading;
        _parasiteWriting = state.ParasiteWriting;
        _parasiteReadDma = state.ParasiteReadDma;
        _parasiteWriteDma = state.ParasiteWriteDma;
        _parasiteReadRegister = state.ParasiteReadRegister;
        _parasiteWriteRegister = state.ParasiteWriteRegister;
        _parasiteWriteData = state.ParasiteWriteData;
        _parasiteData = state.ParasiteData;
    }
}
```

### `src\RetroMediaLab.Emulation.Acorn\Emulators\AcornEmu\Machines\BbcMaster\Turbo\Coprocessor\Contracts\BbcMaster.Turbo.Coprocessor.State.cs`

Créer le fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Contracts;

internal sealed record TurboBoardState
{
    public required int Version { get; init; }
    public required byte[] Ram { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required bool RomMapped { get; init; }
    public required bool ResetHeld { get; init; }
    public required long Target { get; init; }
}
```

### `src\RetroMediaLab.Emulation.Acorn\Emulators\AcornEmu\Machines\BbcMaster\Tube\Services\TurboBoard.cs`

Code à remplacer :

```csharp
using RetroMediaLab.Chips.CPU.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C102.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using C = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;
using Model = RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMaster.Constants.MasterModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services;

/// <summary>Carte interne ADC06 : 65C102 à 4 MHz, 64 Kio de RAM et ROM de démarrage déconnectable.</summary>
internal sealed class TurboBoard : ICpuBus, IDisposable
{
    private readonly TubeUla _tube;
    private readonly byte[] _ram = new byte[C.TurboRamBytes];
    private readonly byte[] _rom;
    private readonly Cpu65C102 _cpu;
    private readonly Action<bool> _irqChanged;
    private readonly Action<bool> _nmiChanged;
    private readonly Action<bool> _resetChanged;
    private bool _romMapped;
    private bool _resetHeld;
    private long _target;
    // Les entrées auxiliaires de ce bus gardent les niveaux constants d'ICpuBus.
    // IRQ/NMI et le reset Tube restent raccordés par leurs notifications ci-dessous.
    public CpuBusControlSignals ControlSignals => CpuBusControlSignals.None;
    public bool Irq => _tube.ParasiteIrq;
    public bool Nmi => _tube.ParasiteNmi;
    internal TurboBoard(TubeUla tube, ReadOnlySpan<byte> rom)
    {
        if (rom.Length != C.TurboRomBytes) throw new ArgumentException(nameof(rom));
        _tube = tube; _rom = rom.ToArray(); _cpu = new Cpu65C102(this, Model.CpuFrequency * C.TurboCyclesPerHostCycle);
        _irqChanged = _cpu.SetIrq;
        _nmiChanged = _cpu.SetNmi;
        _resetChanged = asserted =>
        {
            _resetHeld = asserted;
            _cpu.SetReset(asserted);
        };
        _tube.ParasiteIrqChanged = _irqChanged;
        _tube.ParasiteNmiChanged = _nmiChanged;
        _tube.ParasiteResetChanged = _resetChanged;
        _cpu.SetIrq(_tube.ParasiteIrq);
        _cpu.SetNmi(_tube.ParasiteNmi);
        _resetHeld = _tube.ResetHeld;
        _cpu.SetReset(_resetHeld);
        Reset();
    }
    internal void Reset()
    {
        _romMapped = true;
        if (!_resetHeld) _cpu.Reset();
        _target = _cpu.Cycles;
    }
    internal void RunHostCycle()
    {
        _target += C.TurboCyclesPerHostCycle;
        while (_cpu.Cycles < _target) _cpu.Clock();
    }
    internal bool UseDynarec
    {
        get => _cpu.UseDynarec;
        set => _cpu.UseDynarec = value;
    }

    public void Dispose()
    {
        try
        {
            if (ReferenceEquals(_tube.ParasiteIrqChanged, _irqChanged))
                _tube.ParasiteIrqChanged = null;
            if (ReferenceEquals(_tube.ParasiteNmiChanged, _nmiChanged))
                _tube.ParasiteNmiChanged = null;
            if (ReferenceEquals(_tube.ParasiteResetChanged, _resetChanged))
                _tube.ParasiteResetChanged = null;
        }
        finally { _cpu.Dispose(); }
    }

    public void Tick() { }
    public byte Read(ushort address)
    {
        if ((address & ~C.RegisterMask) == C.TurboRegisters) { if ((address & C.RegisterMask) == 0) _romMapped = false; return _tube.ParasiteRead(address); }
        return _romMapped && address >= C.TurboRomStart ? _rom[address & (C.TurboRomBytes - 1)] : _ram[address];
    }
    public void Write(ushort address, byte value)
    {
        if ((address & ~C.RegisterMask) == C.TurboRegisters) _tube.ParasiteWrite(address, value);
        else _ram[address] = value;
    }
}
```

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.CPU.Common.Enums;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C102.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using C = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;
using Model = RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMaster.Constants.MasterModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services;

/// <summary>Carte interne ADC06 : 65C102 à 4 MHz, 64 Kio de RAM et ROM de démarrage déconnectable.</summary>
internal sealed partial class TurboBoard : ICpuBus, IDisposable
{
    private readonly TubeUla _tube;
    private readonly byte[] _ram = new byte[C.TurboRamBytes];
    private readonly byte[] _rom;
    private readonly Cpu65C102 _cpu;
    private readonly Action<bool> _irqChanged;
    private readonly Action<bool> _nmiChanged;
    private readonly Action<bool> _resetChanged;
    private bool _romMapped;
    private bool _resetHeld;
    private long _target;
    // Les entrées auxiliaires de ce bus gardent les niveaux constants d'ICpuBus.
    // IRQ/NMI et le reset Tube restent raccordés par leurs notifications ci-dessous.
    public CpuBusControlSignals ControlSignals => CpuBusControlSignals.None;
    public bool Irq => _tube.ParasiteIrq;
    public bool Nmi => _tube.ParasiteNmi;
    internal TurboBoard(TubeUla tube, ReadOnlySpan<byte> rom)
    {
        if (rom.Length != C.TurboRomBytes) throw new ArgumentException(nameof(rom));
        _tube = tube; _rom = rom.ToArray(); _cpu = new Cpu65C102(this, Model.CpuFrequency * C.TurboCyclesPerHostCycle);
        _irqChanged = _cpu.SetIrq;
        _nmiChanged = _cpu.SetNmi;
        _resetChanged = asserted =>
        {
            _resetHeld = asserted;
            _cpu.SetReset(asserted);
        };
        _tube.ParasiteIrqChanged = _irqChanged;
        _tube.ParasiteNmiChanged = _nmiChanged;
        _tube.ParasiteResetChanged = _resetChanged;
        _cpu.SetIrq(_tube.ParasiteIrq);
        _cpu.SetNmi(_tube.ParasiteNmi);
        _resetHeld = _tube.ResetHeld;
        _cpu.SetReset(_resetHeld);
        Reset();
    }
    internal void Reset()
    {
        _romMapped = true;
        if (!_resetHeld) _cpu.Reset();
        _target = _cpu.Cycles;
    }
    internal void RunHostCycle()
    {
        _target += C.TurboCyclesPerHostCycle;
        while (_cpu.Cycles < _target) _cpu.Clock();
    }
    internal bool UseDynarec
    {
        get => _cpu.UseDynarec;
        set => _cpu.UseDynarec = value;
    }

    public void Dispose()
    {
        try
        {
            if (ReferenceEquals(_tube.ParasiteIrqChanged, _irqChanged))
                _tube.ParasiteIrqChanged = null;
            if (ReferenceEquals(_tube.ParasiteNmiChanged, _nmiChanged))
                _tube.ParasiteNmiChanged = null;
            if (ReferenceEquals(_tube.ParasiteResetChanged, _resetChanged))
                _tube.ParasiteResetChanged = null;
        }
        finally { _cpu.Dispose(); }
    }

    public void Tick() { }
    public byte Read(ushort address)
    {
        if ((address & ~C.RegisterMask) == C.TurboRegisters) { if ((address & C.RegisterMask) == 0) _romMapped = false; return _tube.ParasiteRead(address); }
        return _romMapped && address >= C.TurboRomStart ? _rom[address & (C.TurboRomBytes - 1)] : _ram[address];
    }
    public void Write(ushort address, byte value)
    {
        if ((address & ~C.RegisterMask) == C.TurboRegisters) _tube.ParasiteWrite(address, value);
        else _ram[address] = value;
    }
}
```

### `src\RetroMediaLab.Emulation.Acorn\Emulators\AcornEmu\Machines\BbcMaster\Turbo\Coprocessor\Services\BbcMaster.Turbo.Coprocessor.Board.State.cs`

Créer le fichier.

Nouveau code complet :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Contracts;
using C = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services;

internal sealed partial class TurboBoard
{
    internal TurboBoardState CaptureState() => new()
    {
        Version = C.TurboStateVersion,
        Ram = (byte[])_ram.Clone(),
        Cpu = _cpu.CaptureState(),
        RomMapped = _romMapped,
        ResetHeld = _resetHeld,
        Target = _target
    };

    internal void RestoreState(TurboBoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.TurboStateVersion || state.Ram?.Length != _ram.Length
            || state.Cpu is null || state.ResetHeld != _tube.ResetHeld)
            throw new ArgumentException(nameof(state));
        state.Ram.CopyTo(_ram, 0);
        _romMapped = state.RomMapped;
        _resetHeld = state.ResetHeld;
        _target = state.Target;
        _cpu.RestoreState(state.Cpu);
    }
}
```

### `src\RetroMediaLab.Emulation.Acorn\Emulators\AcornEmu\Machines\BbcMicro\Common\Constants\Bbc.Micro.State.Constants.cs`

Code à remplacer :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;

internal static class BbcMicroStateConstants
{
    internal const int Version = 1;
}
```

Nouveau code complet :

```csharp
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants;

internal static class BbcMicroStateConstants
{
    internal const int Version = 2;
}
```

### `src\RetroMediaLab.Emulation.Acorn\Emulators\AcornEmu\Machines\BbcMicro\Common\Contracts\Bbc.Micro.State.cs`

Code à remplacer :

```csharp
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

/// <summary>Données de la carte commune BBC ; la sérialisation est assurée par EmulatorCore.</summary>
internal sealed record BbcMicroState
{
    public int Version { get; init; }
    public MasterMemoryState? MasterMemory { get; init; }
    public MasterClockState? MasterClock { get; init; }
    public UserPortPointerState? Pointer { get; init; }
    public long PointerWakeTick { get; init; } = long.MaxValue;
    public required byte[] Ram { get; init; }
    public required ModelBPlusMemoryState? PlusMemory { get; init; }
    public required int CyclesPerFrame { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required Via6522State SystemVia { get; init; }
    public required Via6522State? UserVia { get; init; }
    public required Adc7002State? Adc { get; init; }
    public required KeyboardState Keyboard { get; init; }
    public required SidewaysRamState SidewaysRam { get; init; }
    public required MemoryExtensionState MemoryExtension { get; init; }
    public required AudioState Audio { get; init; }
    public required VideoState Video { get; init; }
    public required SerialState Serial { get; init; }
    public required TapeState Tape { get; init; }
    public required DisksState Disks { get; init; }
    public required EconetState Econet { get; init; }
    public required long MasterClockWakeTick { get; init; }
    public required long WinchesterWakeTick { get; init; }
    public required long AdcWakeTick { get; init; }
    public required byte FireInputs { get; init; }
    public required bool TapeClockRequired { get; init; }
    public required byte Latch { get; init; }
    public required byte SoundDataBus { get; init; }
    public required int KeyboardColumn { get; init; }
    public required long Ticks { get; init; }
    public required long NextFrame { get; init; }
    public required bool Break { get; init; }
    public required BbcInterruptSources InterruptSources { get; init; }
    public required BbcNmiSources NmiSources { get; init; }
    public required bool ViaTrailingEdgePending { get; init; }
}
```

Nouveau code complet :

```csharp
using RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

/// <summary>Données de la carte commune BBC ; la sérialisation est assurée par EmulatorCore.</summary>
internal sealed record BbcMicroState
{
    public int Version { get; init; }
    public TubeUlaState? Tube { get; init; }
    public TurboBoardState? Turbo { get; init; }
    public MasterMemoryState? MasterMemory { get; init; }
    public MasterClockState? MasterClock { get; init; }
    public UserPortPointerState? Pointer { get; init; }
    public long PointerWakeTick { get; init; } = long.MaxValue;
    public required byte[] Ram { get; init; }
    public required ModelBPlusMemoryState? PlusMemory { get; init; }
    public required int CyclesPerFrame { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required Via6522State SystemVia { get; init; }
    public required Via6522State? UserVia { get; init; }
    public required Adc7002State? Adc { get; init; }
    public required KeyboardState Keyboard { get; init; }
    public required SidewaysRamState SidewaysRam { get; init; }
    public required MemoryExtensionState MemoryExtension { get; init; }
    public required AudioState Audio { get; init; }
    public required VideoState Video { get; init; }
    public required SerialState Serial { get; init; }
    public required TapeState Tape { get; init; }
    public required DisksState Disks { get; init; }
    public required EconetState Econet { get; init; }
    public required long MasterClockWakeTick { get; init; }
    public required long WinchesterWakeTick { get; init; }
    public required long AdcWakeTick { get; init; }
    public required byte FireInputs { get; init; }
    public required bool TapeClockRequired { get; init; }
    public required byte Latch { get; init; }
    public required byte SoundDataBus { get; init; }
    public required int KeyboardColumn { get; init; }
    public required long Ticks { get; init; }
    public required long NextFrame { get; init; }
    public required bool Break { get; init; }
    public required BbcInterruptSources InterruptSources { get; init; }
    public required BbcNmiSources NmiSources { get; init; }
    public required bool ViaTrailingEdgePending { get; init; }
}
```

### `src\RetroMediaLab.Emulation.Acorn\Emulators\AcornEmu\Machines\BbcMicro\Common\Services\BbcMicroMachine.State.cs`

Code à remplacer :

```csharp
using S = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class BbcMicroMachine
{
    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => _tube is null
        && !_compact && !_winchester.Enabled ? typeof(BbcMicroState) : null;

    public object CaptureState()
    {
        if (StateType is null) throw new NotSupportedException();
        var masterClock = _masterClock?.CaptureState();
        return new BbcMicroState
        {
            Version = S.Version,
            MasterMemory = _masterMemory?.CaptureState(),
            MasterClock = masterClock,
            Pointer = _pointer?.CaptureState(),
            PointerWakeTick = _pointerWakeTick,
            Ram = (byte[])_ram.Clone(),
            PlusMemory = _plusMemory?.CaptureState(),
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _masterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (StateType is null) throw new NotSupportedException();
        if (state is not BbcMicroState saved || saved.Version is not (0 or S.Version)
            || (_masterMemory is not null && saved.Version != S.Version)
            || (_masterMemory is null) != (saved.MasterMemory is null)
            || (_masterClock is null) != (saved.MasterClock is null)
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || (_plusMemory is null) != (saved.PlusMemory is null))
            throw new ArgumentException(nameof(state));
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _masterMemory?.RestoreState(saved.MasterMemory!);
        _masterClock?.RestoreState(saved.MasterClock!);
        _pointer?.RestoreState(saved.Pointer!);
        _pointerWakeTick = saved.PointerWakeTick;
        if (_plusMemory is not null) _plusMemory.RestoreState(saved.PlusMemory!);
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _masterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        Cpu.RestoreState(saved.Cpu);
    }
}
```

Nouveau code complet :

```csharp
using S = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class BbcMicroMachine
{
    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => (_tube is null || _turbo is not null)
        && !_compact && !_winchester.Enabled ? typeof(BbcMicroState) : null;

    public object CaptureState()
    {
        if (StateType is null) throw new NotSupportedException();
        var masterClock = _masterClock?.CaptureState();
        return new BbcMicroState
        {
            Version = S.Version,
            Tube = _tube?.CaptureState(),
            Turbo = _turbo?.CaptureState(),
            MasterMemory = _masterMemory?.CaptureState(),
            MasterClock = masterClock,
            Pointer = _pointer?.CaptureState(),
            PointerWakeTick = _pointerWakeTick,
            Ram = (byte[])_ram.Clone(),
            PlusMemory = _plusMemory?.CaptureState(),
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _masterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (StateType is null) throw new NotSupportedException();
        if (state is not BbcMicroState saved || saved.Version is < 0 or > S.Version
            || (_masterMemory is not null && saved.Version < 1)
            || (_tube is not null && saved.Version != S.Version)
            || (_tube is null) != (saved.Tube is null)
            || (_turbo is null) != (saved.Turbo is null)
            || (_masterMemory is null) != (saved.MasterMemory is null)
            || (_masterClock is null) != (saved.MasterClock is null)
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || (_plusMemory is null) != (saved.PlusMemory is null))
            throw new ArgumentException(nameof(state));
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _masterMemory?.RestoreState(saved.MasterMemory!);
        _masterClock?.RestoreState(saved.MasterClock!);
        _pointer?.RestoreState(saved.Pointer!);
        _pointerWakeTick = saved.PointerWakeTick;
        _tube?.RestoreState(saved.Tube!);
        _turbo?.RestoreState(saved.Turbo!);
        if (_plusMemory is not null) _plusMemory.RestoreState(saved.PlusMemory!);
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _masterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        Cpu.RestoreState(saved.Cpu);
    }
}
```

### Banc Turbo : partie sauvegardée et rechargée

Code à remplacer :

```csharp
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.
internal static class BbcMasterTurboFpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Master Turbo";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1986)(Acornsoft)[h5]\Elite (1986)(Acornsoft)[h5].ssd";
    private static BbcMicroMachine CreateBoard(byte[] system)
    {
        const int bankBytes = 16 * 1024;
        if (system.Length != 128 * 1024) throw new InvalidDataException("Master system ROM must contain 128 KiB.");
        var banks = new Dictionary<int, byte[]>();
        for (int bank = 9; bank <= 15; bank++)
            banks[bank] = system.AsSpan((bank - 9 + 1) * bankBytes, bankBytes).ToArray();
        byte[] basic = banks[12];
        banks.Remove(12);
        return new BbcMicroMachine(system.AsSpan(0, bankBytes), basic, memoryBytes: 32 * 1024,
            characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
            diskInterface: true, optionRoms: banks, wd1770: true, expandedIo: true, master: true, coprocessor: RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums.MasterCoprocessor.Turbo,
            coprocessorRom: File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom")));
    }

    private static void BootGame(BbcMicroMachine machine)
    {
        Frames(machine, BootFrames);
        Type(machine, "*DISC\r*EXEC !BOOT\r");
        Frames(machine, 1000);
    }

    private static void Press(BbcMicroMachine machine, EmulationKey key)
    {
        machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
        Frames(machine, 60);
        machine.SetInput(EmulationInputSnapshot.Empty);
        Frames(machine, 100);
    }

    private static void EnterFlight(BbcMicroMachine machine)
    {
        Type(machine, "N");
        Frames(machine, 150);
        Press(machine, EmulationKey.Space);
        Press(machine, EmulationKey.AcornF0);
        Press(machine, EmulationKey.F2);
    }

    private static void Frames(BbcMicroMachine machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroMachine machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
            machine.SetInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { key },
                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }
            });
            Frames(machine, 3);
            machine.SetInput(EmulationInputSnapshot.Empty);
            Frames(machine, 3);
        }
    }
    private static void Capture(BbcMicroMachine machine, string name)
    {
        byte[] pixels = machine.Video.Render();
        int width = 640, height = pixels.Length / (width * sizeof(uint));
        Directory.CreateDirectory(Root + "/ScreenShots");
        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(pixels);
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static long Entries(object cpu)
    {
        object? frontend = typeof(RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
            .GetField("_portableFrontend", Hidden)!.GetValue(cpu);
        object? engine = frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
        return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;
    }
    public static int Main(string[] args)
    {
        string config = args[0], mode = args[1], commit = args[2];
        bool prepare = config == "PrepareScene";
        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
        Directory.CreateDirectory(Root + "/Results");
        string resultPath = $"{Root}/Results/Bbc.Master.Turbo.Reference.{config}.{mode}.json";
        BbcMicroMachine? machine = null;
        IEmulationDiskImage? disk = null;
        try
        {
            string mosPath = Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom");
            string tubeRomPath = Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom");
            machine = CreateBoard(File.ReadAllBytes(mosPath));
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            BootGame(machine);
            EnterFlight(machine);
            Press(machine, EmulationKey.AcornF0);
            Press(machine, EmulationKey.F2);
            object turbo = typeof(BbcMicroMachine).GetField("_turbo", Hidden)!.GetValue(machine)!;
            var parasite = (RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
                turbo.GetType().GetField("_cpu", Hidden)!.GetValue(turbo)!;
            string initialVideo = Hash(machine.Video.Render());
            string initialHost = Hash(JsonSerializer.SerializeToUtf8Bytes(machine.Cpu.CaptureState()));
            string initialParasite = Hash(JsonSerializer.SerializeToUtf8Bytes(parasite.CaptureState()));
            long parasiteStart = parasite.Cycles;
            if (prepare)
            {
                Capture(machine, "Bbc.Master.Turbo.Elite.Scene.F2");
                Console.WriteLine(JsonSerializer.Serialize(new { InitialVideoSha256 = initialVideo,
                    InitialHostSha256 = initialHost, InitialParasiteSha256 = initialParasite,
                    ParasiteCycles = parasiteStart, ParasitePc = parasite.PC }));
                return 0;
            }
            machine.SetOption("acornemu.6502-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            if (machine.Cpu.UseDynarec != (mode == "Dynarec") || parasite.UseDynarec != (mode == "Dynarec"))
                throw new InvalidOperationException("Host and parasite engine selection failed.");
            Console.WriteLine($"{config} {mode}: Tube Elite scene ready, warming up.");
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            long hostBefore = Entries(machine.Cpu), parasiteBefore = Entries(parasite);
            long parasiteCyclesBefore = parasite.Cycles, framesBefore = machine.Video.Frame;
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            long frames = machine.Video.Frame - framesBefore;
            long hostEntries = Entries(machine.Cpu) - hostBefore, parasiteEntries = Entries(parasite) - parasiteBefore;
            if (frames <= 0 || parasite.Cycles <= parasiteCyclesBefore)
                throw new InvalidOperationException("No actual video or parasite CPU activity.");
            if (mode == "Dynarec" && (hostEntries == 0 || parasiteEntries == 0))
                throw new InvalidOperationException("Dynarec did not execute on both CPUs.");
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMasterTurbo", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StartMode = "ColdBootReplay", InitialVideoSha256 = initialVideo, InitialHostSha256 = initialHost,
                InitialParasiteSha256 = initialParasite, InitialParasiteCycles = parasiteStart,
                HostNativeEntries = hostEntries, ParasiteNativeEntries = parasiteEntries,
                ParasiteCycles = parasite.Cycles - parasiteCyclesBefore, ParasitePc = parasite.PC,
                MosPath = mosPath, MosSha256 = Hash(File.ReadAllBytes(mosPath)),
                ParasiteRomPath = tubeRomPath, ParasiteRomSha256 = Hash(File.ReadAllBytes(tubeRomPath)),
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)),
                HostMemoryBytes = 128 * 1024, ParasiteMemoryBytes = 64 * 1024,
                ChipsSha256 = Hash(File.ReadAllBytes(machine.Cpu.GetType().Assembly.Location)) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
            int start = document.IndexOf("### BbcMasterTurbo\n", StringComparison.Ordinal);
            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal);
            int end = document.IndexOf('\n', row);
            string[] cells = document[row..end].Split('|');
            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
            cells[2] = " " + commit + " ";
            cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
            File.WriteAllText(Document, document[..row] + string.Join('|', cells) + document[end..]);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Error = error.ToString() }));
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}
```

Nouveau code complet :

```csharp
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.
internal static class BbcMasterTurboFpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Master Turbo";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1986)(Acornsoft)[h5]\Elite (1986)(Acornsoft)[h5].ssd";
    private static BbcMicroMachine CreateBoard(byte[] system)
    {
        const int bankBytes = 16 * 1024;
        if (system.Length != 128 * 1024) throw new InvalidDataException("Master system ROM must contain 128 KiB.");
        var banks = new Dictionary<int, byte[]>();
        for (int bank = 9; bank <= 15; bank++)
            banks[bank] = system.AsSpan((bank - 9 + 1) * bankBytes, bankBytes).ToArray();
        byte[] basic = banks[12];
        banks.Remove(12);
        return new BbcMicroMachine(system.AsSpan(0, bankBytes), basic, memoryBytes: 32 * 1024,
            characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
            diskInterface: true, optionRoms: banks, wd1770: true, expandedIo: true, master: true, coprocessor: RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums.MasterCoprocessor.Turbo,
            coprocessorRom: File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom")));
    }

    private static void BootGame(BbcMicroMachine machine)
    {
        Frames(machine, BootFrames);
        Type(machine, "*DISC\r*EXEC !BOOT\r");
        Frames(machine, 1000);
    }

    private static void Press(BbcMicroMachine machine, EmulationKey key)
    {
        machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
        Frames(machine, 60);
        machine.SetInput(EmulationInputSnapshot.Empty);
        Frames(machine, 100);
    }

    private static void EnterFlight(BbcMicroMachine machine)
    {
        Type(machine, "N");
        Frames(machine, 150);
        Press(machine, EmulationKey.Space);
        Press(machine, EmulationKey.AcornF0);
        Press(machine, EmulationKey.F2);
    }

    private static void Frames(BbcMicroMachine machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroMachine machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
            machine.SetInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { key },
                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }
            });
            Frames(machine, 3);
            machine.SetInput(EmulationInputSnapshot.Empty);
            Frames(machine, 3);
        }
    }
    private static void Capture(BbcMicroMachine machine, string name)
    {
        byte[] pixels = machine.Video.Render();
        int width = 640, height = pixels.Length / (width * sizeof(uint));
        Directory.CreateDirectory(Root + "/ScreenShots");
        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(pixels);
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static long Entries(object cpu)
    {
        object? frontend = typeof(RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
            .GetField("_portableFrontend", Hidden)!.GetValue(cpu);
        object? engine = frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
        return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;
    }
    public static int Main(string[] args)
    {
        string config = args[0], mode = args[1], commit = args[2];
        bool prepare = config is "PrepareScene" or "PrepareState";
        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
        Directory.CreateDirectory(Root + "/Results");
        string resultPath = $"{Root}/Results/Bbc.Master.Turbo.Reference.{config}.{mode}.json";
        BbcMicroMachine? machine = null;
        IEmulationDiskImage? disk = null;
        try
        {
            string mosPath = Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom");
            string tubeRomPath = Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom");
            machine = CreateBoard(File.ReadAllBytes(mosPath));
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            string statePath = Root + "/States/Bbc.Master.Turbo.Elite.json";
            if (prepare)
            {
                BootGame(machine);
                EnterFlight(machine);
                Press(machine, EmulationKey.AcornF0);
                Press(machine, EmulationKey.F2);
                Directory.CreateDirectory(Root + "/States");
                File.WriteAllBytes(statePath, JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
            }
            byte[] state = File.ReadAllBytes(statePath);
            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);
            object turbo = typeof(BbcMicroMachine).GetField("_turbo", Hidden)!.GetValue(machine)!;
            var parasite = (RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
                turbo.GetType().GetField("_cpu", Hidden)!.GetValue(turbo)!;
            string initialVideo = Hash(machine.Video.Render());
            string initialHost = Hash(JsonSerializer.SerializeToUtf8Bytes(machine.Cpu.CaptureState()));
            string initialParasite = Hash(JsonSerializer.SerializeToUtf8Bytes(parasite.CaptureState()));
            long parasiteStart = parasite.Cycles;
            if (prepare)
            {
                Capture(machine, "Bbc.Master.Turbo.Elite.Scene.F2");
                Console.WriteLine(JsonSerializer.Serialize(new { InitialVideoSha256 = initialVideo,
                    InitialHostSha256 = initialHost, InitialParasiteSha256 = initialParasite,
                    ParasiteCycles = parasiteStart, ParasitePc = parasite.PC }));
                return 0;
            }
            machine.SetOption("acornemu.6502-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            if (machine.Cpu.UseDynarec != (mode == "Dynarec") || parasite.UseDynarec != (mode == "Dynarec"))
                throw new InvalidOperationException("Host and parasite engine selection failed.");
            Console.WriteLine($"{config} {mode}: Tube Elite scene ready, warming up.");
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            long hostBefore = Entries(machine.Cpu), parasiteBefore = Entries(parasite);
            long parasiteCyclesBefore = parasite.Cycles, framesBefore = machine.Video.Frame;
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            long frames = machine.Video.Frame - framesBefore;
            long hostEntries = Entries(machine.Cpu) - hostBefore, parasiteEntries = Entries(parasite) - parasiteBefore;
            if (frames <= 0 || parasite.Cycles <= parasiteCyclesBefore)
                throw new InvalidOperationException("No actual video or parasite CPU activity.");
            if (mode == "Dynarec" && (hostEntries == 0 || parasiteEntries == 0))
                throw new InvalidOperationException("Dynarec did not execute on both CPUs.");
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMasterTurbo", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StartMode = "SavedState", StatePath = statePath, StateSha256 = Hash(state), InitialVideoSha256 = initialVideo, InitialHostSha256 = initialHost,
                InitialParasiteSha256 = initialParasite, InitialParasiteCycles = parasiteStart,
                HostNativeEntries = hostEntries, ParasiteNativeEntries = parasiteEntries,
                ParasiteCycles = parasite.Cycles - parasiteCyclesBefore, ParasitePc = parasite.PC,
                MosPath = mosPath, MosSha256 = Hash(File.ReadAllBytes(mosPath)),
                ParasiteRomPath = tubeRomPath, ParasiteRomSha256 = Hash(File.ReadAllBytes(tubeRomPath)),
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)),
                HostMemoryBytes = 128 * 1024, ParasiteMemoryBytes = 64 * 1024,
                ChipsSha256 = Hash(File.ReadAllBytes(machine.Cpu.GetType().Assembly.Location)) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
            int start = document.IndexOf("### BbcMasterTurbo\n", StringComparison.Ordinal);
            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal);
            int end = document.IndexOf('\n', row);
            string[] cells = document[row..end].Split('|');
            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
            cells[2] = " " + commit + " ";
            cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
            File.WriteAllText(Document, document[..row] + string.Join('|', cells) + document[end..]);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Error = error.ToString() }));
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}
```

## Reprise réelle depuis la sauvegarde Turbo

La partie `States/Bbc.Master.Turbo.Elite.json` a été créée puis restaurée. SHA-256 : 777C72098018DD0C012662130F500E38493C96D8D3856B3B96168F1C5DCBC7FD. Vidéo, contexte hôte et contexte parasite initiaux identiques au démarrage rejoué précédent. Debug interpréteur : 30,781 FPS après 10 s de chauffe et 30 s de mesure. Ce chiffre est une référence avant correction de performance, pas un gain attribué au contexte.

Le traitement par cycle de la carte Turbo reste le candidat à examiner. La machine émule un CPU hôte 2 MHz et un parasite 4 MHz ; la seule comparaison avec le Master sans parasite ne permet pas de déduire un défaut.

### Banc : isoler le relevé profilé des références FPS

Code à remplacer :

```csharp
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.
internal static class BbcMasterTurboFpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Master Turbo";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1986)(Acornsoft)[h5]\Elite (1986)(Acornsoft)[h5].ssd";
    private static BbcMicroMachine CreateBoard(byte[] system)
    {
        const int bankBytes = 16 * 1024;
        if (system.Length != 128 * 1024) throw new InvalidDataException("Master system ROM must contain 128 KiB.");
        var banks = new Dictionary<int, byte[]>();
        for (int bank = 9; bank <= 15; bank++)
            banks[bank] = system.AsSpan((bank - 9 + 1) * bankBytes, bankBytes).ToArray();
        byte[] basic = banks[12];
        banks.Remove(12);
        return new BbcMicroMachine(system.AsSpan(0, bankBytes), basic, memoryBytes: 32 * 1024,
            characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
            diskInterface: true, optionRoms: banks, wd1770: true, expandedIo: true, master: true, coprocessor: RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums.MasterCoprocessor.Turbo,
            coprocessorRom: File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom")));
    }

    private static void BootGame(BbcMicroMachine machine)
    {
        Frames(machine, BootFrames);
        Type(machine, "*DISC\r*EXEC !BOOT\r");
        Frames(machine, 1000);
    }

    private static void Press(BbcMicroMachine machine, EmulationKey key)
    {
        machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
        Frames(machine, 60);
        machine.SetInput(EmulationInputSnapshot.Empty);
        Frames(machine, 100);
    }

    private static void EnterFlight(BbcMicroMachine machine)
    {
        Type(machine, "N");
        Frames(machine, 150);
        Press(machine, EmulationKey.Space);
        Press(machine, EmulationKey.AcornF0);
        Press(machine, EmulationKey.F2);
    }

    private static void Frames(BbcMicroMachine machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroMachine machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
            machine.SetInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { key },
                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }
            });
            Frames(machine, 3);
            machine.SetInput(EmulationInputSnapshot.Empty);
            Frames(machine, 3);
        }
    }
    private static void Capture(BbcMicroMachine machine, string name)
    {
        byte[] pixels = machine.Video.Render();
        int width = 640, height = pixels.Length / (width * sizeof(uint));
        Directory.CreateDirectory(Root + "/ScreenShots");
        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(pixels);
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static long Entries(object cpu)
    {
        object? frontend = typeof(RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
            .GetField("_portableFrontend", Hidden)!.GetValue(cpu);
        object? engine = frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
        return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;
    }
    public static int Main(string[] args)
    {
        string config = args[0], mode = args[1], commit = args[2];
        bool prepare = config is "PrepareScene" or "PrepareState";
        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
        Directory.CreateDirectory(Root + "/Results");
        string resultPath = $"{Root}/Results/Bbc.Master.Turbo.Reference.{config}.{mode}.json";
        BbcMicroMachine? machine = null;
        IEmulationDiskImage? disk = null;
        try
        {
            string mosPath = Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom");
            string tubeRomPath = Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom");
            machine = CreateBoard(File.ReadAllBytes(mosPath));
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            string statePath = Root + "/States/Bbc.Master.Turbo.Elite.json";
            if (prepare)
            {
                BootGame(machine);
                EnterFlight(machine);
                Press(machine, EmulationKey.AcornF0);
                Press(machine, EmulationKey.F2);
                Directory.CreateDirectory(Root + "/States");
                File.WriteAllBytes(statePath, JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
            }
            byte[] state = File.ReadAllBytes(statePath);
            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);
            object turbo = typeof(BbcMicroMachine).GetField("_turbo", Hidden)!.GetValue(machine)!;
            var parasite = (RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
                turbo.GetType().GetField("_cpu", Hidden)!.GetValue(turbo)!;
            string initialVideo = Hash(machine.Video.Render());
            string initialHost = Hash(JsonSerializer.SerializeToUtf8Bytes(machine.Cpu.CaptureState()));
            string initialParasite = Hash(JsonSerializer.SerializeToUtf8Bytes(parasite.CaptureState()));
            long parasiteStart = parasite.Cycles;
            if (prepare)
            {
                Capture(machine, "Bbc.Master.Turbo.Elite.Scene.F2");
                Console.WriteLine(JsonSerializer.Serialize(new { InitialVideoSha256 = initialVideo,
                    InitialHostSha256 = initialHost, InitialParasiteSha256 = initialParasite,
                    ParasiteCycles = parasiteStart, ParasitePc = parasite.PC }));
                return 0;
            }
            machine.SetOption("acornemu.6502-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            if (machine.Cpu.UseDynarec != (mode == "Dynarec") || parasite.UseDynarec != (mode == "Dynarec"))
                throw new InvalidOperationException("Host and parasite engine selection failed.");
            Console.WriteLine($"{config} {mode}: Tube Elite scene ready, warming up.");
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            long hostBefore = Entries(machine.Cpu), parasiteBefore = Entries(parasite);
            long parasiteCyclesBefore = parasite.Cycles, framesBefore = machine.Video.Frame;
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            long frames = machine.Video.Frame - framesBefore;
            long hostEntries = Entries(machine.Cpu) - hostBefore, parasiteEntries = Entries(parasite) - parasiteBefore;
            if (frames <= 0 || parasite.Cycles <= parasiteCyclesBefore)
                throw new InvalidOperationException("No actual video or parasite CPU activity.");
            if (mode == "Dynarec" && (hostEntries == 0 || parasiteEntries == 0))
                throw new InvalidOperationException("Dynarec did not execute on both CPUs.");
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMasterTurbo", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StartMode = "SavedState", StatePath = statePath, StateSha256 = Hash(state), InitialVideoSha256 = initialVideo, InitialHostSha256 = initialHost,
                InitialParasiteSha256 = initialParasite, InitialParasiteCycles = parasiteStart,
                HostNativeEntries = hostEntries, ParasiteNativeEntries = parasiteEntries,
                ParasiteCycles = parasite.Cycles - parasiteCyclesBefore, ParasitePc = parasite.PC,
                MosPath = mosPath, MosSha256 = Hash(File.ReadAllBytes(mosPath)),
                ParasiteRomPath = tubeRomPath, ParasiteRomSha256 = Hash(File.ReadAllBytes(tubeRomPath)),
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)),
                HostMemoryBytes = 128 * 1024, ParasiteMemoryBytes = 64 * 1024,
                ChipsSha256 = Hash(File.ReadAllBytes(machine.Cpu.GetType().Assembly.Location)) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
            int start = document.IndexOf("### BbcMasterTurbo\n", StringComparison.Ordinal);
            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal);
            int end = document.IndexOf('\n', row);
            string[] cells = document[row..end].Split('|');
            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
            cells[2] = " " + commit + " ";
            cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
            File.WriteAllText(Document, document[..row] + string.Join('|', cells) + document[end..]);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Error = error.ToString() }));
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}
```

Nouveau code complet :

```csharp
using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

// Adaptation du parcours RunFrame du banc machine existant : aucun dispatcher ou rendu UI.
internal static class BbcMasterTurboFpsReference
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Root = "artifacts/Tests_Machines/Acorn/BBC Master Turbo";
    private const string Document = "docs/project/emulations/Tests.Machines.FPS.Reference.md";
    private const string Firmware = @"C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware";
    private const int BootFrames = 300;
    private static string MediaPath = @"G:\Retro\Ordinateurs\Acorn\Acorn BBC\Disquettes\Simple Face [SSD]\Games\Elite (1986)(Acornsoft)[h5]\Elite (1986)(Acornsoft)[h5].ssd";
    private static BbcMicroMachine CreateBoard(byte[] system)
    {
        const int bankBytes = 16 * 1024;
        if (system.Length != 128 * 1024) throw new InvalidDataException("Master system ROM must contain 128 KiB.");
        var banks = new Dictionary<int, byte[]>();
        for (int bank = 9; bank <= 15; bank++)
            banks[bank] = system.AsSpan((bank - 9 + 1) * bankBytes, bankBytes).ToArray();
        byte[] basic = banks[12];
        banks.Remove(12);
        return new BbcMicroMachine(system.AsSpan(0, bankBytes), basic, memoryBytes: 32 * 1024,
            characters: File.ReadAllBytes(Path.Combine(Firmware, "saa5050")),
            diskInterface: true, optionRoms: banks, wd1770: true, expandedIo: true, master: true, coprocessor: RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums.MasterCoprocessor.Turbo,
            coprocessorRom: File.ReadAllBytes(Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom")));
    }

    private static void BootGame(BbcMicroMachine machine)
    {
        Frames(machine, BootFrames);
        Type(machine, "*DISC\r*EXEC !BOOT\r");
        Frames(machine, 1000);
    }

    private static void Press(BbcMicroMachine machine, EmulationKey key)
    {
        machine.SetInput(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } });
        Frames(machine, 60);
        machine.SetInput(EmulationInputSnapshot.Empty);
        Frames(machine, 100);
    }

    private static void EnterFlight(BbcMicroMachine machine)
    {
        Type(machine, "N");
        Frames(machine, 150);
        Press(machine, EmulationKey.Space);
        Press(machine, EmulationKey.AcornF0);
        Press(machine, EmulationKey.F2);
    }

    private static void Frames(BbcMicroMachine machine, int count)
    {
        for (int i = 0; i < count; i++) { machine.RunFrame(); machine.DrainAudio(); }
    }
    private static void Type(BbcMicroMachine machine, string text)
    {
        foreach (char character in text)
        {
            var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
                ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
            machine.SetInput(EmulationInputSnapshot.Empty with
            {
                Keys = new HashSet<EmulationKey> { key },
                HostCharacters = character == '\r' ? null : new Dictionary<EmulationKey, char> { [key] = character }
            });
            Frames(machine, 3);
            machine.SetInput(EmulationInputSnapshot.Empty);
            Frames(machine, 3);
        }
    }
    private static void Capture(BbcMicroMachine machine, string name)
    {
        byte[] pixels = machine.Video.Render();
        int width = 640, height = pixels.Length / (width * sizeof(uint));
        Directory.CreateDirectory(Root + "/ScreenShots");
        using var stream = File.Create(Root + "/ScreenShots/" + name + ".bmp");
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4D42); writer.Write(54 + pixels.Length); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(pixels);
    }
    private const int WarmupSeconds = 10;
    private const int MeasurementSeconds = 30;
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static long Entries(object cpu)
    {
        object? frontend = typeof(RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
            .GetField("_portableFrontend", Hidden)!.GetValue(cpu);
        object? engine = frontend?.GetType().GetField("_engine", Hidden)!.GetValue(frontend);
        return engine is null ? 0 : (long)engine.GetType().GetField("_diagnosticEntries", Hidden)!.GetValue(engine)!;
    }
    public static int Main(string[] args)
    {
        string config = args[0], mode = args[1], commit = args[2];
        bool profile = args.Contains("--profile", StringComparer.Ordinal);
        string series = profile ? "Profile" : "Reference";
        bool prepare = config is "PrepareScene" or "PrepareState";
        if (mode is not ("Interpreter" or "Dynarec")) throw new ArgumentException(nameof(mode));
        Directory.CreateDirectory(Root + "/Results");
        string resultPath = $"{Root}/Results/Bbc.Master.Turbo.{series}.{config}.{mode}.json";
        BbcMicroMachine? machine = null;
        IEmulationDiskImage? disk = null;
        try
        {
            string mosPath = Path.Combine(Firmware, "Acorn Master MOS 3.20 (128K).rom");
            string tubeRomPath = Path.Combine(Firmware, "Acorn Master Turbo 65C102.rom");
            machine = CreateBoard(File.ReadAllBytes(mosPath));
            disk = EmulationSdk.MediaProcessing.OpenDiskAsync(MediaPath, writable: false).GetAwaiter().GetResult();
            machine.AttachFloppy(0, disk);
            string statePath = Root + "/States/Bbc.Master.Turbo.Elite.json";
            if (prepare)
            {
                BootGame(machine);
                EnterFlight(machine);
                Press(machine, EmulationKey.AcornF0);
                Press(machine, EmulationKey.F2);
                Directory.CreateDirectory(Root + "/States");
                File.WriteAllBytes(statePath, JsonSerializer.SerializeToUtf8Bytes(machine.CaptureState(), machine.StateType!));
            }
            byte[] state = File.ReadAllBytes(statePath);
            machine.RestoreState(JsonSerializer.Deserialize(state, machine.StateType!)!);
            object turbo = typeof(BbcMicroMachine).GetField("_turbo", Hidden)!.GetValue(machine)!;
            var parasite = (RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)
                turbo.GetType().GetField("_cpu", Hidden)!.GetValue(turbo)!;
            string initialVideo = Hash(machine.Video.Render());
            string initialHost = Hash(JsonSerializer.SerializeToUtf8Bytes(machine.Cpu.CaptureState()));
            string initialParasite = Hash(JsonSerializer.SerializeToUtf8Bytes(parasite.CaptureState()));
            long parasiteStart = parasite.Cycles;
            if (prepare)
            {
                Capture(machine, "Bbc.Master.Turbo.Elite.Scene.F2");
                Console.WriteLine(JsonSerializer.Serialize(new { InitialVideoSha256 = initialVideo,
                    InitialHostSha256 = initialHost, InitialParasiteSha256 = initialParasite,
                    ParasiteCycles = parasiteStart, ParasitePc = parasite.PC }));
                return 0;
            }
            machine.SetOption("acornemu.6502-execution", mode == "Dynarec" ? "dynarec" : "interpreter");
            if (machine.Cpu.UseDynarec != (mode == "Dynarec") || parasite.UseDynarec != (mode == "Dynarec"))
                throw new InvalidOperationException("Host and parasite engine selection failed.");
            Console.WriteLine($"{config} {mode}: Tube Elite scene ready, warming up.");
            var warmup = Stopwatch.StartNew();
            while (warmup.Elapsed.TotalSeconds < WarmupSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            long hostBefore = Entries(machine.Cpu), parasiteBefore = Entries(parasite);
            long parasiteCyclesBefore = parasite.Cycles, framesBefore = machine.Video.Frame;
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < MeasurementSeconds) { machine.RunFrame(); machine.DrainAudio(); }
            timer.Stop();
            long frames = machine.Video.Frame - framesBefore;
            long hostEntries = Entries(machine.Cpu) - hostBefore, parasiteEntries = Entries(parasite) - parasiteBefore;
            if (frames <= 0 || parasite.Cycles <= parasiteCyclesBefore)
                throw new InvalidOperationException("No actual video or parasite CPU activity.");
            if (mode == "Dynarec" && (hostEntries == 0 || parasiteEntries == 0))
                throw new InvalidOperationException("Dynarec did not execute on both CPUs.");
            double fps = frames / timer.Elapsed.TotalSeconds;
            var result = new { Machine = "BbcMasterTurbo", Commit = commit, Configuration = config, Mode = mode,
                Frames = frames, Seconds = timer.Elapsed.TotalSeconds, Fps = fps, WarmupSeconds,
                StartMode = "SavedState", StatePath = statePath, StateSha256 = Hash(state), InitialVideoSha256 = initialVideo, InitialHostSha256 = initialHost,
                InitialParasiteSha256 = initialParasite, InitialParasiteCycles = parasiteStart,
                HostNativeEntries = hostEntries, ParasiteNativeEntries = parasiteEntries,
                ParasiteCycles = parasite.Cycles - parasiteCyclesBefore, ParasitePc = parasite.PC,
                MosPath = mosPath, MosSha256 = Hash(File.ReadAllBytes(mosPath)),
                ParasiteRomPath = tubeRomPath, ParasiteRomSha256 = Hash(File.ReadAllBytes(tubeRomPath)),
                MediaPath = MediaPath, MediaSha256 = Hash(File.ReadAllBytes(MediaPath)),
                HostMemoryBytes = 128 * 1024, ParasiteMemoryBytes = 64 * 1024,
                ChipsSha256 = Hash(File.ReadAllBytes(machine.Cpu.GetType().Assembly.Location)) };
            File.WriteAllText(resultPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            if (!profile)
            {
            string document = File.ReadAllText(Document).Replace("\r\n", "\n");
            int start = document.IndexOf("### BbcMasterTurbo\n", StringComparison.Ordinal);
            int row = document.IndexOf("| Référence |", start, StringComparison.Ordinal);
            int end = document.IndexOf('\n', row);
            string[] cells = document[row..end].Split('|');
            int column = 3 + (config == "Debug" ? 0 : config == "DebugOptimized" ? 2 : 4) + (mode == "Dynarec" ? 1 : 0);
            cells[2] = " " + commit + " ";
            cells[column] = " " + fps.ToString("F3", CultureInfo.InvariantCulture) + " ";
            File.WriteAllText(Document, document[..row] + string.Join('|', cells) + document[end..]);
            }
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath + ".Failure.json", JsonSerializer.Serialize(new { Error = error.ToString() }));
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { try { machine?.Dispose(); } finally { disk?.Dispose(); } }
    }
}
```

## Essai de réduction d’un appel par cycle interprété

La collecte PerfView n’a pas donné de piles CPU exploitables à l’export ; aucun pourcentage de coût n’en est déduit. Le chemin statique montre que RunClockCycle appelle RunPortableClockPhase même quand _portableRequested vaut false. Cette méthode retourne alors immédiatement false sans effet secondaire. Déplacer ce premier test au site d’appel supprime cet appel en interpréteur ; les autres contrôles sont conservés dans le chemin natif. Aucun cycle, accès bus ou phase n’est supprimé. Le bénéfice reste à mesurer avant conservation.

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Clock/Mos.6502.Clock.cs`.

Code à remplacer :

```csharp
    private void RunClockCycle()
    {
        if (RunPortableClockPhase()) return;
        if (cmos) ClockCmos();
        else ClockNmos();
    }
```

Nouveau code :

```csharp
    private void RunClockCycle()
    {
        if (_portableRequested && RunPortableClockPhase()) return;
        if (cmos) ClockCmos();
        else ClockNmos();
    }
```

### Comparaison du garde-fou interpréteur

A conserve le build Debug avant modification sous Reference/Debug/Current ; B utilise Reference/Debug. Même sauvegarde, mêmes empreintes initiales, chauffe 10 s et mesure 30 s. Charge hôte non isolée.

| Passage | Version | FPS |
|---|---|---:|
| A1 | Avant | 30,781 |
| B1 | Garde-fou au site d’appel | 31,648 |

Premier écart +2,82 %, encore insuffisant pour conclure à un gain reproductible.

B2 : 32,158 FPS, même empreinte initiale et même build candidat que B1.

A2 (build avant) : 31,190 FPS. Moyennes A = 30,985 FPS et B = 31,903 FPS, soit +2,96 %. Les deux passages B dépassent les deux passages A : A min/max 30,781–31,190 ; B 31,648–32,158. Même état initial dans les quatre passages. Le garde-fou est conservé comme amélioration modeste observée dans cette série, avec charge hôte non isolée. L’utilisateur demande maintenant de terminer les tests complets du Turbo et d’arrêter les optimisations.

## Références depuis la sauvegarde complète, correctif conservé

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 32,158 | 2,966 |
| DebugOptimized | 208,977 | 14,643 |
| Release | 203,860 | 14,745 |

La référence Debug interpréteur reprend B2, passage non profilé mesuré avec le code conservé. Les mesures précédentes par démarrage rejoué sont historiques.

## Vérifications finales de la matrice Turbo

Les six résultats proviennent de la même partie sauvegardée et des builds présents dans Reference/Debug, Reference/DebugOptimized et Reference/Release ; leurs SHA-256 Chips correspondent aux DLL conservées. Même empreinte de sauvegarde, même image initiale et mêmes contextes CPU hôte/parasite dans les six passages. Chaque mesure compte des frames CRTC réelles pendant au moins 30 s après 10 s de chauffe. Les CPU hôte et parasite exécutent le moteur sélectionné : aucune entrée native en interpréteur, entrées natives sur les deux CPU en dynarec. Tous les processus se sont terminés normalement et les ressources sont libérées dans finally.

La partie a été capturée puis rechargée ; la capture BMP montre le vol en vue gauche. Ces essais vérifient la reprise et l’activité de la machine sur ce scénario. Ils ne constituent pas une comparaison finale bit à bit des contextes et du PCM à durée émulée fixe. Charge hôte non isolée. Compilation réussie dans les trois configurations ; avertissements NU1900 concernant l’accès au flux d’audit NuGet, aucune erreur.

Le surcoût dynarec reste présent : le raccordement parasite Clock travaille encore au cycle. Il est documenté et n’a pas été modifié pendant cette finalisation demandée. Aucun autre composant ni algorithme n’a été modifié pour améliorer artificiellement les résultats.
