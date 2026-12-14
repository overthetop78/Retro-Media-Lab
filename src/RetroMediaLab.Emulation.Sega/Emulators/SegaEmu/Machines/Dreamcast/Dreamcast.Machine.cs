using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using GdRomDisc = RetroMediaLab.Emulation.Interfaces.IEmulationGdRomDisc;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Memory.Flash;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

/// <summary>Dreamcast hardware connected to the SH7750 bus.</summary>
internal sealed class DreamcastMachine : ISh4Bus
{
    internal enum VideoCable : ushort
    {
        Vga = 0,
        Rgb = 2,
        Composite = 3
    }

    internal const int BootRomSize = 2 * 1024 * 1024;
    private const ushort CableSensePins = 0x0300;
    private const uint FlashBase = 0x00200000;
    private const uint FlashEnd = FlashBase + DreamcastFlash.Size;
    private const int MainRamSize = 16 * 1024 * 1024;
    private const uint PhysicalMask = 0x1FFFFFFF;
    private const uint MainRamBase = 0x0C000000;
    private const uint MainRamEnd = 0x10000000;
    private const uint CacheControlRegister = 0x1F00001C;
    private const uint TrapRegister = 0x1F000020;
    private const uint ExceptionEventRegister = 0x1F000024;
    private const uint InterruptEventRegister = 0x1F000028;
    private const uint StoreQueue0AddressControl = 0x1F000038;
    private const uint StoreQueue1AddressControl = 0x1F00003C;
    private const uint NormalInterruptStatus = 0x005F6900;
    private const uint ExternalInterruptStatus = 0x005F6904;
    private const uint ErrorInterruptStatus = 0x005F6908;
    private const uint GdCommandInterrupt = 1u;
    private const uint SoundInterrupt = 1u << 1;
    private const uint GdDmaInterrupt = 1u << 14;
    private const uint Channel2DmaInterrupt = 1u << 19;
    private const uint SortDmaInterrupt = 1u << 20;
    private const uint PowerVrDmaInterrupt = 1u << 11;
    private const uint MapleDmaInterrupt = 1u << 12;
    private const uint SortDmaParameterError = 1u << 28;
    private const int CpuClockHz = 200_000_000;
    private static readonly DateTime RtcEpoch = new(1950, 1, 1);
    private const int GdDmaBytesPerSecond = 14_400_000;
    private const long GdDmaBurstPeriod = (long)SegaGdRomDma.BurstSize * CpuClockHz;

    private readonly byte[] _bootRom;
    private readonly DreamcastFlash _flash;
    private readonly byte[] _ram = new byte[MainRamSize];
    private readonly ulong[] _ramCodeVersions = new ulong[MainRamSize / ISh4Bus.CodePageSize];
    private readonly uint[] _interruptMasks = new uint[9];
    private readonly HollyG2Dma _g2Dma;
    private readonly HollyChannel2Dma _channel2Dma;
    private readonly HollySortDma _sortDma;
    private readonly HollyPowerVrDma _powerVrDma;
    private readonly HollyMapleDma _maple;
    private readonly HollyBusControl _busControl = new();
    private readonly HollyTextureMemory _textureMemory = new();
    private readonly DreamcastAicaRtc _rtc = new(
        unchecked((uint)((DateTime.Now.Ticks - RtcEpoch.Ticks) / TimeSpan.TicksPerSecond)), CpuClockHz);
    private DreamcastGdRomFirmware? _gdRomFirmware;
    private long _dmaClockRemainder;

    internal DreamcastMachine(ReadOnlySpan<byte> bootRom, ReadOnlySpan<byte> flashImage = default,
        VideoCable videoCable = VideoCable.Composite)
    {
        if (bootRom.Length != BootRomSize)
            throw new ArgumentException("Dreamcast boot ROM must be 2 MiB.", nameof(bootRom));

        _bootRom = bootRom.ToArray();
        _flash = new DreamcastFlash(flashImage);
        Cpu = new Sh4(this);
        Audio = new DreamcastAica(DiscDrive.ReadAudioSample);
        Cpu.SetPortAInputs(CableSensePins, (ushort)((ushort)videoCable << 8));
        DiscDma = new SegaGdRomDma(DiscDrive, WriteGdDmaBurst);
        _g2Dma = new HollyG2Dma(CopyAicaDmaBurst);
        _channel2Dma = new HollyChannel2Dma(Cpu.Dma, CopyChannel2DmaBurst);
        _sortDma = new HollySortDma(_ram, SubmitSortDmaBurst);
        _powerVrDma = new HollyPowerVrDma(CopyPowerVrDmaBurst);
        _maple = new HollyMapleDma(ReadMapleRamWord, WriteMapleResponse);
        _maple.AttachController(0, new DreamcastMapleController());
    }

