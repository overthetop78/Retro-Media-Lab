# SegaEmu — corrections de compilation

## Corrections faites : pourquoi Pause et Reset ne compilaient-ils pas ?

Après correction des six diagnostics SC-3000/SF-7000, le build Debug expose deux CS1061 dans `Services/Managed.Core.Input.cs`, lignes 36 et 37. Le code appelle ConsolePausePressed et ConsoleResetPressed sur ISegaMachine, dont le contrat ne déclare pas ces setters. Les seize boards possèdent déjà ces états, mais leurs propriétés internal ne peuvent pas implémenter implicitement un membre d’interface. Ajouter les deux setters au contrat et exposer les propriétés correspondantes des classes internes conserve les états et les effets propres à chaque board ; leurs lectures demeurent privées.

Base Git conservée pour la campagne : `8c0115b814`. Corrections appliquées dans le worktree.

## Contrat

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Contracts/ISega.Machine.cs`

### Code remplacé
```csharp
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

internal interface ISegaMachine : IDisposable
{
    bool Has32X { get; }
    Action? PollInput { get; set; }
    SegaInput Input { get; }
    Vdp Video { get; }
    BackupRam Backup { get; }
    RomInformation Information { get; }
    byte Hardware { get; }
    uint MasterClock { get; }
    uint FrameCycles { get; }
    double NominalFrameRate { get; }
    byte PicoPage { get; set; }
    Memory<byte> CdBackupRam { get; }
    Memory<byte> CdCartridgeRam { get; }
    int StateSize { get; }
    byte DetectedHardware { get; }
    byte Region { get; }
    void Reset(bool hard = true);
    int RunFrame(Span<short> audio, bool skipVideo = false);
    void SetAudioRate(int sampleRate, double frameRate = 0);
    void RefreshConfiguration(int overclockPercent = 100);
    void ConfigureInputPort(int port, byte system, byte padType);
    void MountDisc(string path);
    void UnmountDisc();
    int SaveState(Span<byte> state);
    int LoadState(Span<byte> state);
    string GetCompany();
    bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default);
    void GetRegion(bool detectFromHeader);
}

```

### Nouveau code complet
```csharp
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

internal interface ISegaMachine : IDisposable
{
    bool Has32X { get; }
    bool ConsolePausePressed { set; }
    bool ConsoleResetPressed { set; }
    Action? PollInput { get; set; }
    SegaInput Input { get; }
    Vdp Video { get; }
    BackupRam Backup { get; }
    RomInformation Information { get; }
    byte Hardware { get; }
    uint MasterClock { get; }
    uint FrameCycles { get; }
    double NominalFrameRate { get; }
    byte PicoPage { get; set; }
    Memory<byte> CdBackupRam { get; }
    Memory<byte> CdCartridgeRam { get; }
    int StateSize { get; }
    byte DetectedHardware { get; }
    byte Region { get; }
    void Reset(bool hard = true);
    int RunFrame(Span<short> audio, bool skipVideo = false);
    void SetAudioRate(int sampleRate, double frameRate = 0);
    void RefreshConfiguration(int overclockPercent = 100);
    void ConfigureInputPort(int port, byte system, byte padType);
    void MountDisc(string path);
    void UnmountDisc();
    int SaveState(Span<byte> state);
    int LoadState(Span<byte> state);
    string GetCompany();
    bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default);
    void GetRegion(bool detectFromHeader);
}

```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\GameGear\Buses\GameGear.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MarkIII\Buses\MarkIII.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\Pico\Buses\Pico.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\ThirtyTwoX\Buses\ThirtyTwoX.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MasterSystem\Buses\MasterSystem.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MasterSystem\Buses\MasterSystemII.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\Sc3000\Buses\SC3000.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MegaDrive\Buses\MegaDrive.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MegaDrive\Buses\MegaDriveII.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\Sg1000\Buses\SG1000II.Ram.Expansion.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\Sg1000\Buses\SG1000II.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\Sg1000\Buses\SG1000.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\Sf7000\Buses\SF7000.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MegaCd\Buses\MegaCd.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MegaCd\Buses\MegaCdThirtyTwoX.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

## Implémentation de la board

Fichier : `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines\MegaCd\Buses\MegaCdII.Board.Chip.Wiring.cs`

### Code remplacé
```csharp
    internal bool ConsolePausePressed { private get; set; }
    internal bool ConsoleResetPressed { private get; set; }
```

### Nouveau code
```csharp
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
```

Validation : builds Debug, DebugOptimized et Release terminés sans erreur. Les six passages Master System sont terminés ; BIOS, média, état et empreintes initiales CPU/vidéo identiques. Les builds conservent 19 avertissements, dont NU1900 et des diagnostics de nullabilité/champs non utilisés ; ils ne sont pas corrigés dans ce lot.

## Version des mappings cartouche par machine

Defaut constate : CartridgeMemoryBank._mappingVersion etait global. Les bus 68000 de toutes les machines le lisaient ; ROM, BIOS et 32X de toutes les machines le modifiaient. Un changement local pouvait donc provoquer une reevaluation dans des machines independantes. La version appartient maintenant au CartridgeAddressSpace de la board. Ses banques principales, les banques secondaires MegaCD, la cartouche et les chargements BIOS utilisent ce meme compteur local, afin de conserver les notifications entre alias du meme montage. Le registre faible des backings reste indexe par leur tableau propre ; aucun compteur global de mapping ne subsiste. Aucun changement dans Common/Dynarec. Compilation a effectuer, aucun gain de performance mesure.

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Buses\MappedCpuBus.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;

/// <summary>Borrowed bank map; the machine owns its memory and mapped devices.</summary>
internal abstract class MappedCpuBus(CartridgeMemoryBank[] banks) : ICpu68000Bus, ICpu68000StableCodeBus, ICpu68000DirectMemoryBus, ICpu68000NativeRefreshBus, ICpu68000ObservedCodeBus
{
    private long _writableBackingRevision = long.MinValue;
    private readonly HashSet<byte[]> _writableBackings = [];
    public uint Read8(uint address)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        return bank.read8 is { } read ? read(address) : bank.Data.Span[(int)((address & 65535) ^ 1)];
    }
    public uint Read16(uint address)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        return bank.read16 is { } read ? read(address) : BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(address & 65534)..]);
    }
    public void Write8(uint address, uint value)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        if (bank.write8 is { } write) write(address, value);
        else bank.Data.Span[(int)((address & 65535) ^ 1)] = (byte)value;
    }
    public void Write16(uint address, uint value)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        if (bank.write16 is { } write) write(address, value);
        else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(address & 65534)..], (ushort)value);
    }
    public uint ReadMapped8(uint address) => banks[(address >> 16) & 255].MappedReadsUseHandlers
        ? banks[(address >> 16) & 255].CodeWindow is null || banks[(address >> 16) & 255].CodeFetchObserver is not null ? Read8(address) : ReadMappedHandler8(address)
        : banks[(address >> 16) & 255].Data.Span[(int)((address & 65535) ^ 1)];
    public uint ReadMapped16(uint address) => banks[(address >> 16) & 255].MappedReadsUseHandlers
        ? banks[(address >> 16) & 255].CodeWindow is null || banks[(address >> 16) & 255].CodeFetchObserver is not null ? Read16(address) : ReadMappedHandler16(address)
        : BinaryPrimitives.ReadUInt16LittleEndian(banks[(address >> 16) & 255].Data.Span[(int)(address & 65534)..]);
    public bool RequiresCodeFetchObservation(uint address) => banks[(address >> 16) & 255].CodeWindow is not null
        && banks[(address >> 16) & 255].CodeFetchObserver is not null;
    public void ObserveCodeFetch(uint address) => banks[(address >> 16) & 255].CodeFetchObserver?.Invoke(address);
    private uint ReadMappedHandler8(uint address)
    {
        var provider = banks[(address >> 16) & 255].CodeWindow;
        return provider is not null && provider(address, out var memory, out uint start)
            ? memory.Span[(int)(((address & 0x00ffffff) - start) ^ 1)] : Read8(address);
    }
    private uint ReadMappedHandler16(uint address)
    {
        var provider = banks[(address >> 16) & 255].CodeWindow;
        return provider is not null && provider(address, out var memory, out uint start)
            ? BinaryPrimitives.ReadUInt16LittleEndian(memory.Span[(int)(((address & 0x00ffffff) - start) & ~1u)..]) : Read16(address);
    }
    public bool TryGetCodeMemory(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        logicalBase = address & 0x00ff0000;
        if (!bank.MappedReadsUseHandlers && bank.Data.Length >= 65536)
        {
            memory = bank.Data[..65536];
            return true;
        }
        if (bank.CodeWindow is { } provider) return provider(address, out memory, out logicalBase);
        memory = default;
        return false;
    }
    public abstract void AcknowledgeInterrupt(uint level);
    public bool IsCodeContentStable(uint address, ReadOnlyMemory<byte> memory, uint logicalBase)
    {
        if (!TryGetCodeMemory(address, out var current, out uint currentBase)
            || currentBase != logicalBase || !current.Equals(memory)
            || !CartridgeRomCode.TryGetStableBacking(memory, out var backing)) return false;
        // A protected read alias does not make the backing array immutable if
        // another bank can write it directly, bypassing mapper notifications.
        long revision = CodeMemoryVersion;
        if (_writableBackingRevision != revision)
        {
            _writableBackings.Clear();
            foreach (var bank in banks)
            {
                if (bank.write8 is not null && bank.write16 is not null) continue;
                if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)bank.Data, out ArraySegment<byte> segment)
                    && segment.Array is not null) _writableBackings.Add(segment.Array);
            }
            _writableBackingRevision = revision;
        }
        return !_writableBackings.Contains(backing!);
    }
    public long GetStableCodeContentVersion(uint address, ReadOnlyMemory<byte> memory, uint logicalBase)
        => CartridgeRomCode.ContentVersion(memory);
    public virtual long DirectMemoryVersion => CartridgeMemoryBank.MappingVersion;
    public long CodeMemoryVersion => CartridgeMemoryBank.MappingVersion;
    public virtual void GetDirectMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, 255);
        CartridgeMemoryBank bank = banks[page];
        if (bank.Data.Length < 65536) { read = default; write = default; return; }
        read = bank.read8 is null && bank.read16 is null ? bank.Data[..65536] : default;
        write = bank.write8 is null && bank.write16 is null ? bank.Data[..65536] : default;
    }
    public virtual bool IsRefreshWindowElapsed(int cycles, int deadline) => cycles >= deadline;
    public virtual Cpu68000NativeRefreshMode NativeRefreshMode => Cpu68000NativeRefreshMode.OwnState;
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;

/// <summary>Borrowed bank map; the machine owns its memory and mapped devices.</summary>
internal abstract class MappedCpuBus(CartridgeMemoryBank[] banks) : ICpu68000Bus, ICpu68000StableCodeBus, ICpu68000DirectMemoryBus, ICpu68000NativeRefreshBus, ICpu68000ObservedCodeBus
{
    private readonly CartridgeMappingVersion _mapping = banks[0].Mapping;
    private long _writableBackingRevision = long.MinValue;
    private readonly HashSet<byte[]> _writableBackings = [];
    public uint Read8(uint address)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        return bank.read8 is { } read ? read(address) : bank.Data.Span[(int)((address & 65535) ^ 1)];
    }
    public uint Read16(uint address)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        return bank.read16 is { } read ? read(address) : BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(address & 65534)..]);
    }
    public void Write8(uint address, uint value)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        if (bank.write8 is { } write) write(address, value);
        else bank.Data.Span[(int)((address & 65535) ^ 1)] = (byte)value;
    }
    public void Write16(uint address, uint value)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        if (bank.write16 is { } write) write(address, value);
        else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(address & 65534)..], (ushort)value);
    }
    public uint ReadMapped8(uint address) => banks[(address >> 16) & 255].MappedReadsUseHandlers
        ? banks[(address >> 16) & 255].CodeWindow is null || banks[(address >> 16) & 255].CodeFetchObserver is not null ? Read8(address) : ReadMappedHandler8(address)
        : banks[(address >> 16) & 255].Data.Span[(int)((address & 65535) ^ 1)];
    public uint ReadMapped16(uint address) => banks[(address >> 16) & 255].MappedReadsUseHandlers
        ? banks[(address >> 16) & 255].CodeWindow is null || banks[(address >> 16) & 255].CodeFetchObserver is not null ? Read16(address) : ReadMappedHandler16(address)
        : BinaryPrimitives.ReadUInt16LittleEndian(banks[(address >> 16) & 255].Data.Span[(int)(address & 65534)..]);
    public bool RequiresCodeFetchObservation(uint address) => banks[(address >> 16) & 255].CodeWindow is not null
        && banks[(address >> 16) & 255].CodeFetchObserver is not null;
    public void ObserveCodeFetch(uint address) => banks[(address >> 16) & 255].CodeFetchObserver?.Invoke(address);
    private uint ReadMappedHandler8(uint address)
    {
        var provider = banks[(address >> 16) & 255].CodeWindow;
        return provider is not null && provider(address, out var memory, out uint start)
            ? memory.Span[(int)(((address & 0x00ffffff) - start) ^ 1)] : Read8(address);
    }
    private uint ReadMappedHandler16(uint address)
    {
        var provider = banks[(address >> 16) & 255].CodeWindow;
        return provider is not null && provider(address, out var memory, out uint start)
            ? BinaryPrimitives.ReadUInt16LittleEndian(memory.Span[(int)(((address & 0x00ffffff) - start) & ~1u)..]) : Read16(address);
    }
    public bool TryGetCodeMemory(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
    {
        CartridgeMemoryBank bank = banks[(address >> 16) & 255];
        logicalBase = address & 0x00ff0000;
        if (!bank.MappedReadsUseHandlers && bank.Data.Length >= 65536)
        {
            memory = bank.Data[..65536];
            return true;
        }
        if (bank.CodeWindow is { } provider) return provider(address, out memory, out logicalBase);
        memory = default;
        return false;
    }
    public abstract void AcknowledgeInterrupt(uint level);
    public bool IsCodeContentStable(uint address, ReadOnlyMemory<byte> memory, uint logicalBase)
    {
        if (!TryGetCodeMemory(address, out var current, out uint currentBase)
            || currentBase != logicalBase || !current.Equals(memory)
            || !CartridgeRomCode.TryGetStableBacking(memory, out var backing)) return false;
        // A protected read alias does not make the backing array immutable if
        // another bank can write it directly, bypassing mapper notifications.
        long revision = CodeMemoryVersion;
        if (_writableBackingRevision != revision)
        {
            _writableBackings.Clear();
            foreach (var bank in banks)
            {
                if (bank.write8 is not null && bank.write16 is not null) continue;
                if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)bank.Data, out ArraySegment<byte> segment)
                    && segment.Array is not null) _writableBackings.Add(segment.Array);
            }
            _writableBackingRevision = revision;
        }
        return !_writableBackings.Contains(backing!);
    }
    public long GetStableCodeContentVersion(uint address, ReadOnlyMemory<byte> memory, uint logicalBase)
        => CartridgeRomCode.ContentVersion(memory);
    public virtual long DirectMemoryVersion => _mapping.Value;
    public long CodeMemoryVersion => _mapping.Value;
    public virtual void GetDirectMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, 255);
        CartridgeMemoryBank bank = banks[page];
        if (bank.Data.Length < 65536) { read = default; write = default; return; }
        read = bank.read8 is null && bank.read16 is null ? bank.Data[..65536] : default;
        write = bank.write8 is null && bank.write16 is null ? bank.Data[..65536] : default;
    }
    public virtual bool IsRefreshWindowElapsed(int cycles, int deadline) => cycles >= deadline;
    public virtual Cpu68000NativeRefreshMode NativeRefreshMode => Cpu68000NativeRefreshMode.OwnState;
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Cartridge\CartridgeAddressSpace.cs

Code remplacé
```csharp
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal delegate bool CartridgeCodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase);

internal sealed class CartridgeMemoryBank
{
    private static long _mappingVersion;
    internal static long MappingVersion => System.Threading.Volatile.Read(ref _mappingVersion);
    private static void Changed() => System.Threading.Interlocked.Increment(ref _mappingVersion);
    internal static void NotifyCodeContentChanged() => Changed();
    private bool _mappedReadsUseHandlers;
    private Memory<byte> _data;
    private Func<uint, uint>? _read8, _read16;
    private Action<uint, uint>? _write8, _write16;
    private CartridgeCodeWindow? _codeWindow;
    private Action<uint>? _codeFetchObserver;
    internal Action<uint>? CodeFetchObserver
    { get => _codeFetchObserver; set { if (ReferenceEquals(_codeFetchObserver, value)) return; _codeFetchObserver = value; Changed(); } }
    /// <summary>Optional pure instruction view. Data accesses keep their handlers.</summary>
    internal CartridgeCodeWindow? CodeWindow
    { get => _codeWindow; set { if (ReferenceEquals(_codeWindow, value)) return; _codeWindow = value; Changed(); } }
    public bool MappedReadsUseHandlers
    { get => _mappedReadsUseHandlers; set { if (_mappedReadsUseHandlers == value) return; _mappedReadsUseHandlers = value; Changed(); } }
    internal Memory<byte> Data
    { get => _data; set { if (_data.Equals(value)) return; _data = value; Changed(); } }
    internal ArrayPointer<byte> @base { get => new(Data); set => Data = value.IsNull ? default : value.Memory; }
    internal Func<uint, uint>? read8
    { get => _read8; set { if (ReferenceEquals(_read8, value)) return; _read8 = value; Changed(); } }
    internal Func<uint, uint>? read16
    { get => _read16; set { if (ReferenceEquals(_read16, value)) return; _read16 = value; Changed(); } }
    internal Action<uint, uint>? write8
    { get => _write8; set { if (ReferenceEquals(_write8, value)) return; _write8 = value; Changed(); } }
    internal Action<uint, uint>? write16
    { get => _write16; set { if (ReferenceEquals(_write16, value)) return; _write16 = value; Changed(); } }
}

internal sealed class CartridgeZ80Bank
{
    internal Func<uint, uint>? read;
    internal Action<uint, uint>? write;
}

internal sealed class CartridgeHardware
{
    internal readonly byte[] regs = new byte[4];
    internal readonly uint[] mask = new uint[4], addr = new uint[4];
    internal ushort realtec, bankshift;
    internal Func<uint, uint>? time_r, regs_r;
    internal Action<uint, uint>? time_w, regs_w;
}

internal sealed class CartridgeState
{
    internal const int MaximumRomCapacity = 0xa00000;
    private byte[] _rom;
    internal byte[] rom => _rom;
    private bool _nativeRomCodeReadOnly;
    private long _nativeRomContentVersion;
    internal long NativeRomContentVersion => System.Threading.Volatile.Read(ref _nativeRomContentVersion);
    internal void NotifyRomCodeContentChanged()
    {
        System.Threading.Interlocked.Increment(ref _nativeRomContentVersion);
        CartridgeMemoryBank.NotifyCodeContentChanged();
    }
    internal bool NativeRomCodeReadOnly
    {
        get => _nativeRomCodeReadOnly;
        set
        {
            if (_nativeRomCodeReadOnly == value) return;
            _nativeRomCodeReadOnly = value;
            CartridgeMemoryBank.NotifyCodeContentChanged();
        }
    }
    internal CartridgeState(int capacity = MaximumRomCapacity)
    {
        _rom = new byte[capacity]; CartridgeRomCode.Register(_rom, this);
    }
    internal void EnsureRomCapacity(int minimum)
    {
        if (minimum > MaximumRomCapacity) throw new ArgumentOutOfRangeException(nameof(minimum));
        if (minimum > _rom.Length)
        {
            NativeRomCodeReadOnly = false;
            Array.Resize(ref _rom, minimum);
            CartridgeRomCode.Register(_rom, this);
            CartridgeMemoryBank.NotifyCodeContentChanged();
        }
    }
    internal readonly CartridgeHardware hw = new();
    internal Memory<byte> Base;
    internal ArrayPointer<byte> @base { get => new(Base); set => Base = value.IsNull ? default : value.Memory; }
    internal uint romsize, mask;
    internal byte special;

    internal byte ReadByte(uint address) => rom[address ^ 1];
    internal uint ReadLong(uint address) =>
        ((uint)rom[address + 1] << 24) | ((uint)rom[address] << 16) | ((uint)rom[address + 3] << 8) | rom[address + 2];
}

internal sealed class CartridgeAddressSpace
{
    private CartridgeMemoryBank[]? _main;
    public CartridgeMemoryBank[] Main => _main ??= CreateMain();
    private CartridgeZ80Bank[]? _z80;
    public CartridgeZ80Bank[] Z80 => _z80 ??= CreateZ80();
    public void Clear()
    {
        if (_main is not null)
            foreach (var bank in _main) { bank.Data = default; bank.read8 = bank.read16 = null; bank.write8 = bank.write16 = null; }
        if (_z80 is not null)
            foreach (var bank in _z80) { bank.read = null; bank.write = null; }
    }
    private static CartridgeMemoryBank[] CreateMain()
    {
        CartridgeMemoryBank[] banks = new CartridgeMemoryBank[256];
        for (int i = 0; i < banks.Length; i++) banks[i] = new();
        return banks;
    }
    private static CartridgeZ80Bank[] CreateZ80()
    {
        CartridgeZ80Bank[] banks = new CartridgeZ80Bank[256];
        for (int i = 0; i < banks.Length; i++) banks[i] = new();
        return banks;
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal delegate bool CartridgeCodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase);

internal sealed class CartridgeMappingVersion
{
    private long _value;
    internal long Value => System.Threading.Volatile.Read(ref _value);
    internal void Changed() => System.Threading.Interlocked.Increment(ref _value);
}

internal sealed class CartridgeMemoryBank(CartridgeMappingVersion mapping)
{
    internal CartridgeMappingVersion Mapping { get; } = mapping;
    private void Changed() => Mapping.Changed();
    private bool _mappedReadsUseHandlers;
    private Memory<byte> _data;
    private Func<uint, uint>? _read8, _read16;
    private Action<uint, uint>? _write8, _write16;
    private CartridgeCodeWindow? _codeWindow;
    private Action<uint>? _codeFetchObserver;
    internal Action<uint>? CodeFetchObserver
    { get => _codeFetchObserver; set { if (ReferenceEquals(_codeFetchObserver, value)) return; _codeFetchObserver = value; Changed(); } }
    /// <summary>Optional pure instruction view. Data accesses keep their handlers.</summary>
    internal CartridgeCodeWindow? CodeWindow
    { get => _codeWindow; set { if (ReferenceEquals(_codeWindow, value)) return; _codeWindow = value; Changed(); } }
    public bool MappedReadsUseHandlers
    { get => _mappedReadsUseHandlers; set { if (_mappedReadsUseHandlers == value) return; _mappedReadsUseHandlers = value; Changed(); } }
    internal Memory<byte> Data
    { get => _data; set { if (_data.Equals(value)) return; _data = value; Changed(); } }
    internal ArrayPointer<byte> @base { get => new(Data); set => Data = value.IsNull ? default : value.Memory; }
    internal Func<uint, uint>? read8
    { get => _read8; set { if (ReferenceEquals(_read8, value)) return; _read8 = value; Changed(); } }
    internal Func<uint, uint>? read16
    { get => _read16; set { if (ReferenceEquals(_read16, value)) return; _read16 = value; Changed(); } }
    internal Action<uint, uint>? write8
    { get => _write8; set { if (ReferenceEquals(_write8, value)) return; _write8 = value; Changed(); } }
    internal Action<uint, uint>? write16
    { get => _write16; set { if (ReferenceEquals(_write16, value)) return; _write16 = value; Changed(); } }
}

internal sealed class CartridgeZ80Bank
{
    internal Func<uint, uint>? read;
    internal Action<uint, uint>? write;
}

internal sealed class CartridgeHardware
{
    internal readonly byte[] regs = new byte[4];
    internal readonly uint[] mask = new uint[4], addr = new uint[4];
    internal ushort realtec, bankshift;
    internal Func<uint, uint>? time_r, regs_r;
    internal Action<uint, uint>? time_w, regs_w;
}

internal sealed class CartridgeState
{
    internal const int MaximumRomCapacity = 0xa00000;
    private byte[] _rom;
    internal byte[] rom => _rom;
    private bool _nativeRomCodeReadOnly;
    private long _nativeRomContentVersion;
    internal long NativeRomContentVersion => System.Threading.Volatile.Read(ref _nativeRomContentVersion);
    internal void NotifyRomCodeContentChanged()
    {
        System.Threading.Interlocked.Increment(ref _nativeRomContentVersion);
        Mapping.Changed();
    }
    internal bool NativeRomCodeReadOnly
    {
        get => _nativeRomCodeReadOnly;
        set
        {
            if (_nativeRomCodeReadOnly == value) return;
            _nativeRomCodeReadOnly = value;
            Mapping.Changed();
        }
    }
    internal CartridgeMappingVersion Mapping { get; }
    internal CartridgeState(int capacity = MaximumRomCapacity, CartridgeMappingVersion? mapping = null)
    {
        Mapping = mapping ?? new();
        _rom = new byte[capacity]; CartridgeRomCode.Register(_rom, this);
    }
    internal void EnsureRomCapacity(int minimum)
    {
        if (minimum > MaximumRomCapacity) throw new ArgumentOutOfRangeException(nameof(minimum));
        if (minimum > _rom.Length)
        {
            NativeRomCodeReadOnly = false;
            Array.Resize(ref _rom, minimum);
            CartridgeRomCode.Register(_rom, this);
            Mapping.Changed();
        }
    }
    internal readonly CartridgeHardware hw = new();
    internal Memory<byte> Base;
    internal ArrayPointer<byte> @base { get => new(Base); set => Base = value.IsNull ? default : value.Memory; }
    internal uint romsize, mask;
    internal byte special;

