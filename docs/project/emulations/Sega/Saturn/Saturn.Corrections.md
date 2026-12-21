# Saturn - corrections de compilation

## Corrections faites

CS8602/CS8604 : les delegates sont enregistres avant affectation des bus et CPU, puis appeles apres leur creation. Des methodes de raccordement nommees remplacent les lambdas capturant ces champs pendant le constructeur. Aucune suppression de controle nullable, aucun ordre de creation modifie.

### Saturn/Saturn.Machine.cs

Code remplacé
```csharp
using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnMachine : IDisposable
{
    internal sealed record MemoryConnections(
        SaturnMemory Memory,
        SaturnCartridge Cartridge);

    internal sealed record CdInitialization(
        SaturnCartridge.CartridgeType CartridgeType,
        int CoreId,
        string? ImagePath,
        string? MpegPath,
        string? ModemIp,
        string? ModemPort,
        Action<string> ReportInitializationError,
        Func<string?, string?, int> InitializeNetlink,
        Action DeinitializeNetlink,
        Func<string?, string?, int> InitializeJapaneseModem,
        Action DeinitializeJapaneseModem,
        Action<uint> ExecuteNetlink,
        Action<uint> ExecuteJapaneseModem);

    internal sealed record Connections(
        Action<uint, uint> NotifySh2Write,
        CdInitialization Cd,
        SaturnMpegCard MpegCard,
        SaturnScspHost.Connections Scsp,
        SaturnPeripheral Peripheral,
        Action MarkFramePolled,
        Action DoMovie,
        Func<int> FrameCounter,
        Func<bool> MovieActive,
        Action ApplyCheats,
        Action FlushBackups,
        Action FlushTsunami);

    private const int TimingBits = 20;
    private const uint TimingMask = (1u << TimingBits) - 1;
    private const int ScspFractionalBits = 20;

    private readonly Connections _connections;
    private readonly SaturnMemory _memory;
    private readonly Sh7095 _master;
    private readonly Sh7095 _slave;
    private readonly SaturnCpuExternalBus _masterMemory;
    private readonly SaturnCpuExternalBus _slaveMemory;
    private readonly ISh7034? _sh7034;
    private readonly SaturnCdDrive? _cdDrive;
    private readonly Ygr019a? _ygr;
    private readonly SaturnCdAudio _cdAudio;
    private readonly SaturnScspHost _scspHost;
    private readonly SaturnBios<SaturnChipBiosCpu, SaturnChipBiosMemory>? _biosEmulator;
    private readonly bool _emulateBios;
    private readonly bool _useCdBlockLle;
    private readonly bool _useNewScsp;
    private readonly bool _useScsp2;
    private readonly bool _useQuickLoad;
    private bool _slaveRunning;
    private int _decilineCount;
    private int _maxLineCount;
    private int _sh2FrequencyType;
    private uint _decilineStop;
    private uint _decilineUsec;
    private uint _sh2CycleFrac;
    private uint _usecFrac;
    private uint _savedCenticycles;
    private uint _savedM68kCycles;
    private uint _savedScspCycles;
    private uint _savedSh1Cycles;
    private uint _savedCddCycles;

    public SaturnMachine(
        Connections connections,
        MemoryConnections memory,
        SmpcRegion region,
        bool clockSync,
        uint baseTime,
        bool? pal,
        Stream? bios,
        bool useSh2Cache,
        bool useSh2DmaTiming,
        bool useCdBlockLle,
        bool useScuDmaTiming,
        bool useNewScsp,
        bool useThreads = false,
        int numThreads = 1,
        Stream? backupRam = null,
        Stream? sh1Rom = null,
        bool useQuickLoad = false,
        bool useScsp2 = false,
        ScspEngine? scspEngine = null,
        bool useDspDynarec = false,
        bool useScuDspDynarec = false,
        bool useSoundCpuDynarec = false,
        bool useCpuDynarec = false,
        bool useCpuThreads = false)
    {
        _useCpuWorkers = useCpuThreads;
        _cpuBusGate = useCpuThreads ? new object() : null;
        _connections = connections;
        _memory = memory.Memory;
        _emulateBios = bios is null;
        _useCdBlockLle = useCdBlockLle;
        ScspEngine engine = scspEngine ?? (useScsp2 ? ScspEngine.Scsp2 : useNewScsp ? ScspEngine.Pipeline : ScspEngine.Legacy);
        useScsp2 = engine == ScspEngine.Scsp2;
        _useNewScsp = engine != ScspEngine.Legacy;
        _useScsp2 = useScsp2;
        _useQuickLoad = useQuickLoad;
        if (!_memory.LoadBackupRam(backupRam))
            _memory.FormatBackupRam();
        _memory.BackupRamWritten = false;

        Scu = new Scu(
            new SaturnScuBus(new Sh2MemoryHandlers(
                address => _masterMemory.Read8(address), (address, value) => _masterMemory.Write8(address, value),
                address => _masterMemory.Read16(address), (address, value) => _masterMemory.Write16(address, value),
                address => _masterMemory.Read32(address), (address, value) => _masterMemory.Write32(address, value)),
                (address, size) => _masterMemory.ShouldWaitForRead(address, 1 << size),
                connections.NotifySh2Write, SendMasterInterrupt),
            useCdBlockLle || useScuDmaTiming);

        CdInitialization cd = connections.Cd;
        var drive = new SaturnDiscDrive();
        CdBlock = new SaturnCdBlock(new SaturnCdBlock.Connections(
            [SaturnDiscDrive.Empty, drive.Media],
            SaturnDiscDrive.Empty,
            cd.ReportInitializationError, RecheckCdRegion,
            cd.InitializeNetlink, cd.DeinitializeNetlink,
            cd.InitializeJapaneseModem, cd.DeinitializeJapaneseModem,
            cd.ExecuteNetlink, cd.ExecuteJapaneseModem, ReceiveCdda, ClearCdda, _useCdBlockLle ? static _ => { } : Scu.SetCdInterruptLine));
        _cdAudio = new SaturnCdAudio(useScsp2, CdBlock.SetAudioPlaying, CdBlock.SetTiming);
        bool initialized = false;
        try
        {
            Scu.DspExecutionMode = !useScuDspDynarec
                ? ScuDspExecutionMode.Interpreter
                : RuntimeInformation.ProcessArchitecture switch
                {
                    Architecture.X64 => ScuDspExecutionMode.X64,
                    Architecture.X86 => ScuDspExecutionMode.X86,
                    Architecture.Arm64 => ScuDspExecutionMode.Arm64,
                    _ => throw new PlatformNotSupportedException()
                };
            SaturnYgrBus? ygr = null;
            if (_useCdBlockLle)
            {
                if (sh1Rom is null || !_memory.LoadSh1Rom(sh1Rom))
                    throw new InvalidDataException("Failed to load the Saturn SH-1 ROM.");

                if (!string.IsNullOrEmpty(cd.MpegPath))
                {
                    using Stream mpegRom = File.OpenRead(cd.MpegPath);
                    if (!_memory.LoadMpegRom(mpegRom))
                        throw new InvalidDataException("Failed to load the Saturn MPEG ROM.");
                }

                var ygrChip = new Ygr019a(
                    () => _sh7034!.SendInterrupt(
                        SaturnYgrBus.CommandInterruptVector,
                        (_sh7034!.Iprb >> SaturnYgrBus.CommandInterruptPriorityShift)
                            & SaturnYgrBus.InterruptPriorityMask),
                    () => _sh7034!.SendInterrupt(
                        SaturnYgrBus.CdInterruptVector,
                        _sh7034!.Iprb & SaturnYgrBus.InterruptPriorityMask),
                    Scu.SetCdInterruptLine);
                _ygr = ygrChip;
                ygr = new SaturnYgrBus(ygrChip,
                    connections.MpegCard.ReadWord, connections.MpegCard.WriteWord);
                _sh7034 = _memory.CreateSh7034(ygr);
                _sh7034.UseDynarec = useCpuDynarec;
                connections.MpegCard.ConnectSh1(_sh7034);
                _cdDrive = new SaturnCdDrive(CdBlock, _sh7034, _memory, ygrChip, ReceiveCdda);
            }

            if (CdBlock.Initialize((int)cd.CartridgeType, cd.CoreId, cd.ImagePath, cd.MpegPath, cd.ModemIp, cd.ModemPort) != 0)
                throw new InvalidOperationException("Failed to initialize the Saturn CD block.");

            _scspHost = new SaturnScspHost(connections.Scsp,
                new Scsp.RegisterConnections(Scu.SendSoundRequest, connections.Scsp.NextRandom)
                {
                    ReadExternalSample = _cdAudio.ReadSample,
                    ReadExternalBlock = _cdAudio.ReadBlock,
                    ReleaseExternalBlock = _cdAudio.CompleteRead,
                }, engine, useThreads);
            Scsp = _scspHost.Chip;
            _scspHost.UseDspDynarec = useDspDynarec;
            _scspHost.UseSoundCpuDynarec = useSoundCpuDynarec;
            if (useScsp2) _scspHost.SetFrameAccurate(true);

            Video = new SaturnVideoSoftware();
            Vdp1 = new Vdp1(Video, Scu.SendDrawEnd);
            Vdp2 = new Vdp2(new Vdp2.Connections(
                () => LineCount, CompleteVideoFrame, BeginVideoFrame,
                SendVideoVBlankIn, SendVideoHBlankIn, Scu.SendVBlankOut));

            _smpcRegion = region;
            DateTime rtcTime = connections.MovieActive()
                ? new DateTime(1998, 1, 1, 12, 0, 0).AddSeconds(connections.FrameCounter() / 60)
                : clockSync && baseTime != 0
                    ? DateTimeOffset.FromUnixTimeSeconds(baseTime).LocalDateTime
                    : DateTime.Now;
            Smpc = new Smpc(new SaturnSmpcBus(
                StartSlave, StopSlave, _scspHost.StartSoundCpu, _scspHost.StopSoundCpu,
                Vdp1.Reset, Vdp2.Reset, ResetScu, ResetScsp, SendMasterNmi,
                Scu.SendSystemManager,
                () => SaturnPeripheral.Flush(connections.Peripheral.Port1),
                () => SaturnPeripheral.Flush(connections.Peripheral.Port2),
                connections.MarkFramePolled, ChangeTiming, () => { },
                SetCdRunning, () => _smpcResetRequested = true,
                connections.Peripheral.Port1, connections.Peripheral.Port2), region, rtcTime);

            var cartridgeHandlers = CreateCartridgeHandlers(memory.Cartridge);
            var peripherals = new SaturnMemory.Peripherals(
                    Smpc, CdBlock, ygr,
                    new Sh2MemoryHandlers(
                        _scspHost.SoundRamReadByte, _scspHost.SoundRamWriteByte,
                        _scspHost.SoundRamReadWord, _scspHost.SoundRamWriteWord,
                        _scspHost.SoundRamReadLong, _scspHost.SoundRamWriteLong),
                    new Sh2MemoryHandlers(
                        _scspHost.ReadByte, _scspHost.WriteByte, _scspHost.ReadWord, _scspHost.WriteWord,
                        _scspHost.ReadLong, _scspHost.WriteLong),
                    Vdp1, Vdp2, Scu, Scsp, _scspHost.SynchronizeSoundCpu);
            _masterMemory = _memory.CreateExternalCpuBus(cartridgeHandlers, peripherals,
                CaptureMasterCpu, CaptureSlaveCpu, static (_, _) => 0, static _ => { },
                static () => ulong.MaxValue, static () => int.MaxValue,
                static _ => -1, static (_, _) => { },
                _ => HandleCpuBios(_master, false), AcknowledgeMasterInterrupt, _cpuBusGate);
            _slaveMemory = _memory.CreateExternalCpuBus(cartridgeHandlers, peripherals,
                CaptureMasterCpu, CaptureSlaveCpu, static (_, _) => 0, static _ => { },
                static () => ulong.MaxValue, static () => int.MaxValue,
                static _ => -1, static (_, _) => { },
                _ => HandleCpuBios(_slave, true), AcknowledgeSlaveInterrupt, _cpuBusGate);
            if (bios is not null && !_memory.LoadBios(bios))
                throw new InvalidDataException("Failed to load the Saturn BIOS.");
            _master = new Sh7095(_masterMemory, false)
            {
                UseDynarec = useCpuDynarec,
                UseDmaTiming = useCdBlockLle || useSh2DmaTiming,
                MemoryMode = useCdBlockLle || useSh2Cache ? Sh7095MemoryMode.Cached : Sh7095MemoryMode.DirectMapped,
                DmaWriteCompleted = connections.NotifySh2Write,
            };
            _slave = new Sh7095(_slaveMemory, true)
            {
                UseDynarec = useCpuDynarec,
                UseDmaTiming = useCdBlockLle || useSh2DmaTiming,
                MemoryMode = useCdBlockLle || useSh2Cache ? Sh7095MemoryMode.Cached : Sh7095MemoryMode.DirectMapped,
                DmaWriteCompleted = connections.NotifySh2Write,
            };
            _memory.InitializeExternalCpuPeripherals(_masterMemory, peripherals, _sh7034,
                connections.NotifySh2Write, () => _master.DivisionInterruptPriority);
            PublishMasterInterrupt();
            PublishSlaveInterrupt();
            SetVideoFormat(pal ?? (((byte)region & 0x08) != 0));
            ChangeTiming(0);
            if (_emulateBios && _useCdBlockLle)
                throw new InvalidOperationException("The Saturn CD block LLE requires a real BIOS.");

            if (_emulateBios)
            {
                _biosEmulator = new SaturnBios<SaturnChipBiosCpu, SaturnChipBiosMemory>(_memory, () => memory.Cartridge.CartridgeId,
                    memory.Cartridge.FormatBackup, Smpc, connections.FlushBackups);
            }

            Reset();
            if (pal is null)
            {
                bool detectedPal = ((byte)Smpc.RegionId & 0x08) != 0;
                if (IsPal != detectedPal)
                    SetVideoFormat(detectedPal);
            }

            if (useThreads)
            {
                int count = Math.Max(numThreads, 1);
                Video.SetVdp1ThreadEnable(count != 1);
                Video.SetNumLayerThreads(count);
                Video.SetNumPriorityThreads(count);
            }
            else
            {
                Video.SetVdp1ThreadEnable(false);
                Video.SetNumLayerThreads(0);
                Video.SetNumPriorityThreads(0);
            }
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    public void Dispose()
    {
        try { CloseCpuWorkers(); }
        finally { DisposeMachineResources(); }
    }

    private void DisposeMachineResources()
    {
        try
        {
            try { _master?.Dispose(); }
            finally
            {
                try { _slave?.Dispose(); }
                finally { _sh7034?.Dispose(); }
            }
        }
        finally
        {
            try { CdBlock.Dispose(); }
            finally
            {
                try { _scspHost?.Dispose(); }
                finally
                {
                    try { Video?.Dispose(); }
                    finally { Scu?.Dispose(); }
                }
            }
        }
    }

    public SaturnCdBlock CdBlock { get; }
    public Scu Scu { get; }
    public Scsp Scsp { get; }
    public SaturnVideoSoftware Video { get; }
    public Vdp1 Vdp1 { get; }
    public Vdp2 Vdp2 { get; }
    public Smpc Smpc { get; }
    public int LineCount { get; private set; }
    public bool IsPal { get; private set; }
    public bool DecilineMode { get; set; } = true;
    public bool PlayingSsf { get; set; }

    public void ChangeDisc(string? imagePath)
    {
        if (CdBlock.ChangeMedia(imagePath) != 0)
            throw new InvalidDataException("Failed to change the Saturn CD drive.");

        if (imagePath is not null && _emulateBios)
        {
            CdBlock.GetInitialProgram(false);
            if (!QuickLoadGame())
                throw new InvalidDataException("Failed to load the Saturn game with the emulated BIOS.");
        }
    }

    public bool BackupRamWritten => _memory.BackupRamWritten;

    public void SaveBackupRam(Stream output)
    {
        if (!_memory.SaveBackupRam(output))
            throw new IOException("Failed to save Saturn backup RAM.");

        _memory.BackupRamWritten = false;
    }

    private readonly SmpcRegion _smpcRegion;
    private bool _smpcResetRequested;
    private bool _smpcCdRunning = true;

    private void SetCdRunning(bool running)
    {
        if (!running)
            CdBlock.Reset();
        _smpcCdRunning = running;
    }

    private void RecheckCdRegion()
    {
        if (Smpc is null)
            return;
        var region = _smpcRegion;
        if (region == SmpcRegion.AutoDetect)
        {
            region = (SmpcRegion)CdBlock.GetRegionId();
            if (region == SmpcRegion.AutoDetect)
                region = SmpcRegion.Japan;
        }
        else
            CdBlock.GetInitialProgram(false);
        Smpc.SetRegion(region);
    }

    private void ReceiveCdda(ReadOnlySpan<byte> sector) => _cdAudio.ReceiveCdda(sector);

    private void ResetScsp()
    {
        _scspHost.Reset();
        if (_useScsp2) _cdAudio.Clear();
    }

    private void ClearCdda()
    {
        if (_useScsp2) _scspHost?.SynchronizeSoundCpu();
        _cdAudio?.Clear();
    }

    public void ReceiveMpeg(ReadOnlySpan<byte> samples) => _cdAudio.ReceiveMpeg(samples);

    public void Reset()
    {
        PlayingSsf = false;
        ResetNoLoad();
        if ((_useQuickLoad || _emulateBios) && !QuickLoadGame())
        {
            if (_emulateBios)
                throw new InvalidDataException("Failed to load the Saturn game with the emulated BIOS.");
            ResetNoLoad();
        }
    }

    private void SpeedySetup()
    {
        if (_biosEmulator is { } biosEmulator)
            biosEmulator.Initialize(new SaturnChipBiosMemory(_master));
        else
        {
            for (uint i = 0; i < 0x210; i += 4)
                _masterMemory.Write32(0x06000000 + i,
                    _masterMemory.Read32(0x00000600 + i));
            for (uint i = 0; i < 0x8E0; i += 4)
                _masterMemory.Write32(0x06000220 + i,
                    _masterMemory.Read32(0x00000820 + i));
            for (uint i = 0; i < 0x700; i += 4)
                _masterMemory.Write32(0x06001100 + i,
                    _masterMemory.Read32(0x00001100 + i));

            _masterMemory.Write32(0x06000234, 0x000002AC);
            _masterMemory.Write32(0x06000238, 0x000002BC);
            _masterMemory.Write32(0x0600023C, 0x00000350);
            _masterMemory.Write32(0x06000240, 0x32524459);
            _masterMemory.Write32(0x0600024C, 0);
            _masterMemory.Write32(0x06000268, _masterMemory.Read32(0x00001344));
            _masterMemory.Write32(0x0600026C, _masterMemory.Read32(0x00001348));
            _masterMemory.Write32(0x0600029C, _masterMemory.Read32(0x00001354));
            _masterMemory.Write32(0x060002C4, _masterMemory.Read32(0x00001104));
            _masterMemory.Write32(0x060002C8, _masterMemory.Read32(0x00001108));
            _masterMemory.Write32(0x060002CC, _masterMemory.Read32(0x0000110C));
            _masterMemory.Write32(0x060002D0, _masterMemory.Read32(0x00001110));
            _masterMemory.Write32(0x060002D4, _masterMemory.Read32(0x00001114));
            _masterMemory.Write32(0x060002D8, _masterMemory.Read32(0x00001118));
            _masterMemory.Write32(0x060002DC, _masterMemory.Read32(0x0000111C));
            _masterMemory.Write32(0x06000328, 0x000004C8);
            _masterMemory.Write32(0x0600032C, 0x00001800);
            for (uint i = 0; i < 0x80; i += 4)
                _masterMemory.Write32(0x06000A00 + i, 0x0600083C);
        }

        CdBlock.SetupQuickLoad();
        SaturnChipBiosCpu registers = new(_master);
        for (int i = 0; i < 15; i++)
            registers[i] = 0;
        registers[15] = 0x06002000;
        registers.StatusRegister = 0;
        registers.GBR = 0;
        registers.VBR = 0x06000000;
        registers.MultiplyAccumulatorHigh = 0;
        registers.MultiplyAccumulatorLow = 0;
        registers.PR = 0;

        Scu.SetupQuickLoad();
        Smpc.SetupQuickLoad();

        ref Vdp1Registers vdp1 = ref Vdp1.Registers;
        vdp1.EDSR = 3;
        vdp1.LocalX = 160;
        vdp1.LocalY = 112;
        vdp1.SystemClipX2 = 319;
        vdp1.SystemClipY2 = 223;

        ref Vdp2Registers vdp2 = ref Vdp2.Registers;
        vdp2 = default;
        vdp2.TVMD = 0x8000;
        vdp2.TVSTAT = 0x020A;
        vdp2.CYCA0L = 0x0F44;
        vdp2.CYCA0U = 0xFFFF;
        vdp2.CYCA1L = 0xFFFF;
        vdp2.CYCA1U = 0xFFFF;
        vdp2.CYCB0L = 0xFFFF;
        vdp2.CYCB0U = 0xFFFF;
        vdp2.CYCB1L = 0xFFFF;
        vdp2.CYCB1U = 0xFFFF;
        vdp2.BGON = 0x0001;
        vdp2.PNCN0 = 0x8000;
        vdp2.MPABN0 = 0x0303;
        vdp2.MPCDN0 = 0x0303;
        vdp2.ZMXN0.All = 0x00010000;
        vdp2.ZMYN0.All = 0x00010000;
        vdp2.ZMXN1.All = 0x00010000;
        vdp2.ZMYN1.All = 0x00010000;
        vdp2.BKTAL = 0x4000;
        vdp2.SPCTL = 0x0020;
        vdp2.PRINA = 0x0007;
        vdp2.CLOFEN = 0x0001;
        vdp2.COAR = 0x0200;
        vdp2.COAG = 0x0200;
        vdp2.COAB = 0x0200;
    }

    private bool QuickLoadGame()
    {
        CdBlock.SelectQuickLoadPartition();
        if (!CdBlock.ReadQuickLoadSector(150, out ReadOnlySpan<byte> buffer))
            return false;

        uint size;
        uint address;
        try
        {
            SpeedySetup();
            if (!buffer[..15].SequenceEqual("SEGA SEGASATURN"u8))
                return false;
            size = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xE0..]);
            address = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xF0..]);
        }
        finally
        {
            CdBlock.ReleaseQuickLoadSector();
        }

        uint blocks = (size >> 11) + ((size & 0x7FF) != 0 ? 1u : 0u);
        for (uint i = 0; i < blocks; i++)
        {
            if (!CdBlock.ReadQuickLoadSector(150 + i, out buffer))
                return false;
            try
            {
                uint length = Math.Min(size, 2048u);
                for (uint j = 0; j < length; j++)
                    _masterMemory.Write8(0x06002000 + i * 0x800 + j, buffer[(int)j]);
                size = unchecked(size - 2048);
            }
            finally
            {
                CdBlock.ReleaseQuickLoadSector();
            }
        }
        _connections.NotifySh2Write(0x06002000, blocks << 11);

        if (!CdBlock.ReadQuickLoadSector(166, out buffer))
            return false;
        uint lba;
        try
        {
            if (SaturnCdBlock.ReadQuickLoadDirectoryRecord(buffer[0x9C..], out lba, out _) == 0)
                return false;
        }
        finally
        {
            CdBlock.ReleaseQuickLoadSector();
        }

        if (!CdBlock.ReadQuickLoadSector(lba + 150, out buffer))
            return false;
        try
        {
            for (int i = 0; i < 3; i++)
            {
                int length = SaturnCdBlock.ReadQuickLoadDirectoryRecord(buffer, out lba, out size);
                if (length == 0)
                    return false;
                buffer = buffer[length..];
            }
        }
        finally
        {
            CdBlock.ReleaseQuickLoadSector();
        }

        blocks = (size >> 11) + ((size & 0x7FF) != 0 ? 1u : 0u);
        for (uint i = 0; i < blocks; i++)
        {
            if (!CdBlock.ReadQuickLoadSector(150 + lba + i, out buffer))
                return false;
            try
            {
                uint length = Math.Min(size, 2048u);
                for (uint j = 0; j < length; j++)
                    _masterMemory.Write8(address + i * 0x800 + j, buffer[(int)j]);
                size = unchecked(size - 2048);
            }
            finally
            {
                CdBlock.ReleaseQuickLoadSector();
            }
        }
        _connections.NotifySh2Write(address, blocks << 11);

        _master.ProgramCounter = 0x06002E00;
        _master[15] = CdBlock.GetMasterStackAddress();
        return true;
    }

    public void ResetNoLoad()
    {
        CloseCpuWorkers();
        _masterSignals.Clear();
        _masterPendingInterrupts.Clear();
        _masterCpuBudget.Reset();
        _master.Reset();
        StopSlave();
        _memory.ClearWorkRam();

        _sh7034?.ResetCpu();
        _ygr?.Reset();
        CdBlock.Reset();
        ResetScu();
        ResetScsp();
        Vdp1.Reset();
        Vdp2.Reset();
        RecheckCdRegion();
        Smpc.Reset();
        _smpcCdRunning = true;

        _master.Reset();
        if (_useCdBlockLle)
        {
            _sh7034!.Initialize();
            _cdDrive!.Reset();
            _connections.MpegCard.Initialize();
            _sh7034!.PowerOnCpu();
        }
    }

    private void ResetScu()
    {
        Scu.Reset();

        if (_ygr is not null)
            _ygr.SynchronizeHostInterrupt();
        else
            CdBlock.UpdateInterruptLine();
    }

    public void ResetButton() => Smpc.ResetButton();

    private void StartSlave()
    {
        if (_slaveWorker is { } worker) worker.InvokeOwner(_ => StartSlaveCore());
        else StartSlaveCore();
    }

    private void StartSlaveCore()
    {
        if (_emulateBios)
        {
            _slave.Write32(0xFFFFFFE0, 0xA55A03F1);
            _slave.Write32(0xFFFFFFE4, 0xA55A00FC);
            _slave.Write32(0xFFFFFFE8, 0xA55A5555);
            _slave.Write32(0xFFFFFFEC, 0xA55A0070);

            _slave.Write16(0xFFFFFEE0, 0x0000);
            _slave.Write16(0xFFFFFEE2, 0x0000);
            _slave.Write16(0xFFFFFE60, 0x0F00);
            _slave.Write16(0xFFFFFE62, 0x6061);
            _slave.Write16(0xFFFFFE64, 0x6263);
            _slave.Write16(0xFFFFFE66, 0x6465);
            _slave.Write16(0xFFFFFE68, 0x6600);
            _slave.Write16(0xFFFFFEE4, 0x6869);
            _slave.Write32(0xFFFFFFA8, 0x0000006C);
            _slave.Write32(0xFFFFFFA0, 0x0000006D);
            _slave.Write32(0xFFFFFF0C, 0x0000006E);
            _slave.Write32(0xFFFFFE10, 0x00000081);

            SaturnChipBiosCpu registers = new(_slave);
            registers[15] = CdBlock.GetSlaveStackAddress();
            registers.VBR = 0x06000400;
            registers.PC = _masterMemory.Read32(0x06000250);
            if (_masterMemory.Read32(0x060002AC) != 0)
                registers[15] = _masterMemory.Read32(0x060002AC);
        }
        else
        {
            _slave.Reset();
        }

        _slaveRunning = true;
    }

    private void StopSlave()
    {
        if (_slaveWorker is { } worker) worker.InvokeOwner(_ => StopSlaveCore());
        else StopSlaveCore();
    }

    private void StopSlaveCore()
    {
        _slaveSignals.Clear();
        _slavePendingInterrupts.Clear();
        _slaveCpuBudget.Reset();
        _slave.Reset();
        _slaveRunning = false;
    }

    internal long ProcessorClockHz => (long)Math.Round(Sh2Frequency(_sh2FrequencyType));

    private double Sh2Frequency(int frequencyType)
    {
        double frequencyBase = IsPal ? 28437500.0 : (39375000.0 / 11.0) * 8.0;
        double frequencyMultiplier = frequencyType == 0 ? 15.0 / 16.0 : 1.0;
        return frequencyBase * frequencyMultiplier;
    }

    private void ChangeTiming(int frequencyType)
    {
        double shiftedFrequency = Sh2Frequency(frequencyType) * (1 << TimingBits);
        double shiftedUsec = 1.0e6 * (1 << TimingBits);
        double decilineTime = IsPal ? 1.0 / 50 / 313 / 10 : 1.0 / (60 / 1.001) / 263 / 10;

        _decilineCount = 0;
        LineCount = 0;
        _sh2FrequencyType = frequencyType;
        _decilineStop = (uint)(shiftedFrequency * decilineTime + 0.5);
        _sh2CycleFrac = 0;
        _decilineUsec = (uint)(shiftedUsec * decilineTime + 0.5);
        _usecFrac = 0;
    }

    private static uint GetCyclesPerLineDivision(uint clock, uint frames, uint lines, uint divisionsPerLine)
        => (uint)(((ulong)(clock / frames) << ScspFractionalBits) / (lines * divisionsPerLine));

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private void LatchGunCoordinates(ReadOnlySpan<byte> port)
    {
        if (port[0] != SaturnInputConstants.GunHeader || port[1] != (byte)SaturnPeripheralId.Gun)
            return;

        Vdp2.SendExternalLatch(
            BinaryPrimitives.ReadUInt16BigEndian(port.Slice(SaturnInputConstants.GunHorizontalOffset, sizeof(ushort))),
            BinaryPrimitives.ReadUInt16BigEndian(port.Slice(SaturnInputConstants.GunVerticalOffset, sizeof(ushort))));
    }

    public void ExecuteFrame()
    {
        bool oneFrameExecuted = false;
        uint cyclesIncrement = DecilineMode ? _decilineStop : _decilineStop * 10;
        uint usecIncrement = DecilineMode ? _decilineUsec : _decilineUsec * 10;

        uint m68kCycles = 0;
        uint m68kCenticycles = 0;
        uint m68kCyclesPerDeciline = 0;
        uint scspCyclesPerDeciline = 0;
        uint sh1CyclesPerDeciline = 0;
        uint cddCyclesPerDeciline = 0;
        uint lines = IsPal ? 313u : 263u;
        uint frames = IsPal ? 50u : 60u;

        if (_useCdBlockLle)
        {
            sh1CyclesPerDeciline = GetCyclesPerLineDivision(20_000_000, frames, lines, 10);
            cddCyclesPerDeciline = GetCyclesPerLineDivision(1_000_000, frames, lines, 10);
        }

        if (!_useScsp2 && _useNewScsp)
        {
            scspCyclesPerDeciline = GetCyclesPerLineDivision(44100 * 512, frames, lines, 10);
            m68kCyclesPerDeciline = GetCyclesPerLineDivision(44100 * 256, frames, lines, 10);
        }
        else if (IsPal)
        {
            m68kCycles = DecilineMode ? 72u : 722u;
            m68kCenticycles = DecilineMode ? 20u : 0;
        }
        else
        {
            m68kCycles = DecilineMode ? 71u : 716u;
            m68kCenticycles = DecilineMode ? 62u : 20u;
        }

        _connections.DoMovie();

        while (!oneFrameExecuted)
        {
            if (DecilineMode)
            {
                _sh2CycleFrac += cyclesIncrement;
                uint sh2Cycles = (_sh2CycleFrac >> (TimingBits + 1)) << 1;
                _sh2CycleFrac &= (TimingMask << 1) | 1;

                if (!PlayingSsf)
                {
                    ExecuteCpuPair(sh2Cycles);
                }
                if (_useScsp2)
                    _scspHost.ExecuteNewScsp(1);
                _decilineCount++;
                if (_decilineCount == 9)
                    Vdp2.HBlankIn();

                Scu.Execute(sh2Cycles);
            }
            else
            {
                uint decilineCycles = _decilineStop >> TimingBits;
                _sh2CycleFrac += cyclesIncrement;
                uint sh2Cycles = (_sh2CycleFrac >> (TimingBits + 1)) << 1;
                _sh2CycleFrac &= (TimingMask << 1) | 1;

                if (!PlayingSsf)
                {
                    ExecuteCpuPair(sh2Cycles - decilineCycles);
                }
                Vdp2.HBlankIn();
                if (!PlayingSsf)
                {
                    ExecuteCpuPair(decilineCycles);
                }
                if (_useScsp2)
                    _scspHost.ExecuteNewScsp(10);
                Scu.Execute(sh2Cycles);
            }

            if (!_useScsp2)
                _scspHost.SynchronizeSoundCpu();

            if (!DecilineMode || _decilineCount == 10)
            {
                Vdp2.HBlankOut();
                if (!_useScsp2)
                    _scspHost.Execute();
                _decilineCount = 0;
                LineCount++;
                if (LineCount == Vdp2.VBlankLineCount)
                {
                    Smpc.NotifyVBlankIn();
                    Vdp2.VBlankIn();
                    _connections.ApplyCheats();
                }
                else if (LineCount == _maxLineCount)
                {
                    Smpc.NotifyVBlankOut();
                    Vdp2.VBlankOut();
                    if ((Smpc.ExternalLatchEnable & SaturnInputConstants.ExternalLatchPort1) != 0)
                    {
                        LatchGunCoordinates(_connections.Peripheral.Port1.Data);
                    }
                    if ((Smpc.ExternalLatchEnable & SaturnInputConstants.ExternalLatchPort2) != 0)
                    {
                        LatchGunCoordinates(_connections.Peripheral.Port2.Data);
                    }
                    _connections.MpegCard.SetVideoInterrupt(Vdp2.Registers, Video);
                    LineCount = 0;
                    oneFrameExecuted = true;
                }
            }

            _usecFrac += usecIncrement;
            Smpc.Execute((int)(_usecFrac >> TimingBits));
            if (_smpcResetRequested)
            {
                _smpcResetRequested = false;
                ResetNoLoad();
            }
            if (_smpcCdRunning)
                CdBlock.Execute(_usecFrac >> TimingBits);
            _usecFrac &= TimingMask;

            if (!_useScsp2 && !_useNewScsp)
            {
                uint cycles = m68kCycles;
                _savedCenticycles += m68kCenticycles;
                if (_savedCenticycles >= 100)
                {
                    cycles++;
                    _savedCenticycles -= 100;
                }
                _scspHost.ExecuteSoundCpu((int)cycles);
            }
            else if (!_useScsp2)
            {
                _savedM68kCycles += m68kCyclesPerDeciline;
                uint m68kIntegerPart = _savedM68kCycles >> ScspFractionalBits;
                _scspHost.ExecuteSoundCpu((int)m68kIntegerPart);
                _savedM68kCycles -= m68kIntegerPart << ScspFractionalBits;

                _savedScspCycles += scspCyclesPerDeciline;
                uint scspIntegerPart = _savedScspCycles >> ScspFractionalBits;
                _scspHost.ExecuteNewScspMixer((int)scspIntegerPart);
                _savedScspCycles -= scspIntegerPart << ScspFractionalBits;
            }

            if (_useCdBlockLle && _smpcCdRunning)
            {
                _savedSh1Cycles += sh1CyclesPerDeciline;
                uint sh1IntegerPart = _savedSh1Cycles >> ScspFractionalBits;
                _sh7034!.ExecuteCpu(sh1IntegerPart, _cdDrive!);
                _savedSh1Cycles -= sh1IntegerPart << ScspFractionalBits;

                _savedCddCycles += cddCyclesPerDeciline;
                uint cddIntegerPart = _savedCddCycles >> ScspFractionalBits;
                _cdDrive!.Execute((int)cddIntegerPart);
                _savedCddCycles -= cddIntegerPart << ScspFractionalBits;
            }
        }

        if (!_useScsp2)
            _scspHost.SynchronizeSoundCpu();
        _connections.FlushTsunami();
    }

    public void SetVideoFormat(bool pal)
    {
        IsPal = pal;
        _maxLineCount = pal ? 313 : 263;
        Vdp2.Registers.TVSTAT = (ushort)(Vdp2.Registers.TVSTAT | (pal ? 1 : 0));
        _scspHost.ChangeVideoFormat(pal);
        ChangeTiming(_sh2FrequencyType);
    }

    private static (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) CreateCartridgeHandlers(SaturnCartridge cartridge)
    {
        return (
            new Sh2MemoryHandlers(
                cartridge.ReadCs0Byte,
                cartridge.WriteCs0Byte,
                cartridge.ReadCs0Word,
                cartridge.WriteCs0Word,
                cartridge.ReadCs0Long,
                cartridge.WriteCs0Long),
            new Sh2MemoryHandlers(
                cartridge.ReadCs1Byte,
                cartridge.WriteCs1Byte,
                cartridge.ReadCs1Word,
                cartridge.WriteCs1Word,
                cartridge.ReadCs1Long,
                cartridge.WriteCs1Long),
            new Sh2MemoryHandlers(
                cartridge.ReadCs2Byte,
                cartridge.WriteCs2Byte,
                cartridge.ReadCs2Word,
                cartridge.WriteCs2Word,
                cartridge.ReadCs2Long,
                cartridge.WriteCs2Long));
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnMachine : IDisposable
{
    internal sealed record MemoryConnections(
        SaturnMemory Memory,
        SaturnCartridge Cartridge);

    internal sealed record CdInitialization(
        SaturnCartridge.CartridgeType CartridgeType,
        int CoreId,
        string? ImagePath,
        string? MpegPath,
        string? ModemIp,
        string? ModemPort,
        Action<string> ReportInitializationError,
        Func<string?, string?, int> InitializeNetlink,
        Action DeinitializeNetlink,
        Func<string?, string?, int> InitializeJapaneseModem,
        Action DeinitializeJapaneseModem,
        Action<uint> ExecuteNetlink,
        Action<uint> ExecuteJapaneseModem);

    internal sealed record Connections(
        Action<uint, uint> NotifySh2Write,
        CdInitialization Cd,
        SaturnMpegCard MpegCard,
        SaturnScspHost.Connections Scsp,
        SaturnPeripheral Peripheral,
        Action MarkFramePolled,
        Action DoMovie,
        Func<int> FrameCounter,
        Func<bool> MovieActive,
        Action ApplyCheats,
        Action FlushBackups,
        Action FlushTsunami);

    private byte ReadScuBusByte(uint address) => _masterMemory.Read8(address);
    private ushort ReadScuBusWord(uint address) => _masterMemory.Read16(address);
    private uint ReadScuBusLong(uint address) => _masterMemory.Read32(address);
    private void WriteScuBusByte(uint address, byte value) => _masterMemory.Write8(address, value);
    private void WriteScuBusWord(uint address, ushort value) => _masterMemory.Write16(address, value);
    private void WriteScuBusLong(uint address, uint value) => _masterMemory.Write32(address, value);
    private bool ShouldWaitForScuBusRead(uint address, int size) => _masterMemory.ShouldWaitForRead(address, 1 << size);
    private bool HandleMasterCpuBios(uint address) => HandleCpuBios(_master, false);
    private bool HandleSlaveCpuBios(uint address) => HandleCpuBios(_slave, true);

    private const int TimingBits = 20;
    private const uint TimingMask = (1u << TimingBits) - 1;
    private const int ScspFractionalBits = 20;

    private readonly Connections _connections;
    private readonly SaturnMemory _memory;
    private readonly Sh7095 _master;
    private readonly Sh7095 _slave;
    private readonly SaturnCpuExternalBus _masterMemory;
    private readonly SaturnCpuExternalBus _slaveMemory;
    private readonly ISh7034? _sh7034;
    private readonly SaturnCdDrive? _cdDrive;
    private readonly Ygr019a? _ygr;
    private readonly SaturnCdAudio _cdAudio;
    private readonly SaturnScspHost _scspHost;
    private readonly SaturnBios<SaturnChipBiosCpu, SaturnChipBiosMemory>? _biosEmulator;
    private readonly bool _emulateBios;
    private readonly bool _useCdBlockLle;
    private readonly bool _useNewScsp;
    private readonly bool _useScsp2;
    private readonly bool _useQuickLoad;
    private bool _slaveRunning;
    private int _decilineCount;
    private int _maxLineCount;
    private int _sh2FrequencyType;
    private uint _decilineStop;
    private uint _decilineUsec;
    private uint _sh2CycleFrac;
    private uint _usecFrac;
    private uint _savedCenticycles;
    private uint _savedM68kCycles;
    private uint _savedScspCycles;
    private uint _savedSh1Cycles;
    private uint _savedCddCycles;

    public SaturnMachine(
        Connections connections,
        MemoryConnections memory,
        SmpcRegion region,
        bool clockSync,
        uint baseTime,
        bool? pal,
        Stream? bios,
        bool useSh2Cache,
        bool useSh2DmaTiming,
        bool useCdBlockLle,
        bool useScuDmaTiming,
        bool useNewScsp,
        bool useThreads = false,
        int numThreads = 1,
        Stream? backupRam = null,
        Stream? sh1Rom = null,
        bool useQuickLoad = false,
        bool useScsp2 = false,
        ScspEngine? scspEngine = null,
        bool useDspDynarec = false,
        bool useScuDspDynarec = false,
        bool useSoundCpuDynarec = false,
        bool useCpuDynarec = false,
        bool useCpuThreads = false)
    {
        _useCpuWorkers = useCpuThreads;
        _cpuBusGate = useCpuThreads ? new object() : null;
        _connections = connections;
        _memory = memory.Memory;
        _emulateBios = bios is null;
        _useCdBlockLle = useCdBlockLle;
        ScspEngine engine = scspEngine ?? (useScsp2 ? ScspEngine.Scsp2 : useNewScsp ? ScspEngine.Pipeline : ScspEngine.Legacy);
        useScsp2 = engine == ScspEngine.Scsp2;
        _useNewScsp = engine != ScspEngine.Legacy;
        _useScsp2 = useScsp2;
        _useQuickLoad = useQuickLoad;
        if (!_memory.LoadBackupRam(backupRam))
            _memory.FormatBackupRam();
        _memory.BackupRamWritten = false;

        Scu = new Scu(
            new SaturnScuBus(new Sh2MemoryHandlers(
                ReadScuBusByte, WriteScuBusByte,
                ReadScuBusWord, WriteScuBusWord,
                ReadScuBusLong, WriteScuBusLong),
                ShouldWaitForScuBusRead,
                connections.NotifySh2Write, SendMasterInterrupt),
            useCdBlockLle || useScuDmaTiming);

        CdInitialization cd = connections.Cd;
        var drive = new SaturnDiscDrive();
        CdBlock = new SaturnCdBlock(new SaturnCdBlock.Connections(
            [SaturnDiscDrive.Empty, drive.Media],
            SaturnDiscDrive.Empty,
            cd.ReportInitializationError, RecheckCdRegion,
            cd.InitializeNetlink, cd.DeinitializeNetlink,
            cd.InitializeJapaneseModem, cd.DeinitializeJapaneseModem,
            cd.ExecuteNetlink, cd.ExecuteJapaneseModem, ReceiveCdda, ClearCdda, _useCdBlockLle ? static _ => { } : Scu.SetCdInterruptLine));
        _cdAudio = new SaturnCdAudio(useScsp2, CdBlock.SetAudioPlaying, CdBlock.SetTiming);
        bool initialized = false;
        try
        {
            Scu.DspExecutionMode = !useScuDspDynarec
                ? ScuDspExecutionMode.Interpreter
                : RuntimeInformation.ProcessArchitecture switch
                {
                    Architecture.X64 => ScuDspExecutionMode.X64,
                    Architecture.X86 => ScuDspExecutionMode.X86,
                    Architecture.Arm64 => ScuDspExecutionMode.Arm64,
                    _ => throw new PlatformNotSupportedException()
                };
            SaturnYgrBus? ygr = null;
            if (_useCdBlockLle)
            {
                if (sh1Rom is null || !_memory.LoadSh1Rom(sh1Rom))
                    throw new InvalidDataException("Failed to load the Saturn SH-1 ROM.");

                if (!string.IsNullOrEmpty(cd.MpegPath))
                {
                    using Stream mpegRom = File.OpenRead(cd.MpegPath);
                    if (!_memory.LoadMpegRom(mpegRom))
                        throw new InvalidDataException("Failed to load the Saturn MPEG ROM.");
                }

                var ygrChip = new Ygr019a(
                    () => _sh7034!.SendInterrupt(
                        SaturnYgrBus.CommandInterruptVector,
                        (_sh7034!.Iprb >> SaturnYgrBus.CommandInterruptPriorityShift)
                            & SaturnYgrBus.InterruptPriorityMask),
                    () => _sh7034!.SendInterrupt(
                        SaturnYgrBus.CdInterruptVector,
                        _sh7034!.Iprb & SaturnYgrBus.InterruptPriorityMask),
                    Scu.SetCdInterruptLine);
                _ygr = ygrChip;
                ygr = new SaturnYgrBus(ygrChip,
                    connections.MpegCard.ReadWord, connections.MpegCard.WriteWord);
                _sh7034 = _memory.CreateSh7034(ygr);
                _sh7034.UseDynarec = useCpuDynarec;
                connections.MpegCard.ConnectSh1(_sh7034);
                _cdDrive = new SaturnCdDrive(CdBlock, _sh7034, _memory, ygrChip, ReceiveCdda);
            }

            if (CdBlock.Initialize((int)cd.CartridgeType, cd.CoreId, cd.ImagePath, cd.MpegPath, cd.ModemIp, cd.ModemPort) != 0)
                throw new InvalidOperationException("Failed to initialize the Saturn CD block.");

            _scspHost = new SaturnScspHost(connections.Scsp,
                new Scsp.RegisterConnections(Scu.SendSoundRequest, connections.Scsp.NextRandom)
                {
                    ReadExternalSample = _cdAudio.ReadSample,
                    ReadExternalBlock = _cdAudio.ReadBlock,
                    ReleaseExternalBlock = _cdAudio.CompleteRead,
                }, engine, useThreads);
            Scsp = _scspHost.Chip;
            _scspHost.UseDspDynarec = useDspDynarec;
            _scspHost.UseSoundCpuDynarec = useSoundCpuDynarec;
            if (useScsp2) _scspHost.SetFrameAccurate(true);

            Video = new SaturnVideoSoftware();
            Vdp1 = new Vdp1(Video, Scu.SendDrawEnd);
            Vdp2 = new Vdp2(new Vdp2.Connections(
                () => LineCount, CompleteVideoFrame, BeginVideoFrame,
                SendVideoVBlankIn, SendVideoHBlankIn, Scu.SendVBlankOut));

            _smpcRegion = region;
            DateTime rtcTime = connections.MovieActive()
                ? new DateTime(1998, 1, 1, 12, 0, 0).AddSeconds(connections.FrameCounter() / 60)
                : clockSync && baseTime != 0
                    ? DateTimeOffset.FromUnixTimeSeconds(baseTime).LocalDateTime
                    : DateTime.Now;
            Smpc = new Smpc(new SaturnSmpcBus(
                StartSlave, StopSlave, _scspHost.StartSoundCpu, _scspHost.StopSoundCpu,
                Vdp1.Reset, Vdp2.Reset, ResetScu, ResetScsp, SendMasterNmi,
                Scu.SendSystemManager,
                () => SaturnPeripheral.Flush(connections.Peripheral.Port1),
                () => SaturnPeripheral.Flush(connections.Peripheral.Port2),
                connections.MarkFramePolled, ChangeTiming, () => { },
                SetCdRunning, () => _smpcResetRequested = true,
                connections.Peripheral.Port1, connections.Peripheral.Port2), region, rtcTime);

            var cartridgeHandlers = CreateCartridgeHandlers(memory.Cartridge);
            var peripherals = new SaturnMemory.Peripherals(
                    Smpc, CdBlock, ygr,
                    new Sh2MemoryHandlers(
                        _scspHost.SoundRamReadByte, _scspHost.SoundRamWriteByte,
                        _scspHost.SoundRamReadWord, _scspHost.SoundRamWriteWord,
                        _scspHost.SoundRamReadLong, _scspHost.SoundRamWriteLong),
                    new Sh2MemoryHandlers(
                        _scspHost.ReadByte, _scspHost.WriteByte, _scspHost.ReadWord, _scspHost.WriteWord,
                        _scspHost.ReadLong, _scspHost.WriteLong),
                    Vdp1, Vdp2, Scu, Scsp, _scspHost.SynchronizeSoundCpu);
            _masterMemory = _memory.CreateExternalCpuBus(cartridgeHandlers, peripherals,
                CaptureMasterCpu, CaptureSlaveCpu, static (_, _) => 0, static _ => { },
                static () => ulong.MaxValue, static () => int.MaxValue,
                static _ => -1, static (_, _) => { },
                HandleMasterCpuBios, AcknowledgeMasterInterrupt, _cpuBusGate);
            _slaveMemory = _memory.CreateExternalCpuBus(cartridgeHandlers, peripherals,
                CaptureMasterCpu, CaptureSlaveCpu, static (_, _) => 0, static _ => { },
                static () => ulong.MaxValue, static () => int.MaxValue,
                static _ => -1, static (_, _) => { },
                HandleSlaveCpuBios, AcknowledgeSlaveInterrupt, _cpuBusGate);
            if (bios is not null && !_memory.LoadBios(bios))
                throw new InvalidDataException("Failed to load the Saturn BIOS.");
            _master = new Sh7095(_masterMemory, false)
            {
                UseDynarec = useCpuDynarec,
                UseDmaTiming = useCdBlockLle || useSh2DmaTiming,
                MemoryMode = useCdBlockLle || useSh2Cache ? Sh7095MemoryMode.Cached : Sh7095MemoryMode.DirectMapped,
                DmaWriteCompleted = connections.NotifySh2Write,
            };
            _slave = new Sh7095(_slaveMemory, true)
            {
                UseDynarec = useCpuDynarec,
                UseDmaTiming = useCdBlockLle || useSh2DmaTiming,
                MemoryMode = useCdBlockLle || useSh2Cache ? Sh7095MemoryMode.Cached : Sh7095MemoryMode.DirectMapped,
                DmaWriteCompleted = connections.NotifySh2Write,
            };
            _memory.InitializeExternalCpuPeripherals(_masterMemory, peripherals, _sh7034,
                connections.NotifySh2Write, () => _master.DivisionInterruptPriority);
            PublishMasterInterrupt();
            PublishSlaveInterrupt();
            SetVideoFormat(pal ?? (((byte)region & 0x08) != 0));
            ChangeTiming(0);
            if (_emulateBios && _useCdBlockLle)
                throw new InvalidOperationException("The Saturn CD block LLE requires a real BIOS.");

            if (_emulateBios)
            {
                _biosEmulator = new SaturnBios<SaturnChipBiosCpu, SaturnChipBiosMemory>(_memory, () => memory.Cartridge.CartridgeId,
                    memory.Cartridge.FormatBackup, Smpc, connections.FlushBackups);
            }

            Reset();
            if (pal is null)
            {
                bool detectedPal = ((byte)Smpc.RegionId & 0x08) != 0;
                if (IsPal != detectedPal)
                    SetVideoFormat(detectedPal);
            }

            if (useThreads)
            {
                int count = Math.Max(numThreads, 1);
                Video.SetVdp1ThreadEnable(count != 1);
                Video.SetNumLayerThreads(count);
                Video.SetNumPriorityThreads(count);
            }
            else
            {
                Video.SetVdp1ThreadEnable(false);
                Video.SetNumLayerThreads(0);
                Video.SetNumPriorityThreads(0);
            }
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    public void Dispose()
    {
        try { CloseCpuWorkers(); }
        finally { DisposeMachineResources(); }
    }

    private void DisposeMachineResources()
    {
        try
        {
            try { _master?.Dispose(); }
            finally
            {
                try { _slave?.Dispose(); }
                finally { _sh7034?.Dispose(); }
            }
        }
        finally
        {
            try { CdBlock.Dispose(); }
            finally
            {
                try { _scspHost?.Dispose(); }
                finally
                {
                    try { Video?.Dispose(); }
                    finally { Scu?.Dispose(); }
                }
            }
        }
    }

    public SaturnCdBlock CdBlock { get; }
    public Scu Scu { get; }
    public Scsp Scsp { get; }
    public SaturnVideoSoftware Video { get; }
    public Vdp1 Vdp1 { get; }
    public Vdp2 Vdp2 { get; }
    public Smpc Smpc { get; }
    public int LineCount { get; private set; }
    public bool IsPal { get; private set; }
    public bool DecilineMode { get; set; } = true;
    public bool PlayingSsf { get; set; }

    public void ChangeDisc(string? imagePath)
    {
        if (CdBlock.ChangeMedia(imagePath) != 0)
            throw new InvalidDataException("Failed to change the Saturn CD drive.");

        if (imagePath is not null && _emulateBios)
        {
            CdBlock.GetInitialProgram(false);
            if (!QuickLoadGame())
                throw new InvalidDataException("Failed to load the Saturn game with the emulated BIOS.");
        }
    }

    public bool BackupRamWritten => _memory.BackupRamWritten;

    public void SaveBackupRam(Stream output)
    {
        if (!_memory.SaveBackupRam(output))
            throw new IOException("Failed to save Saturn backup RAM.");

        _memory.BackupRamWritten = false;
    }

    private readonly SmpcRegion _smpcRegion;
    private bool _smpcResetRequested;
    private bool _smpcCdRunning = true;

    private void SetCdRunning(bool running)
    {
        if (!running)
            CdBlock.Reset();
        _smpcCdRunning = running;
    }

    private void RecheckCdRegion()
    {
        if (Smpc is null)
            return;
        var region = _smpcRegion;
        if (region == SmpcRegion.AutoDetect)
        {
            region = (SmpcRegion)CdBlock.GetRegionId();
            if (region == SmpcRegion.AutoDetect)
                region = SmpcRegion.Japan;
        }
        else
            CdBlock.GetInitialProgram(false);
        Smpc.SetRegion(region);
    }

    private void ReceiveCdda(ReadOnlySpan<byte> sector) => _cdAudio.ReceiveCdda(sector);

    private void ResetScsp()
    {
        _scspHost.Reset();
        if (_useScsp2) _cdAudio.Clear();
    }

    private void ClearCdda()
    {
        if (_useScsp2) _scspHost?.SynchronizeSoundCpu();
        _cdAudio?.Clear();
    }

    public void ReceiveMpeg(ReadOnlySpan<byte> samples) => _cdAudio.ReceiveMpeg(samples);

    public void Reset()
    {
        PlayingSsf = false;
        ResetNoLoad();
        if ((_useQuickLoad || _emulateBios) && !QuickLoadGame())
        {
            if (_emulateBios)
                throw new InvalidDataException("Failed to load the Saturn game with the emulated BIOS.");
            ResetNoLoad();
        }
    }

    private void SpeedySetup()
    {
        if (_biosEmulator is { } biosEmulator)
            biosEmulator.Initialize(new SaturnChipBiosMemory(_master));
        else
        {
            for (uint i = 0; i < 0x210; i += 4)
                _masterMemory.Write32(0x06000000 + i,
                    _masterMemory.Read32(0x00000600 + i));
            for (uint i = 0; i < 0x8E0; i += 4)
                _masterMemory.Write32(0x06000220 + i,
                    _masterMemory.Read32(0x00000820 + i));
            for (uint i = 0; i < 0x700; i += 4)
                _masterMemory.Write32(0x06001100 + i,
                    _masterMemory.Read32(0x00001100 + i));

            _masterMemory.Write32(0x06000234, 0x000002AC);
            _masterMemory.Write32(0x06000238, 0x000002BC);
            _masterMemory.Write32(0x0600023C, 0x00000350);
            _masterMemory.Write32(0x06000240, 0x32524459);
            _masterMemory.Write32(0x0600024C, 0);
            _masterMemory.Write32(0x06000268, _masterMemory.Read32(0x00001344));
            _masterMemory.Write32(0x0600026C, _masterMemory.Read32(0x00001348));
            _masterMemory.Write32(0x0600029C, _masterMemory.Read32(0x00001354));
            _masterMemory.Write32(0x060002C4, _masterMemory.Read32(0x00001104));
            _masterMemory.Write32(0x060002C8, _masterMemory.Read32(0x00001108));
            _masterMemory.Write32(0x060002CC, _masterMemory.Read32(0x0000110C));
            _masterMemory.Write32(0x060002D0, _masterMemory.Read32(0x00001110));
            _masterMemory.Write32(0x060002D4, _masterMemory.Read32(0x00001114));
            _masterMemory.Write32(0x060002D8, _masterMemory.Read32(0x00001118));
            _masterMemory.Write32(0x060002DC, _masterMemory.Read32(0x0000111C));
            _masterMemory.Write32(0x06000328, 0x000004C8);
            _masterMemory.Write32(0x0600032C, 0x00001800);
            for (uint i = 0; i < 0x80; i += 4)
                _masterMemory.Write32(0x06000A00 + i, 0x0600083C);
        }

        CdBlock.SetupQuickLoad();
        SaturnChipBiosCpu registers = new(_master);
        for (int i = 0; i < 15; i++)
            registers[i] = 0;
        registers[15] = 0x06002000;
        registers.StatusRegister = 0;
        registers.GBR = 0;
        registers.VBR = 0x06000000;
        registers.MultiplyAccumulatorHigh = 0;
        registers.MultiplyAccumulatorLow = 0;
        registers.PR = 0;

        Scu.SetupQuickLoad();
        Smpc.SetupQuickLoad();

        ref Vdp1Registers vdp1 = ref Vdp1.Registers;
        vdp1.EDSR = 3;
        vdp1.LocalX = 160;
        vdp1.LocalY = 112;
        vdp1.SystemClipX2 = 319;
        vdp1.SystemClipY2 = 223;

        ref Vdp2Registers vdp2 = ref Vdp2.Registers;
        vdp2 = default;
        vdp2.TVMD = 0x8000;
        vdp2.TVSTAT = 0x020A;
        vdp2.CYCA0L = 0x0F44;
        vdp2.CYCA0U = 0xFFFF;
        vdp2.CYCA1L = 0xFFFF;
        vdp2.CYCA1U = 0xFFFF;
        vdp2.CYCB0L = 0xFFFF;
        vdp2.CYCB0U = 0xFFFF;
        vdp2.CYCB1L = 0xFFFF;
        vdp2.CYCB1U = 0xFFFF;
        vdp2.BGON = 0x0001;
        vdp2.PNCN0 = 0x8000;
        vdp2.MPABN0 = 0x0303;
        vdp2.MPCDN0 = 0x0303;
        vdp2.ZMXN0.All = 0x00010000;
        vdp2.ZMYN0.All = 0x00010000;
        vdp2.ZMXN1.All = 0x00010000;
        vdp2.ZMYN1.All = 0x00010000;
        vdp2.BKTAL = 0x4000;
        vdp2.SPCTL = 0x0020;
        vdp2.PRINA = 0x0007;
        vdp2.CLOFEN = 0x0001;
        vdp2.COAR = 0x0200;
        vdp2.COAG = 0x0200;
        vdp2.COAB = 0x0200;
    }

    private bool QuickLoadGame()
    {
        CdBlock.SelectQuickLoadPartition();
        if (!CdBlock.ReadQuickLoadSector(150, out ReadOnlySpan<byte> buffer))
            return false;

        uint size;
        uint address;
        try
        {
            SpeedySetup();
            if (!buffer[..15].SequenceEqual("SEGA SEGASATURN"u8))
                return false;
            size = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xE0..]);
            address = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xF0..]);
        }
        finally
        {
            CdBlock.ReleaseQuickLoadSector();
        }

        uint blocks = (size >> 11) + ((size & 0x7FF) != 0 ? 1u : 0u);
        for (uint i = 0; i < blocks; i++)
        {
            if (!CdBlock.ReadQuickLoadSector(150 + i, out buffer))
                return false;
            try
            {
                uint length = Math.Min(size, 2048u);
                for (uint j = 0; j < length; j++)
                    _masterMemory.Write8(0x06002000 + i * 0x800 + j, buffer[(int)j]);
                size = unchecked(size - 2048);
            }
            finally
            {
                CdBlock.ReleaseQuickLoadSector();
            }
        }
        _connections.NotifySh2Write(0x06002000, blocks << 11);

        if (!CdBlock.ReadQuickLoadSector(166, out buffer))
            return false;
        uint lba;
        try
        {
            if (SaturnCdBlock.ReadQuickLoadDirectoryRecord(buffer[0x9C..], out lba, out _) == 0)
                return false;
        }
        finally
        {
            CdBlock.ReleaseQuickLoadSector();
        }

        if (!CdBlock.ReadQuickLoadSector(lba + 150, out buffer))
            return false;
        try
        {
            for (int i = 0; i < 3; i++)
            {
                int length = SaturnCdBlock.ReadQuickLoadDirectoryRecord(buffer, out lba, out size);
                if (length == 0)
                    return false;
                buffer = buffer[length..];
            }
        }
        finally
        {
            CdBlock.ReleaseQuickLoadSector();
        }

        blocks = (size >> 11) + ((size & 0x7FF) != 0 ? 1u : 0u);
        for (uint i = 0; i < blocks; i++)
        {
            if (!CdBlock.ReadQuickLoadSector(150 + lba + i, out buffer))
                return false;
            try
            {
                uint length = Math.Min(size, 2048u);
                for (uint j = 0; j < length; j++)
                    _masterMemory.Write8(address + i * 0x800 + j, buffer[(int)j]);
                size = unchecked(size - 2048);
            }
            finally
            {
                CdBlock.ReleaseQuickLoadSector();
            }
        }
        _connections.NotifySh2Write(address, blocks << 11);

        _master.ProgramCounter = 0x06002E00;
        _master[15] = CdBlock.GetMasterStackAddress();
        return true;
    }

    public void ResetNoLoad()
    {
        CloseCpuWorkers();
        _masterSignals.Clear();
        _masterPendingInterrupts.Clear();
        _masterCpuBudget.Reset();
        _master.Reset();
        StopSlave();
        _memory.ClearWorkRam();

        _sh7034?.ResetCpu();
        _ygr?.Reset();
        CdBlock.Reset();
        ResetScu();
        ResetScsp();
        Vdp1.Reset();
        Vdp2.Reset();
        RecheckCdRegion();
        Smpc.Reset();
        _smpcCdRunning = true;

        _master.Reset();
        if (_useCdBlockLle)
        {
            _sh7034!.Initialize();
            _cdDrive!.Reset();
            _connections.MpegCard.Initialize();
            _sh7034!.PowerOnCpu();
        }
    }

    private void ResetScu()
    {
        Scu.Reset();

        if (_ygr is not null)
            _ygr.SynchronizeHostInterrupt();
        else
            CdBlock.UpdateInterruptLine();
    }

    public void ResetButton() => Smpc.ResetButton();

    private void StartSlave()
    {
        if (_slaveWorker is { } worker) worker.InvokeOwner(_ => StartSlaveCore());
        else StartSlaveCore();
    }

    private void StartSlaveCore()
    {
        if (_emulateBios)
        {
            _slave.Write32(0xFFFFFFE0, 0xA55A03F1);
            _slave.Write32(0xFFFFFFE4, 0xA55A00FC);
            _slave.Write32(0xFFFFFFE8, 0xA55A5555);
            _slave.Write32(0xFFFFFFEC, 0xA55A0070);

            _slave.Write16(0xFFFFFEE0, 0x0000);
            _slave.Write16(0xFFFFFEE2, 0x0000);
            _slave.Write16(0xFFFFFE60, 0x0F00);
            _slave.Write16(0xFFFFFE62, 0x6061);
            _slave.Write16(0xFFFFFE64, 0x6263);
            _slave.Write16(0xFFFFFE66, 0x6465);
            _slave.Write16(0xFFFFFE68, 0x6600);
            _slave.Write16(0xFFFFFEE4, 0x6869);
            _slave.Write32(0xFFFFFFA8, 0x0000006C);
            _slave.Write32(0xFFFFFFA0, 0x0000006D);
            _slave.Write32(0xFFFFFF0C, 0x0000006E);
            _slave.Write32(0xFFFFFE10, 0x00000081);

            SaturnChipBiosCpu registers = new(_slave);
            registers[15] = CdBlock.GetSlaveStackAddress();
            registers.VBR = 0x06000400;
            registers.PC = _masterMemory.Read32(0x06000250);
            if (_masterMemory.Read32(0x060002AC) != 0)
                registers[15] = _masterMemory.Read32(0x060002AC);
        }
        else
        {
            _slave.Reset();
        }

        _slaveRunning = true;
    }

    private void StopSlave()
    {
        if (_slaveWorker is { } worker) worker.InvokeOwner(_ => StopSlaveCore());
        else StopSlaveCore();
    }

    private void StopSlaveCore()
    {
        _slaveSignals.Clear();
        _slavePendingInterrupts.Clear();
        _slaveCpuBudget.Reset();
        _slave.Reset();
        _slaveRunning = false;
    }

    internal long ProcessorClockHz => (long)Math.Round(Sh2Frequency(_sh2FrequencyType));

    private double Sh2Frequency(int frequencyType)
    {
        double frequencyBase = IsPal ? 28437500.0 : (39375000.0 / 11.0) * 8.0;
        double frequencyMultiplier = frequencyType == 0 ? 15.0 / 16.0 : 1.0;
        return frequencyBase * frequencyMultiplier;
    }

    private void ChangeTiming(int frequencyType)
    {
        double shiftedFrequency = Sh2Frequency(frequencyType) * (1 << TimingBits);
        double shiftedUsec = 1.0e6 * (1 << TimingBits);
        double decilineTime = IsPal ? 1.0 / 50 / 313 / 10 : 1.0 / (60 / 1.001) / 263 / 10;

        _decilineCount = 0;
        LineCount = 0;
        _sh2FrequencyType = frequencyType;
        _decilineStop = (uint)(shiftedFrequency * decilineTime + 0.5);
        _sh2CycleFrac = 0;
        _decilineUsec = (uint)(shiftedUsec * decilineTime + 0.5);
        _usecFrac = 0;
    }

    private static uint GetCyclesPerLineDivision(uint clock, uint frames, uint lines, uint divisionsPerLine)
        => (uint)(((ulong)(clock / frames) << ScspFractionalBits) / (lines * divisionsPerLine));

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private void LatchGunCoordinates(ReadOnlySpan<byte> port)
    {
        if (port[0] != SaturnInputConstants.GunHeader || port[1] != (byte)SaturnPeripheralId.Gun)
            return;

        Vdp2.SendExternalLatch(
            BinaryPrimitives.ReadUInt16BigEndian(port.Slice(SaturnInputConstants.GunHorizontalOffset, sizeof(ushort))),
            BinaryPrimitives.ReadUInt16BigEndian(port.Slice(SaturnInputConstants.GunVerticalOffset, sizeof(ushort))));
    }

    public void ExecuteFrame()
    {
        bool oneFrameExecuted = false;
        uint cyclesIncrement = DecilineMode ? _decilineStop : _decilineStop * 10;
        uint usecIncrement = DecilineMode ? _decilineUsec : _decilineUsec * 10;

        uint m68kCycles = 0;
        uint m68kCenticycles = 0;
        uint m68kCyclesPerDeciline = 0;
        uint scspCyclesPerDeciline = 0;
        uint sh1CyclesPerDeciline = 0;
        uint cddCyclesPerDeciline = 0;
        uint lines = IsPal ? 313u : 263u;
        uint frames = IsPal ? 50u : 60u;

        if (_useCdBlockLle)
        {
            sh1CyclesPerDeciline = GetCyclesPerLineDivision(20_000_000, frames, lines, 10);
            cddCyclesPerDeciline = GetCyclesPerLineDivision(1_000_000, frames, lines, 10);
        }

        if (!_useScsp2 && _useNewScsp)
        {
            scspCyclesPerDeciline = GetCyclesPerLineDivision(44100 * 512, frames, lines, 10);
            m68kCyclesPerDeciline = GetCyclesPerLineDivision(44100 * 256, frames, lines, 10);
        }
        else if (IsPal)
        {
            m68kCycles = DecilineMode ? 72u : 722u;
            m68kCenticycles = DecilineMode ? 20u : 0;
        }
        else
        {
            m68kCycles = DecilineMode ? 71u : 716u;
            m68kCenticycles = DecilineMode ? 62u : 20u;
        }

        _connections.DoMovie();

        while (!oneFrameExecuted)
        {
            if (DecilineMode)
            {
                _sh2CycleFrac += cyclesIncrement;
                uint sh2Cycles = (_sh2CycleFrac >> (TimingBits + 1)) << 1;
                _sh2CycleFrac &= (TimingMask << 1) | 1;

                if (!PlayingSsf)
                {
                    ExecuteCpuPair(sh2Cycles);
                }
                if (_useScsp2)
                    _scspHost.ExecuteNewScsp(1);
                _decilineCount++;
                if (_decilineCount == 9)
                    Vdp2.HBlankIn();

                Scu.Execute(sh2Cycles);
            }
            else
            {
                uint decilineCycles = _decilineStop >> TimingBits;
                _sh2CycleFrac += cyclesIncrement;
                uint sh2Cycles = (_sh2CycleFrac >> (TimingBits + 1)) << 1;
                _sh2CycleFrac &= (TimingMask << 1) | 1;

                if (!PlayingSsf)
                {
                    ExecuteCpuPair(sh2Cycles - decilineCycles);
                }
                Vdp2.HBlankIn();
                if (!PlayingSsf)
                {
                    ExecuteCpuPair(decilineCycles);
                }
                if (_useScsp2)
                    _scspHost.ExecuteNewScsp(10);
                Scu.Execute(sh2Cycles);
            }

            if (!_useScsp2)
                _scspHost.SynchronizeSoundCpu();

            if (!DecilineMode || _decilineCount == 10)
            {
                Vdp2.HBlankOut();
                if (!_useScsp2)
                    _scspHost.Execute();
                _decilineCount = 0;
                LineCount++;
                if (LineCount == Vdp2.VBlankLineCount)
                {
                    Smpc.NotifyVBlankIn();
                    Vdp2.VBlankIn();
                    _connections.ApplyCheats();
                }
                else if (LineCount == _maxLineCount)
                {
                    Smpc.NotifyVBlankOut();
                    Vdp2.VBlankOut();
                    if ((Smpc.ExternalLatchEnable & SaturnInputConstants.ExternalLatchPort1) != 0)
                    {
                        LatchGunCoordinates(_connections.Peripheral.Port1.Data);
                    }
                    if ((Smpc.ExternalLatchEnable & SaturnInputConstants.ExternalLatchPort2) != 0)
                    {
                        LatchGunCoordinates(_connections.Peripheral.Port2.Data);
                    }
                    _connections.MpegCard.SetVideoInterrupt(Vdp2.Registers, Video);
                    LineCount = 0;
                    oneFrameExecuted = true;
                }
            }

            _usecFrac += usecIncrement;
            Smpc.Execute((int)(_usecFrac >> TimingBits));
            if (_smpcResetRequested)
            {
                _smpcResetRequested = false;
                ResetNoLoad();
            }
            if (_smpcCdRunning)
                CdBlock.Execute(_usecFrac >> TimingBits);
            _usecFrac &= TimingMask;

            if (!_useScsp2 && !_useNewScsp)
            {
                uint cycles = m68kCycles;
                _savedCenticycles += m68kCenticycles;
                if (_savedCenticycles >= 100)
                {
                    cycles++;
                    _savedCenticycles -= 100;
                }
                _scspHost.ExecuteSoundCpu((int)cycles);
            }
            else if (!_useScsp2)
            {
                _savedM68kCycles += m68kCyclesPerDeciline;
                uint m68kIntegerPart = _savedM68kCycles >> ScspFractionalBits;
                _scspHost.ExecuteSoundCpu((int)m68kIntegerPart);
                _savedM68kCycles -= m68kIntegerPart << ScspFractionalBits;

                _savedScspCycles += scspCyclesPerDeciline;
                uint scspIntegerPart = _savedScspCycles >> ScspFractionalBits;
                _scspHost.ExecuteNewScspMixer((int)scspIntegerPart);
                _savedScspCycles -= scspIntegerPart << ScspFractionalBits;
            }

            if (_useCdBlockLle && _smpcCdRunning)
            {
                _savedSh1Cycles += sh1CyclesPerDeciline;
                uint sh1IntegerPart = _savedSh1Cycles >> ScspFractionalBits;
                _sh7034!.ExecuteCpu(sh1IntegerPart, _cdDrive!);
                _savedSh1Cycles -= sh1IntegerPart << ScspFractionalBits;

                _savedCddCycles += cddCyclesPerDeciline;
                uint cddIntegerPart = _savedCddCycles >> ScspFractionalBits;
                _cdDrive!.Execute((int)cddIntegerPart);
                _savedCddCycles -= cddIntegerPart << ScspFractionalBits;
            }
        }

        if (!_useScsp2)
            _scspHost.SynchronizeSoundCpu();
        _connections.FlushTsunami();
    }

    public void SetVideoFormat(bool pal)
    {
        IsPal = pal;
        _maxLineCount = pal ? 313 : 263;
        Vdp2.Registers.TVSTAT = (ushort)(Vdp2.Registers.TVSTAT | (pal ? 1 : 0));
        _scspHost.ChangeVideoFormat(pal);
        ChangeTiming(_sh2FrequencyType);
    }

    private static (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) CreateCartridgeHandlers(SaturnCartridge cartridge)
    {
        return (
            new Sh2MemoryHandlers(
                cartridge.ReadCs0Byte,
                cartridge.WriteCs0Byte,
                cartridge.ReadCs0Word,
                cartridge.WriteCs0Word,
                cartridge.ReadCs0Long,
                cartridge.WriteCs0Long),
            new Sh2MemoryHandlers(
                cartridge.ReadCs1Byte,
                cartridge.WriteCs1Byte,
                cartridge.ReadCs1Word,
                cartridge.WriteCs1Word,
                cartridge.ReadCs1Long,
                cartridge.WriteCs1Long),
            new Sh2MemoryHandlers(
                cartridge.ReadCs2Byte,
                cartridge.WriteCs2Byte,
                cartridge.ReadCs2Word,
                cartridge.WriteCs2Word,
                cartridge.ReadCs2Long,
                cartridge.WriteCs2Long));
    }
}

```

Validation : builds Dreamcast/Sega refaits en Debug, DebugOptimized et Release ; 0 avertissement, 0 erreur dans les trois configurations. Corrections non commitees apres 90ca63a4e5.