    internal Sh4 Cpu { get; }
    internal void AttachController(int port, DreamcastMapleController? controller) => _maple.AttachController(port, controller);
    internal DreamcastPowerVr2 Video { get; } = new();
    private DreamcastAica Audio { get; }
    internal SegaGdRomDrive DiscDrive { get; } = new();
    internal SegaGdRomDma DiscDma { get; }

    internal int ReadAudio(Span<short> destination) => Audio.ReadAudio(destination);

    private bool _runningFrame;
    private int _pendingDeviceClocks;
    private int _deviceDeadline;
    private int? _cachedInterruptLevel;

    internal int ExecuteFrame(Span<short> audio, bool useDynarec)
    {
        uint startingField = Video.ScanFieldCount;
        _runningFrame = true;
        _deviceDeadline = 0;
        _cachedInterruptLevel = null;
        try
        {
            do
            {
                Cpu.RunClocks(Video.CpuClocksUntilNextLine, useDynarec);
            } while (Video.ScanFieldCount == startingField);
        }
        finally
        {
            _runningFrame = false;
            SynchronizeDevices();
        }

        return ReadAudio(audio);
    }

    internal static DreamcastMachine CreateWithBootstrapFirmware(ReadOnlySpan<byte> bootstrap,
        ReadOnlySpan<byte> executable, ReadOnlySpan<byte> flashImage = default, VideoCable videoCable = VideoCable.Composite)
    {
        const int bootstrapSize = 32 * 1024;
        const int maxExecutableSize = MainRamSize - 64 * 1024;
        if (bootstrap.Length != bootstrapSize)
            throw new ArgumentException("Dreamcast disc bootstrap must be 32 KiB.", nameof(bootstrap));
        if (executable.IsEmpty || executable.Length > maxExecutableSize)
            throw new ArgumentException("Dreamcast disc executable must fit in system RAM.", nameof(executable));

        var firmware = DreamcastBootstrapFirmware.CreateRom();
        if (flashImage.IsEmpty)
            flashImage = DreamcastBootstrapFirmware.CreateDefaultFlash();
        var machine = new DreamcastMachine(firmware, flashImage, videoCable);
        machine.WriteGdDmaBurst(DreamcastBootstrapFirmware.BootstrapAddress, bootstrap);
        machine.WriteGdDmaBurst(DreamcastBootstrapFirmware.ExecutableAddress, executable);
        machine.Write(DreamcastBootstrapFirmware.MiscVector, sizeof(uint), DreamcastBootstrapFirmware.MiscEntry);
        machine.Write(DreamcastBootstrapFirmware.GdRomVector, sizeof(uint), DreamcastBootstrapFirmware.GdRomEntry);
        machine.Write(DreamcastBootstrapFirmware.SysInfoVector, sizeof(uint), DreamcastBootstrapFirmware.SysInfoEntry);
        machine.Write(DreamcastBootstrapFirmware.FlashRomVector, sizeof(uint), DreamcastBootstrapFirmware.FlashRomEntry);
        machine._gdRomFirmware = new DreamcastGdRomFirmware(machine.Cpu, machine.DiscDrive, machine.DiscDma);
        uint transferredBytes = (uint)(executable.Length / GdRomDisc.DataSectorSize * GdRomDisc.DataSectorSize);
        machine.DiscDma.RestoreAddressCounter(DreamcastBootstrapFirmware.ExecutableAddress + transferredBytes);
        // Enable direct data transfers as the BIOS does before entering the bootstrap.
        machine.Write(0xFFA00040, sizeof(uint), 0x8201);
        return machine;
    }

    internal static async Task<DreamcastMachine> CreateWithBootstrapFirmwareAsync(GdRomDisc disc,
        ReadOnlyMemory<byte> flashImage = default, VideoCable videoCable = VideoCable.Composite,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(disc);
        var boot = await disc.ReadBootImageAsync(MainRamSize - 64 * 1024, cancellationToken).ConfigureAwait(false);
        var machine = CreateWithBootstrapFirmware(boot.Bootstrap, boot.Executable, flashImage.Span, videoCable);
        machine.MountDisc(disc);
        return machine;
    }