    internal byte ReadByte(uint address) => rom[address ^ 1];
    internal uint ReadLong(uint address) =>
        ((uint)rom[address + 1] << 24) | ((uint)rom[address] << 16) | ((uint)rom[address + 3] << 8) | rom[address + 2];
}

internal sealed class CartridgeAddressSpace
{
    internal CartridgeMappingVersion Mapping { get; } = new();
    private CartridgeMemoryBank[]? _main;
    public CartridgeMemoryBank[] Main => _main ??= CreateMain();
    private CartridgeZ80Bank[]? _z80;
    public CartridgeZ80Bank[] Z80 => _z80 ??= CreateZ80();
    public void Clear()
    {
        if (_main is not null)
            foreach (var bank in _main) { bank.Data = default; bank.read8 = bank.read16 = null; bank.write8 = bank.write16 = null; }
        if (_z80 is not null)
            foreach (var bank in _z80) { bank.read = null; bank.write = null; }
    }
    private CartridgeMemoryBank[] CreateMain()
    {
        CartridgeMemoryBank[] banks = new CartridgeMemoryBank[256];
        for (int i = 0; i < banks.Length; i++) banks[i] = new(Mapping);
        return banks;
    }
    private static CartridgeZ80Bank[] CreateZ80()
    {
        CartridgeZ80Bank[] banks = new CartridgeZ80Bank[256];
        for (int i = 0; i < banks.Length; i++) banks[i] = new();
        return banks;
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Cartridge\CartridgeRomCode.cs

Code remplacé
```csharp
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

/// <summary>Associates ROM backing arrays with their existing cartridge owner, without retaining dead media.</summary>
internal static class CartridgeRomCode
{
    private static readonly ConditionalWeakTable<byte[], CartridgeState> Owners = new();
    private static readonly ConditionalWeakTable<byte[], FirmwareBacking> Firmware = new();
    internal sealed class FirmwareBacking { internal bool Ready; internal long Revision; }

    internal static void Register(byte[] bytes, CartridgeState owner) => Owners.Add(bytes, owner);

    /// <summary>Invalidates before a firmware load, then publishes only an explicitly completed write.</summary>
    internal static FirmwareWrite BeginFirmwareWrite(Memory<byte> memory)
    {
        FirmwareBacking? backing = null;
        if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out ArraySegment<byte> segment)
            && segment.Array is not null && segment.Offset == 0 && segment.Count == segment.Array.Length)
        {
            backing = Firmware.GetValue(segment.Array, static _ => new());
            backing.Ready = false;
            System.Threading.Interlocked.Increment(ref backing.Revision);
        }
        CartridgeMemoryBank.NotifyCodeContentChanged();
        return new FirmwareWrite(backing);
    }

    internal sealed class FirmwareWrite : IDisposable
    {
        private readonly FirmwareBacking? _backing;
        private bool _complete, _disposed;
        internal FirmwareWrite(FirmwareBacking? backing) => _backing = backing;
        internal void Complete()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _complete = true;
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_backing is not null)
            {
                _backing.Ready = _complete;
                System.Threading.Interlocked.Increment(ref _backing.Revision);
            }
            CartridgeMemoryBank.NotifyCodeContentChanged();
        }
    }

    internal static bool TryGetStableBacking(ReadOnlyMemory<byte> window, out byte[]? backing)
    {
        backing = null;
        if (!MemoryMarshal.TryGetArray(window, out ArraySegment<byte> segment) || segment.Array is null) return false;
        bool cartridge = Owners.TryGetValue(segment.Array, out var owner) && owner.NativeRomCodeReadOnly
            && ReferenceEquals(owner.rom, segment.Array);
        bool firmware = Firmware.TryGetValue(segment.Array, out var loaded) && loaded.Ready;
        if (!cartridge && !firmware) return false;
        backing = segment.Array;
        return true;
    }

    internal static long ContentVersion(ReadOnlyMemory<byte> memory)
    {
        if (!MemoryMarshal.TryGetArray(memory, out ArraySegment<byte> segment) || segment.Array is null) return 0;
        if (Owners.TryGetValue(segment.Array, out var owner) && ReferenceEquals(owner.rom, segment.Array))
            return owner.NativeRomContentVersion;
        return Firmware.TryGetValue(segment.Array, out var loaded)
            ? System.Threading.Volatile.Read(ref loaded.Revision) : 0;
    }

    internal static void NotifyContentChanged(Memory<byte> memory)
    {
        if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out ArraySegment<byte> segment) && segment.Array is not null)
        {
            if (Owners.TryGetValue(segment.Array, out var owner) && ReferenceEquals(owner.rom, segment.Array))
            {
                owner.NotifyRomCodeContentChanged();
                return;
            }
            if (Firmware.TryGetValue(segment.Array, out var loaded))
                System.Threading.Interlocked.Increment(ref loaded.Revision);
        }
        CartridgeMemoryBank.NotifyCodeContentChanged();
    }
}

```

Nouveau code
```csharp
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

/// <summary>Associates ROM backing arrays with their existing cartridge owner, without retaining dead media.</summary>
internal static class CartridgeRomCode
{
    private static readonly ConditionalWeakTable<byte[], CartridgeState> Owners = new();
    private static readonly ConditionalWeakTable<byte[], FirmwareBacking> Firmware = new();
    internal sealed class FirmwareBacking { internal bool Ready; internal long Revision; }

    internal static void Register(byte[] bytes, CartridgeState owner) => Owners.Add(bytes, owner);

    /// <summary>Invalidates before a firmware load, then publishes only an explicitly completed write.</summary>
    internal static FirmwareWrite BeginFirmwareWrite(Memory<byte> memory, CartridgeMappingVersion mapping)
    {
        FirmwareBacking? backing = null;
        if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out ArraySegment<byte> segment)
            && segment.Array is not null && segment.Offset == 0 && segment.Count == segment.Array.Length)
        {
            backing = Firmware.GetValue(segment.Array, static _ => new());
            backing.Ready = false;
            System.Threading.Interlocked.Increment(ref backing.Revision);
        }
        mapping.Changed();
        return new FirmwareWrite(backing, mapping);
    }

    internal sealed class FirmwareWrite : IDisposable
    {
        private readonly FirmwareBacking? _backing;
        private readonly CartridgeMappingVersion _mapping;
        private bool _complete, _disposed;
        internal FirmwareWrite(FirmwareBacking? backing, CartridgeMappingVersion mapping)
        {
            _backing = backing;
            _mapping = mapping;
        }
        internal void Complete()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _complete = true;
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_backing is not null)
            {
                _backing.Ready = _complete;
                System.Threading.Interlocked.Increment(ref _backing.Revision);
            }
            _mapping.Changed();
        }
    }

    internal static bool TryGetStableBacking(ReadOnlyMemory<byte> window, out byte[]? backing)
    {
        backing = null;
        if (!MemoryMarshal.TryGetArray(window, out ArraySegment<byte> segment) || segment.Array is null) return false;
        bool cartridge = Owners.TryGetValue(segment.Array, out var owner) && owner.NativeRomCodeReadOnly
            && ReferenceEquals(owner.rom, segment.Array);
        bool firmware = Firmware.TryGetValue(segment.Array, out var loaded) && loaded.Ready;
        if (!cartridge && !firmware) return false;
        backing = segment.Array;
        return true;
    }

    internal static long ContentVersion(ReadOnlyMemory<byte> memory)
    {
        if (!MemoryMarshal.TryGetArray(memory, out ArraySegment<byte> segment) || segment.Array is null) return 0;
        if (Owners.TryGetValue(segment.Array, out var owner) && ReferenceEquals(owner.rom, segment.Array))
            return owner.NativeRomContentVersion;
        return Firmware.TryGetValue(segment.Array, out var loaded)
            ? System.Threading.Volatile.Read(ref loaded.Revision) : 0;
    }

    internal static void NotifyContentChanged(Memory<byte> memory, CartridgeMappingVersion mapping)
    {
        if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out ArraySegment<byte> segment) && segment.Array is not null)
        {
            if (Owners.TryGetValue(segment.Array, out var owner) && ReferenceEquals(owner.rom, segment.Array))
            {
                owner.NotifyRomCodeContentChanged();
                return;
            }
            if (Firmware.TryGetValue(segment.Array, out var loaded))
                System.Threading.Interlocked.Increment(ref loaded.Revision);
        }
        mapping.Changed();
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Cartridge\Md.Cartridge.cs

Code remplacé
```csharp
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Controllers.Sega.SVP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal interface IMdCartridgeBus
{
    byte Hardware { get; }
    int DiscLoaded { get; }
    int SampleRate { get; }
    bool CdAudioAllocated { get; }
    Memory<byte> BootRom { get; }
    uint ReadOpenBus8(uint address);
    uint ReadOpenBus16(uint address);
    void WriteUnused8(uint address, uint data);
    void WriteUnused16(uint address, uint data);
    uint ReadUnusedZ80Bank(uint address);
    void WriteUnusedZ80Bank(uint address, uint data);
    void ResetMainCpu();
    void WriteControlIoByte(uint address, uint data);
    int LoadLockOnRom(int kind, Span<byte> destination);
    void EnsureCdAudio();
    void EnsureCartridgeAudio();
    void InitializeYx5200(int sampleRate);
    void ResetYx5200();
    void WriteYx5200(uint data);
    int Yx5200ContextSize { get; }
    int GetYx5200SavedContextSize(ReadOnlySpan<byte> header);
    int SaveYx5200Context(Span<byte> state);
    int LoadYx5200Context(Span<byte> state);
    void ResetMegaSd();
    void WriteMegaSdRomMapper(uint address, uint data);
    void WriteMegaSdEnhancedMapper(uint address, uint data);
    int MegaSdContextSize { get; }
    int SaveMegaSdContext(Span<byte> state);
    int LoadMegaSdContext(Span<byte> state);
}

internal sealed class MdCartridgeConfiguration
{
    public byte lock_on, add_on;
    public byte[] CheatAdapters = [];
    public bool UseSvpDynarec { get; set; }
}

internal sealed partial class MdCartridge : IDisposable
{
    private readonly IMdCartridgeBus _bus;
    private readonly SegaInput _input;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo;
    private readonly BackupRam sram;
    private readonly MdCartridgeConfiguration config;
    private readonly CartridgeMemoryBank[] memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private readonly EepromI2c _i2c;
    private readonly EepromSpi _spi;
    private readonly FlashCfi _flash;
    private readonly GameGenie _gameGenie;
    private readonly ActionReplay _actionReplay;
    private int _activeCheat;
    private CartridgeMemoryBank? _cartridgeBank;
    private readonly MdEntry[] rom_database;
    private readonly Func<uint, uint> m68k_read_bus_8, m68k_read_bus_16, zbank_unused_r;
    private readonly Action<uint, uint> m68k_unused_8_w, m68k_unused_16_w, zbank_unused_w;
    private Svp? _svp;
    private bool svp
    {
        get => _svp is not null;
        set
        {
            if (value) return;
            Svp? previous = _svp;
            _svp = null;
            previous?.Dispose();
        }
    }
    public Svp? Svp => _svp;
    private byte system_hw => _bus.Hardware;
    private int disc_loaded => _bus.DiscLoaded;
    private int sample_rate => _bus.SampleRate;
    private bool has_cd_audio => _bus.CdAudioAllocated;
    private ArrayPointer<byte> boot_rom => new(_bus.BootRom);
    private Span<ushort> digital_inputs => _input.DigitalInputs;
    private sealed record MdEntry(ushort chk_1, ushort chk_2, byte bank_start, byte bank_end, CartridgeHardware cart_hw);

    public MdCartridge(IMdCartridgeBus bus, CartridgeState cartridge, RomInformation information,
        BackupRam backup, CartridgeAddressSpace addresses, SegaInput input, MdCartridgeConfiguration configuration)
    {
        _bus = bus; cart = cartridge; rominfo = information; sram = backup; _input = input; config = configuration;
        memory_map = addresses.Main; zbank_memory_map = addresses.Z80;
        m68k_read_bus_8 = bus.ReadOpenBus8; m68k_read_bus_16 = bus.ReadOpenBus16;
        m68k_unused_8_w = bus.WriteUnused8; m68k_unused_16_w = bus.WriteUnused16;
        zbank_unused_r = bus.ReadUnusedZ80Bank; zbank_unused_w = bus.WriteUnusedZ80Bank;
        _spi = new(backup);
        _flash = new(backup, cartridge, addresses, m68k_unused_16_w);
        _i2c = new(backup, cartridge, addresses, m68k_read_bus_8, m68k_unused_8_w, m68k_unused_16_w, ReadJCart, WriteJCart);
        _gameGenie = new(cartridge, addresses, m68k_unused_8_w, m68k_unused_16_w);
        _actionReplay = new(cartridge, addresses, m68k_unused_16_w);
        _gameGenie.PassThrough = () => ReleaseCheat(1);
        _actionReplay.PassThrough = () => ReleaseCheat(2);
        rom_database = CreateDatabase();
    }

    public void Initialize()
    {
        cart.NativeRomCodeReadOnly = false;
        cart.NotifyRomCodeContentChanged();
        md_cart_init();
        // These configurations can alter backing ROM outside the ordinary
        // mapper copy path. Their native blocks keep the complete byte guards.
        cart.NativeRomCodeReadOnly = cart.romsize != 0 && config.lock_on == 0 && config.CheatAdapters.Length == 0
            && _svp is null && !_flash.UsesWritableRom && (cart.special & 0x38) == 0;
    }
    public void Reset(bool hard)
    {
        cart.NotifyRomCodeContentChanged();
        md_cart_reset(hard ? 1 : 0);
    }
    private static int strstr(string text, string value) => text.Contains(value, StringComparison.Ordinal) ? 1 : 0;
    private static int memcmp(ArrayPointer<byte> data, string text, int length)
    {
        for (int i = 0; i < length; i++)
        {
            int difference = data[i] - (i < text.Length ? (byte)text[i] : 0);
            if (difference != 0) return difference;
        }
        return 0;
    }
    private static void CopyMemory(ArrayPointer<byte> destination, ArrayPointer<byte> source, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(destination.Memory);
        source.Bytes(length).CopyTo(destination.Bytes(length));
    }
    private static void FillMemory(ArrayPointer<byte> memory, int value, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(memory.Memory);
        memory.Bytes(length).Fill(unchecked((byte)value));
    }
    private void m68k_pulse_reset() => _bus.ResetMainCpu();
    private void ctrl_io_write_byte(uint address, uint data) => _bus.WriteControlIoByte(address, data);
    private void EnsureYxAudio() => _bus.EnsureCartridgeAudio();
    private void EnsureCdAudio() => _bus.EnsureCdAudio();
    private void sram_init() => sram.Initialize(cart, rominfo);
    private uint sram_read_byte(uint address) => sram.ReadByte(address);
    private uint sram_read_word(uint address) => sram.ReadWord(address);
    private void sram_write_byte(uint address, uint data) => sram.WriteByte(address, data);
    private void sram_write_word(uint address, uint data) => sram.WriteWord(address, data);
    private void eeprom_i2c_init() => _i2c.Initialize(rominfo.product, rominfo.checksum);
    private void eeprom_spi_init() => _spi.Initialize();
    private void eeprom_spi_write(byte data) => _spi.Write(data);
    private uint eeprom_spi_read(uint address) => _spi.Read(address);
    private void flash_cfi_init(int type, ArrayPointer<ushort> otp) => _flash.Initialize(type,
        otp.IsNull ? ReadOnlySpan<ushort>.Empty : MemoryMarshal.Cast<byte, ushort>(otp.Cast<byte>().Bytes(128 * 2)));
    private uint flash_cfi_read(uint address) => _flash.Read(address);
    private void flash_cfi_write(uint address, uint data) => _flash.Write(address, data);
    private void yx5200_init(int rate) => _bus.InitializeYx5200(rate);
    private void yx5200_reset() => _bus.ResetYx5200();
    private void yx5200_write(uint data) => _bus.WriteYx5200(data);
    private void megasd_reset() => _bus.ResetMegaSd();
    private void megasd_rom_mapper_w(uint address, uint data) => _bus.WriteMegaSdRomMapper(address, data);
    private void megasd_enhanced_ssf2_mapper_w(uint address, uint data) => _bus.WriteMegaSdEnhancedMapper(address, data);
    public void Dispose()
    {
        try { _gameGenie.Dispose(); }
        finally
        {
            try { _actionReplay.Dispose(); }
            finally
            {
                Svp? previous = _svp;
                _svp = null;
                previous?.Dispose();
            }
        }
    }
    private void areplay_shutdown() => _actionReplay.Dispose();
    private void ggenie_reset(int hard) => _gameGenie.Reset(hard != 0);
    private void areplay_reset(int hard) => _actionReplay.Reset(hard != 0);
    private void ggenie_init()
    {
        int length = _bus.LoadLockOnRom(2, _gameGenie.Firmware.AsSpan(0, 0x8000));
        _gameGenie.Initialize(length > 0 ? _gameGenie.Firmware.AsSpan(0, Math.Min(length, 0x8000)) : []);
    }
    private void areplay_init()
    {
        int length = _bus.LoadLockOnRom(3, _actionReplay.Firmware);
        _actionReplay.Initialize(length > 0 ? _actionReplay.Firmware.AsSpan(0, Math.Min(length, 0x10000)) : []);
    }
    private int load_archive(int kind, ArrayPointer<byte> destination, int maximum, ArrayPointer<byte> extension) => _bus.LoadLockOnRom(kind, destination.Bytes(maximum));

    private static MdEntry CreateEntry(ushort first, ushort second, byte start, byte end, ReadOnlySpan<byte> registers,
        ReadOnlySpan<uint> masks, ReadOnlySpan<uint> addresses, ushort realtec, ushort bankshift,
        Func<uint, uint>? timeRead, Action<uint, uint>? timeWrite, Func<uint, uint>? registerRead, Action<uint, uint>? registerWrite)
    {
        CartridgeHardware hardware = new() { realtec = realtec, bankshift = bankshift, time_r = timeRead, time_w = timeWrite, regs_r = registerRead, regs_w = registerWrite };
        registers.CopyTo(hardware.regs); masks.CopyTo(hardware.mask); addresses.CopyTo(hardware.addr);
        return new(first, second, start, end, hardware);
    }
    private void ClearHardware()
    {
        cart.hw.regs.AsSpan().Clear(); cart.hw.mask.AsSpan().Clear(); cart.hw.addr.AsSpan().Clear();
        cart.hw.realtec = cart.hw.bankshift = 0;
        cart.hw.time_r = cart.hw.regs_r = null; cart.hw.time_w = cart.hw.regs_w = null;
    }
    private void CopyHardware(CartridgeHardware hardware)
    {
        hardware.regs.CopyTo(cart.hw.regs, 0); hardware.mask.CopyTo(cart.hw.mask, 0); hardware.addr.CopyTo(cart.hw.addr, 0);
        cart.hw.realtec = hardware.realtec; cart.hw.bankshift = hardware.bankshift;
        cart.hw.time_r = hardware.time_r; cart.hw.time_w = hardware.time_w; cart.hw.regs_r = hardware.regs_r; cart.hw.regs_w = hardware.regs_w;
    }
    private void svp_init()
    {
        Svp? previous = _svp;
        _svp = null;
        previous?.Dispose();
        var created = new Svp(cart.rom);
        bool adopted = false;
        try
        {
            created.UseDynarec = config.UseSvpDynarec;
            _svp = created;
            adopted = true;
        }
        finally
        {
            if (!adopted) created.Dispose();
        }
        memory_map[0x30].Data = _svp.Dram;
        memory_map[0x30].read8 = memory_map[0x30].read16 = null;
        memory_map[0x30].write8 = null; memory_map[0x30].write16 = _svp.WriteDram;
        zbank_memory_map[0x30].read = null; zbank_memory_map[0x30].write = null;
        memory_map[0x31].Data = _svp.Dram[0x10000..];
        memory_map[0x31].read8 = memory_map[0x31].read16 = null;
        memory_map[0x31].write8 = memory_map[0x31].write16 = null;
        zbank_memory_map[0x31].read = null; zbank_memory_map[0x31].write = null;
        memory_map[0x39].read8 = _svp.ReadCellByte; memory_map[0x39].read16 = _svp.ReadCell1;
        zbank_memory_map[0x39].read = _svp.ReadCellByte;
        memory_map[0x3a].read8 = _svp.ReadCellByte; memory_map[0x3a].read16 = _svp.ReadCell2;
        zbank_memory_map[0x3a].read = _svp.ReadCellByte;
    }
    private void svp_reset() => _svp!.Reset();
}

```

Nouveau code
```csharp
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Controllers.Sega.SVP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal interface IMdCartridgeBus
{
    byte Hardware { get; }
    int DiscLoaded { get; }
    int SampleRate { get; }
    bool CdAudioAllocated { get; }
    Memory<byte> BootRom { get; }
    uint ReadOpenBus8(uint address);
    uint ReadOpenBus16(uint address);
    void WriteUnused8(uint address, uint data);
    void WriteUnused16(uint address, uint data);
    uint ReadUnusedZ80Bank(uint address);
    void WriteUnusedZ80Bank(uint address, uint data);
    void ResetMainCpu();
    void WriteControlIoByte(uint address, uint data);
    int LoadLockOnRom(int kind, Span<byte> destination);
    void EnsureCdAudio();
    void EnsureCartridgeAudio();
    void InitializeYx5200(int sampleRate);
    void ResetYx5200();
    void WriteYx5200(uint data);
    int Yx5200ContextSize { get; }
    int GetYx5200SavedContextSize(ReadOnlySpan<byte> header);
    int SaveYx5200Context(Span<byte> state);
    int LoadYx5200Context(Span<byte> state);
    void ResetMegaSd();
    void WriteMegaSdRomMapper(uint address, uint data);
    void WriteMegaSdEnhancedMapper(uint address, uint data);
    int MegaSdContextSize { get; }
    int SaveMegaSdContext(Span<byte> state);
    int LoadMegaSdContext(Span<byte> state);
}

internal sealed class MdCartridgeConfiguration
{
    public byte lock_on, add_on;
    public byte[] CheatAdapters = [];
    public bool UseSvpDynarec { get; set; }
}

internal sealed partial class MdCartridge : IDisposable
{
    private readonly IMdCartridgeBus _bus;
    private readonly SegaInput _input;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo;
    private readonly BackupRam sram;
    private readonly MdCartridgeConfiguration config;
    private readonly CartridgeMemoryBank[] memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private readonly EepromI2c _i2c;
    private readonly EepromSpi _spi;
    private readonly FlashCfi _flash;
    private readonly GameGenie _gameGenie;
    private readonly ActionReplay _actionReplay;
    private int _activeCheat;
    private CartridgeMemoryBank? _cartridgeBank;
    private readonly MdEntry[] rom_database;
    private readonly Func<uint, uint> m68k_read_bus_8, m68k_read_bus_16, zbank_unused_r;
    private readonly Action<uint, uint> m68k_unused_8_w, m68k_unused_16_w, zbank_unused_w;
    private Svp? _svp;
    private bool svp
    {
        get => _svp is not null;
        set
        {
            if (value) return;
            Svp? previous = _svp;
            _svp = null;
            previous?.Dispose();
        }
    }
    public Svp? Svp => _svp;
    private byte system_hw => _bus.Hardware;
    private int disc_loaded => _bus.DiscLoaded;
    private int sample_rate => _bus.SampleRate;
    private bool has_cd_audio => _bus.CdAudioAllocated;
    private ArrayPointer<byte> boot_rom => new(_bus.BootRom);
    private Span<ushort> digital_inputs => _input.DigitalInputs;
    private sealed record MdEntry(ushort chk_1, ushort chk_2, byte bank_start, byte bank_end, CartridgeHardware cart_hw);

    public MdCartridge(IMdCartridgeBus bus, CartridgeState cartridge, RomInformation information,
        BackupRam backup, CartridgeAddressSpace addresses, SegaInput input, MdCartridgeConfiguration configuration)
    {
        _bus = bus; cart = cartridge; rominfo = information; sram = backup; _input = input; config = configuration;
        memory_map = addresses.Main; zbank_memory_map = addresses.Z80;
        m68k_read_bus_8 = bus.ReadOpenBus8; m68k_read_bus_16 = bus.ReadOpenBus16;
        m68k_unused_8_w = bus.WriteUnused8; m68k_unused_16_w = bus.WriteUnused16;
        zbank_unused_r = bus.ReadUnusedZ80Bank; zbank_unused_w = bus.WriteUnusedZ80Bank;
        _spi = new(backup);
        _flash = new(backup, cartridge, addresses, m68k_unused_16_w);
        _i2c = new(backup, cartridge, addresses, m68k_read_bus_8, m68k_unused_8_w, m68k_unused_16_w, ReadJCart, WriteJCart);
        _gameGenie = new(cartridge, addresses, m68k_unused_8_w, m68k_unused_16_w);
        _actionReplay = new(cartridge, addresses, m68k_unused_16_w);
        _gameGenie.PassThrough = () => ReleaseCheat(1);
        _actionReplay.PassThrough = () => ReleaseCheat(2);
        rom_database = CreateDatabase();
    }

    public void Initialize()
    {
        cart.NativeRomCodeReadOnly = false;
        cart.NotifyRomCodeContentChanged();
        md_cart_init();
        // These configurations can alter backing ROM outside the ordinary
        // mapper copy path. Their native blocks keep the complete byte guards.
        cart.NativeRomCodeReadOnly = cart.romsize != 0 && config.lock_on == 0 && config.CheatAdapters.Length == 0
            && _svp is null && !_flash.UsesWritableRom && (cart.special & 0x38) == 0;
    }
    public void Reset(bool hard)
    {
        cart.NotifyRomCodeContentChanged();
        md_cart_reset(hard ? 1 : 0);
    }
    private static int strstr(string text, string value) => text.Contains(value, StringComparison.Ordinal) ? 1 : 0;
    private static int memcmp(ArrayPointer<byte> data, string text, int length)
    {
        for (int i = 0; i < length; i++)
        {
            int difference = data[i] - (i < text.Length ? (byte)text[i] : 0);
            if (difference != 0) return difference;
        }
        return 0;
    }
    private static void CopyMemory(ArrayPointer<byte> destination, ArrayPointer<byte> source, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(destination.Memory, cart.Mapping);
        source.Bytes(length).CopyTo(destination.Bytes(length));
    }
    private static void FillMemory(ArrayPointer<byte> memory, int value, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(memory.Memory, cart.Mapping);
        memory.Bytes(length).Fill(unchecked((byte)value));
    }
    private void m68k_pulse_reset() => _bus.ResetMainCpu();
    private void ctrl_io_write_byte(uint address, uint data) => _bus.WriteControlIoByte(address, data);
    private void EnsureYxAudio() => _bus.EnsureCartridgeAudio();
    private void EnsureCdAudio() => _bus.EnsureCdAudio();
    private void sram_init() => sram.Initialize(cart, rominfo);
    private uint sram_read_byte(uint address) => sram.ReadByte(address);
    private uint sram_read_word(uint address) => sram.ReadWord(address);
    private void sram_write_byte(uint address, uint data) => sram.WriteByte(address, data);
    private void sram_write_word(uint address, uint data) => sram.WriteWord(address, data);
    private void eeprom_i2c_init() => _i2c.Initialize(rominfo.product, rominfo.checksum);
    private void eeprom_spi_init() => _spi.Initialize();
    private void eeprom_spi_write(byte data) => _spi.Write(data);
    private uint eeprom_spi_read(uint address) => _spi.Read(address);
    private void flash_cfi_init(int type, ArrayPointer<ushort> otp) => _flash.Initialize(type,
        otp.IsNull ? ReadOnlySpan<ushort>.Empty : MemoryMarshal.Cast<byte, ushort>(otp.Cast<byte>().Bytes(128 * 2)));
    private uint flash_cfi_read(uint address) => _flash.Read(address);
    private void flash_cfi_write(uint address, uint data) => _flash.Write(address, data);
    private void yx5200_init(int rate) => _bus.InitializeYx5200(rate);
    private void yx5200_reset() => _bus.ResetYx5200();
    private void yx5200_write(uint data) => _bus.WriteYx5200(data);
    private void megasd_reset() => _bus.ResetMegaSd();
    private void megasd_rom_mapper_w(uint address, uint data) => _bus.WriteMegaSdRomMapper(address, data);
    private void megasd_enhanced_ssf2_mapper_w(uint address, uint data) => _bus.WriteMegaSdEnhancedMapper(address, data);
    public void Dispose()
    {
        try { _gameGenie.Dispose(); }
        finally
        {
            try { _actionReplay.Dispose(); }
            finally
            {
                Svp? previous = _svp;
                _svp = null;
                previous?.Dispose();
            }
        }
    }
    private void areplay_shutdown() => _actionReplay.Dispose();
    private void ggenie_reset(int hard) => _gameGenie.Reset(hard != 0);
    private void areplay_reset(int hard) => _actionReplay.Reset(hard != 0);
    private void ggenie_init()
    {
        int length = _bus.LoadLockOnRom(2, _gameGenie.Firmware.AsSpan(0, 0x8000));
        _gameGenie.Initialize(length > 0 ? _gameGenie.Firmware.AsSpan(0, Math.Min(length, 0x8000)) : []);
    }
    private void areplay_init()
    {
        int length = _bus.LoadLockOnRom(3, _actionReplay.Firmware);
        _actionReplay.Initialize(length > 0 ? _actionReplay.Firmware.AsSpan(0, Math.Min(length, 0x10000)) : []);
    }
    private int load_archive(int kind, ArrayPointer<byte> destination, int maximum, ArrayPointer<byte> extension) => _bus.LoadLockOnRom(kind, destination.Bytes(maximum));

    private static MdEntry CreateEntry(ushort first, ushort second, byte start, byte end, ReadOnlySpan<byte> registers,
        ReadOnlySpan<uint> masks, ReadOnlySpan<uint> addresses, ushort realtec, ushort bankshift,
        Func<uint, uint>? timeRead, Action<uint, uint>? timeWrite, Func<uint, uint>? registerRead, Action<uint, uint>? registerWrite)
    {
        CartridgeHardware hardware = new() { realtec = realtec, bankshift = bankshift, time_r = timeRead, time_w = timeWrite, regs_r = registerRead, regs_w = registerWrite };
        registers.CopyTo(hardware.regs); masks.CopyTo(hardware.mask); addresses.CopyTo(hardware.addr);
        return new(first, second, start, end, hardware);
    }
    private void ClearHardware()
    {
        cart.hw.regs.AsSpan().Clear(); cart.hw.mask.AsSpan().Clear(); cart.hw.addr.AsSpan().Clear();
        cart.hw.realtec = cart.hw.bankshift = 0;
        cart.hw.time_r = cart.hw.regs_r = null; cart.hw.time_w = cart.hw.regs_w = null;
    }
    private void CopyHardware(CartridgeHardware hardware)
    {
        hardware.regs.CopyTo(cart.hw.regs, 0); hardware.mask.CopyTo(cart.hw.mask, 0); hardware.addr.CopyTo(cart.hw.addr, 0);
        cart.hw.realtec = hardware.realtec; cart.hw.bankshift = hardware.bankshift;
        cart.hw.time_r = hardware.time_r; cart.hw.time_w = hardware.time_w; cart.hw.regs_r = hardware.regs_r; cart.hw.regs_w = hardware.regs_w;
    }
    private void svp_init()
    {
        Svp? previous = _svp;
        _svp = null;
        previous?.Dispose();
        var created = new Svp(cart.rom);
        bool adopted = false;
        try
        {
            created.UseDynarec = config.UseSvpDynarec;
            _svp = created;
            adopted = true;
        }
        finally
        {
            if (!adopted) created.Dispose();
        }
        memory_map[0x30].Data = _svp.Dram;
        memory_map[0x30].read8 = memory_map[0x30].read16 = null;
        memory_map[0x30].write8 = null; memory_map[0x30].write16 = _svp.WriteDram;
        zbank_memory_map[0x30].read = null; zbank_memory_map[0x30].write = null;
        memory_map[0x31].Data = _svp.Dram[0x10000..];
        memory_map[0x31].read8 = memory_map[0x31].read16 = null;
        memory_map[0x31].write8 = memory_map[0x31].write16 = null;
        zbank_memory_map[0x31].read = null; zbank_memory_map[0x31].write = null;
        memory_map[0x39].read8 = _svp.ReadCellByte; memory_map[0x39].read16 = _svp.ReadCell1;
        zbank_memory_map[0x39].read = _svp.ReadCellByte;
        memory_map[0x3a].read8 = _svp.ReadCellByte; memory_map[0x3a].read16 = _svp.ReadCell2;
        zbank_memory_map[0x3a].read = _svp.ReadCellByte;
    }
    private void svp_reset() => _svp!.Reset();
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\ThirtyTwoX\Media\Loading\ThirtyTwoX.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Media\Loading\MegaCdThirtyTwoX.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Media\Loading\MegaCdII.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Media\Loading\MegaCd.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Board\MegaCdThirtyTwoX.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks, useCpuOwnerWorkers: config.Use32XCpuThreads);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks, useCpuOwnerWorkers: config.Use32XCpuThreads);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\ThirtyTwoX\Board\ThirtyTwoX.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks, useCpuOwnerWorkers: config.Use32XCpuThreads);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks, useCpuOwnerWorkers: config.Use32XCpuThreads);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Board\MegaCdII.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Board\MegaCd.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Pico\Board\Pico.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Pico\Media\Loading\Pico.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaDrive\Board\MegaDrive.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaDrive\Board\MegaDriveII.Board.32X.cs

Code remplacé
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) CartridgeMemoryBank.NotifyCodeContentChanged(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

Nouveau code
```csharp
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX.Hardware;
using RetroMediaLab.Chips.Video.Sega.VDP32X;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine
{
    private Mega32X? _mega32X;
    private readonly HashSet<int> _mapped32XPages = [];
    private readonly List<Action> _unmap32X = [];
    private List<(CartridgeMemoryBank Bank, CartridgeCodeWindow Window, Action<uint>? Observer)>? _32XCodeWindows;
    private bool _useMapped32XRomFetch;
    private bool _synchronizeMapped32XRomFetch = true;
    internal bool SynchronizeMapped32XRomFetch
    {
        get => _synchronizeMapped32XRomFetch;
        set
        {
            if (_synchronizeMapped32XRomFetch == value) return;
            _synchronizeMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                    binding.Bank.CodeFetchObserver = _useMapped32XRomFetch && value ? binding.Observer : null;
        }
    }
    /// <summary>Experimental Gens-style pure ROM fetches; select outside RunFrame. Data/IO still synchronize.</summary>
    internal bool UseMapped32XRomFetch
    {
        get => _useMapped32XRomFetch;
        set
        {
            if (value == _useMapped32XRomFetch) return;
            _useMapped32XRomFetch = value;
            if (_32XCodeWindows is not null)
                foreach (var binding in _32XCodeWindows)
                {
                    binding.Bank.CodeWindow = value ? binding.Window : null;
                    binding.Bank.CodeFetchObserver = value && _synchronizeMapped32XRomFetch ? binding.Observer : null;
                }
        }
    }
    private byte[] _machineBitmap = null!;
    private int _machinePitch;
    public bool Has32X => _mega32X is not null;
    internal Mega32X? Adapter32X => _mega32X;
    private void Configure32X()
    {
        if (!config.Enable32X || system_hw is not (SystemHardware.MegaDrive or SystemHardware.MegaCd)) return;
        _mega32X ??= new(address => cart.romsize == 0 ? (byte)255 : cart.ReadByte(address % cart.romsize),
            address => cart.romsize < 2 ? (ushort)0xffff : BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan((int)((address % cart.romsize) & ~1u), 2)),
            () => unchecked((uint)MainCycles), _mainAudio, _loadFirmware, cart.romsize > 0 && (system_hw != SystemHardware.MegaCd || cd_boot != 0), vdp_pal != 0, _useDynamicCpuBlocks, _useNative68000Blocks);
        _mega32X.SetCartridgeView(Create32XCartridgeView());
        Map32XBanks(); _vdp.LineRendered = Compose32XLine;
    }
    private ReadOnlyMemory<byte> Create32XCartridgeView()
    {
        // The MD keeps word-swapped ROM bytes; the SH-2 fetch mapper consumes
        // big-endian bytes. Convert once, preserving the existing 4 MiB mirrors.
        if (cart.romsize == 0 || (cart.romsize & 1) != 0 || system_hw == SystemHardware.MegaCd && cd_boot == 0)
            return ReadOnlyMemory<byte>.Empty;
        byte[] source = cart.rom, view = new byte[0x400000];
        int length = (int)Math.Min(cart.romsize, (uint)view.Length);
        for (int i = 0; i < length; i += 2)
        {
            view[i] = source[i + 1]; view[i + 1] = source[i];
        }
        for (int offset = length; offset < view.Length; offset += length)
            Array.Copy(view, 0, view, offset, Math.Min(length, view.Length - offset));
        return view;
    }
    private void Map32XBanks()
    {
        if (_mega32X is null) return;
        _mega32X.CodeMappingChanged = () => { if (_useMapped32XRomFetch) _addresses.Mapping.Changed(); };
        foreach (int page in new[] { 0, 0xa1 }.Concat(Enumerable.Range(0x84, 0x1c)))
        {
            if (!_mapped32XPages.Add(page)) continue;
            CartridgeMemoryBank bank = memory_map[page];
            bool mappedHandlers = bank.MappedReadsUseHandlers; bank.MappedReadsUseHandlers = true;
            var oldCodeWindow = bank.CodeWindow;
            var oldObserver = bank.CodeFetchObserver;
            var r8 = bank.read8; var r16 = bank.read16; var w8 = bank.write8; var w16 = bank.write16;
            uint Read8(uint a) => r8 is null ? bank.Data.Span[(int)((a & 65535) ^ 1)] : r8(a);
            uint Read16(uint a) => r16 is null ? BinaryPrimitives.ReadUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..]) : r16(a);
            void Write8(uint a, uint v) { if (w8 is not null) w8(a, v); else bank.Data.Span[(int)((a & 65535) ^ 1)] = (byte)v; }
            void Write16(uint a, uint v) { if (w16 is not null) w16(a, v); else BinaryPrimitives.WriteUInt16LittleEndian(bank.Data.Span[(int)(a & 65534)..], (ushort)v); }
            bool Handle(uint a) => _mega32X.Handles68k(a) && (a >= 0x100 || _mega32X.Enabled);
            bank.read8 = a => Handle(a) ? _mega32X.Read68k8(a) : Read8(a);
            bank.read16 = a => Handle(a) ? _mega32X.Read68k16(a) : Read16(a);
            bank.write8 = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else Write8(a, v); };
            bank.write16 = (a, v) => { if (Handle(a)) _mega32X.Write68k16(a, (ushort)v); else Write16(a, v); };
            bool CodeWindow(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
            {
                address &= 0x00ffffff;
                memory = default; logicalBase = address & ~1u;
                // Only the transparent suffix of page zero; the BIOS/vector
                // overlay remains on its handler even when the adapter is off.
                if (page == 0 && !mappedHandlers && address >= 0x100 && bank.Data.Length >= 65536)
                { memory = bank.Data[0x100..65536]; logicalBase = 0x100; return true; }
                if ((cart.romsize & 1) != 0 || cart.romsize == 0
                    || !_mega32X.TryGet68kRomAddress(address & ~1u, out uint physical)) return false;
                physical %= cart.romsize;
                int bytes = (int)Math.Min(cart.romsize - physical, 65536 - (logicalBase & 65535));
                memory = cart.rom.AsMemory((int)physical, bytes); return true;
            }
            if (page == 0 && !mappedHandlers || page is >= 0x88 and <= 0x9f)
            {
                Action<uint>? observer = page >= 0x88 ? _ => _mega32X.Synchronize(unchecked((uint)MainCycles)) : null;
                (_32XCodeWindows ??= []).Add((bank, CodeWindow, observer));
                if (_useMapped32XRomFetch) bank.CodeWindow = CodeWindow;
                if (_useMapped32XRomFetch && _synchronizeMapped32XRomFetch) bank.CodeFetchObserver = observer;
            }
            var oldZRead = zbank_memory_map[page].read; var oldZWrite = zbank_memory_map[page].write;
            zbank_memory_map[page].read = a => Handle(a) ? _mega32X.Read68k8(a) : oldZRead?.Invoke(a) ?? Read8(a);
            zbank_memory_map[page].write = (a, v) => { if (Handle(a)) _mega32X.Write68k8(a, (byte)v); else if (oldZWrite is not null) oldZWrite(a, v); else Write8(a, v); };
            _unmap32X.Add(() => { bank.CodeFetchObserver = oldObserver; bank.CodeWindow = oldCodeWindow; bank.MappedReadsUseHandlers = mappedHandlers; bank.read8 = r8; bank.read16 = r16; bank.write8 = w8; bank.write16 = w16; zbank_memory_map[page].read = oldZRead; zbank_memory_map[page].write = oldZWrite; });
        }
    }
    private void Unmap32XBanks()
    {
        foreach (var undo in _unmap32X) undo(); _unmap32X.Clear(); _mapped32XPages.Clear();
        _32XCodeWindows?.Clear();
        if (_mega32X is not null) _mega32X.CodeMappingChanged = null;
    }
    private void Compose32XLine(int line)
    {
        var adapter = _mega32X!; _vdp.ExternalOutputWidth = 0;
        Span<ushort> colors = stackalloc ushort[320];
        if (!adapter.Enabled || !adapter.Video.RenderLine(line, colors)) return;
        int rowIndex = _vdp.OutputLineIndex(line), depth = _vdp.EffectivePixelDepth, stride = depth == 32 ? 4 : depth == 8 ? 1 : 2;
        if (rowIndex < 0 || rowIndex * _machinePitch + _machinePitch > _machineBitmap.Length) return;
        int nativeWidth = _vdp.OutputWidth, outputWidth = config.Video.ntsc == 0 ? 320 + 2 * _vdp.ViewportX : nativeWidth;
        _vdp.ExternalOutputWidth = outputWidth;
        Span<byte> row = _machineBitmap.AsSpan(rowIndex * _machinePitch, _machinePitch);
        var indices = _vdp.CurrentLineIndices;
        if (_gpu32XComposer?.TryCaptureLine(rowIndex, depth, outputWidth, nativeWidth,
            _vdp.ViewportWidth, _vdp.ViewportX, (_vdp.reg[1] & 0x40) != 0,
            (adapter.Video.ReadRegister(0) >> 7) & 1, colors, indices) == true) return;
        // Output is at least as wide as the MD line. Walking backwards preserves every unread source pixel.
        for (int x = outputWidth - 1; x >= 0; x--)
        {
            int source = Math.Clamp(x * nativeWidth / outputWidth, 0, nativeWidth - 1);
            int active = x * (_vdp.ViewportWidth + 2 * _vdp.ViewportX) / outputWidth - _vdp.ViewportX;
            uint pixel = stride == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(row[(source * 4)..]) : stride == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(row[(source * 2)..]) : row[source];
            if ((uint)active < _vdp.ViewportWidth)
            {
                ushort color = colors[active * 320 / _vdp.ViewportWidth];
                bool backdrop = (_vdp.reg[1] & 0x40) == 0 || (indices[active] & 15) == 0;
                if (adapter.Video.OverridesMegaDrive(color, backdrop))
                {
                    uint rgb = Vdp32X.ToXrgb8888(color);
                    pixel = depth switch { 16 => ((rgb >> 19 & 31) << 11) | ((rgb >> 10 & 63) << 5) | (rgb >> 3 & 31),
                        15 => 0x8000 | ((rgb >> 19 & 31) << 10) | ((rgb >> 11 & 31) << 5) | (rgb >> 3 & 31),
                        8 => ((rgb >> 21 & 7) << 5) | ((rgb >> 13 & 7) << 2) | (rgb >> 6 & 3), _ => rgb };
                }
            }
            if (stride == 4) BinaryPrimitives.WriteUInt32LittleEndian(row[(x * 4)..], pixel);
            else if (stride == 2) BinaryPrimitives.WriteUInt16LittleEndian(row[(x * 2)..], (ushort)pixel); else row[x] = (byte)pixel;
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaDrive\Media\Loading\MegaDrive.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaDrive\Media\Loading\MegaDriveII.Media.Load.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine
{
    private byte romtype, rom_region;
    public byte DetectedHardware => romtype;
    public byte Region => region_code;
    public static int FirmwareId(byte hardware, byte region) => hardware | region << 8;

    public bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool completed = false;
        try
        {
            _cancellation.ThrowIfCancellationRequested();
            _mediaPath = filename;
            bool noContent = filename.Length == 0 && cartridgeImage.IsEmpty;
            if (noContent) cart.rom.AsSpan().Fill(0xff);
            int size = noContent ? 0 : TryMountDiscImage(filename, cart.rom);
            if (size < 0) return false;
            if (size != 0) { cart.EnsureRomCapacity(CartridgeState.MaximumRomCapacity); system_hw = SystemHardware.MegaCd; }
            else
            {
                int maximum = DiscLoaded != 0 ? 0x800000 : CartridgeState.MaximumRomCapacity;
                if (!cartridgeImage.IsEmpty)
                {
                    size = Math.Min(maximum, cartridgeImage.Length);
                    cart.EnsureRomCapacity(size);
                    cartridgeImage[..size].CopyTo(cart.rom);
                }
                else if (!noContent)
                {
                    Stream? stream = null;
                    try
                    {
                        stream = _openFile(filename);
                        if (stream is null) return false;
                        if (stream.CanSeek) cart.EnsureRomCapacity((int)Math.Min(maximum, stream.Length));
                        while (size < maximum)
                        {
                            _cancellation.ThrowIfCancellationRequested();
                            if (size == cart.rom.Length) cart.EnsureRomCapacity(Math.Min(maximum, cart.rom.Length * 2));
                            int count = stream.Read(cart.rom.AsSpan(size, Math.Min(maximum - size, cart.rom.Length - size)));
                            if (count == 0) break;
                            size += count;
                        }
                    }
                    finally { stream?.Dispose(); }
                }
                if (size > 0x800000) system_bios &= unchecked((byte)~0x10);
                else if (size > 0x400000) system_bios &= unchecked((byte)~0x60);
                else if (size <= 0 && !noContent) return false;
                string extension = Path.GetExtension(filename).ToUpperInvariant();
                system_hw = noContent ? system_hw : extension switch
                {
                    ".SMS" or ".MV" => SystemHardware.MasterSystemII,
                    ".GG" => SystemHardware.GameGear,
                    ".SG" => SystemHardware.Sg1000,
                    var value when value.Equals(ContentConstants.ScExtension, StringComparison.OrdinalIgnoreCase) => SystemHardware.Sg1000,
                    _ => SystemHardware.MegaDrive
                };
                if (system_hw == SystemHardware.MegaDrive)
                {
                    if (extension == ".MDX")
                    {
                        for (int i = 4; i < size - 1; i++) cart.rom[i - 4] = (byte)(cart.rom[i] ^ 0x40);
                        size -= 5;
                    }
                    if (Matches(0x100, "ESAGM GE ARDVI E") || Matches(0x100, "ESAGG NESESI") ||
                        Matches(0x80100, "ESAGM GE ARDVI E") || Matches(0x80100, "ESAGG NESESI"))
                        SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
                }
                if (!Matches(0x100, "SEGA") && ((size / 512) & 1) != 0 && size % 512 == 0)
                {
                    size -= 512;
                    cart.rom.AsSpan(512, size).CopyTo(cart.rom);
                    if (system_hw == SystemHardware.MegaDrive)
                    {
                        Span<byte> block = stackalloc byte[0x4000];
                        for (int offset = 0; offset < size / 0x4000 * 0x4000; offset += 0x4000)
                        {
                            cart.rom.AsSpan(offset, 0x4000).CopyTo(block);
                            for (int i = 0; i < 0x2000; i++)
                            {
                                cart.rom[offset + i * 2] = block[0x2000 + i];
                                cart.rom[offset + i * 2 + 1] = block[i];
                            }
                        }
                    }
                }
            }
            cart.romsize = checked((uint)size);
            GetRomInformation();
            bool swapCartridgeWords = system_hw == SystemHardware.MegaDrive;
            if (swapCartridgeWords && (Path.GetExtension(filename).Equals(".32x", StringComparison.OrdinalIgnoreCase)
                || rominfo.consoletype.Contains("32X", StringComparison.OrdinalIgnoreCase)))
            {
                if (!config.Enable32X && !config.AllowAutomatic32X) return false;
                config.Enable32X = true;
            }
            if (rominfo.consoletype.Contains("SEGA PICO", StringComparison.Ordinal)) system_hw = SystemHardware.Pico;
            GetRegion(true);
            if (swapCartridgeWords) SwapWords(cart.rom.AsSpan(0, (size + 1) & ~1));
            romtype = system_hw;
            if (system_hw == SystemHardware.MegaCd)
            {
                if (LoadBios(SystemHardware.MegaCd) == 0) return false;
                cd_boot = 0;
            }
            else if (!noContent && system_hw == SystemHardware.MegaDrive && cart.romsize <= 0x800000 && config.add_on != 3)
            {
                if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".chd"));
                if ((rominfo.peripherals & 0x1000) != 0 || rominfo.domestic.Contains("FLUX", StringComparison.Ordinal) ||
                    config.add_on == 1 || (config.add_on | DiscLoaded) == 1)
                {
                    if (LoadBios(SystemHardware.MegaCd) != 0)
                    {
                        if (DiscLoaded == 0) TryMountAddonDisc(Path.ChangeExtension(filename, ".iso"));
                        system_hw = SystemHardware.MegaCd; cd_boot = 0x40;
                    }
                    else
                    {
                        if (config.system == SystemHardware.MegaCd) return false;
                        _cd.Drive.Unload();
                    }
                }
                else if (rominfo.ROMType.Contains("BR", StringComparison.Ordinal))
                {
                    system_hw = SystemHardware.MegaCd; cd_boot = 0;
                    DetectCdHardware(rominfo.domestic);
                    using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
                    cart.rom.AsSpan(0, _cd.BootRom.Length).CopyTo(_cd.BootRom.Span);
                    biosWrite.Complete();
                    system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
                }
            }
            if (config.system == SystemHardware.MegaDrive)
            {
                if ((system_hw & 0x80) == 0 || noContent && config.UsePowerBaseConverter) system_hw = SystemHardware.PowerBaseConverter;
            }
            else if (config.system == SystemHardware.GameGear)
            {
                if (system_hw != SystemHardware.GameGear) system_hw = SystemHardware.GameGearMasterSystem;
            }
            else if (config.system != 0) system_hw = config.system;
            if (!AcceptsHardware(system_hw)) return false;
            if ((config.bios & 1) != 0 && system_hw == SystemHardware.MegaDrive)
            {
                using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(boot_rom, _addresses.Mapping);
                int bytes = _loadFirmware(FirmwareId(SystemHardware.MegaDrive, region_code), boot_rom);
                if (bytes > 0)
                {
                    SwapWords(boot_rom.AsSpan(0, (bytes + 1) & ~1));
                    for (int i = bytes; i < boot_rom.Length; i++) boot_rom[i] = boot_rom[i % bytes];
                    biosWrite.Complete();
                    system_bios |= SystemHardware.MegaDrive;
                }
            }
            config.PortSystems.CopyTo(_input.PortSystems);
            ConfigureRomInputs();
            if (_cdComponent is not null) _cdComponent.PcmChip.Volume = config.pcm_volume;
            if (_cdComponent is not null) _cdComponent.Drive.AudioVolume = config.cdda_volume;
            if (_cdComponent is not null) _cdComponent.Drive.LatencyFactor = config.cd_latency;
            InitializeSystem();
            Reset();
            completed = true;
            return true;
        }
        finally { if (!completed) Dispose(); }
    }

    private int LoadBios(int hardware)
    {
        if (hardware == SystemHardware.MegaCd)
        {
            if ((system_bios & 0x10) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            using var biosWrite = CartridgeRomCode.BeginFirmwareWrite(_cd.BootRom, _addresses.Mapping);
            int size = _loadFirmware(FirmwareId((byte)hardware, region_code), _cd.BootRom);
            if (size > 0)
            {
                DetectCdHardware(Encoding.Latin1.GetString(_cd.BootRom.Span.Slice(0x120, 16)));
                SwapWords(_cd.BootRom.Span[..((size + 1) & ~1)]);
                biosWrite.Complete();
                system_bios = (byte)((system_bios | 0x10) & 0xf0 | region_code >> 4);
            }
            return size;
        }
        if (hardware is SystemHardware.GameGear or SystemHardware.GameGearMasterSystem)
        {
            if ((system_bios & 0x40) != 0) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.GameGear, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios |= 0x40;
            return size;
        }
        if (hardware is SystemHardware.MasterSystem or SystemHardware.MasterSystemII)
        {
            if ((system_bios & 0x20) != 0 && (system_bios & 0x0c) == region_code >> 4) return -1;
            system_bios &= unchecked((byte)~0x60);
            int size = cart.romsize <= 0x400000 ? _loadFirmware(FirmwareId(SystemHardware.MasterSystem, region_code), cart.rom.AsMemory(0x400000, 0x400000)) : 0;
            if (size > 0) system_bios = (byte)((system_bios | 0x20) & 0xf0 | region_code >> 4);
            return size;
        }
        system_bios &= unchecked((byte)~0x70);
        return 0;
    }

    private void DetectCdHardware(string title) => _cd.HardwareType = title.StartsWith("WONDER-MEGA BOOT", StringComparison.Ordinal) ? (byte)1 :
        title.StartsWith("WONDERMEGA2 BOOT", StringComparison.Ordinal) ? (byte)2 : title.StartsWith("CDX BOOT ROM", StringComparison.Ordinal) ? (byte)3 : (byte)0;
    private static void SwapWords(Span<byte> bytes)
    {
        for (int i = 0; i < bytes.Length; i += 2) (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
    }
    private bool Matches(int offset, string text)
    {
        for (int i = 0; i < text.Length; i++) if (cart.rom[offset + i] != (byte)text[i]) return false;
        return true;
    }

    private void GetRomInformation()
    {
        rominfo.consoletype = rominfo.copyright = rominfo.domestic = rominfo.international = rominfo.ROMType = rominfo.product = rominfo.country = "";
        rominfo.checksum = rominfo.realchecksum = rominfo.peripherals = 0;
        rominfo.romstart = rominfo.romend = 0;
        if (cart.romsize == 0) return;
        if ((system_hw & 0x80) != 0)
        {
            rominfo.consoletype = HeaderText(256, 16); rominfo.copyright = HeaderText(272, 16);
            rominfo.domestic = HeaderName(288); rominfo.international = HeaderName(336);
            rominfo.ROMType = HeaderText(384, 2); rominfo.product = HeaderText(386, 12);
            rominfo.checksum = BinaryPrimitives.ReadUInt16BigEndian(cart.rom.AsSpan(398));
            // The Windows source copies these uint32 header fields directly.
            rominfo.romstart = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(416));
            rominfo.romend = BinaryPrimitives.ReadUInt32LittleEndian(cart.rom.AsSpan(420));
            rominfo.country = HeaderText(496, 16);
            for (int i = 0x200; i < cart.romsize; i += 2)
                rominfo.realchecksum = unchecked((ushort)(rominfo.realchecksum + (cart.rom[i] << 8) + cart.rom[i + 1]));
            const string codes = "J6KPBFL40RTVCMG";
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < codes.Length; j++)
                    if (cart.rom[400 + i] == codes[j]) rominfo.peripherals |= (ushort)(1 << j);
        }
        else
        {
            int offset = Matches(0x1ff0, "TMR SEGA") ? 0x1ff0 : Matches(0x3ff0, "TMR SEGA") ? 0x3ff0 : Matches(0x7ff0, "TMR SEGA") ? 0x7ff0 : 0;
            if (offset == 0 || offset >= cart.romsize) return;
            rominfo.checksum = BinaryPrimitives.ReadUInt16LittleEndian(cart.rom.AsSpan(offset + 10));
            rominfo.product = (cart.rom[offset + 14] >> 4).ToString("D2", CultureInfo.InvariantCulture) +
                cart.rom[offset + 13].ToString("x2", CultureInfo.InvariantCulture) + cart.rom[offset + 12].ToString("x2", CultureInfo.InvariantCulture) + "-" + (cart.rom[offset + 14] & 15).ToString(CultureInfo.InvariantCulture);
            int country = cart.rom[offset + 15] >> 4;
            rominfo.country = country switch { 3 => "SMS Japan", 4 => "SMS Export", 5 => "GG Japan", 6 => "GG Export", 7 => "GG International", _ => "Unknown (" + country.ToString(CultureInfo.InvariantCulture) + ")" };
            rominfo.romend = (cart.rom[offset + 15] & 15) switch { 0 => 0x3ffff, 1 => 0x7ffff, 2 => 0xfffff, 10 => 0x1fff, 11 => 0x3fff, 12 => 0x7fff, 13 => 0xbfff, 14 => 0xffff, 15 => 0x1ffff, _ => 0u };
        }
    }
    private string HeaderText(int offset, int length)
    {
        ReadOnlySpan<byte> bytes = cart.rom.AsSpan(offset, length);
        int zero = bytes.IndexOf((byte)0);
        return Encoding.Latin1.GetString(zero >= 0 ? bytes[..zero] : bytes);
    }
    private string HeaderName(int offset)
    {
        Span<byte> bytes = stackalloc byte[48];
        int length = 1; bytes[0] = cart.rom[offset];
        for (int i = 1; i < 48; i++) if (bytes[length - 1] != 32 || cart.rom[offset + i] != 32) bytes[length++] = cart.rom[offset + i];
        int zero = bytes[..length].IndexOf((byte)0);
        return Encoding.Latin1.GetString(bytes[..(zero >= 0 ? zero : length)]);
    }
}


```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\ThirtyTwoX\ThirtyTwoX.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<ThirtyTwoXMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private ThirtyTwoXMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;

internal sealed partial class ThirtyTwoXMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<ThirtyTwoXMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private ThirtyTwoXMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Pico\Pico.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private readonly byte[] _legacyZ80Context = new byte[PicoLegacyCpuConstants.StorageBytes];
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private void DisposeMachineDevices() { }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private PicoMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp, fmPresent: false);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        {
                        
                        Array.Clear(_legacyZ80Context); zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private readonly byte[] _legacyZ80Context = new byte[PicoLegacyCpuConstants.StorageBytes];
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private void DisposeMachineDevices() { }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private PicoMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp, fmPresent: false);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        {
                        
                        Array.Clear(_legacyZ80Context); zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaDrive\MegaDriveII.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaDriveIIMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaDriveIIMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveIIMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaDriveIIMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaDriveIIMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\MegaCdThirtyTwoX.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaCdThirtyTwoXMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaCdThirtyTwoXMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaCdThirtyTwoXMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaCdThirtyTwoXMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaDrive\MegaDrive.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaDriveMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaDriveMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;

internal sealed partial class MegaDriveMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaDriveMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaDriveMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\MegaCdII.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaCdIIMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaCdIIMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdIIMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaCdIIMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaCdIIMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\MegaCd.Board.cs

Code remplacé
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaCdMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaCdMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus,
    ISmsCartridgeBus, IMdCartridgeBus, IScdHost, IMegaSdBus, IYx5200MediaProvider, IDisposable
{

    private Action<int> _executeFrame = null!;



    private MainCpuTiming _eightBitMainTiming;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly CartridgeAddressSpace _addresses = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64], _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly Func<uint, byte> _nativeZ80RamRead;
    private readonly Action<uint, byte> _nativeZ80RamWrite;
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536], zram = new byte[8192], boot_rom = new byte[65536], tmss = new byte[4];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private BlipBuffer? _pcmAudioBuffer, _cdAudioBuffer, _cartridgeAudioBuffer;
    private BlipBuffer _pcmAudio => _pcmAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cdAudio => _cdAudioBuffer ??= new(_sampleRate / 10);
    private BlipBuffer _cartridgeAudio => _cartridgeAudioBuffer ??= new(_sampleRate / 10);
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly Gpu32XFrameComposer? _gpu32XComposer;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;

    private Cpu68000<MegaDriveCpuBus>? _mainCpuComponent;
    private Cpu68000<MegaDriveCpuBus> _mainCpu => _mainCpuComponent ??= Functions.CpuConfigurationFunctions.CreateMain(new(_addresses.Main, _vdp, MachineInterruptAcknowledger), _useDynamicCpuBlocks);
    private MdCartridge? _mdComponent;
    private MdCartridge _md => _mdComponent ??= new(this,cart,rominfo,_backup,_addresses,_input,config.Cartridge);
    private Scd? _cdComponent;
    private Scd _cd
    {
        get
        {
            if (_cdComponent is null)
            {
                _cdComponent = new(this,_addresses,_pcmAudio,_cdAudio,_openFile,_cancellation,config.CdMceRevision ?? throw new InvalidOperationException(),config.CdDataControllerProfile);
                _cdComponent.ConfigureSubCpuExecution(
                    _useDynamicCpuBlocks, _useNative68000Blocks, config.UseMegaCdSubCpuThread);
            }
            return _cdComponent;
        }
    }
    private CdCartridge? _cdCartridgeComponent;
    private CdCartridge _cdCartridge => _cdCartridgeComponent ??= new(this,_md.Initialize,_backup,_addresses) { ConfiguredRamId = config.CdCartridgeId };
    private MegaSd? _megaSdComponent;
    private MegaSd _megaSd => _megaSdComponent ??= new(this,cart,_backup,_addresses);
    private Yx5200? _yx5200Component;
    private Yx5200 _yx5200 => _yx5200Component ??= new(_cartridgeAudio,this,_cancellation, transmitConnected: false);
    private int DiscLoaded => _cdComponent?.Drive.Loaded ?? 0;
    private CpuZ80<MegaCdMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _cdAudioAttached, _cartridgeAudioAttached, _disposed;
    private string _mediaPath = "";
    private uint zbank, mcycles_vdp;
    private byte zstate, pause_b, system_hw, system_bios, region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private short SVP_cycles = 800;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!, z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!, z80_writeport = null!;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);
    private BlipBuffer MachineAudioBuffer => _mainAudio;
    private uint MachineCpuCycles => unchecked((uint)MainCycles);
    private Action<uint>? MachineAudioSynchronizer => _mega32X is null ? null : _mega32X.Synchronize;
    private Func<uint, bool>? MachineInterruptAcknowledger => null;
    private uint AuxiliaryInterruptLevel => 0;
    private uint MapVideoInterruptLevel(uint level) => level;
    private void ConfigureMachineAudio(int sampleRate, double frameRate) { }
    private void ResetMachineDevices() { _mega32X?.Reset(); }
    private void DisposeMachineDevices() { }
    private void FinishMachineAudioFrame(uint cycles) { _mega32X?.EndFrame(cycles); }
    private void RefreshMachineInterrupt()
    {
        uint video = (_vdp.reg[1] & _vdp.vint_pending) != 0 ? 6u : (_vdp.reg[0] & _vdp.hint_pending) != 0 ? 4u : 0u;
        _mainCpu.SetIrq(Math.Max(MapVideoInterruptLevel(video), AuxiliaryInterruptLevel));
    }

    private MegaCdMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer,
        int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile,
        Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation,
        Gpu32XFrameComposer? gpu32XComposer = null, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration; system_hw = hardware; _sampleRate = sampleRate;
        _nativeZ80RamRead = z80_memory_r; _nativeZ80RamWrite = z80_memory_w;
        _machineBitmap = framebuffer; _machinePitch = pitch;
        _gpu32XComposer = gpu32XComposer;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000, _addresses.Mapping);
        if (config.system == 0) config.system = hardware;
        _openFile = openFile; _loadFirmware = loadFirmware; _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(
            this,
            z80_irq_callback,
            _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this) { HasExtensionPort = config.HasExtensionPort };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);

    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        Configure32X();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        if (_cdAudioAttached || system_hw == SystemHardware.MegaCd) EnsureCdAudio();
        if (_cartridgeAudioAttached) EnsureCartridgeAudio();
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        Unmap32XBanks();
        gen_reset(hard ? 1 : 0);
        if (_mega32X is not null) Map32XBanks();
        if (hard)
        {
            _input.ResetIo(); _vdp.Reset(GetVideoResetPreset()); _sound.Reset(); _sound.ResetOutput();
        }
        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _gpu32XComposer?.BeginFrame();
            _executeFrame(skipVideo ? 1 : 0);
            _gpu32XComposer?.FinishFrame();
            AdvanceYx5200Transmit(mcycles_vdp);
            _yx5200UartCycle = _yx5200UartCycle > mcycles_vdp ? _yx5200UartCycle - mcycles_vdp : 0;
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally { if (!completed) Dispose(); }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate; _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
        if (_cdAudioAttached)
        {
            double clock = frameRate != 0 ? 3420 * (vdp_pal != 0 ? 313 : 262) * frameRate : system_clock;
            _cd.PcmChip.Initialize(clock / system_clock * Scd.MasterClock, sampleRate);
            _cd.Drive.Initialize(sampleRate);
        }
        if (_cartridgeAudioAttached) _yx5200.Initialize(sampleRate);
    }

    private void EnsureCdAudio()
    {
        _cdAudioAttached = true;
        if (_sound is not null)
            _sound.AttachCdAudio(_pcmAudio, _cdAudio, samples => _cd.PcmChip.Update((uint)samples), samples => _cd.Drive.UpdateAudio((uint)samples));
    }
    private void EnsureCartridgeAudio()
    {
        _cartridgeAudioAttached = true;
        if (_sound is not null) _sound.AttachCartridgeAudio(_cartridgeAudio, _yx5200.Update);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { try { _yx5200Component?.Dispose(); } finally { DisposeMachineDevices(); } }
        finally
        {
            try { _cdComponent?.Dispose(); }
            finally
            {
                try { _cdCartridgeComponent?.Dispose(); }
                finally
                {
                    try { _mdComponent?.Dispose(); }
                    finally
                    {
                        try { _mega32X?.Dispose(); }
                        finally
                        {
                        _mainCpuComponent?.Halt();
                        try { _mainCpuComponent?.Dispose(); }
                        finally
                        {
                        try { _z80.Dispose(); }
                        finally
                        {
                        _z80.Cycles = uint.MaxValue; zstate = 0;
                        if (_sound is not null) { _sound.AttachCdAudio(null,null,null,null); _sound.AttachCartridgeAudio(null,null); }
                        _vdp.LineRendered = null; _vdp.ExternalOutputWidth = 0; _mega32X = null; _unmap32X.Clear(); _mapped32XPages.Clear(); _32XCodeWindows?.Clear();
                        _addresses.Clear();
                        Array.Clear(_readMap); Array.Clear(_writeMap);
                        z80_readport = z80_readmem = null!; z80_writeport = z80_writemem = null!;
                        _mainAudio.Clear(); _pcmAudioBuffer?.Clear(); _cdAudioBuffer?.Clear(); _cartridgeAudioBuffer?.Clear(); PollInput = null; _executeFrame = null!;
                        }
                        }
                        }
                    }
                }
            }
        }
    }
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\MegaCd\Hardware\Scd.cs