    // The session that supplies the disc keeps ownership of the image.
    internal void MountDisc(GdRomDisc? disc)
    {
        DiscDma.Cancel();
        if (disc is null)
        {
            DiscDrive.SetDisc([], null);
            GdRom.Media.Unmount(this);
            return;
        }

        var tracks = disc.Tracks.Select(track => new GdRomMediaTrack(track.SessionNumber, track.TrackNumber,
            checked((uint)(track.FirstSector + GdRomDisc.FirstFrameAddress)),
            checked((uint)(track.FirstSector + track.SectorCount + GdRomDisc.FirstFrameAddress)), track.IsAudio)).ToArray();
        var driveTracks = tracks.Select(track => new SegaGdRomTrack(track.Session, track.Number,
            checked((int)track.StartFad), checked((int)track.EndFadExclusive), track.IsAudio)).ToArray();

        bool ReadData(int frame, Memory<byte> destination) => TryReadDiscSector(disc.ReadDataSectorAsync, frame, destination);
        bool ReadAudio(int frame, Memory<byte> destination) => TryReadDiscSector(disc.ReadAudioSectorAsync, frame, destination);
        bool ReadRaw(int frame, Memory<byte> destination) => TryReadDiscSector(disc.ReadRawSectorAsync, frame, destination);

        DiscDrive.SetDisc(driveTracks, ReadData, ReadAudio, ReadRaw);
        GdRom.Media.Mount(this, tracks, ReadData, ReadAudio, ReadRaw);
    }

    private static bool TryReadDiscSector(
        Func<int, Memory<byte>, CancellationToken, ValueTask> readSector, int frame, Memory<byte> destination)
    {
        try
        {
            var read = readSector(frame, destination, default);
            if (read.IsCompletedSuccessfully)
                read.GetAwaiter().GetResult();
            else
                read.AsTask().GetAwaiter().GetResult();
            return true;
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IOException or InvalidDataException)
        {
            return false;
        }
    }

    byte ISh4Bus.Read8(uint address) => (byte)Read(address, 1);
    ushort ISh4Bus.Read16(uint address) => (ushort)Read(address, 2);
    uint ISh4Bus.Read32(uint address) => Read(address, 4);
    void ISh4Bus.Write8(uint address, byte value) => Write(address, 1, value);
    void ISh4Bus.Write16(uint address, ushort value) => Write(address, 2, value);
    void ISh4Bus.Write32(uint address, uint value) => Write(address, 4, value);

    void ISh4Bus.WriteStoreQueueBurst(uint address, ReadOnlySpan<uint> words)
    {
        uint physical = address & PhysicalMask;
        if (physical is >= MainRamBase and < MainRamEnd)
        {
            Span<byte> destination = MainRam(physical, address, words.Length * sizeof(uint));
            for (int index = 0; index < words.Length; index++)
                BinaryPrimitives.WriteUInt32LittleEndian(destination[(index * sizeof(uint))..], words[index]);
            _ramCodeVersions[RamPage(physical)]++;
            return;
        }

        if (DreamcastPowerVr2.HandlesYuvInput(physical))
        {
            if (_runningFrame)
                SynchronizeDevices();
            Video.SubmitYuvWords(words);
            return;
        }
        if (DreamcastPowerVr2.HandlesTileInput(physical))
        {
            if (_runningFrame)
                SynchronizeDevices();
            foreach (uint word in words)
                Video.WriteTileWord(word);
            return;
        }

        foreach (uint word in words)
        {
            Write(address, sizeof(uint), word);
            address += sizeof(uint);
        }
    }

    bool ISh4Bus.IsOperandCacheable(uint physicalAddress) => physicalAddress is >= MainRamBase and < MainRamEnd;
    Sh4DirectRam ISh4Bus.DirectRam => new(_ram, _ramCodeVersions, MainRamBase, MainRamEnd);

    bool ISh4Bus.TryHandleFirmwareTrap(uint address, byte trap, ReadOnlySpan<uint> registers, out uint result)
    {
        result = 0;
        if (_gdRomFirmware is null || trap != DreamcastBootstrapFirmware.ServiceTrap)
            return false;
        SynchronizeDevices();
        switch (address)
        {
            case DreamcastBootstrapFirmware.GdRomEntry:
                result = _gdRomFirmware.Invoke(registers);
                return true;
            case DreamcastBootstrapFirmware.SysInfoEntry:
                result = DreamcastBootstrapFirmware.InvokeSysInfo(Cpu, _flash, registers[7]);
                return true;
            case DreamcastBootstrapFirmware.FlashRomEntry:
                result = DreamcastBootstrapFirmware.InvokeFlashRom(Cpu, _flash, registers);
                return true;
            default:
                return false;
        }
    }

    // All devices here are scheduled against elapsed SH-4 clocks.
    int ISh4Bus.InstructionsUntilEvent =>
        (_runningFrame ? DeviceDeadline : NextDeviceEvent) - _pendingDeviceClocks;