Code remplacé
```csharp
using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;
using Pcm = RetroMediaLab.Chips.Audio.Ricoh.RF5C164.Rf5c164;
using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

using System.Runtime.InteropServices;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal interface IScdHost
{
    int MainCycles { get; set; }
    int MainRefreshDeadline { get; set; }
    uint MainRunDeadline { get; set; }
    uint MainSuspensionMask { get; set; }
    uint MainPollingProgramCounter { get; set; }
    uint MainPollingDeadline { get; set; }
    uint MainPollingFlags { get; set; }
    double MasterClock { get; }
    void RunMain(uint cycles);
    uint ReadMainBus8(uint address);
    uint ReadMainBus16(uint address);
    void WriteMainUnused8(uint address, uint data);
    void WriteMainUnused16(uint address, uint data);
    uint ReadZ80Unused(uint address);
    void WriteZ80Unused(uint address, uint data);
    void InitializeCdCartridge();
    int MdCartridgeContextSize { get; }
    int SaveMdCartridgeContext(Span<byte> state);
    int LoadMdCartridgeContext(ReadOnlySpan<byte> state);
    bool MegaSdEnabled { get; }
    void UpdateMegaSdCdda(uint samples);
    void SynchronizeSubCpu();
    void DetectMainPolling(uint mask);
    void SynchronizeMainPolling(uint mask);
}

internal sealed partial class Scd : ILc8951Bus, ICddBus, IMceBus, IDisposable
{
    public const uint MasterClock = 50_000_000;
    private readonly IScdHost _host;
    private readonly Cpu68000<MegaCdCpuBus> _cpu;
    private readonly Lc8951 _cdc;
    private readonly Mce _mce;
    private readonly Pcm _pcm;
    private readonly CdDrive _cdd;
    private readonly byte[] bootrom = new byte[0x20000], bram = new byte[0x2000];
    private byte[] prg_ram => _mce.ProgramRam;
    private byte[] word_ram_2M => _mce.WordRam2M;
    private byte[] _wordRam1M => _mce.WordRam1M;
    private Memory<byte>[] _wordPages => _mce.WordRam;
    private readonly BytePageMap word_ram;
    private readonly CartridgeMemoryBank[] memory_map, sub_memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private uint cycles_per_line;
    private uint cd_cycles { get => _mce.ElapsedCycles; set => _mce.ElapsedCycles = value; }
    private byte hardware_type, cd_boot;
    private double system_clock => _host.MasterClock;
    private ArrayPointer<int> cdc_cycles => new(_cdc.CycleCounters);
    private Action<uint>? cdc_dma { get => _cdc.ActiveDma; set => _cdc.ActiveDma = value; }
    private Action<uint>? cdc_halted_dma { get => _cdc.HaltedDma; set => _cdc.HaltedDma = value; }
    private uint drive_cycles { get => _cdd.Cycles; set => _cdd.Cycles = value; }
    private ArrayPointer<ushort> drive_fader => new(_cdd.Fader);

    public Lc8951 DataController => _cdc;
    public CdDrive Drive => _cdd;
    public Mce Controller => _mce;
    public Pcm PcmChip => _pcm;
    public Register16[] Registers => _mce.Registers;
    internal CartridgeMemoryBank[] SubMemoryMap => sub_memory_map;
    public Memory<byte> BootRom => bootrom;
    public Memory<byte> ProgramRam => prg_ram;
    public Memory<byte> BackupRam => bram;
    public Memory<byte>[] WordRam => _wordPages;
    public byte[] WordRam2M => word_ram_2M;
    public byte Boot { get => cd_boot; set => cd_boot = value; }
    public byte HardwareType { get => hardware_type; set => hardware_type = value; }
    public byte PendingInterrupts { get => _mce.PendingInterrupts; set => _mce.PendingInterrupts = value; }
    public byte PendingDmna { get => _mce.PendingDmna; set => _mce.PendingDmna = value; }
    public uint Cycles { get => cd_cycles; set => cd_cycles = value; }
    public uint CyclesPerLine => cycles_per_line;
    public int Stopwatch { get => _mce.Stopwatch; set => _mce.Stopwatch = value; }

    public Scd(IScdHost host, CartridgeAddressSpace addressSpace, BlipBuffer pcmOutput, BlipBuffer cdOutput,
        Func<string, Stream?> openFile, CancellationToken cancellation, MceRevision mceRevision,
        Lc8951Profile dataControllerProfile = Lc8951Profile.Lc8951)
    {
        _host = host; memory_map = addressSpace.Main; zbank_memory_map = addressSpace.Z80;
        sub_memory_map = new CartridgeMemoryBank[256];
        for (int i = 0; i < sub_memory_map.Length; i++) sub_memory_map[i] = new();
        _mce = new(this, mceRevision);
        word_ram = new(_wordPages);
        InitializeNativeMemoryDelegates();
        _cpu = Functions.CpuConfigurationFunctions.CreateSecondary(new(sub_memory_map, _host, level => _mce.AcknowledgeInterrupt((int)level), this));
        _pcm = new(pcmOutput, MachineClockRatios.Pcm); _cdc = new(this, dataControllerProfile);
        _cdd = new(this, cdOutput, cancellation);
        _cdcTransfers = [null, DmaPcm, DmaProgramRam, DmaWordRam0, DmaWordRam1, DmaWordRam2M];
    }
    public void Initialize() => scd_init();
    public void Reset(bool hard) { CloseSubCpuWorker(); scd_reset(hard ? 1 : 0); }
    public void Update(uint mainCycles) => scd_update(mainCycles);
    public void EndFrame(uint cycles) => scd_end_frame(cycles);
    public void SwitchWordRam(byte mode) => word_ram_switch(mode);

    private void m68k_run(uint cycles) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(cycles, static (board, requested) => board._host.RunMain(requested)); else _host.RunMain(cycles); }
    private bool UseNative68000Blocks { get; set; }
    private void s68k_run(uint cycles) => RunSubCpu(cycles);
    private void s68k_pulse_wait(uint address, uint write) { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation((address, write), static (board, requested) => board._cpu.PulseWait(requested.address, requested.write != 0)); else _cpu.PulseWait(address, write != 0); }
    private void s68k_pulse_reset() => ResetSubCpu();
    private void s68k_pulse_halt() => HaltSubCpu();
    private void s68k_update_irq(uint mask) => UpdateSubIrq(mask);
    private uint m68k_read_bus_8(uint address) => NeedsHostCpuDispatch ? ReadHostCpu(address, static (board, requested) => board._host.ReadMainBus8(requested)) : _host.ReadMainBus8(address);
    private uint m68k_read_bus_16(uint address) => NeedsHostCpuDispatch ? ReadHostCpu(address, static (board, requested) => board._host.ReadMainBus16(requested)) : _host.ReadMainBus16(address);
    private void m68k_unused_8_w(uint address, uint data) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation((address, data), static (board, requested) => board._host.WriteMainUnused8(requested.address, requested.data)); else _host.WriteMainUnused8(address, data); }
    private void m68k_unused_16_w(uint address, uint data) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation((address, data), static (board, requested) => board._host.WriteMainUnused16(requested.address, requested.data)); else _host.WriteMainUnused16(address, data); }
    private uint zbank_unused_r(uint address) => NeedsHostCpuDispatch ? ReadHostCpu(address, static (board, requested) => board._host.ReadZ80Unused(requested)) : _host.ReadZ80Unused(address);
    private void zbank_unused_w(uint address, uint data) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation((address, data), static (board, requested) => board._host.WriteZ80Unused(requested.address, requested.data)); else _host.WriteZ80Unused(address, data); }
    private void cd_cart_init() { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(() => _host.InitializeCdCartridge()); else _host.InitializeCdCartridge(); }
    private void cdc_reset() => _cdc.Reset();
    private void cdc_dma_init() => _cdc.InitializeDma();
    private void cdc_dma_update(uint cycles) => _cdc.UpdateDma(cycles);
    private void cdd_reset() => _cdd.Reset();
    private void cdd_update() => _cdd.Update();
    private void cdd_process() => _cdd.ProcessCommand();
    private void pcm_reset() => _pcm.Reset();
    private byte pcm_read(uint address, uint cycles) => _pcm.Read(address, cycles);
    private void pcm_write(uint address, byte data, uint cycles) => _pcm.Write(address, data, cycles);
    private void ClearBackupRam() => Array.Clear(bram);
    private void ClearMainPolling() { MainPollingProgramCounter = MainPollingDeadline = MainPollingFlags = 0; }
    private void ClearSubPolling() { SubPollingProgramCounter = SubPollingDeadline = SubPollingFlags = 0; }

    public uint SubStopped { get => SubSuspensionMask; set => SubSuspensionMask = value; }
    public void UpdateSubIrq(uint mask)
    {
        uint level = mask == 0 ? 0u : (uint)(32 - System.Numerics.BitOperations.LeadingZeroCount(mask & 63));
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(level, static (board, requested) => board._cpu.SetIrq(requested));
        else _cpu.SetIrq(level);
    }
    public void DmaPcm(uint length)
    {
        int source = _cdc.DataAddress.Word & 0x3fff;
        int destination = (_mce.Registers[0x0a >> 1].Word << 2) & 0xfff;
        _mce.Registers[0x0a >> 1].Word = unchecked((ushort)(_mce.Registers[0x0a >> 1].Word + (length >> 2)));
        _cdc.DataAddress.Word = unchecked((ushort)(_cdc.DataAddress.Word + length));
        while (length != 0)
        {
            int count = (int)Math.Min(length, (uint)(0x4000 - source));
            _pcm.WriteWaveRam(destination, _cdc.Ram.Span.Slice(source, count));
            destination = (destination + count) & 0xfff;
            source = 0;
            length -= (uint)count;
        }
    }
    public void DmaProgramRam(uint length) => _mce.DmaProgramRam(length);
    public void DmaWordRam0(uint length) => _mce.DmaWordRam0(length);
    public void DmaWordRam1(uint length) => _mce.DmaWordRam1(length);
    public void DmaWordRam2M(uint length) => _mce.DmaWordRam2M(length);
    public Memory<byte> CdcRam => _cdc.Ram;
    public ref Register16 CdcDataAddress => ref _cdc.DataAddress;
    public void ReadCdData(Span<byte> destination, Span<byte> subheader) => _cdd.ReadData(destination, subheader);
    public void UpdateDecoder(uint header) => _cdc.UpdateDecoder(header);
    public bool MegaSdEnabled => _host.MegaSdEnabled;
    public void UpdateMegaSdCdda(uint samples) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(samples, static (board, requested) => board._host.UpdateMegaSdCdda(requested)); else _host.UpdateMegaSdCdda(samples); }
    public void Dispose()
    {
        try { CloseSubCpuWorker(); }
        finally { DisposeCdResources(); }
    }
    private void DisposeCdResources()
    {
        try { _cdd.Dispose(); }
        finally
        {
            _cpu.Halt(); SubRunDeadline = 0;
            try { _cpu.Dispose(); }
            finally
            {
            foreach (CartridgeMemoryBank bank in sub_memory_map)
            { bank.Data = default; bank.read8 = bank.read16 = null; bank.write8 = bank.write16 = null; }
            foreach (CartridgeMemoryBank bank in memory_map)
            {
                if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)bank.Data, out ArraySegment<byte> segment) &&
                    (ReferenceEquals(segment.Array, bootrom) || ReferenceEquals(segment.Array, prg_ram) ||
                    ReferenceEquals(segment.Array, _wordRam1M) || ReferenceEquals(segment.Array, word_ram_2M))) bank.Data = default;
                if ((ReferenceEquals(bank.read8?.Target, this) || ReferenceEquals(bank.read8?.Target, _mce))) bank.read8 = null;
                if ((ReferenceEquals(bank.read16?.Target, this) || ReferenceEquals(bank.read16?.Target, _mce))) bank.read16 = null;
                if ((ReferenceEquals(bank.write8?.Target, this) || ReferenceEquals(bank.write8?.Target, _mce))) bank.write8 = null;
                if ((ReferenceEquals(bank.write16?.Target, this) || ReferenceEquals(bank.write16?.Target, _mce))) bank.write16 = null;
            }
            foreach (CartridgeZ80Bank bank in zbank_memory_map)
            {
                if (ReferenceEquals(bank.read?.Target, this) || ReferenceEquals(bank.read?.Target, _mce)) bank.read = null;
                if (ReferenceEquals(bank.write?.Target, this) || ReferenceEquals(bank.write?.Target, _mce)) bank.write = null;
            }
            }
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;
using Pcm = RetroMediaLab.Chips.Audio.Ricoh.RF5C164.Rf5c164;
using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

using System.Runtime.InteropServices;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal interface IScdHost
{
    int MainCycles { get; set; }
    int MainRefreshDeadline { get; set; }
    uint MainRunDeadline { get; set; }
    uint MainSuspensionMask { get; set; }
    uint MainPollingProgramCounter { get; set; }
    uint MainPollingDeadline { get; set; }
    uint MainPollingFlags { get; set; }
    double MasterClock { get; }
    void RunMain(uint cycles);
    uint ReadMainBus8(uint address);
    uint ReadMainBus16(uint address);
    void WriteMainUnused8(uint address, uint data);
    void WriteMainUnused16(uint address, uint data);
    uint ReadZ80Unused(uint address);
    void WriteZ80Unused(uint address, uint data);
    void InitializeCdCartridge();
    int MdCartridgeContextSize { get; }
    int SaveMdCartridgeContext(Span<byte> state);
    int LoadMdCartridgeContext(ReadOnlySpan<byte> state);
    bool MegaSdEnabled { get; }
    void UpdateMegaSdCdda(uint samples);
    void SynchronizeSubCpu();
    void DetectMainPolling(uint mask);
    void SynchronizeMainPolling(uint mask);
}

internal sealed partial class Scd : ILc8951Bus, ICddBus, IMceBus, IDisposable
{
    public const uint MasterClock = 50_000_000;
    private readonly IScdHost _host;
    private readonly Cpu68000<MegaCdCpuBus> _cpu;
    private readonly Lc8951 _cdc;
    private readonly Mce _mce;
    private readonly Pcm _pcm;
    private readonly CdDrive _cdd;
    private readonly byte[] bootrom = new byte[0x20000], bram = new byte[0x2000];
    private byte[] prg_ram => _mce.ProgramRam;
    private byte[] word_ram_2M => _mce.WordRam2M;
    private byte[] _wordRam1M => _mce.WordRam1M;
    private Memory<byte>[] _wordPages => _mce.WordRam;
    private readonly BytePageMap word_ram;
    private readonly CartridgeMemoryBank[] memory_map, sub_memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private uint cycles_per_line;
    private uint cd_cycles { get => _mce.ElapsedCycles; set => _mce.ElapsedCycles = value; }
    private byte hardware_type, cd_boot;
    private double system_clock => _host.MasterClock;
    private ArrayPointer<int> cdc_cycles => new(_cdc.CycleCounters);
    private Action<uint>? cdc_dma { get => _cdc.ActiveDma; set => _cdc.ActiveDma = value; }
    private Action<uint>? cdc_halted_dma { get => _cdc.HaltedDma; set => _cdc.HaltedDma = value; }
    private uint drive_cycles { get => _cdd.Cycles; set => _cdd.Cycles = value; }
    private ArrayPointer<ushort> drive_fader => new(_cdd.Fader);

    public Lc8951 DataController => _cdc;
    public CdDrive Drive => _cdd;
    public Mce Controller => _mce;
    public Pcm PcmChip => _pcm;
    public Register16[] Registers => _mce.Registers;
    internal CartridgeMemoryBank[] SubMemoryMap => sub_memory_map;
    public Memory<byte> BootRom => bootrom;
    public Memory<byte> ProgramRam => prg_ram;
    public Memory<byte> BackupRam => bram;
    public Memory<byte>[] WordRam => _wordPages;
    public byte[] WordRam2M => word_ram_2M;
    public byte Boot { get => cd_boot; set => cd_boot = value; }
    public byte HardwareType { get => hardware_type; set => hardware_type = value; }
    public byte PendingInterrupts { get => _mce.PendingInterrupts; set => _mce.PendingInterrupts = value; }
    public byte PendingDmna { get => _mce.PendingDmna; set => _mce.PendingDmna = value; }
    public uint Cycles { get => cd_cycles; set => cd_cycles = value; }
    public uint CyclesPerLine => cycles_per_line;
    public int Stopwatch { get => _mce.Stopwatch; set => _mce.Stopwatch = value; }

    public Scd(IScdHost host, CartridgeAddressSpace addressSpace, BlipBuffer pcmOutput, BlipBuffer cdOutput,
        Func<string, Stream?> openFile, CancellationToken cancellation, MceRevision mceRevision,
        Lc8951Profile dataControllerProfile = Lc8951Profile.Lc8951)
    {
        _host = host; memory_map = addressSpace.Main; zbank_memory_map = addressSpace.Z80;
        sub_memory_map = new CartridgeMemoryBank[256];
        for (int i = 0; i < sub_memory_map.Length; i++) sub_memory_map[i] = new(addressSpace.Mapping);
        _mce = new(this, mceRevision);
        word_ram = new(_wordPages);
        InitializeNativeMemoryDelegates();
        _cpu = Functions.CpuConfigurationFunctions.CreateSecondary(new(sub_memory_map, _host, level => _mce.AcknowledgeInterrupt((int)level), this));
        _pcm = new(pcmOutput, MachineClockRatios.Pcm); _cdc = new(this, dataControllerProfile);
        _cdd = new(this, cdOutput, cancellation);
        _cdcTransfers = [null, DmaPcm, DmaProgramRam, DmaWordRam0, DmaWordRam1, DmaWordRam2M];
    }
    public void Initialize() => scd_init();
    public void Reset(bool hard) { CloseSubCpuWorker(); scd_reset(hard ? 1 : 0); }
    public void Update(uint mainCycles) => scd_update(mainCycles);
    public void EndFrame(uint cycles) => scd_end_frame(cycles);
    public void SwitchWordRam(byte mode) => word_ram_switch(mode);

    private void m68k_run(uint cycles) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(cycles, static (board, requested) => board._host.RunMain(requested)); else _host.RunMain(cycles); }
    private bool UseNative68000Blocks { get; set; }
    private void s68k_run(uint cycles) => RunSubCpu(cycles);
    private void s68k_pulse_wait(uint address, uint write) { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation((address, write), static (board, requested) => board._cpu.PulseWait(requested.address, requested.write != 0)); else _cpu.PulseWait(address, write != 0); }
    private void s68k_pulse_reset() => ResetSubCpu();
    private void s68k_pulse_halt() => HaltSubCpu();
    private void s68k_update_irq(uint mask) => UpdateSubIrq(mask);
    private uint m68k_read_bus_8(uint address) => NeedsHostCpuDispatch ? ReadHostCpu(address, static (board, requested) => board._host.ReadMainBus8(requested)) : _host.ReadMainBus8(address);
    private uint m68k_read_bus_16(uint address) => NeedsHostCpuDispatch ? ReadHostCpu(address, static (board, requested) => board._host.ReadMainBus16(requested)) : _host.ReadMainBus16(address);
    private void m68k_unused_8_w(uint address, uint data) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation((address, data), static (board, requested) => board._host.WriteMainUnused8(requested.address, requested.data)); else _host.WriteMainUnused8(address, data); }
    private void m68k_unused_16_w(uint address, uint data) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation((address, data), static (board, requested) => board._host.WriteMainUnused16(requested.address, requested.data)); else _host.WriteMainUnused16(address, data); }
    private uint zbank_unused_r(uint address) => NeedsHostCpuDispatch ? ReadHostCpu(address, static (board, requested) => board._host.ReadZ80Unused(requested)) : _host.ReadZ80Unused(address);
    private void zbank_unused_w(uint address, uint data) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation((address, data), static (board, requested) => board._host.WriteZ80Unused(requested.address, requested.data)); else _host.WriteZ80Unused(address, data); }
    private void cd_cart_init() { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(() => _host.InitializeCdCartridge()); else _host.InitializeCdCartridge(); }
    private void cdc_reset() => _cdc.Reset();
    private void cdc_dma_init() => _cdc.InitializeDma();
    private void cdc_dma_update(uint cycles) => _cdc.UpdateDma(cycles);
    private void cdd_reset() => _cdd.Reset();
    private void cdd_update() => _cdd.Update();
    private void cdd_process() => _cdd.ProcessCommand();
    private void pcm_reset() => _pcm.Reset();
    private byte pcm_read(uint address, uint cycles) => _pcm.Read(address, cycles);
    private void pcm_write(uint address, byte data, uint cycles) => _pcm.Write(address, data, cycles);
    private void ClearBackupRam() => Array.Clear(bram);
    private void ClearMainPolling() { MainPollingProgramCounter = MainPollingDeadline = MainPollingFlags = 0; }
    private void ClearSubPolling() { SubPollingProgramCounter = SubPollingDeadline = SubPollingFlags = 0; }

    public uint SubStopped { get => SubSuspensionMask; set => SubSuspensionMask = value; }
    public void UpdateSubIrq(uint mask)
    {
        uint level = mask == 0 ? 0u : (uint)(32 - System.Numerics.BitOperations.LeadingZeroCount(mask & 63));
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(level, static (board, requested) => board._cpu.SetIrq(requested));
        else _cpu.SetIrq(level);
    }
    public void DmaPcm(uint length)
    {
        int source = _cdc.DataAddress.Word & 0x3fff;
        int destination = (_mce.Registers[0x0a >> 1].Word << 2) & 0xfff;
        _mce.Registers[0x0a >> 1].Word = unchecked((ushort)(_mce.Registers[0x0a >> 1].Word + (length >> 2)));
        _cdc.DataAddress.Word = unchecked((ushort)(_cdc.DataAddress.Word + length));
        while (length != 0)
        {
            int count = (int)Math.Min(length, (uint)(0x4000 - source));
            _pcm.WriteWaveRam(destination, _cdc.Ram.Span.Slice(source, count));
            destination = (destination + count) & 0xfff;
            source = 0;
            length -= (uint)count;
        }
    }
    public void DmaProgramRam(uint length) => _mce.DmaProgramRam(length);
    public void DmaWordRam0(uint length) => _mce.DmaWordRam0(length);
    public void DmaWordRam1(uint length) => _mce.DmaWordRam1(length);
    public void DmaWordRam2M(uint length) => _mce.DmaWordRam2M(length);
    public Memory<byte> CdcRam => _cdc.Ram;
    public ref Register16 CdcDataAddress => ref _cdc.DataAddress;
    public void ReadCdData(Span<byte> destination, Span<byte> subheader) => _cdd.ReadData(destination, subheader);
    public void UpdateDecoder(uint header) => _cdc.UpdateDecoder(header);
    public bool MegaSdEnabled => _host.MegaSdEnabled;
    public void UpdateMegaSdCdda(uint samples) { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(samples, static (board, requested) => board._host.UpdateMegaSdCdda(requested)); else _host.UpdateMegaSdCdda(samples); }
    public void Dispose()
    {
        try { CloseSubCpuWorker(); }
        finally { DisposeCdResources(); }
    }
    private void DisposeCdResources()
    {
        try { _cdd.Dispose(); }
        finally
        {
            _cpu.Halt(); SubRunDeadline = 0;
            try { _cpu.Dispose(); }
            finally
            {
            foreach (CartridgeMemoryBank bank in sub_memory_map)
            { bank.Data = default; bank.read8 = bank.read16 = null; bank.write8 = bank.write16 = null; }
            foreach (CartridgeMemoryBank bank in memory_map)
            {
                if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)bank.Data, out ArraySegment<byte> segment) &&
                    (ReferenceEquals(segment.Array, bootrom) || ReferenceEquals(segment.Array, prg_ram) ||
                    ReferenceEquals(segment.Array, _wordRam1M) || ReferenceEquals(segment.Array, word_ram_2M))) bank.Data = default;
                if ((ReferenceEquals(bank.read8?.Target, this) || ReferenceEquals(bank.read8?.Target, _mce))) bank.read8 = null;
                if ((ReferenceEquals(bank.read16?.Target, this) || ReferenceEquals(bank.read16?.Target, _mce))) bank.read16 = null;
                if ((ReferenceEquals(bank.write8?.Target, this) || ReferenceEquals(bank.write8?.Target, _mce))) bank.write8 = null;
                if ((ReferenceEquals(bank.write16?.Target, this) || ReferenceEquals(bank.write16?.Target, _mce))) bank.write16 = null;
            }
            foreach (CartridgeZ80Bank bank in zbank_memory_map)
            {
                if (ReferenceEquals(bank.read?.Target, this) || ReferenceEquals(bank.read?.Target, _mce)) bank.read = null;
                if (ReferenceEquals(bank.write?.Target, this) || ReferenceEquals(bank.write?.Target, _mce)) bank.write = null;
            }
            }
        }
    }
}

```