    // Like Flycast's SH-4 scheduler, keep the next deadline on the execution path.
    private int DeviceDeadline => _deviceDeadline == 0 ? _deviceDeadline = NextDeviceEvent : _deviceDeadline;

    // Flycast schedules the AICA ARM update at the audio sample cadence (aica.cpp, AicaUpdate).
    private int NextDeviceEvent => Math.Min(
        Math.Min(Math.Min(Math.Min(Video.CpuClocksUntilNextLine, Video.CpuClocksUntilRenderEnd), Audio.CpuClocksUntilNextSample),
            Math.Min(_powerVrDma.CpuClocksUntilNextBurst, _maple.CpuClocksUntilNextCommand)),
        Math.Min(Math.Min(_g2Dma.CpuClocksUntilNextBurst, _channel2Dma.CpuClocksUntilNextBurst),
            Math.Min(_sortDma.CpuClocksUntilNextStep, DiscDma.IsActive
                ? (int)((GdDmaBurstPeriod - _dmaClockRemainder + GdDmaBytesPerSecond - 1) / GdDmaBytesPerSecond)
                : int.MaxValue)));

    void ISh4Bus.AdvanceInstructions(int clocks)
    {
        if (!_runningFrame)
        {
            AdvanceDevices(clocks);
            return;
        }

        _pendingDeviceClocks += clocks;
        if (_pendingDeviceClocks >= DeviceDeadline)
            SynchronizeDevices();
    }

    private void SynchronizeDevices()
    {
        int clocks = _pendingDeviceClocks;
        _pendingDeviceClocks = 0;
        _deviceDeadline = 0;
        _cachedInterruptLevel = null;
        if (clocks != 0)
            AdvanceDevices(clocks);
    }

    private void AdvanceDevices(int clocks)
    {
        _rtc.AdvanceCpuClocks(clocks);
        _powerVrDma.AdvanceCpuClocks(clocks);
        _maple.AdvanceCpuClocks(clocks);
        uint previousBlank = Video.VerticalBlankCount;
        Video.AdvanceCpuClocks(clocks);
        if (Video.VerticalBlankCount != previousBlank && _maple.UsesHardwareTrigger)
            _maple.OnVerticalBlank();
        Audio.AdvanceCpuClocks(clocks);
        _g2Dma.AdvanceCpuClocks(clocks);
        _channel2Dma.AdvanceCpuClocks(clocks);
        _sortDma.AdvanceCpuClocks(clocks);
        if (!DiscDma.IsActive)
        {
            _dmaClockRemainder = 0;
        }
        else
        {
            long elapsed = _dmaClockRemainder + (long)clocks * GdDmaBytesPerSecond;
            long bursts = Math.DivRem(elapsed, GdDmaBurstPeriod, out _dmaClockRemainder);
            if (bursts != 0)
                DiscDma.Advance((int)bursts);
        }

        ObserveDmaInterrupts();
    }

    private void ObserveDmaInterrupts()
    {
        uint normal = PendingNormalInterrupts;
        uint external = PendingExternalInterrupts;
        _powerVrDma.ObserveInterrupts(normal, external);
        if (_g2Dma.HasInterruptTrigger)
            _g2Dma.ObserveInterrupts(normal, external);
    }

    private uint PendingNormalInterrupts => Video.PendingInterrupts
        | (DiscDma.InterruptPending ? GdDmaInterrupt : 0u)
        | (_channel2Dma.InterruptPending ? Channel2DmaInterrupt : 0u)
        | (_sortDma.CompletionPending ? SortDmaInterrupt : 0u)
        | (_powerVrDma.CompletionPending ? PowerVrDmaInterrupt : 0u)
        | (_maple.CompletionPending ? MapleDmaInterrupt : 0u)
        | _g2Dma.CompletionInterrupts;
    private uint PendingExternalInterrupts => (DiscDrive.InterruptPending ? GdCommandInterrupt : 0u)
        | (Audio.MainInterruptAsserted ? SoundInterrupt : 0u);
    private uint PendingErrorInterrupts => Video.PendingErrors | _g2Dma.ErrorInterrupts
        | _powerVrDma.ErrorInterrupts
        | _maple.ErrorInterrupts
        | (_sortDma.ParameterErrorPending ? SortDmaParameterError : 0u);

    int ISh4Bus.InterruptLevel => _runningFrame
        ? _cachedInterruptLevel ??= ReadInterruptLevel()
        : ReadInterruptLevel();

    private int ReadInterruptLevel()
    {
        uint normal = PendingNormalInterrupts;
        uint external = PendingExternalInterrupts;
        uint error = PendingErrorInterrupts;
        for (int level = 2; level >= 0; level--)
        {
            int index = level * 3;
            if (((normal & _interruptMasks[index]) | (external & _interruptMasks[index + 1])
                | (error & _interruptMasks[index + 2])) != 0)
                return (level + 1) * 2;
        }
        return 0;
    }

    bool ISh4Bus.TryReadImmutableCode(uint address, int size, out uint value)
    {
        uint physical = address & PhysicalMask;
        if (size is 1 or 2 or 4 && address < 0xC0000000 && physical <= BootRomSize - size &&
            (address & (uint)(size - 1)) == 0)
        {
            value = ReadLittleEndian(_bootRom.AsSpan((int)physical, size), size);
            return true;
        }

        value = 0;
        return false;
    }

    bool ISh4Bus.TryGetCodePageVersion(uint pageAddress, out ulong version)
    {
        version = 0;
        if (pageAddress >= 0xC0000000 || Sh4.IsOperandRamAddress(pageAddress)
            || (pageAddress & (ISh4Bus.CodePageSize - 1)) != 0)
            return false;

        uint physical = pageAddress & PhysicalMask;
        if (physical < BootRomSize)
            return true;
        if (physical < MainRamBase || physical >= MainRamEnd)
            return false;

        version = _ramCodeVersions[RamPage(physical)];
        return true;
    }

    private uint Read(uint address, int size)
    {
        uint ramAddress = address & PhysicalMask;
        if (address < 0xC0000000 && ramAddress is >= MainRamBase and < MainRamEnd && (address & (uint)(size - 1)) == 0)
            return ReadLittleEndian(_ram.AsSpan((int)(ramAddress & (MainRamSize - 1)), size), size);
        if (address < 0xC0000000 && ramAddress <= BootRomSize - size && (address & (uint)(size - 1)) == 0)
            return ReadLittleEndian(_bootRom.AsSpan((int)ramAddress, size), size);

        if (Sh4.IsOperandRamAddress(address))
        {
            PhysicalAddress(address, size); // Check alignment before accessing the on-chip memory.
            return ReadLittleEndian(Cpu.OperandRam(address, size), size);
        }
        if (_runningFrame)
            SynchronizeDevices();
        uint onChip = OnChipAddress(address);
        if (Cpu.TryReadPeripheralRegister(onChip, size, out uint peripheralValue))
            return peripheralValue;
        if (size == 4)
        {
            switch (onChip)
            {
                case CacheControlRegister: return Cpu.CacheControl;
                case TrapRegister: return Cpu.TrapRegister;
                case ExceptionEventRegister: return Cpu.ExceptionEvent;
                case InterruptEventRegister: return Cpu.InterruptEvent;
                case StoreQueue0AddressControl: return Cpu.ReadStoreQueueAddressControl(0);
                case StoreQueue1AddressControl: return Cpu.ReadStoreQueueAddressControl(1);
            }
        }
        uint physical = PhysicalAddress(address, size);
        if (DreamcastPowerVr2.HandlesVideoRam(physical))
            return ReadLittleEndian(Video.VideoRam(physical, size), size);
        if (_textureMemory.TryMap(physical, out uint textureAddress, out _))
            return ReadLittleEndian(Video.VideoRam(textureAddress, size), size);
        if (DreamcastAica.HandlesWaveRam(physical))
            return ReadLittleEndian(Audio.WaveRam(physical, size), size);
        if (DreamcastAica.HandlesControlRegister(physical))
            return Audio.ReadRegister(physical, size);
        if (DreamcastAicaRtc.Handles(physical))
            return _rtc.ReadRegister(physical, size);
        if (size == 4)
        {
            if (HollyChannel2Dma.Handles(physical))
                return _channel2Dma.ReadRegister(physical);
            if (HollySortDma.Handles(physical))
                return _sortDma.ReadRegister(physical);
            if (HollyPowerVrDma.Handles(physical))
                return _powerVrDma.ReadRegister(physical);
            if (HollyMapleDma.Handles(physical))
                return _maple.ReadRegister(physical);
            if (HollyBusControl.Handles(physical))
                return _busControl.ReadRegister(physical);
            if (HollyTextureMemory.HandlesRegister(physical))
                return _textureMemory.ReadRegister(physical);
            if (DreamcastPowerVr2.HandlesRegister(physical))
                return Video.ReadRegister(physical);
            if (physical == NormalInterruptStatus)
                return PendingNormalInterrupts | (PendingExternalInterrupts != 0 ? 1u << 30 : 0u)
                    | (PendingErrorInterrupts != 0 ? 1u << 31 : 0u);
            if (physical == ExternalInterruptStatus)
                return PendingExternalInterrupts;
            if (physical == ErrorInterruptStatus)
                return PendingErrorInterrupts;
            int maskIndex = InterruptMaskIndex(physical);
            if (maskIndex >= 0)
                return _interruptMasks[maskIndex];
            if (SegaGdRomDma.Handles(physical))
                return DiscDma.ReadRegister(physical);
            if (HollyG2Dma.Handles(physical))
                return _g2Dma.ReadRegister(physical);
        }
        if (SegaGdRomDrive.Handles(physical))
            return DiscDrive.ReadRegister(physical, size);

        if (physical >= FlashBase && physical < FlashEnd)
        {
            int offset = (int)(physical - FlashBase);
            uint value = 0;
            for (int i = 0; i < size; i++)
                value |= (uint)_flash.ReadByte(offset + i) << (8 * i);
            return value;
        }

        ReadOnlySpan<byte> source = physical <= BootRomSize - size
            ? _bootRom.AsSpan((int)physical, size)
            : MainRam(physical, address, size);
        return ReadLittleEndian(source, size);
    }