## Raccordements cartouche supplementaires

Le compilateur releve deux helpers restes statiques et la banque de sauvegarde des adaptateurs de triche sans compteur fourni. Les helpers deviennent membres de la cartouche et la banque recoit le meme cart.Mapping. Les copies et notifications conservent leur ordre.

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Cartridge\Md.Cartridge.cs

Code remplacé
```csharp
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Controllers.Sega.SVP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal interface IMdCartridgeBus
{
    byte Hardware { get; }
    int DiscLoaded { get; }
    int SampleRate { get; }
    bool CdAudioAllocated { get; }
    Memory<byte> BootRom { get; }
    uint ReadOpenBus8(uint address);
    uint ReadOpenBus16(uint address);
    void WriteUnused8(uint address, uint data);
    void WriteUnused16(uint address, uint data);
    uint ReadUnusedZ80Bank(uint address);
    void WriteUnusedZ80Bank(uint address, uint data);
    void ResetMainCpu();
    void WriteControlIoByte(uint address, uint data);
    int LoadLockOnRom(int kind, Span<byte> destination);
    void EnsureCdAudio();
    void EnsureCartridgeAudio();
    void InitializeYx5200(int sampleRate);
    void ResetYx5200();
    void WriteYx5200(uint data);
    int Yx5200ContextSize { get; }
    int GetYx5200SavedContextSize(ReadOnlySpan<byte> header);
    int SaveYx5200Context(Span<byte> state);
    int LoadYx5200Context(Span<byte> state);
    void ResetMegaSd();
    void WriteMegaSdRomMapper(uint address, uint data);
    void WriteMegaSdEnhancedMapper(uint address, uint data);
    int MegaSdContextSize { get; }
    int SaveMegaSdContext(Span<byte> state);
    int LoadMegaSdContext(Span<byte> state);
}

internal sealed class MdCartridgeConfiguration
{
    public byte lock_on, add_on;
    public byte[] CheatAdapters = [];
    public bool UseSvpDynarec { get; set; }
}

internal sealed partial class MdCartridge : IDisposable
{
    private readonly IMdCartridgeBus _bus;
    private readonly SegaInput _input;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo;
    private readonly BackupRam sram;
    private readonly MdCartridgeConfiguration config;
    private readonly CartridgeMemoryBank[] memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private readonly EepromI2c _i2c;
    private readonly EepromSpi _spi;
    private readonly FlashCfi _flash;
    private readonly GameGenie _gameGenie;
    private readonly ActionReplay _actionReplay;
    private int _activeCheat;
    private CartridgeMemoryBank? _cartridgeBank;
    private readonly MdEntry[] rom_database;
    private readonly Func<uint, uint> m68k_read_bus_8, m68k_read_bus_16, zbank_unused_r;
    private readonly Action<uint, uint> m68k_unused_8_w, m68k_unused_16_w, zbank_unused_w;
    private Svp? _svp;
    private bool svp
    {
        get => _svp is not null;
        set
        {
            if (value) return;
            Svp? previous = _svp;
            _svp = null;
            previous?.Dispose();
        }
    }
    public Svp? Svp => _svp;
    private byte system_hw => _bus.Hardware;
    private int disc_loaded => _bus.DiscLoaded;
    private int sample_rate => _bus.SampleRate;
    private bool has_cd_audio => _bus.CdAudioAllocated;
    private ArrayPointer<byte> boot_rom => new(_bus.BootRom);
    private Span<ushort> digital_inputs => _input.DigitalInputs;
    private sealed record MdEntry(ushort chk_1, ushort chk_2, byte bank_start, byte bank_end, CartridgeHardware cart_hw);

    public MdCartridge(IMdCartridgeBus bus, CartridgeState cartridge, RomInformation information,
        BackupRam backup, CartridgeAddressSpace addresses, SegaInput input, MdCartridgeConfiguration configuration)
    {
        _bus = bus; cart = cartridge; rominfo = information; sram = backup; _input = input; config = configuration;
        memory_map = addresses.Main; zbank_memory_map = addresses.Z80;
        m68k_read_bus_8 = bus.ReadOpenBus8; m68k_read_bus_16 = bus.ReadOpenBus16;
        m68k_unused_8_w = bus.WriteUnused8; m68k_unused_16_w = bus.WriteUnused16;
        zbank_unused_r = bus.ReadUnusedZ80Bank; zbank_unused_w = bus.WriteUnusedZ80Bank;
        _spi = new(backup);
        _flash = new(backup, cartridge, addresses, m68k_unused_16_w);
        _i2c = new(backup, cartridge, addresses, m68k_read_bus_8, m68k_unused_8_w, m68k_unused_16_w, ReadJCart, WriteJCart);
        _gameGenie = new(cartridge, addresses, m68k_unused_8_w, m68k_unused_16_w);
        _actionReplay = new(cartridge, addresses, m68k_unused_16_w);
        _gameGenie.PassThrough = () => ReleaseCheat(1);
        _actionReplay.PassThrough = () => ReleaseCheat(2);
        rom_database = CreateDatabase();
    }

    public void Initialize()
    {
        cart.NativeRomCodeReadOnly = false;
        cart.NotifyRomCodeContentChanged();
        md_cart_init();
        // These configurations can alter backing ROM outside the ordinary
        // mapper copy path. Their native blocks keep the complete byte guards.
        cart.NativeRomCodeReadOnly = cart.romsize != 0 && config.lock_on == 0 && config.CheatAdapters.Length == 0
            && _svp is null && !_flash.UsesWritableRom && (cart.special & 0x38) == 0;
    }
    public void Reset(bool hard)
    {
        cart.NotifyRomCodeContentChanged();
        md_cart_reset(hard ? 1 : 0);
    }
    private static int strstr(string text, string value) => text.Contains(value, StringComparison.Ordinal) ? 1 : 0;
    private static int memcmp(ArrayPointer<byte> data, string text, int length)
    {
        for (int i = 0; i < length; i++)
        {
            int difference = data[i] - (i < text.Length ? (byte)text[i] : 0);
            if (difference != 0) return difference;
        }
        return 0;
    }
    private static void CopyMemory(ArrayPointer<byte> destination, ArrayPointer<byte> source, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(destination.Memory, cart.Mapping);
        source.Bytes(length).CopyTo(destination.Bytes(length));
    }
    private static void FillMemory(ArrayPointer<byte> memory, int value, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(memory.Memory, cart.Mapping);
        memory.Bytes(length).Fill(unchecked((byte)value));
    }
    private void m68k_pulse_reset() => _bus.ResetMainCpu();
    private void ctrl_io_write_byte(uint address, uint data) => _bus.WriteControlIoByte(address, data);
    private void EnsureYxAudio() => _bus.EnsureCartridgeAudio();
    private void EnsureCdAudio() => _bus.EnsureCdAudio();
    private void sram_init() => sram.Initialize(cart, rominfo);
    private uint sram_read_byte(uint address) => sram.ReadByte(address);
    private uint sram_read_word(uint address) => sram.ReadWord(address);
    private void sram_write_byte(uint address, uint data) => sram.WriteByte(address, data);
    private void sram_write_word(uint address, uint data) => sram.WriteWord(address, data);
    private void eeprom_i2c_init() => _i2c.Initialize(rominfo.product, rominfo.checksum);
    private void eeprom_spi_init() => _spi.Initialize();
    private void eeprom_spi_write(byte data) => _spi.Write(data);
    private uint eeprom_spi_read(uint address) => _spi.Read(address);
    private void flash_cfi_init(int type, ArrayPointer<ushort> otp) => _flash.Initialize(type,
        otp.IsNull ? ReadOnlySpan<ushort>.Empty : MemoryMarshal.Cast<byte, ushort>(otp.Cast<byte>().Bytes(128 * 2)));
    private uint flash_cfi_read(uint address) => _flash.Read(address);
    private void flash_cfi_write(uint address, uint data) => _flash.Write(address, data);
    private void yx5200_init(int rate) => _bus.InitializeYx5200(rate);
    private void yx5200_reset() => _bus.ResetYx5200();
    private void yx5200_write(uint data) => _bus.WriteYx5200(data);
    private void megasd_reset() => _bus.ResetMegaSd();
    private void megasd_rom_mapper_w(uint address, uint data) => _bus.WriteMegaSdRomMapper(address, data);
    private void megasd_enhanced_ssf2_mapper_w(uint address, uint data) => _bus.WriteMegaSdEnhancedMapper(address, data);
    public void Dispose()
    {
        try { _gameGenie.Dispose(); }
        finally
        {
            try { _actionReplay.Dispose(); }
            finally
            {
                Svp? previous = _svp;
                _svp = null;
                previous?.Dispose();
            }
        }
    }
    private void areplay_shutdown() => _actionReplay.Dispose();
    private void ggenie_reset(int hard) => _gameGenie.Reset(hard != 0);
    private void areplay_reset(int hard) => _actionReplay.Reset(hard != 0);
    private void ggenie_init()
    {
        int length = _bus.LoadLockOnRom(2, _gameGenie.Firmware.AsSpan(0, 0x8000));
        _gameGenie.Initialize(length > 0 ? _gameGenie.Firmware.AsSpan(0, Math.Min(length, 0x8000)) : []);
    }
    private void areplay_init()
    {
        int length = _bus.LoadLockOnRom(3, _actionReplay.Firmware);
        _actionReplay.Initialize(length > 0 ? _actionReplay.Firmware.AsSpan(0, Math.Min(length, 0x10000)) : []);
    }
    private int load_archive(int kind, ArrayPointer<byte> destination, int maximum, ArrayPointer<byte> extension) => _bus.LoadLockOnRom(kind, destination.Bytes(maximum));

    private static MdEntry CreateEntry(ushort first, ushort second, byte start, byte end, ReadOnlySpan<byte> registers,
        ReadOnlySpan<uint> masks, ReadOnlySpan<uint> addresses, ushort realtec, ushort bankshift,
        Func<uint, uint>? timeRead, Action<uint, uint>? timeWrite, Func<uint, uint>? registerRead, Action<uint, uint>? registerWrite)
    {
        CartridgeHardware hardware = new() { realtec = realtec, bankshift = bankshift, time_r = timeRead, time_w = timeWrite, regs_r = registerRead, regs_w = registerWrite };
        registers.CopyTo(hardware.regs); masks.CopyTo(hardware.mask); addresses.CopyTo(hardware.addr);
        return new(first, second, start, end, hardware);
    }
    private void ClearHardware()
    {
        cart.hw.regs.AsSpan().Clear(); cart.hw.mask.AsSpan().Clear(); cart.hw.addr.AsSpan().Clear();
        cart.hw.realtec = cart.hw.bankshift = 0;
        cart.hw.time_r = cart.hw.regs_r = null; cart.hw.time_w = cart.hw.regs_w = null;
    }
    private void CopyHardware(CartridgeHardware hardware)
    {
        hardware.regs.CopyTo(cart.hw.regs, 0); hardware.mask.CopyTo(cart.hw.mask, 0); hardware.addr.CopyTo(cart.hw.addr, 0);
        cart.hw.realtec = hardware.realtec; cart.hw.bankshift = hardware.bankshift;
        cart.hw.time_r = hardware.time_r; cart.hw.time_w = hardware.time_w; cart.hw.regs_r = hardware.regs_r; cart.hw.regs_w = hardware.regs_w;
    }
    private void svp_init()
    {
        Svp? previous = _svp;
        _svp = null;
        previous?.Dispose();
        var created = new Svp(cart.rom);
        bool adopted = false;
        try
        {
            created.UseDynarec = config.UseSvpDynarec;
            _svp = created;
            adopted = true;
        }
        finally
        {
            if (!adopted) created.Dispose();
        }
        memory_map[0x30].Data = _svp.Dram;
        memory_map[0x30].read8 = memory_map[0x30].read16 = null;
        memory_map[0x30].write8 = null; memory_map[0x30].write16 = _svp.WriteDram;
        zbank_memory_map[0x30].read = null; zbank_memory_map[0x30].write = null;
        memory_map[0x31].Data = _svp.Dram[0x10000..];
        memory_map[0x31].read8 = memory_map[0x31].read16 = null;
        memory_map[0x31].write8 = memory_map[0x31].write16 = null;
        zbank_memory_map[0x31].read = null; zbank_memory_map[0x31].write = null;
        memory_map[0x39].read8 = _svp.ReadCellByte; memory_map[0x39].read16 = _svp.ReadCell1;
        zbank_memory_map[0x39].read = _svp.ReadCellByte;
        memory_map[0x3a].read8 = _svp.ReadCellByte; memory_map[0x3a].read16 = _svp.ReadCell2;
        zbank_memory_map[0x3a].read = _svp.ReadCellByte;
    }
    private void svp_reset() => _svp!.Reset();
}

```