    private static uint ReadLittleEndian(ReadOnlySpan<byte> source, int size) => size switch
    {
        1 => source[0],
        2 => BinaryPrimitives.ReadUInt16LittleEndian(source),
        _ => BinaryPrimitives.ReadUInt32LittleEndian(source)
    };

    private void Write(uint address, int size, uint value)
    {
        uint ramAddress = address & PhysicalMask;
        if (address < 0xC0000000 && ramAddress is >= MainRamBase and < MainRamEnd && (address & (uint)(size - 1)) == 0)
        {
            WriteLittleEndian(_ram.AsSpan((int)(ramAddress & (MainRamSize - 1)), size), size, value);
            _ramCodeVersions[RamPage(ramAddress)]++;
            return;
        }
        if (Sh4.IsStoreQueueAddress(address))
        {
            if (size != 4 || (address & 3u) != 0)
                throw new NotSupportedException($"Dreamcast invalid SH-4 store queue write at {address:X8}.");
            Cpu.WriteStoreQueueWord(address, value);
            return;
        }

        if (Sh4.IsOperandRamAddress(address))
        {
            PhysicalAddress(address, size);
            WriteLittleEndian(Cpu.OperandRam(address, size), size, value);
            return;
        }
        if (_runningFrame)
            SynchronizeDevices();
        uint onChip = OnChipAddress(address);
        if (Cpu.TryWritePeripheralRegister(onChip, size, value))
            return;
        if (size == 4)
        {
            switch (onChip)
            {
                case CacheControlRegister: Cpu.CacheControl = value; return;
                case TrapRegister: Cpu.TrapRegister = value & 0x3FC; return;
                case ExceptionEventRegister: Cpu.ExceptionEvent = value & 0xFFF; return;
                case InterruptEventRegister: Cpu.InterruptEvent = value & 0xFFF; return;
                case StoreQueue0AddressControl: Cpu.WriteStoreQueueAddressControl(0, value); return;
                case StoreQueue1AddressControl: Cpu.WriteStoreQueueAddressControl(1, value); return;
            }
        }
        uint physical = PhysicalAddress(address, size);
        if (size == sizeof(uint) && DreamcastPowerVr2.HandlesTileInput(physical))
        {
            Video.WriteTileWord(value);
            return;
        }
        if (DreamcastPowerVr2.HandlesVideoRam(physical))
        {
            if (size != 1)
                WriteLittleEndian(Video.VideoRam(physical, size), size, value);
            return;
        }
        if (_textureMemory.TryMap(physical, out uint textureAddress, out bool byteWrites))
        {
            if (size != 1 || byteWrites)
                WriteLittleEndian(Video.VideoRam(textureAddress, size), size, value);
            return;
        }
        if (DreamcastAica.HandlesWaveRam(physical))
        {
            WriteLittleEndian(Audio.WaveRam(physical, size), size, value);
            return;
        }
        if (DreamcastAicaRtc.Handles(physical))
        {
            _rtc.WriteRegister(physical, size, value);
            return;
        }
        if (DreamcastAica.HandlesControlRegister(physical))
        {
            Audio.WriteRegister(physical, size, value);
            return;
        }
        if (size == 4)
        {
            if (HollyChannel2Dma.Handles(physical))
            {
                _channel2Dma.WriteRegister(physical, value);
                return;
            }
            if (HollyPowerVrDma.Handles(physical))
            {
                _powerVrDma.WriteRegister(physical, value);
                return;
            }
            if (HollyMapleDma.Handles(physical))
            {
                _maple.WriteRegister(physical, value);
                return;
            }
            if (HollySortDma.Handles(physical))
            {
                _sortDma.WriteRegister(physical, value);
                return;
            }
            if (HollyBusControl.IsReservedZeroWrite(physical, value))
                return;
            if (HollyBusControl.Handles(physical))
            {
                _busControl.WriteRegister(physical, value);
                return;
            }
            if (HollyTextureMemory.HandlesRegister(physical))
            {
                _textureMemory.WriteRegister(physical, value);
                return;
            }
            if (DreamcastPowerVr2.HandlesRegister(physical))
            {
                Video.WriteRegister(physical, value);
                return;
            }
            if (physical == NormalInterruptStatus)
            {
                Video.AcknowledgeInterrupts(value);
                if ((value & GdDmaInterrupt) != 0)
                    DiscDma.AcknowledgeInterrupt();
                _g2Dma.AcknowledgeCompletion(value);
                if ((value & Channel2DmaInterrupt) != 0)
                    _channel2Dma.AcknowledgeInterrupt();
                if ((value & SortDmaInterrupt) != 0)
                    _sortDma.AcknowledgeCompletion();
                if ((value & PowerVrDmaInterrupt) != 0)
                    _powerVrDma.AcknowledgeCompletion();
                if ((value & MapleDmaInterrupt) != 0)
                    _maple.AcknowledgeCompletion();
                ObserveDmaInterrupts();
                return;
            }
            if (physical == ExternalInterruptStatus)
                return;
            if (physical == ErrorInterruptStatus)
            {
                Video.AcknowledgeErrors(value);
                _g2Dma.AcknowledgeErrors(value);
                if ((value & SortDmaParameterError) != 0)
                    _sortDma.AcknowledgeParameterError();
                _powerVrDma.AcknowledgeErrors(value);
                _maple.AcknowledgeErrors(value);
                return;
            }
            int maskIndex = InterruptMaskIndex(physical);
            if (maskIndex >= 0)
            {
                _interruptMasks[maskIndex] = value;
                return;
            }
            if (SegaGdRomDma.Handles(physical))
            {
                bool wasActive = DiscDma.IsActive;
                DiscDma.WriteRegister(physical, value);
                if (!wasActive && DiscDma.IsActive)
                    _dmaClockRemainder = 0;
                return;
            }
            if (HollyG2Dma.Handles(physical))
            {
                _g2Dma.WriteRegister(physical, value);
                return;
            }
        }
        if (SegaGdRomDrive.Handles(physical))
        {
            DiscDrive.WriteRegister(physical, size, value);
            return;
        }

        if (physical >= FlashBase && physical < FlashEnd)
        {
            if (size == 1)
                _flash.WriteByte((int)(physical - FlashBase), (byte)value);
            return;
        }

        // The mask ROM ignores writes while its chip select is active.
        if (physical <= BootRomSize - size)
            return;

        Span<byte> destination = MainRam(physical, address, size);
        _ramCodeVersions[RamPage(physical)]++;
        WriteLittleEndian(destination, size, value);
    }

    private static void WriteLittleEndian(Span<byte> destination, int size, uint value)
    {
        switch (size)
        {
            case 1: destination[0] = (byte)value; break;
            case 2: BinaryPrimitives.WriteUInt16LittleEndian(destination, (ushort)value); break;
            case 4: BinaryPrimitives.WriteUInt32LittleEndian(destination, value); break;
        }
    }

    private static uint OnChipAddress(uint address) => address < 0xC0000000 || address >= 0xFF000000
        ? address & PhysicalMask
        : address;

    private static int InterruptMaskIndex(uint physical) => physical switch
    {
        0x005F6910 => 0,
        0x005F6914 => 1,
        0x005F6918 => 2,
        0x005F6920 => 3,
        0x005F6924 => 4,
        0x005F6928 => 5,
        0x005F6930 => 6,
        0x005F6934 => 7,
        0x005F6938 => 8,
        _ => -1
    };

    private static uint PhysicalAddress(uint address, int size)
    {
        if ((address & (uint)(size - 1)) != 0)
            throw new NotSupportedException($"Dreamcast unaligned SH-4 bus access at {address:X8}.");
        if (address >= 0xC0000000)
            throw new NotSupportedException($"Dreamcast SH-4 address space {address:X8} is not implemented.");
        return address & PhysicalMask;
    }

    private static int RamPage(uint physical) => (int)(physical & (MainRamSize - 1)) / ISh4Bus.CodePageSize;

    private bool WriteGdDmaBurst(uint physical, ReadOnlySpan<byte> data)
    {
        if (physical < MainRamBase || physical >= MainRamEnd)
            return false;
        data.CopyTo(MainRam(physical, physical, data.Length));
        _ramCodeVersions[RamPage(physical)]++;
        return true;
    }