Nouveau code
```csharp
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Controllers.Sega.SVP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal interface IMdCartridgeBus
{
    byte Hardware { get; }
    int DiscLoaded { get; }
    int SampleRate { get; }
    bool CdAudioAllocated { get; }
    Memory<byte> BootRom { get; }
    uint ReadOpenBus8(uint address);
    uint ReadOpenBus16(uint address);
    void WriteUnused8(uint address, uint data);
    void WriteUnused16(uint address, uint data);
    uint ReadUnusedZ80Bank(uint address);
    void WriteUnusedZ80Bank(uint address, uint data);
    void ResetMainCpu();
    void WriteControlIoByte(uint address, uint data);
    int LoadLockOnRom(int kind, Span<byte> destination);
    void EnsureCdAudio();
    void EnsureCartridgeAudio();
    void InitializeYx5200(int sampleRate);
    void ResetYx5200();
    void WriteYx5200(uint data);
    int Yx5200ContextSize { get; }
    int GetYx5200SavedContextSize(ReadOnlySpan<byte> header);
    int SaveYx5200Context(Span<byte> state);
    int LoadYx5200Context(Span<byte> state);
    void ResetMegaSd();
    void WriteMegaSdRomMapper(uint address, uint data);
    void WriteMegaSdEnhancedMapper(uint address, uint data);
    int MegaSdContextSize { get; }
    int SaveMegaSdContext(Span<byte> state);
    int LoadMegaSdContext(Span<byte> state);
}

internal sealed class MdCartridgeConfiguration
{
    public byte lock_on, add_on;
    public byte[] CheatAdapters = [];
    public bool UseSvpDynarec { get; set; }
}

internal sealed partial class MdCartridge : IDisposable
{
    private readonly IMdCartridgeBus _bus;
    private readonly SegaInput _input;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo;
    private readonly BackupRam sram;
    private readonly MdCartridgeConfiguration config;
    private readonly CartridgeMemoryBank[] memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private readonly EepromI2c _i2c;
    private readonly EepromSpi _spi;
    private readonly FlashCfi _flash;
    private readonly GameGenie _gameGenie;
    private readonly ActionReplay _actionReplay;
    private int _activeCheat;
    private CartridgeMemoryBank? _cartridgeBank;
    private readonly MdEntry[] rom_database;
    private readonly Func<uint, uint> m68k_read_bus_8, m68k_read_bus_16, zbank_unused_r;
    private readonly Action<uint, uint> m68k_unused_8_w, m68k_unused_16_w, zbank_unused_w;
    private Svp? _svp;
    private bool svp
    {
        get => _svp is not null;
        set
        {
            if (value) return;
            Svp? previous = _svp;
            _svp = null;
            previous?.Dispose();
        }
    }
    public Svp? Svp => _svp;
    private byte system_hw => _bus.Hardware;
    private int disc_loaded => _bus.DiscLoaded;
    private int sample_rate => _bus.SampleRate;
    private bool has_cd_audio => _bus.CdAudioAllocated;
    private ArrayPointer<byte> boot_rom => new(_bus.BootRom);
    private Span<ushort> digital_inputs => _input.DigitalInputs;
    private sealed record MdEntry(ushort chk_1, ushort chk_2, byte bank_start, byte bank_end, CartridgeHardware cart_hw);

    public MdCartridge(IMdCartridgeBus bus, CartridgeState cartridge, RomInformation information,
        BackupRam backup, CartridgeAddressSpace addresses, SegaInput input, MdCartridgeConfiguration configuration)
    {
        _bus = bus; cart = cartridge; rominfo = information; sram = backup; _input = input; config = configuration;
        memory_map = addresses.Main; zbank_memory_map = addresses.Z80;
        m68k_read_bus_8 = bus.ReadOpenBus8; m68k_read_bus_16 = bus.ReadOpenBus16;
        m68k_unused_8_w = bus.WriteUnused8; m68k_unused_16_w = bus.WriteUnused16;
        zbank_unused_r = bus.ReadUnusedZ80Bank; zbank_unused_w = bus.WriteUnusedZ80Bank;
        _spi = new(backup);
        _flash = new(backup, cartridge, addresses, m68k_unused_16_w);
        _i2c = new(backup, cartridge, addresses, m68k_read_bus_8, m68k_unused_8_w, m68k_unused_16_w, ReadJCart, WriteJCart);
        _gameGenie = new(cartridge, addresses, m68k_unused_8_w, m68k_unused_16_w);
        _actionReplay = new(cartridge, addresses, m68k_unused_16_w);
        _gameGenie.PassThrough = () => ReleaseCheat(1);
        _actionReplay.PassThrough = () => ReleaseCheat(2);
        rom_database = CreateDatabase();
    }

    public void Initialize()
    {
        cart.NativeRomCodeReadOnly = false;
        cart.NotifyRomCodeContentChanged();
        md_cart_init();
        // These configurations can alter backing ROM outside the ordinary
        // mapper copy path. Their native blocks keep the complete byte guards.
        cart.NativeRomCodeReadOnly = cart.romsize != 0 && config.lock_on == 0 && config.CheatAdapters.Length == 0
            && _svp is null && !_flash.UsesWritableRom && (cart.special & 0x38) == 0;
    }
    public void Reset(bool hard)
    {
        cart.NotifyRomCodeContentChanged();
        md_cart_reset(hard ? 1 : 0);
    }
    private static int strstr(string text, string value) => text.Contains(value, StringComparison.Ordinal) ? 1 : 0;
    private static int memcmp(ArrayPointer<byte> data, string text, int length)
    {
        for (int i = 0; i < length; i++)
        {
            int difference = data[i] - (i < text.Length ? (byte)text[i] : 0);
            if (difference != 0) return difference;
        }
        return 0;
    }
    private void CopyMemory(ArrayPointer<byte> destination, ArrayPointer<byte> source, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(destination.Memory, cart.Mapping);
        source.Bytes(length).CopyTo(destination.Bytes(length));
    }
    private void FillMemory(ArrayPointer<byte> memory, int value, int length)
    {
        if (length > 0) CartridgeRomCode.NotifyContentChanged(memory.Memory, cart.Mapping);
        memory.Bytes(length).Fill(unchecked((byte)value));
    }
    private void m68k_pulse_reset() => _bus.ResetMainCpu();
    private void ctrl_io_write_byte(uint address, uint data) => _bus.WriteControlIoByte(address, data);
    private void EnsureYxAudio() => _bus.EnsureCartridgeAudio();
    private void EnsureCdAudio() => _bus.EnsureCdAudio();
    private void sram_init() => sram.Initialize(cart, rominfo);
    private uint sram_read_byte(uint address) => sram.ReadByte(address);
    private uint sram_read_word(uint address) => sram.ReadWord(address);
    private void sram_write_byte(uint address, uint data) => sram.WriteByte(address, data);
    private void sram_write_word(uint address, uint data) => sram.WriteWord(address, data);
    private void eeprom_i2c_init() => _i2c.Initialize(rominfo.product, rominfo.checksum);
    private void eeprom_spi_init() => _spi.Initialize();
    private void eeprom_spi_write(byte data) => _spi.Write(data);
    private uint eeprom_spi_read(uint address) => _spi.Read(address);
    private void flash_cfi_init(int type, ArrayPointer<ushort> otp) => _flash.Initialize(type,
        otp.IsNull ? ReadOnlySpan<ushort>.Empty : MemoryMarshal.Cast<byte, ushort>(otp.Cast<byte>().Bytes(128 * 2)));
    private uint flash_cfi_read(uint address) => _flash.Read(address);
    private void flash_cfi_write(uint address, uint data) => _flash.Write(address, data);
    private void yx5200_init(int rate) => _bus.InitializeYx5200(rate);
    private void yx5200_reset() => _bus.ResetYx5200();
    private void yx5200_write(uint data) => _bus.WriteYx5200(data);
    private void megasd_reset() => _bus.ResetMegaSd();
    private void megasd_rom_mapper_w(uint address, uint data) => _bus.WriteMegaSdRomMapper(address, data);
    private void megasd_enhanced_ssf2_mapper_w(uint address, uint data) => _bus.WriteMegaSdEnhancedMapper(address, data);
    public void Dispose()
    {
        try { _gameGenie.Dispose(); }
        finally
        {
            try { _actionReplay.Dispose(); }
            finally
            {
                Svp? previous = _svp;
                _svp = null;
                previous?.Dispose();
            }
        }
    }
    private void areplay_shutdown() => _actionReplay.Dispose();
    private void ggenie_reset(int hard) => _gameGenie.Reset(hard != 0);
    private void areplay_reset(int hard) => _actionReplay.Reset(hard != 0);
    private void ggenie_init()
    {
        int length = _bus.LoadLockOnRom(2, _gameGenie.Firmware.AsSpan(0, 0x8000));
        _gameGenie.Initialize(length > 0 ? _gameGenie.Firmware.AsSpan(0, Math.Min(length, 0x8000)) : []);
    }
    private void areplay_init()
    {
        int length = _bus.LoadLockOnRom(3, _actionReplay.Firmware);
        _actionReplay.Initialize(length > 0 ? _actionReplay.Firmware.AsSpan(0, Math.Min(length, 0x10000)) : []);
    }
    private int load_archive(int kind, ArrayPointer<byte> destination, int maximum, ArrayPointer<byte> extension) => _bus.LoadLockOnRom(kind, destination.Bytes(maximum));

    private static MdEntry CreateEntry(ushort first, ushort second, byte start, byte end, ReadOnlySpan<byte> registers,
        ReadOnlySpan<uint> masks, ReadOnlySpan<uint> addresses, ushort realtec, ushort bankshift,
        Func<uint, uint>? timeRead, Action<uint, uint>? timeWrite, Func<uint, uint>? registerRead, Action<uint, uint>? registerWrite)
    {
        CartridgeHardware hardware = new() { realtec = realtec, bankshift = bankshift, time_r = timeRead, time_w = timeWrite, regs_r = registerRead, regs_w = registerWrite };
        registers.CopyTo(hardware.regs); masks.CopyTo(hardware.mask); addresses.CopyTo(hardware.addr);
        return new(first, second, start, end, hardware);
    }
    private void ClearHardware()
    {
        cart.hw.regs.AsSpan().Clear(); cart.hw.mask.AsSpan().Clear(); cart.hw.addr.AsSpan().Clear();
        cart.hw.realtec = cart.hw.bankshift = 0;
        cart.hw.time_r = cart.hw.regs_r = null; cart.hw.time_w = cart.hw.regs_w = null;
    }
    private void CopyHardware(CartridgeHardware hardware)
    {
        hardware.regs.CopyTo(cart.hw.regs, 0); hardware.mask.CopyTo(cart.hw.mask, 0); hardware.addr.CopyTo(cart.hw.addr, 0);
        cart.hw.realtec = hardware.realtec; cart.hw.bankshift = hardware.bankshift;
        cart.hw.time_r = hardware.time_r; cart.hw.time_w = hardware.time_w; cart.hw.regs_r = hardware.regs_r; cart.hw.regs_w = hardware.regs_w;
    }
    private void svp_init()
    {
        Svp? previous = _svp;
        _svp = null;
        previous?.Dispose();
        var created = new Svp(cart.rom);
        bool adopted = false;
        try
        {
            created.UseDynarec = config.UseSvpDynarec;
            _svp = created;
            adopted = true;
        }
        finally
        {
            if (!adopted) created.Dispose();
        }
        memory_map[0x30].Data = _svp.Dram;
        memory_map[0x30].read8 = memory_map[0x30].read16 = null;
        memory_map[0x30].write8 = null; memory_map[0x30].write16 = _svp.WriteDram;
        zbank_memory_map[0x30].read = null; zbank_memory_map[0x30].write = null;
        memory_map[0x31].Data = _svp.Dram[0x10000..];
        memory_map[0x31].read8 = memory_map[0x31].read16 = null;
        memory_map[0x31].write8 = memory_map[0x31].write16 = null;
        zbank_memory_map[0x31].read = null; zbank_memory_map[0x31].write = null;
        memory_map[0x39].read8 = _svp.ReadCellByte; memory_map[0x39].read16 = _svp.ReadCell1;
        zbank_memory_map[0x39].read = _svp.ReadCellByte;
        memory_map[0x3a].read8 = _svp.ReadCellByte; memory_map[0x3a].read16 = _svp.ReadCell2;
        zbank_memory_map[0x3a].read = _svp.ReadCellByte;
    }
    private void svp_reset() => _svp!.Reset();
}

```

### src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Cartridge\MdCartridge.Hardware.cs