    private bool CopyAicaDmaBurst(uint systemAddress, uint waveAddress, int length, bool toSystem)
    {
        if (systemAddress < MainRamBase || systemAddress >= MainRamEnd
            || !DreamcastAica.HandlesWaveRam(waveAddress))
            return false;

        Span<byte> wave = Audio.WaveRam(waveAddress, length);
        if (toSystem)
        {
            wave.CopyTo(MainRam(systemAddress, systemAddress, length));
            _ramCodeVersions[RamPage(systemAddress)]++;
        }
        else
        {
            MainRam(systemAddress, systemAddress, length).CopyTo(wave);
        }
        return true;
    }

    private uint ReadMapleRamWord(uint address) =>
        BinaryPrimitives.ReadUInt32LittleEndian(MainRam(address, address, sizeof(uint)));

    private void WriteMapleResponse(uint address, ReadOnlySpan<byte> response)
    {
        // Aligned response buffers are smaller than a page, but may cross a page or RAM mirror.
        int firstLength = Math.Min(response.Length, ISh4Bus.CodePageSize - (int)(address % ISh4Bus.CodePageSize));
        WriteGdDmaBurst(address, response[..firstLength]);
        if (firstLength != response.Length)
            WriteGdDmaBurst(address + (uint)firstLength, response[firstLength..]);
    }

    private bool CopyPowerVrDmaBurst(uint ramAddress, uint pvrAddress, bool toRam)
    {
        const int count = HollyPowerVrDma.BurstBytes;
        uint lastPvrWord = pvrAddress + count - sizeof(uint);
        if (ramAddress < MainRamBase || ramAddress >= MainRamEnd)
            return false;
        bool isVram = DreamcastPowerVr2.HandlesVideoRam(pvrAddress) && DreamcastPowerVr2.HandlesVideoRam(lastPvrWord);
        if (!isVram && !(pvrAddress >= 0x005F9000 && lastPvrWord < 0x005FA000))
            return false;

        Span<byte> ramBurst = MainRam(ramAddress, ramAddress, count);
        for (int offset = 0; offset < count; offset += sizeof(uint))
        {
            uint address = pvrAddress + (uint)offset;
            if (toRam)
            {
                uint value = isVram
                    ? BinaryPrimitives.ReadUInt32LittleEndian(Video.VideoRam(address, sizeof(uint)))
                    : Video.ReadRegister(address);
                BinaryPrimitives.WriteUInt32LittleEndian(ramBurst[offset..], value);
            }
            else
            {
                uint value = BinaryPrimitives.ReadUInt32LittleEndian(ramBurst[offset..]);
                if (isVram)
                    BinaryPrimitives.WriteUInt32LittleEndian(Video.VideoRam(address, sizeof(uint)), value);
                else
                    Video.WriteRegister(address, value);
            }
        }
        if (toRam)
            _ramCodeVersions[RamPage(ramAddress)]++;
        return true;
    }

    private void SubmitSortDmaBurst(ReadOnlySpan<byte> burst) => Video.SubmitTileBurst(burst);

    private bool CopyChannel2DmaBurst(uint source, uint destination)
    {
        uint physical = source & PhysicalMask;
        const int count = Sh4DmaController.DirectBurstSize;
        if (physical < MainRamBase || physical >= MainRamEnd || (physical & (count - 1)) != 0)
            return false;

        ReadOnlySpan<byte> burst = MainRam(physical, source, count);
        if (DreamcastPowerVr2.HandlesYuvInput(destination))
        {
            Video.SubmitYuvBurst(burst);
            return true;
        }
        if (DreamcastPowerVr2.HandlesTileInput(destination))
        {
            Video.SubmitTileBurst(burst);
            return true;
        }
        if (!_textureMemory.TryMap(destination, out uint aperture, out _))
            return false;

        // A 64-bit aperture interleaves banks per word. A full span there would use the wrong bank order.
        for (int offset = 0; offset < count; offset += sizeof(uint))
            burst.Slice(offset, sizeof(uint)).CopyTo(Video.VideoRam(aperture + (uint)offset, sizeof(uint)));
        return true;
    }

    private Span<byte> MainRam(uint physical, uint address, int size)
    {
        int offset = (int)(physical & (MainRamSize - 1));
        if (physical < MainRamBase || physical >= MainRamEnd || offset > MainRamSize - size)
            throw new NotSupportedException($"Dreamcast bus address {address:X8} is not implemented.");
        return _ram.AsSpan(offset, size);
    }
}