Code remplacé
```csharp
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal sealed partial class MdCartridge
{
    private void md_cart_init()
    {
        _cartridgeBank = null;
        unchecked
        {
            int i = default;
            uint size = unchecked((uint)(65536));
            while ((cart.romsize > size)) size <<= 1;
            if ((strstr(rominfo.international, "SONIC & KNUCKLES") != 0)) {
            size = unchecked((uint)(4194304));
            }
            if ((cart.romsize < size)) {
            if ((size < unchecked((uint)(10485760)))) {
            FillMemory((new ArrayPointer<byte>(cart.rom) + unchecked((int)(cart.romsize))), 255, unchecked((int)((size - cart.romsize))));
            } else {
            FillMemory((new ArrayPointer<byte>(cart.rom) + unchecked((int)(cart.romsize))), 255, unchecked((int)((unchecked((uint)(10485760)) - cart.romsize))));
            }
            }
            cart.mask = (size - unchecked((uint)(1)));
            cart.special = unchecked((byte)(0));
            for (i = 0; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + unchecked((int)((unchecked((uint)((i << 16))) & cart.mask))));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            for (i = 64; (i < 128); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + (i << 16));
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = zbank_unused_r;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            if ((((strstr(rominfo.product, "00004054-01") != 0) && (cart.romsize == unchecked((uint)(524288)))) && (unchecked((int)(rominfo.checksum)) == 42163))) {
            for (i = 0; (i < 16); i++) {
            memory_map[(int)(i)].@base = (memory_map[(int)((i + 32))].@base = (new ArrayPointer<byte>(cart.rom) + ((i & 3) << 16)));
            }
            for (i = 16; (i < 32); i++) {
            memory_map[(int)(i)].@base = (memory_map[(int)((i + 32))].@base = ((new ArrayPointer<byte>(cart.rom) + 262144) + ((i & 3) << 16)));
            }
            }
            sram_init();
            eeprom_i2c_init();
            if (((sram.on != 0) && (!(sram.type != 0)))) {
            if ((sram.start >= cart.romsize)) {
            if ((strstr(rominfo.international, "SONIC THE HEDGEHOG 3") == 0)) {
            memory_map[(int)((sram.start >> 16))].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)((sram.start >> 16))].read8 = sram_read_byte;
            memory_map[(int)((sram.start >> 16))].read16 = sram_read_word;
            memory_map[(int)((sram.start >> 16))].write8 = sram_write_byte;
            memory_map[(int)((sram.start >> 16))].write16 = sram_write_word;
            zbank_memory_map[(int)((sram.start >> 16))].read = sram_read_byte;
            zbank_memory_map[(int)((sram.start >> 16))].write = sram_write_byte;
            }
            if ((strstr(rominfo.product, "T-119186") != 0)) {
            for (i = 33; (i < 64); i++) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = sram_read_byte;
            memory_map[(int)(i)].read16 = sram_read_word;
            memory_map[(int)(i)].write8 = sram_write_byte;
            memory_map[(int)(i)].write16 = sram_write_word;
            zbank_memory_map[(int)(i)].read = sram_read_byte;
            zbank_memory_map[(int)(i)].write = sram_write_byte;
            }
            }
            } else if (((strstr(rominfo.product, "T-172026") != 0) || (strstr(rominfo.product, "T-172116") != 0))) {
            for (i = 32; (i < 48); i++) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = sram_read_byte;
            memory_map[(int)(i)].read16 = sram_read_word;
            memory_map[(int)(i)].write8 = sram_write_byte;
            memory_map[(int)(i)].write16 = sram_write_word;
            zbank_memory_map[(int)(i)].read = sram_read_byte;
            zbank_memory_map[(int)(i)].write = sram_write_byte;
            }
            if ((unchecked((int)(cart.rom[(int)((2097152 ^ 1))])) != 255)) {
            for (i = 48; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + ((i - 16) << 16));
            }
            }
            }
            }
            svp = (0 != 0);
            if (((unchecked((int)(cart.rom[(int)((456 ^ 1))])) == (int)'S') && (unchecked((int)(cart.rom[(int)((457 ^ 1))])) == (int)'V'))) {
            svp_init();
            }
            ClearHardware();
            if (memory_map[(int)(32)].@base.Same(sram.sram)) {
            cart.hw.regs[(int)(0)] = unchecked((byte)(((unchecked((uint)(2097152)) & cart.mask) >> 16)));
            }
            for (i = 0; (i < 71); i++) {
            if (((unchecked((int)(rominfo.checksum)) == unchecked((int)(rom_database[(int)(i)].chk_1))) && (unchecked((int)(rominfo.realchecksum)) == unchecked((int)(rom_database[(int)(i)].chk_2))))) {
            int j = unchecked((int)(rom_database[(int)(i)].bank_start));
            CopyHardware(rom_database[(int)(i)].cart_hw);
            while ((j <= unchecked((int)(rom_database[(int)(i)].bank_end)))) {
            if ((cart.hw.regs_r != null)) {
            memory_map[(int)(j)].read8 = cart.hw.regs_r;
            memory_map[(int)(j)].read16 = cart.hw.regs_r;
            zbank_memory_map[(int)(j)].read = cart.hw.regs_r;
            }
            if ((cart.hw.regs_w != null)) {
            memory_map[(int)(j)].write8 = cart.hw.regs_w;
            memory_map[(int)(j)].write16 = cart.hw.regs_w;
            zbank_memory_map[(int)(j)].write = cart.hw.regs_w;
            }
            j++;
            }
            break;
            }
            }
            if ((cart.hw.realtec != 0)) {
            for (i = 0; (i < 8); i++) {
            CopyMemory(((new ArrayPointer<byte>(cart.rom) + 4194304) + (i * 8192)), (new ArrayPointer<byte>(cart.rom) + 516096), 8192);
            }
            memory_map[(int)(0)].read16 = mapper_realtec_r;
            } else if (((((strstr(rominfo.international, "DEMONS OF ASTEBORG") != 0) || (strstr(rominfo.international, "ASTEBROS") != 0)) || (strstr(rominfo.domestic, "DAEMON CLAW") != 0)) || (strstr(rominfo.domestic, "Real Bout Fatal Fury Genesis Lite") != 0))) {
            cart.hw.time_w = default_time_w;
            } else if ((strstr(rominfo.consoletype, "SEGA SSF") != 0)) {
            cart.hw.time_w = mapper_512k_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            } else if (((strstr(rominfo.consoletype, "SEGA SSF2") != 0) && (cart.romsize <= unchecked((uint)(8388608))))) {
            cart.special |= unchecked((byte)(16));
            cart.hw.time_w = megasd_enhanced_ssf2_mapper_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            } else if (((strstr(rominfo.consoletype, "SEGA MEGASD") != 0) && (cart.romsize <= unchecked((uint)(4194304))))) {
            cart.special |= unchecked((byte)(16));
            cart.hw.time_w = megasd_rom_mapper_w;
            } else if ((strstr(rominfo.domestic, "SUPER STREET FIGHTER2") != 0)) {
            cart.hw.time_w = mapper_ssf2_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            } else if ((strstr(rominfo.product, "T-5740") != 0)) {
            cart.hw.bankshift = unchecked((ushort)(1));
            memory_map[(int)(1)].read8 = mapper_t5740_r;
            zbank_memory_map[(int)(1)].read = mapper_t5740_r;
            cart.hw.time_w = mapper_t5740_w;
            cart.hw.time_r = eeprom_spi_read;
            eeprom_spi_init();
            } else if (((strstr(rominfo.ROMType, "SF") != 0) && (strstr(rominfo.product, "001") != 0))) {
            memory_map[(int)(0)].write8 = mapper_sf001_w;
            memory_map[(int)(0)].write16 = mapper_sf001_w;
            zbank_memory_map[(int)(0)].write = mapper_sf001_w;
            cart.hw.time_w = m68k_unused_8_w;
            for (i = 60; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + (i << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = m68k_unused_8_w;
            }
            } else if (((strstr(rominfo.ROMType, "SF") != 0) && (strstr(rominfo.product, "002") != 0))) {
            memory_map[(int)(0)].write8 = mapper_sf002_w;
            memory_map[(int)(0)].write16 = mapper_sf002_w;
            zbank_memory_map[(int)(0)].write = mapper_sf002_w;
            cart.hw.time_w = m68k_unused_8_w;
            } else if (((strstr(rominfo.ROMType, "SF") != 0) && (strstr(rominfo.product, "004") != 0))) {
            memory_map[(int)(0)].write8 = mapper_sf004_w;
            memory_map[(int)(0)].write16 = mapper_sf004_w;
            zbank_memory_map[(int)(0)].write = mapper_sf004_w;
            cart.hw.time_r = mapper_sf004_r;
            cart.hw.time_w = m68k_unused_8_w;
            for (i = 0; (i < 32); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + ((i & 3) << 16));
            }
            for (i = 32; (i < 48); i++) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = m68k_read_bus_8;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            for (i = 48; (i < 64); i++) {
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = m68k_read_bus_8;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if (((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-42") != 0))) {
            flash_cfi_init(0, default(ArrayPointer<ushort>));
            memory_map[(int)(0)].read8 = mapper_flash_r8;
            memory_map[(int)(0)].read16 = mapper_flash_r16;
            memory_map[(int)(0)].write8 = mapper_flash_w8;
            memory_map[(int)(0)].write16 = mapper_flash_w16;
            zbank_memory_map[(int)(0)].read = mapper_flash_r8;
            zbank_memory_map[(int)(0)].write = mapper_flash_w8;
            } else if ((((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-00") != 0)) && (((unchecked((int)(rominfo.checksum)) == 52725) && (unchecked((int)(rominfo.realchecksum)) == 24634)) || ((unchecked((int)(rominfo.checksum)) == 27605) && (unchecked((int)(rominfo.realchecksum)) == 8170))))) {
            flash_cfi_init(1, default(ArrayPointer<ushort>));
            memory_map[(int)(63)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(0)].read8 = (memory_map[(int)(63)].read8 = mapper_flash_r8);
            memory_map[(int)(0)].read16 = (memory_map[(int)(63)].read16 = mapper_flash_r16);
            memory_map[(int)(0)].write8 = (memory_map[(int)(63)].write8 = mapper_flash_w8);
            memory_map[(int)(0)].write16 = (memory_map[(int)(63)].write16 = mapper_flash_w16);
            zbank_memory_map[(int)(0)].read = (zbank_memory_map[(int)(63)].read = mapper_flash_r8);
            zbank_memory_map[(int)(0)].write = (zbank_memory_map[(int)(63)].write = mapper_flash_w8);
            } else if ((((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-00") != 0)) && ((unchecked((int)(rominfo.checksum)) == 17857) && (unchecked((int)(rominfo.realchecksum)) == 50707)))) {
            cart.hw.time_w = mapper_kaiserwave_w;
            cart.special |= unchecked((byte)(32));
            EnsureYxAudio();
            yx5200_init(sample_rate);
            flash_cfi_init(1, default(ArrayPointer<ushort>));
            memory_map[(int)(63)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(0)].read8 = (memory_map[(int)(63)].read8 = mapper_flash_r8);
            memory_map[(int)(0)].read16 = (memory_map[(int)(63)].read16 = mapper_flash_r16);
            memory_map[(int)(0)].write8 = (memory_map[(int)(63)].write8 = mapper_flash_w8);
            memory_map[(int)(0)].write16 = (memory_map[(int)(63)].write16 = mapper_flash_w16);
            zbank_memory_map[(int)(0)].read = (zbank_memory_map[(int)(63)].read = mapper_flash_r8);
            zbank_memory_map[(int)(0)].write = (zbank_memory_map[(int)(63)].write = mapper_flash_w8);
            for (i = 64; (i < 128); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if ((((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-00") != 0)) && ((unchecked((int)(rominfo.checksum)) == 8836) && (unchecked((int)(rominfo.realchecksum)) == 36303)))) {
            cart.hw.time_w = mapper_kaiserwave_w;
            cart.special |= unchecked((byte)(32));
            EnsureYxAudio();
            yx5200_init(sample_rate);
            for (i = 64; (i < 128); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if ((strstr(rominfo.international, "COLOCODX") != 0)) {
            flash_cfi_init(1, new ArrayPointer<ushort>(FlashOtp));
            memory_map[(int)(126)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(0)].read8 = (memory_map[(int)(127)].read8 = (memory_map[(int)(126)].read8 = mapper_flash_r8));
            memory_map[(int)(0)].read16 = (memory_map[(int)(127)].read16 = (memory_map[(int)(126)].read16 = mapper_flash_r16));
            memory_map[(int)(0)].write8 = (memory_map[(int)(127)].write8 = (memory_map[(int)(126)].write8 = mapper_flash_w8));
            memory_map[(int)(0)].write16 = (memory_map[(int)(127)].write16 = (memory_map[(int)(126)].write16 = mapper_flash_w16));
            zbank_memory_map[(int)(0)].read = (zbank_memory_map[(int)(127)].read = (zbank_memory_map[(int)(126)].read = mapper_flash_r8));
            zbank_memory_map[(int)(0)].write = (zbank_memory_map[(int)(127)].write = (zbank_memory_map[(int)(126)].write = mapper_flash_w8));
            for (i = 64; (i < 126); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if ((unchecked((int)(sram.type)) >= 4)) {
            int i__1 = default;
            int sram_start = unchecked((int)((sram.start >> 16)));
            int sram_end = unchecked((int)((sram.end >> 16)));
            flash_cfi_init((unchecked((int)(sram.type)) - 4), default(ArrayPointer<ushort>));
            for (i__1 = 0; (i__1 < 128); i__1++) {
            if (((i__1 == 0) || ((i__1 >= sram_start) && (i__1 <= sram_end)))) {
            memory_map[(int)(i__1)].@base = ((i__1 != sram_start) ? (new ArrayPointer<byte>(cart.rom) + (i__1 << 16)) : new ArrayPointer<byte>(sram.sram));
            memory_map[(int)(i__1)].read8 = mapper_flash_r8;
            memory_map[(int)(i__1)].read16 = mapper_flash_r16;
            memory_map[(int)(i__1)].write8 = mapper_flash_w8;
            memory_map[(int)(i__1)].write16 = mapper_flash_w16;
            zbank_memory_map[(int)(i__1)].read = mapper_flash_r8;
            zbank_memory_map[(int)(i__1)].write = mapper_flash_w8;
            } else {
            memory_map[(int)(i__1)].@base = (new ArrayPointer<byte>(cart.rom) + (i__1 << 16));
            memory_map[(int)(i__1)].read8 = null;
            memory_map[(int)(i__1)].read16 = null;
            memory_map[(int)(i__1)].write8 = m68k_unused_8_w;
            memory_map[(int)(i__1)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i__1)].read = null;
            zbank_memory_map[(int)(i__1)].write = zbank_unused_w;
            }
            }
            } else if (((((((cart.romsize == unchecked((uint)(4194304))) && (unchecked((int)(cart.rom[(int)((2097488 ^ 1))])) == (int)'C')) && (unchecked((int)(cart.rom[(int)((2097489 ^ 1))])) == (int)'A')) && (unchecked((int)(cart.rom[(int)((2097490 ^ 1))])) == (int)'N')) && (unchecked((int)(cart.rom[(int)((2097491 ^ 1))])) == (int)'O')) && (unchecked((int)(cart.rom[(int)((2097492 ^ 1))])) == (int)'N'))) {
            cart.hw.time_w = mapper_wd1601_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            sram.on = unchecked((byte)(1));
            sram.start = unchecked((uint)(2097152));
            sram.end = unchecked((uint)(2105343));
            } else if ((((unchecked((int)((new ArrayPointer<byte>(cart.rom) + 8).Cast<ushort>()[0])) == 24576) && (unchecked((int)((new ArrayPointer<byte>(cart.rom) + 10).Cast<ushort>()[0])) == 502)) && (unchecked((int)(rominfo.realchecksum)) == 63636))) {
            for (i = 8; (i < 16); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + ((i & 7) << 16));
            }
            for (i = 16; (i < 64); i++) {
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = m68k_read_bus_8;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            for (i = 96; (i < 112); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + 983040);
            memory_map[(int)(i)].read8 = (((i & 7) < 4) ? null : mapper_smw_64_r);
            memory_map[(int)(i)].read16 = (((i & 7) < 4) ? null : mapper_smw_64_r);
            memory_map[(int)(i)].write8 = mapper_smw_64_w;
            memory_map[(int)(i)].write16 = mapper_smw_64_w;
            zbank_memory_map[(int)(i)].read = (((i & 7) < 4) ? null : mapper_smw_64_r);
            zbank_memory_map[(int)(i)].write = mapper_smw_64_w;
            }
            } else if ((((unchecked((int)((new ArrayPointer<byte>(cart.rom) + 4).Cast<ushort>()[0])) == 0) && (unchecked((int)((new ArrayPointer<byte>(cart.rom) + 6).Cast<ushort>()[0])) == 260)) && (unchecked((int)(rominfo.checksum)) == 12796))) {
            memory_map[(int)(161)].write8 = mapper_sr16v1_w;
            } else if ((cart.romsize > unchecked((uint)(4194304)))) {
            for (i = 64; (i < 160); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + (i << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            zbank_memory_map[(int)(i)].read = null;
            }
            }
            if ((!(cart.hw.time_w != null))) {
            cart.hw.time_w = default_time_w;
            }
            _gameGenie.Dispose();
            areplay_shutdown();
            switch (config.lock_on) {
            case 1:
            {
            ggenie_init();
            break;
            }
            case 2:
            {
            areplay_init();
            break;
            }
            case 3:
            {
            if ((cart.romsize > unchecked((uint)(4194304)))) break;
            if ((load_archive(0, (new ArrayPointer<byte>(cart.rom) + 4194304), 2097152, default(ArrayPointer<byte>)) == 2097152)) {
            if ((!(memcmp(((new ArrayPointer<byte>(cart.rom) + 4194304) + 288), "SONIC & KNUCKLES", 16) != 0))) {
            if ((load_archive(1, (new ArrayPointer<byte>(cart.rom) + 6291456), 262144, default(ArrayPointer<byte>)) == 262144)) {
            for (i = 0; (i < 32); i++) {
            memory_map[(int)(i)].@base = ((new ArrayPointer<byte>(cart.rom) + 4194304) + (i << 16));
            }
            for (i = 0; (i < 2097152); i += 2) {
            byte temp = cart.rom[(int)((i + 4194304))];
            cart.rom[(int)((i + 4194304))] = cart.rom[(int)(((i + 4194304) + 1))];
            cart.rom[(int)(((i + 4194304) + 1))] = temp;
            }
            for (i = 0; (i < 262144); i += 2) {
            byte temp = cart.rom[(int)((i + 6291456))];
            cart.rom[(int)((i + 6291456))] = cart.rom[(int)(((i + 6291456) + 1))];
            cart.rom[(int)(((i + 6291456) + 1))] = temp;
            }
            cart.special |= unchecked((byte)(8));
            }
            }
            }
            break;
            }
            default:
            {
            break;
            }
            }
            if (config.CheatAdapters.Contains((byte)1)) ggenie_init();
            if (config.CheatAdapters.Contains((byte)2)) areplay_init();
            if ((((cart.romsize <= unchecked((uint)(8388608))) && (unchecked((int)(system_hw)) == 128)) && ((unchecked((int)(config.add_on)) == 2) || ((unchecked((int)(config.add_on)) | disc_loaded) == 2)))) {
            cart.special |= unchecked((byte)(16));
            }
            if ((((unchecked((int)(cart.special)) & 16) != 0) && (!has_cd_audio))) {
            EnsureCdAudio();
            }
        }
    }
    private static void CopyBank(CartridgeMemoryBank target, CartridgeMemoryBank source)
    {
        target.Data = source.Data;
        target.read8 = source.read8;
        target.read16 = source.read16;
        target.write8 = source.write8;
        target.write16 = source.write16;
        target.CodeFetchObserver = source.CodeFetchObserver;
        target.CodeWindow = source.CodeWindow;
        target.MappedReadsUseHandlers = source.MappedReadsUseHandlers;
    }

    private void ResetCheatAdapters(bool hard)
    {
        if (config.CheatAdapters.Length == 0) return;
        _cartridgeBank ??= new();
        CopyBank(_cartridgeBank, memory_map[0]);
        for (int i = config.CheatAdapters.Length - 1; i >= 0; i--)
            if (config.CheatAdapters[i] == 1) _gameGenie.Switch(false);
            else _actionReplay.Status = ActionReplay.Off;
        ggenie_reset(hard ? 1 : 0);
        areplay_reset(hard ? 1 : 0);
        _activeCheat = -1;
        AdvanceCheat();
    }

    private bool ReleaseCheat(byte adapter)
    {
        if (_cartridgeBank is null) return false;
        if (_activeCheat < config.CheatAdapters.Length && config.CheatAdapters[_activeCheat] == adapter)
            AdvanceCheat();
        return true;
    }

    private bool AdvanceCheat()
    {
        if (_cartridgeBank is null) return false;
        CopyBank(memory_map[0], _cartridgeBank);
        while (++_activeCheat < config.CheatAdapters.Length)
        {
            if (config.CheatAdapters[_activeCheat] == 1 && _gameGenie.Enabled)
            {
                ClearCheatCodeWindow();
                ggenie_reset(0);
                return true;
            }
            if (config.CheatAdapters[_activeCheat] == 2 && _actionReplay.Enabled)
            {
                ClearCheatCodeWindow();
                _actionReplay.MapFirmware();
                return true;
            }
        }
        return true;
    }
    private void ClearCheatCodeWindow()
    {
        memory_map[0].CodeWindow = null;
        memory_map[0].CodeFetchObserver = null;
        memory_map[0].MappedReadsUseHandlers = false;
    }

    private void md_cart_reset(int hard_reset)
    {
        unchecked
        {
            if (_cartridgeBank is not null)
                CopyBank(memory_map[0], _cartridgeBank);
            int i = default;
            if ((cart.hw.realtec != 0)) {
            for (i = 0; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + 4194304);
            }
            cart.hw.regs[(int)(0)] = unchecked((byte)(0));
            cart.hw.regs[(int)(1)] = unchecked((byte)(0));
            cart.hw.regs[(int)(2)] = unchecked((byte)(0));
            } else if ((cart.hw.bankshift != 0)) {
            for (i = 0; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + unchecked((int)((unchecked((uint)((i << 16))) & cart.mask))));
            }
            }
            if (((unchecked((int)(cart.special)) & 16) != 0)) {
            megasd_reset();
            }
            if (((unchecked((int)(cart.special)) & 32) != 0)) {
            yx5200_reset();
            }
            if (svp) {
            svp_reset();
            }
            switch (config.lock_on) {
            case 1:
            {
            ggenie_reset(hard_reset);
            break;
            }
            case 2:
            {
            areplay_reset(hard_reset);
            break;
            }
            case 3:
            {
            if (((unchecked((int)(cart.special)) & 8) != 0)) {
            for (i = 48; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + unchecked((int)((unchecked((uint)((i << 16))) & cart.mask))));
            }
            }
            break;
            }
            default:
            {
            break;
            }
            }
            ResetCheatAdapters(hard_reset != 0);
        }
    }
    private int md_cart_context_save(ArrayPointer<byte> state)
    {
        unchecked
        {
            int i = default;
            int bufferptr = 0;
            ArrayPointer<byte> @base = default;
            for (i = 0; (i < 64); i++) {
            @base = memory_map[(int)(i)].@base;
            if (@base.Same(sram.sram)) {
            state[(int)((bufferptr++))] = unchecked((byte)(255));
            } else if (@base.Same(boot_rom)) {
            state[(int)((bufferptr++))] = unchecked((byte)(254));
            } else {
            state[(int)((bufferptr++))] = unchecked((byte)((((@base - new ArrayPointer<byte>(cart.rom)) >> 16) & 255)));
            }
            }
            bufferptr += SaveChunk((state + bufferptr), new ArrayPointer<byte>(cart.hw.regs), 4);
            if (svp) {
            bufferptr += SaveSvp((state + bufferptr));
            }
            if (((unchecked((int)(cart.special)) & 16) != 0)) {
            bufferptr += megasd_context_save((state + (int)(bufferptr)));
            }
            if ((memory_map[(int)(0)].read8 == mapper_flash_r8)) {
            bufferptr += flash_cfi_context_save((state + (int)(bufferptr)));
            }
            if (((unchecked((int)(cart.special)) & 32) != 0)) {
            bufferptr += yx5200_context_save((state + (int)(bufferptr)));
            }
            return bufferptr;
        }
    }
    private int md_cart_context_load(ArrayPointer<byte> state)
    {
        unchecked
        {
            int i = default;
            int bufferptr = 0;
            byte offset = default;
            for (i = 0; (i < 64); i++) {
            offset = state[(int)((bufferptr++))];
            if ((unchecked((int)(offset)) == 255)) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = sram_read_byte;
            memory_map[(int)(i)].read16 = sram_read_word;
            memory_map[(int)(i)].write8 = sram_write_byte;
            memory_map[(int)(i)].write16 = sram_write_word;
            zbank_memory_map[(int)(i)].read = sram_read_byte;
            zbank_memory_map[(int)(i)].write = sram_write_byte;
            } else {
            if (memory_map[(int)(i)].@base.Same(sram.sram)) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            memory_map[(int)(i)].@base = ((unchecked((int)(offset)) == 254) ? boot_rom : (new ArrayPointer<byte>(cart.rom) + (unchecked((int)(offset)) << 16)));
            }
            }
            bufferptr += LoadChunk((state + bufferptr), new ArrayPointer<byte>(cart.hw.regs), 4);
            if (svp) {
            bufferptr += LoadSvp((state + bufferptr));
            }
            if (((unchecked((int)(cart.special)) & 16) != 0)) {
            bufferptr += megasd_context_load((state + (int)(bufferptr)));
            }
            if ((memory_map[(int)(0)].read8 == mapper_flash_r8)) {
            bufferptr += flash_cfi_context_load((state + (int)(bufferptr)));
            }
            if (((unchecked((int)(cart.special)) & 32) != 0)) {
            bufferptr += yx5200_context_load((state + (int)(bufferptr)));
            }
            return bufferptr;
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal sealed partial class MdCartridge
{
    private void md_cart_init()
    {
        _cartridgeBank = null;
        unchecked
        {
            int i = default;
            uint size = unchecked((uint)(65536));
            while ((cart.romsize > size)) size <<= 1;
            if ((strstr(rominfo.international, "SONIC & KNUCKLES") != 0)) {
            size = unchecked((uint)(4194304));
            }
            if ((cart.romsize < size)) {
            if ((size < unchecked((uint)(10485760)))) {
            FillMemory((new ArrayPointer<byte>(cart.rom) + unchecked((int)(cart.romsize))), 255, unchecked((int)((size - cart.romsize))));
            } else {
            FillMemory((new ArrayPointer<byte>(cart.rom) + unchecked((int)(cart.romsize))), 255, unchecked((int)((unchecked((uint)(10485760)) - cart.romsize))));
            }
            }
            cart.mask = (size - unchecked((uint)(1)));
            cart.special = unchecked((byte)(0));
            for (i = 0; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + unchecked((int)((unchecked((uint)((i << 16))) & cart.mask))));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            for (i = 64; (i < 128); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + (i << 16));
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = zbank_unused_r;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            if ((((strstr(rominfo.product, "00004054-01") != 0) && (cart.romsize == unchecked((uint)(524288)))) && (unchecked((int)(rominfo.checksum)) == 42163))) {
            for (i = 0; (i < 16); i++) {
            memory_map[(int)(i)].@base = (memory_map[(int)((i + 32))].@base = (new ArrayPointer<byte>(cart.rom) + ((i & 3) << 16)));
            }
            for (i = 16; (i < 32); i++) {
            memory_map[(int)(i)].@base = (memory_map[(int)((i + 32))].@base = ((new ArrayPointer<byte>(cart.rom) + 262144) + ((i & 3) << 16)));
            }
            }
            sram_init();
            eeprom_i2c_init();
            if (((sram.on != 0) && (!(sram.type != 0)))) {
            if ((sram.start >= cart.romsize)) {
            if ((strstr(rominfo.international, "SONIC THE HEDGEHOG 3") == 0)) {
            memory_map[(int)((sram.start >> 16))].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)((sram.start >> 16))].read8 = sram_read_byte;
            memory_map[(int)((sram.start >> 16))].read16 = sram_read_word;
            memory_map[(int)((sram.start >> 16))].write8 = sram_write_byte;
            memory_map[(int)((sram.start >> 16))].write16 = sram_write_word;
            zbank_memory_map[(int)((sram.start >> 16))].read = sram_read_byte;
            zbank_memory_map[(int)((sram.start >> 16))].write = sram_write_byte;
            }
            if ((strstr(rominfo.product, "T-119186") != 0)) {
            for (i = 33; (i < 64); i++) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = sram_read_byte;
            memory_map[(int)(i)].read16 = sram_read_word;
            memory_map[(int)(i)].write8 = sram_write_byte;
            memory_map[(int)(i)].write16 = sram_write_word;
            zbank_memory_map[(int)(i)].read = sram_read_byte;
            zbank_memory_map[(int)(i)].write = sram_write_byte;
            }
            }
            } else if (((strstr(rominfo.product, "T-172026") != 0) || (strstr(rominfo.product, "T-172116") != 0))) {
            for (i = 32; (i < 48); i++) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = sram_read_byte;
            memory_map[(int)(i)].read16 = sram_read_word;
            memory_map[(int)(i)].write8 = sram_write_byte;
            memory_map[(int)(i)].write16 = sram_write_word;
            zbank_memory_map[(int)(i)].read = sram_read_byte;
            zbank_memory_map[(int)(i)].write = sram_write_byte;
            }
            if ((unchecked((int)(cart.rom[(int)((2097152 ^ 1))])) != 255)) {
            for (i = 48; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + ((i - 16) << 16));
            }
            }
            }
            }
            svp = (0 != 0);
            if (((unchecked((int)(cart.rom[(int)((456 ^ 1))])) == (int)'S') && (unchecked((int)(cart.rom[(int)((457 ^ 1))])) == (int)'V'))) {
            svp_init();
            }
            ClearHardware();
            if (memory_map[(int)(32)].@base.Same(sram.sram)) {
            cart.hw.regs[(int)(0)] = unchecked((byte)(((unchecked((uint)(2097152)) & cart.mask) >> 16)));
            }
            for (i = 0; (i < 71); i++) {
            if (((unchecked((int)(rominfo.checksum)) == unchecked((int)(rom_database[(int)(i)].chk_1))) && (unchecked((int)(rominfo.realchecksum)) == unchecked((int)(rom_database[(int)(i)].chk_2))))) {
            int j = unchecked((int)(rom_database[(int)(i)].bank_start));
            CopyHardware(rom_database[(int)(i)].cart_hw);
            while ((j <= unchecked((int)(rom_database[(int)(i)].bank_end)))) {
            if ((cart.hw.regs_r != null)) {
            memory_map[(int)(j)].read8 = cart.hw.regs_r;
            memory_map[(int)(j)].read16 = cart.hw.regs_r;
            zbank_memory_map[(int)(j)].read = cart.hw.regs_r;
            }
            if ((cart.hw.regs_w != null)) {
            memory_map[(int)(j)].write8 = cart.hw.regs_w;
            memory_map[(int)(j)].write16 = cart.hw.regs_w;
            zbank_memory_map[(int)(j)].write = cart.hw.regs_w;
            }
            j++;
            }
            break;
            }
            }
            if ((cart.hw.realtec != 0)) {
            for (i = 0; (i < 8); i++) {
            CopyMemory(((new ArrayPointer<byte>(cart.rom) + 4194304) + (i * 8192)), (new ArrayPointer<byte>(cart.rom) + 516096), 8192);
            }
            memory_map[(int)(0)].read16 = mapper_realtec_r;
            } else if (((((strstr(rominfo.international, "DEMONS OF ASTEBORG") != 0) || (strstr(rominfo.international, "ASTEBROS") != 0)) || (strstr(rominfo.domestic, "DAEMON CLAW") != 0)) || (strstr(rominfo.domestic, "Real Bout Fatal Fury Genesis Lite") != 0))) {
            cart.hw.time_w = default_time_w;
            } else if ((strstr(rominfo.consoletype, "SEGA SSF") != 0)) {
            cart.hw.time_w = mapper_512k_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            } else if (((strstr(rominfo.consoletype, "SEGA SSF2") != 0) && (cart.romsize <= unchecked((uint)(8388608))))) {
            cart.special |= unchecked((byte)(16));
            cart.hw.time_w = megasd_enhanced_ssf2_mapper_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            } else if (((strstr(rominfo.consoletype, "SEGA MEGASD") != 0) && (cart.romsize <= unchecked((uint)(4194304))))) {
            cart.special |= unchecked((byte)(16));
            cart.hw.time_w = megasd_rom_mapper_w;
            } else if ((strstr(rominfo.domestic, "SUPER STREET FIGHTER2") != 0)) {
            cart.hw.time_w = mapper_ssf2_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            } else if ((strstr(rominfo.product, "T-5740") != 0)) {
            cart.hw.bankshift = unchecked((ushort)(1));
            memory_map[(int)(1)].read8 = mapper_t5740_r;
            zbank_memory_map[(int)(1)].read = mapper_t5740_r;
            cart.hw.time_w = mapper_t5740_w;
            cart.hw.time_r = eeprom_spi_read;
            eeprom_spi_init();
            } else if (((strstr(rominfo.ROMType, "SF") != 0) && (strstr(rominfo.product, "001") != 0))) {
            memory_map[(int)(0)].write8 = mapper_sf001_w;
            memory_map[(int)(0)].write16 = mapper_sf001_w;
            zbank_memory_map[(int)(0)].write = mapper_sf001_w;
            cart.hw.time_w = m68k_unused_8_w;
            for (i = 60; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + (i << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = m68k_unused_8_w;
            }
            } else if (((strstr(rominfo.ROMType, "SF") != 0) && (strstr(rominfo.product, "002") != 0))) {
            memory_map[(int)(0)].write8 = mapper_sf002_w;
            memory_map[(int)(0)].write16 = mapper_sf002_w;
            zbank_memory_map[(int)(0)].write = mapper_sf002_w;
            cart.hw.time_w = m68k_unused_8_w;
            } else if (((strstr(rominfo.ROMType, "SF") != 0) && (strstr(rominfo.product, "004") != 0))) {
            memory_map[(int)(0)].write8 = mapper_sf004_w;
            memory_map[(int)(0)].write16 = mapper_sf004_w;
            zbank_memory_map[(int)(0)].write = mapper_sf004_w;
            cart.hw.time_r = mapper_sf004_r;
            cart.hw.time_w = m68k_unused_8_w;
            for (i = 0; (i < 32); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + ((i & 3) << 16));
            }
            for (i = 32; (i < 48); i++) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = m68k_read_bus_8;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            for (i = 48; (i < 64); i++) {
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = m68k_read_bus_8;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if (((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-42") != 0))) {
            flash_cfi_init(0, default(ArrayPointer<ushort>));
            memory_map[(int)(0)].read8 = mapper_flash_r8;
            memory_map[(int)(0)].read16 = mapper_flash_r16;
            memory_map[(int)(0)].write8 = mapper_flash_w8;
            memory_map[(int)(0)].write16 = mapper_flash_w16;
            zbank_memory_map[(int)(0)].read = mapper_flash_r8;
            zbank_memory_map[(int)(0)].write = mapper_flash_w8;
            } else if ((((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-00") != 0)) && (((unchecked((int)(rominfo.checksum)) == 52725) && (unchecked((int)(rominfo.realchecksum)) == 24634)) || ((unchecked((int)(rominfo.checksum)) == 27605) && (unchecked((int)(rominfo.realchecksum)) == 8170))))) {
            flash_cfi_init(1, default(ArrayPointer<ushort>));
            memory_map[(int)(63)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(0)].read8 = (memory_map[(int)(63)].read8 = mapper_flash_r8);
            memory_map[(int)(0)].read16 = (memory_map[(int)(63)].read16 = mapper_flash_r16);
            memory_map[(int)(0)].write8 = (memory_map[(int)(63)].write8 = mapper_flash_w8);
            memory_map[(int)(0)].write16 = (memory_map[(int)(63)].write16 = mapper_flash_w16);
            zbank_memory_map[(int)(0)].read = (zbank_memory_map[(int)(63)].read = mapper_flash_r8);
            zbank_memory_map[(int)(0)].write = (zbank_memory_map[(int)(63)].write = mapper_flash_w8);
            } else if ((((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-00") != 0)) && ((unchecked((int)(rominfo.checksum)) == 17857) && (unchecked((int)(rominfo.realchecksum)) == 50707)))) {
            cart.hw.time_w = mapper_kaiserwave_w;
            cart.special |= unchecked((byte)(32));
            EnsureYxAudio();
            yx5200_init(sample_rate);
            flash_cfi_init(1, default(ArrayPointer<ushort>));
            memory_map[(int)(63)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(0)].read8 = (memory_map[(int)(63)].read8 = mapper_flash_r8);
            memory_map[(int)(0)].read16 = (memory_map[(int)(63)].read16 = mapper_flash_r16);
            memory_map[(int)(0)].write8 = (memory_map[(int)(63)].write8 = mapper_flash_w8);
            memory_map[(int)(0)].write16 = (memory_map[(int)(63)].write16 = mapper_flash_w16);
            zbank_memory_map[(int)(0)].read = (zbank_memory_map[(int)(63)].read = mapper_flash_r8);
            zbank_memory_map[(int)(0)].write = (zbank_memory_map[(int)(63)].write = mapper_flash_w8);
            for (i = 64; (i < 128); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if ((((strstr(rominfo.ROMType, "GM") != 0) && (strstr(rominfo.product, "00000000-00") != 0)) && ((unchecked((int)(rominfo.checksum)) == 8836) && (unchecked((int)(rominfo.realchecksum)) == 36303)))) {
            cart.hw.time_w = mapper_kaiserwave_w;
            cart.special |= unchecked((byte)(32));
            EnsureYxAudio();
            yx5200_init(sample_rate);
            for (i = 64; (i < 128); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if ((strstr(rominfo.international, "COLOCODX") != 0)) {
            flash_cfi_init(1, new ArrayPointer<ushort>(FlashOtp));
            memory_map[(int)(126)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(0)].read8 = (memory_map[(int)(127)].read8 = (memory_map[(int)(126)].read8 = mapper_flash_r8));
            memory_map[(int)(0)].read16 = (memory_map[(int)(127)].read16 = (memory_map[(int)(126)].read16 = mapper_flash_r16));
            memory_map[(int)(0)].write8 = (memory_map[(int)(127)].write8 = (memory_map[(int)(126)].write8 = mapper_flash_w8));
            memory_map[(int)(0)].write16 = (memory_map[(int)(127)].write16 = (memory_map[(int)(126)].write16 = mapper_flash_w16));
            zbank_memory_map[(int)(0)].read = (zbank_memory_map[(int)(127)].read = (zbank_memory_map[(int)(126)].read = mapper_flash_r8));
            zbank_memory_map[(int)(0)].write = (zbank_memory_map[(int)(127)].write = (zbank_memory_map[(int)(126)].write = mapper_flash_w8));
            for (i = 64; (i < 126); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            } else if ((unchecked((int)(sram.type)) >= 4)) {
            int i__1 = default;
            int sram_start = unchecked((int)((sram.start >> 16)));
            int sram_end = unchecked((int)((sram.end >> 16)));
            flash_cfi_init((unchecked((int)(sram.type)) - 4), default(ArrayPointer<ushort>));
            for (i__1 = 0; (i__1 < 128); i__1++) {
            if (((i__1 == 0) || ((i__1 >= sram_start) && (i__1 <= sram_end)))) {
            memory_map[(int)(i__1)].@base = ((i__1 != sram_start) ? (new ArrayPointer<byte>(cart.rom) + (i__1 << 16)) : new ArrayPointer<byte>(sram.sram));
            memory_map[(int)(i__1)].read8 = mapper_flash_r8;
            memory_map[(int)(i__1)].read16 = mapper_flash_r16;
            memory_map[(int)(i__1)].write8 = mapper_flash_w8;
            memory_map[(int)(i__1)].write16 = mapper_flash_w16;
            zbank_memory_map[(int)(i__1)].read = mapper_flash_r8;
            zbank_memory_map[(int)(i__1)].write = mapper_flash_w8;
            } else {
            memory_map[(int)(i__1)].@base = (new ArrayPointer<byte>(cart.rom) + (i__1 << 16));
            memory_map[(int)(i__1)].read8 = null;
            memory_map[(int)(i__1)].read16 = null;
            memory_map[(int)(i__1)].write8 = m68k_unused_8_w;
            memory_map[(int)(i__1)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i__1)].read = null;
            zbank_memory_map[(int)(i__1)].write = zbank_unused_w;
            }
            }
            } else if (((((((cart.romsize == unchecked((uint)(4194304))) && (unchecked((int)(cart.rom[(int)((2097488 ^ 1))])) == (int)'C')) && (unchecked((int)(cart.rom[(int)((2097489 ^ 1))])) == (int)'A')) && (unchecked((int)(cart.rom[(int)((2097490 ^ 1))])) == (int)'N')) && (unchecked((int)(cart.rom[(int)((2097491 ^ 1))])) == (int)'O')) && (unchecked((int)(cart.rom[(int)((2097492 ^ 1))])) == (int)'N'))) {
            cart.hw.time_w = mapper_wd1601_w;
            cart.hw.bankshift = unchecked((ushort)(1));
            sram.on = unchecked((byte)(1));
            sram.start = unchecked((uint)(2097152));
            sram.end = unchecked((uint)(2105343));
            } else if ((((unchecked((int)((new ArrayPointer<byte>(cart.rom) + 8).Cast<ushort>()[0])) == 24576) && (unchecked((int)((new ArrayPointer<byte>(cart.rom) + 10).Cast<ushort>()[0])) == 502)) && (unchecked((int)(rominfo.realchecksum)) == 63636))) {
            for (i = 8; (i < 16); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + ((i & 7) << 16));
            }
            for (i = 16; (i < 64); i++) {
            memory_map[(int)(i)].read8 = m68k_read_bus_8;
            memory_map[(int)(i)].read16 = m68k_read_bus_16;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = m68k_read_bus_8;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            for (i = 96; (i < 112); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + 983040);
            memory_map[(int)(i)].read8 = (((i & 7) < 4) ? null : mapper_smw_64_r);
            memory_map[(int)(i)].read16 = (((i & 7) < 4) ? null : mapper_smw_64_r);
            memory_map[(int)(i)].write8 = mapper_smw_64_w;
            memory_map[(int)(i)].write16 = mapper_smw_64_w;
            zbank_memory_map[(int)(i)].read = (((i & 7) < 4) ? null : mapper_smw_64_r);
            zbank_memory_map[(int)(i)].write = mapper_smw_64_w;
            }
            } else if ((((unchecked((int)((new ArrayPointer<byte>(cart.rom) + 4).Cast<ushort>()[0])) == 0) && (unchecked((int)((new ArrayPointer<byte>(cart.rom) + 6).Cast<ushort>()[0])) == 260)) && (unchecked((int)(rominfo.checksum)) == 12796))) {
            memory_map[(int)(161)].write8 = mapper_sr16v1_w;
            } else if ((cart.romsize > unchecked((uint)(4194304)))) {
            for (i = 64; (i < 160); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + (i << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            zbank_memory_map[(int)(i)].read = null;
            }
            }
            if ((!(cart.hw.time_w != null))) {
            cart.hw.time_w = default_time_w;
            }
            _gameGenie.Dispose();
            areplay_shutdown();
            switch (config.lock_on) {
            case 1:
            {
            ggenie_init();
            break;
            }
            case 2:
            {
            areplay_init();
            break;
            }
            case 3:
            {
            if ((cart.romsize > unchecked((uint)(4194304)))) break;
            if ((load_archive(0, (new ArrayPointer<byte>(cart.rom) + 4194304), 2097152, default(ArrayPointer<byte>)) == 2097152)) {
            if ((!(memcmp(((new ArrayPointer<byte>(cart.rom) + 4194304) + 288), "SONIC & KNUCKLES", 16) != 0))) {
            if ((load_archive(1, (new ArrayPointer<byte>(cart.rom) + 6291456), 262144, default(ArrayPointer<byte>)) == 262144)) {
            for (i = 0; (i < 32); i++) {
            memory_map[(int)(i)].@base = ((new ArrayPointer<byte>(cart.rom) + 4194304) + (i << 16));
            }
            for (i = 0; (i < 2097152); i += 2) {
            byte temp = cart.rom[(int)((i + 4194304))];
            cart.rom[(int)((i + 4194304))] = cart.rom[(int)(((i + 4194304) + 1))];
            cart.rom[(int)(((i + 4194304) + 1))] = temp;
            }
            for (i = 0; (i < 262144); i += 2) {
            byte temp = cart.rom[(int)((i + 6291456))];
            cart.rom[(int)((i + 6291456))] = cart.rom[(int)(((i + 6291456) + 1))];
            cart.rom[(int)(((i + 6291456) + 1))] = temp;
            }
            cart.special |= unchecked((byte)(8));
            }
            }
            }
            break;
            }
            default:
            {
            break;
            }
            }
            if (config.CheatAdapters.Contains((byte)1)) ggenie_init();
            if (config.CheatAdapters.Contains((byte)2)) areplay_init();
            if ((((cart.romsize <= unchecked((uint)(8388608))) && (unchecked((int)(system_hw)) == 128)) && ((unchecked((int)(config.add_on)) == 2) || ((unchecked((int)(config.add_on)) | disc_loaded) == 2)))) {
            cart.special |= unchecked((byte)(16));
            }
            if ((((unchecked((int)(cart.special)) & 16) != 0) && (!has_cd_audio))) {
            EnsureCdAudio();
            }
        }
    }
    private static void CopyBank(CartridgeMemoryBank target, CartridgeMemoryBank source)
    {
        target.Data = source.Data;
        target.read8 = source.read8;
        target.read16 = source.read16;
        target.write8 = source.write8;
        target.write16 = source.write16;
        target.CodeFetchObserver = source.CodeFetchObserver;
        target.CodeWindow = source.CodeWindow;
        target.MappedReadsUseHandlers = source.MappedReadsUseHandlers;
    }

    private void ResetCheatAdapters(bool hard)
    {
        if (config.CheatAdapters.Length == 0) return;
        _cartridgeBank ??= new(cart.Mapping);
        CopyBank(_cartridgeBank, memory_map[0]);
        for (int i = config.CheatAdapters.Length - 1; i >= 0; i--)
            if (config.CheatAdapters[i] == 1) _gameGenie.Switch(false);
            else _actionReplay.Status = ActionReplay.Off;
        ggenie_reset(hard ? 1 : 0);
        areplay_reset(hard ? 1 : 0);
        _activeCheat = -1;
        AdvanceCheat();
    }

    private bool ReleaseCheat(byte adapter)
    {
        if (_cartridgeBank is null) return false;
        if (_activeCheat < config.CheatAdapters.Length && config.CheatAdapters[_activeCheat] == adapter)
            AdvanceCheat();
        return true;
    }

    private bool AdvanceCheat()
    {
        if (_cartridgeBank is null) return false;
        CopyBank(memory_map[0], _cartridgeBank);
        while (++_activeCheat < config.CheatAdapters.Length)
        {
            if (config.CheatAdapters[_activeCheat] == 1 && _gameGenie.Enabled)
            {
                ClearCheatCodeWindow();
                ggenie_reset(0);
                return true;
            }
            if (config.CheatAdapters[_activeCheat] == 2 && _actionReplay.Enabled)
            {
                ClearCheatCodeWindow();
                _actionReplay.MapFirmware();
                return true;
            }
        }
        return true;
    }
    private void ClearCheatCodeWindow()
    {
        memory_map[0].CodeWindow = null;
        memory_map[0].CodeFetchObserver = null;
        memory_map[0].MappedReadsUseHandlers = false;
    }

    private void md_cart_reset(int hard_reset)
    {
        unchecked
        {
            if (_cartridgeBank is not null)
                CopyBank(memory_map[0], _cartridgeBank);
            int i = default;
            if ((cart.hw.realtec != 0)) {
            for (i = 0; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + 4194304);
            }
            cart.hw.regs[(int)(0)] = unchecked((byte)(0));
            cart.hw.regs[(int)(1)] = unchecked((byte)(0));
            cart.hw.regs[(int)(2)] = unchecked((byte)(0));
            } else if ((cart.hw.bankshift != 0)) {
            for (i = 0; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + unchecked((int)((unchecked((uint)((i << 16))) & cart.mask))));
            }
            }
            if (((unchecked((int)(cart.special)) & 16) != 0)) {
            megasd_reset();
            }
            if (((unchecked((int)(cart.special)) & 32) != 0)) {
            yx5200_reset();
            }
            if (svp) {
            svp_reset();
            }
            switch (config.lock_on) {
            case 1:
            {
            ggenie_reset(hard_reset);
            break;
            }
            case 2:
            {
            areplay_reset(hard_reset);
            break;
            }
            case 3:
            {
            if (((unchecked((int)(cart.special)) & 8) != 0)) {
            for (i = 48; (i < 64); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(cart.rom) + unchecked((int)((unchecked((uint)((i << 16))) & cart.mask))));
            }
            }
            break;
            }
            default:
            {
            break;
            }
            }
            ResetCheatAdapters(hard_reset != 0);
        }
    }
    private int md_cart_context_save(ArrayPointer<byte> state)
    {
        unchecked
        {
            int i = default;
            int bufferptr = 0;
            ArrayPointer<byte> @base = default;
            for (i = 0; (i < 64); i++) {
            @base = memory_map[(int)(i)].@base;
            if (@base.Same(sram.sram)) {
            state[(int)((bufferptr++))] = unchecked((byte)(255));
            } else if (@base.Same(boot_rom)) {
            state[(int)((bufferptr++))] = unchecked((byte)(254));
            } else {
            state[(int)((bufferptr++))] = unchecked((byte)((((@base - new ArrayPointer<byte>(cart.rom)) >> 16) & 255)));
            }
            }
            bufferptr += SaveChunk((state + bufferptr), new ArrayPointer<byte>(cart.hw.regs), 4);
            if (svp) {
            bufferptr += SaveSvp((state + bufferptr));
            }
            if (((unchecked((int)(cart.special)) & 16) != 0)) {
            bufferptr += megasd_context_save((state + (int)(bufferptr)));
            }
            if ((memory_map[(int)(0)].read8 == mapper_flash_r8)) {
            bufferptr += flash_cfi_context_save((state + (int)(bufferptr)));
            }
            if (((unchecked((int)(cart.special)) & 32) != 0)) {
            bufferptr += yx5200_context_save((state + (int)(bufferptr)));
            }
            return bufferptr;
        }
    }
    private int md_cart_context_load(ArrayPointer<byte> state)
    {
        unchecked
        {
            int i = default;
            int bufferptr = 0;
            byte offset = default;
            for (i = 0; (i < 64); i++) {
            offset = state[(int)((bufferptr++))];
            if ((unchecked((int)(offset)) == 255)) {
            memory_map[(int)(i)].@base = new ArrayPointer<byte>(sram.sram);
            memory_map[(int)(i)].read8 = sram_read_byte;
            memory_map[(int)(i)].read16 = sram_read_word;
            memory_map[(int)(i)].write8 = sram_write_byte;
            memory_map[(int)(i)].write16 = sram_write_word;
            zbank_memory_map[(int)(i)].read = sram_read_byte;
            zbank_memory_map[(int)(i)].write = sram_write_byte;
            } else {
            if (memory_map[(int)(i)].@base.Same(sram.sram)) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = m68k_unused_8_w;
            memory_map[(int)(i)].write16 = m68k_unused_16_w;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = zbank_unused_w;
            }
            memory_map[(int)(i)].@base = ((unchecked((int)(offset)) == 254) ? boot_rom : (new ArrayPointer<byte>(cart.rom) + (unchecked((int)(offset)) << 16)));
            }
            }
            bufferptr += LoadChunk((state + bufferptr), new ArrayPointer<byte>(cart.hw.regs), 4);
            if (svp) {
            bufferptr += LoadSvp((state + bufferptr));
            }
            if (((unchecked((int)(cart.special)) & 16) != 0)) {
            bufferptr += megasd_context_load((state + (int)(bufferptr)));
            }
            if ((memory_map[(int)(0)].read8 == mapper_flash_r8)) {
            bufferptr += flash_cfi_context_load((state + (int)(bufferptr)));
            }
            if (((unchecked((int)(cart.special)) & 32) != 0)) {
            bufferptr += yx5200_context_load((state + (int)(bufferptr)));
            }
            return bufferptr;
        }
    }
}

```
