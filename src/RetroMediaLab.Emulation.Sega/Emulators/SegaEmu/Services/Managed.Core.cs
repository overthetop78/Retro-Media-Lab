using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;


using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Security.Cryptography;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Ports;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Printer;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;
using RetroMediaLab.Emulation.Contracts;
using SegaEmuFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore : IEmulatorCore
{
    private const int BitmapWidth = 1024, BitmapHeight = 626, BitmapPitch = BitmapWidth * 4;
    private readonly byte[] _bitmap = new byte[BitmapPitch * BitmapHeight];
    private readonly short[] _samples = new short[4800 * 2];
    private readonly Queue<AudioChunk> _audio = new();
    private readonly object _inputGate = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly List<string> _disks = [];
    private readonly Dictionary<string, bool> _sf7000WriteProtected = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, bool> _leds = new();
    private MachineConfiguration? _configuration;
    private SystemConfiguration _settings = new();
    private ISegaMachine? _system;
    private EmulationTapeSignal? _sc3000Tape;
    private string? _masterSystemCartridge, _masterSystemSegaCard;
    private SaturnMachine? _saturn;
    private readonly SaturnPeripheral _saturnPeripheral = new();
    private readonly Memory<byte>?[] _saturnDevices = new Memory<byte>?[SaturnInputConstants.MaximumPlayers];
    private readonly object _saturnAudioGate = new();
    private bool _saturnScsp2;
    private int _saturnAudioFrames;
    private EmulationInputSnapshot _pendingInput = EmulationInputSnapshot.Empty, _polledInput = EmulationInputSnapshot.Empty;
    private IReadOnlyDictionary<string, string> _firmwarePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private string _contentPath = "", _contentDirectory = "", _systemDirectory = "", _saveDirectory = "";
    private int _diskIndex = -1, _bufferedAudioFrames;
    private bool _ejected, _disposed;
    private long _sequence, _overruns;
    private TimeSpan _timestamp;
    private AudioOutputBufferStatus? _audioStatus;

    public string Emulator => CoreConstants.Id;
    public string CoreName => CoreConstants.DisplayName;
    public string CoreVersion => CoreConstants.Version;
    public string CoreSha256 { get; private set; } = "";
    public IReadOnlySet<string> SupportedContentExtensions { get; } = CoreConstants.Definition.Extensions.ToHashSet(StringComparer.OrdinalIgnoreCase);
    public bool SupportsPointerCapture => true;
    public bool SupportsSaveStates => _dreamcast is not null
        ? _dreamcast!.CanSaveState
        : _system is not null
            && _sc3000Tape is null;
    internal EmulationTapeState TapeState => (_system as ISegaComputer)?.TapeState ?? EmulationTapeState.Empty;
    internal IReadOnlySet<EmulationTapeCommand> TapeCommands =>
        (_system as ISegaComputer)?.TapeCommands ?? Sc3000Cassette.EmptyCommands;

    internal void ExecuteTape(EmulationTapeCommand command)
    {
        if (_system is not ISegaComputer machine)
            throw new InvalidOperationException();
        machine.ExecuteTape(command);
    }
    public bool ShutdownRequested => _lifetime.IsCancellationRequested;
    public VideoFrame? LatestVideoFrame { get; private set; }
    public AudioChunk? LatestAudioChunk { get; private set; }
    public IReadOnlyList<CoreOption> Options => CoreConstants.Definition.Options;
    public IReadOnlyList<string> Diagnostics => [];
    public IReadOnlyDictionary<int, bool> LedStates => _leds;
    public EmulationVideoStandard? Region => _dreamcast is not null ? null : _saturn is { } saturn
        ? saturn.IsPal ? EmulationVideoStandard.Pal : EmulationVideoStandard.Ntsc
        : _system is null ? null : _system.Video.vdp_pal != 0 ? EmulationVideoStandard.Pal : EmulationVideoStandard.Ntsc;
    public long? ProcessorClockHz => _dreamcast is not null ? 200_000_000 : _saturn?.ProcessorClockHz
        ?? (_system is { } system
            ? system.Has32X ? system.MasterClock * 3L / 7 : system.MasterClock / (SystemHardware.IsSixteenBit(system.Hardware) ? 7 : 15)
            : null);
    public int BufferedAudioFrames => _bufferedAudioFrames;
    public long AudioOverrunCount => _overruns;
    public long AudioUnderrunCount => 0;
    public HostProcessState HostProcessState => HostProcessState.InProcess;
    public int? HostProcessId => null;
    public double FramesPerSecond => _dreamcastVideo?.VerticalRefreshRate
        ?? (_saturn is { } saturn ? saturn.IsPal ? 50 : 60 / 1.001 : _system?.NominalFrameRate ?? 60);
    public int SampleRate => 44100;
    public int DiskCount => _disks.Count;
    public int CurrentDiskIndex => _diskIndex;
    public int MinimumAudioLatencyMilliseconds => 0;
    public void SetAudioBufferStatus(AudioOutputBufferStatus? status) => _audioStatus = status;

    public void Initialize(MachineConfiguration configuration, string sessionDirectory, string? saveDirectory = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        bool initialized = false;
        try
        {
            _configuration = configuration;
            _contentDirectory = Path.Combine(sessionDirectory, "content");
            _systemDirectory = Path.Combine(sessionDirectory, "system");
            _saveDirectory = saveDirectory ?? Path.Combine(sessionDirectory, "saves");
            Directory.CreateDirectory(_contentDirectory); Directory.CreateDirectory(_systemDirectory); Directory.CreateDirectory(_saveDirectory);
            _firmwarePaths = Emulators.Common.Interop.Functions.FirmwareFunctions.ResolvePaths(configuration);
            _megaCdBiosRegion = PrepareMegaCdBios(configuration);
            Stream? assembly = null;
            try { assembly = File.OpenRead(typeof(ManagedCore).Assembly.Location); CoreSha256 = Convert.ToHexString(SHA256.HashData(assembly)); }
            finally { assembly?.Dispose(); }
            MediaConfiguration? cartridge = null;
            foreach (MediaConfiguration media in (configuration.Media ?? []).Where(media => media.IsInserted).OrderBy(media => media.MountOrder))
            {
                string path = Path.GetFullPath(media.Path);
                if (UsesMasterSystemMedia())
                {
                    ValidateMasterSystemMedia(media);
                    if (IsMasterSystemSegaCard(media)) _masterSystemSegaCard ??= GetMasterSystemSegaCard(path);
                    else _masterSystemCartridge ??= path;
                }
                else if (configuration.Model == ModelConstants.Sc3000 && media.Category == MediaCategory.Tape)
                {
                    _sc3000Tape ??= ReadSc3000Tape(path);
                }
                else if (configuration.Model == ModelConstants.Sf7000
                    && (media.Category == MediaCategory.Floppy || IsSf7000Disk(path)))
                {
                    _disks.Add(path);
                    _sf7000WriteProtected[path] = media.IsReadOnly;
                }
                else if (Path.GetExtension(path).Equals(".m3u", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string line in File.ReadLines(path))
                    {
                        string entry = line.Trim();
                        if (entry.Length != 0 && !entry.StartsWith('#')) _disks.Add(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, entry)));
                    }
                }
                else if (media.Category == MediaCategory.CompactDisc || (IsDreamcast ? IsDreamcastDisc(path) : IsDisc(path) || (configuration.Model == ModelConstants.Saturn && IsSaturnDisc(path)))) _disks.Add(path);
                else cartridge ??= media;
            }
            if (_disks.Count != 0 && ModelConstants.IsMegaDriveFamily(configuration.Model)
                && !ModelConstants.HasMegaCd(configuration.Model)
                && !(ModelConstants.IsMegaDriveFamily(configuration.Model) && configuration.MegaCdEnabled))
                throw new InvalidDataException(ErrorMessages.MediaRefused());
            _diskIndex = _disks.Count == 0 ? -1 : 0;
            _contentPath = _masterSystemCartridge ?? _masterSystemSegaCard ?? cartridge?.Path ?? _disks.FirstOrDefault() ?? string.Empty;
            if (!IsDreamcast && _contentPath.Length != 0 && CoreConstants.Definition.PrepareContent is { } prepare)
                _contentPath = prepare(configuration, _contentPath, _contentDirectory);
            StartSystem();
            initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }

    private void StartSystem(bool savePrevious = true)
    {
        if (IsDreamcast)
        {
            StartDreamcast();
            ClearAudio();
            return;
        }
        if (_configuration!.Model == ModelConstants.Saturn)
        {
            try { if (savePrevious) SavePersistent(); }
            finally { DisposeSaturn(); }
            StartSaturn();
            ClearAudio();
            return;
        }

        ISegaMachine? previous = _system;
        try { if (previous is not null && savePrevious) SavePersistent(); }
        finally { try { previous?.Dispose(); } finally { _system = null; } }
        _settings = CreateSettings();
        ISegaMachine? next = null;
        bool transferred = false;
        try
        {
            var resources = new MachineResources(_settings, _bitmap, BitmapWidth, BitmapHeight, BitmapPitch,
                SampleRate, OpenMedia, LoadFirmware, _lifetime.Token);
            next = Factories.BoardFactory.Create(_configuration!.Model, resources);
            _system = next;
            if (next is Sf7000Machine sf7000)
            {
                sf7000.LoadIpl(LoadFirmware);
                string? disk = !_ejected && _diskIndex >= 0 ? _disks[_diskIndex] : null;
                sf7000.SetDisk(disk, disk is not null && Sf7000DiskWritable(disk));
                if (!next.Load(string.Empty)) throw new InvalidDataException(ErrorMessages.ContentRefused());
                sf7000.ConnectPrinter(_configuration.Options?.GetValueOrDefault(Sf7000PrintFile.DirectoryOption));
            }
            else if (!next.Load(_contentPath)) throw new InvalidDataException(ErrorMessages.ContentRefused());
            if (next is ISegaComputer computer && _sc3000Tape is { } tape)
                computer.InsertTape(tape);
            next.RefreshConfiguration(Number("overclock", 100));
            next.PollInput = PollInputs;
            LoadPersistent();
            transferred = true;
        }
        finally { if (!transferred) { try { next?.Dispose(); } finally { _system = null; } } }
        ClearAudio();
    }

    private static bool IsDisc(string path) => Path.GetExtension(path).ToLowerInvariant() is ".cue" or ".iso" or ".chd" or ".cdi" or ".mds" or ".ccd";
    private static bool IsSaturnDisc(string path) => Path.GetExtension(path).ToLowerInvariant() is ".cue" or ".iso" or ".bin" or ".mds" or ".ccd" or ".chd" or ".cdi";
    private static bool IsSf7000Disk(string path) => Path.GetExtension(path).ToLowerInvariant() is ".sf" or ".sf7";

    private string SaturnBackupPath => Path.Combine(_saveDirectory, "saturn.segaemu.brm");

    private void StartSaturn()
    {
        string? disc = !_ejected && _diskIndex >= 0 ? _disks[_diskIndex] : null;
        if (disc is not null && !IsSaturnDisc(disc))
            throw new InvalidDataException(ErrorMessages.ContentRefused());

        var cartridge = new SaturnCartridge(static bytes => SaturnMemory.FormatBackupRam(bytes));
        const SaturnCartridge.CartridgeType cartridgeType = SaturnCartridge.CartridgeType.None;
        cartridge.Initialize(cartridgeType, null);
        InitializeSaturnControllers();

        SmpcRegion region = GetOption("region_detect") switch
        {
            "ntsc-u" => SmpcRegion.NorthAmerica,
            "pal" => SmpcRegion.Europe,
            "ntsc-j" => SmpcRegion.Japan,
            _ => SmpcRegion.AutoDetect
        };
        bool? pal = GetOption("vdp_mode") switch
        {
            "50hz" => true,
            "60hz" => false,
            _ => null
        };
        string mpegPath = ResolveFirmwarePath(SegaEmuFirmware.SaturnMpegRomFileName);
        SaturnMachine.CdInitialization cd = new(
            cartridgeType, disc is null ? SaturnCdInterface.Dummy : SaturnCdInterface.Iso, disc,
            File.Exists(mpegPath) ? mpegPath : null, null, null,
            static _ => throw new InvalidDataException(ErrorMessages.ContentRefused()),
            static (_, _) => -1, () => { }, static (_, _) => -1, () => { },
            static _ => { }, static _ => { });
        SaturnScspHost.Connections audio = new(
            Random.Shared.Next,
            GetSaturnAudioSpace, ReceiveSaturnAudio, static _ => { });
        SaturnMachine.Connections connections = new(
            NotifySh2Write: static (_, _) => { },
            Cd: cd,
            MpegCard: new SaturnMpegCard(),
            Scsp: audio,
            Peripheral: _saturnPeripheral,
            MarkFramePolled: () => { },
            DoMovie: () => { },
            FrameCounter: () => unchecked((int)_sequence),
            MovieActive: () => false,
            ApplyCheats: () => { },
            FlushBackups: SavePersistent,
            FlushTsunami: () => { });

        ScspEngine scspEngine = GetOption("scsp_engine") switch
        {
            "legacy" => ScspEngine.Legacy,
            "pipeline" => ScspEngine.Pipeline,
            "scsp2" => ScspEngine.Scsp2,
            "accurate" => ScspEngine.Accurate,
#if USE_SCSP2
            _ => ScspEngine.Scsp2
#else
            _ => ScspEngine.Legacy
#endif
        };
        _saturnScsp2 = scspEngine == ScspEngine.Scsp2;
        bool useCdBlockLle = GetOption("cdblock_lle") == "enabled";
        int numThreads = Environment.ProcessorCount;
        Stream? bios = null;
        Stream? backup = null;
        Stream? sh1Rom = null;
        try
        {
            bios = OpenMedia(ResolveFirmwarePath(SegaEmuFirmware.SaturnBiosFileName));
            if (bios is null && useCdBlockLle)
                throw new FileNotFoundException("Saturn BIOS", SegaEmuFirmware.SaturnBiosFileName);
            if (useCdBlockLle)
            {
                string sh1Path = ResolveFirmwarePath(SegaEmuFirmware.SaturnSh1RomFileName);
                sh1Rom = OpenMedia(sh1Path) ?? throw new FileNotFoundException("Saturn SH-1 ROM", sh1Path);
            }
            backup = OpenMedia(SaturnBackupPath);
            _saturn = new SaturnMachine(connections, new(new SaturnMemory(), cartridge),
                region, clockSync: false, baseTime: 0, pal: pal,
                bios: bios, useSh2Cache: GetOption("sh2_cache") == "enabled",
                useSh2DmaTiming: false, useCdBlockLle: useCdBlockLle,
                useScuDmaTiming: false, useNewScsp: false,
                useThreads: numThreads > 1, numThreads: numThreads,
                backupRam: backup, sh1Rom: sh1Rom, scspEngine: scspEngine,
                useDspDynarec: GetOption("scsp_dsp") == OptionConstants.Dynarec,
                useScuDspDynarec: GetOption(OptionConstants.ScuDsp) == OptionConstants.Dynarec,
                useSoundCpuDynarec: GetOption(OptionConstants.SaturnSoundCpu) == OptionConstants.Dynarec,
                useCpuDynarec: GetOption(OptionConstants.SaturnCpu) == OptionConstants.Dynarec,
                useCpuThreads: GetOption(OptionConstants.SaturnCpuThreads) == "enabled");
        }
        finally
        {
            try { backup?.Dispose(); }
            finally
            {
                try { sh1Rom?.Dispose(); }
                finally { bios?.Dispose(); }
            }
        }
    }

    private void DisposeSaturn()
    {
        try { _saturn?.Dispose(); }
        finally { _saturn = null; Array.Clear(_saturnDevices); }
    }

    private void InitializeSaturnControllers()
    {
        SegaInputTopology.Validate(_configuration!);
        _saturnPeripheral.ResetPorts();
        Array.Clear(_saturnDevices);
        var ports = SegaInputTopology.Ports(_configuration!);
        int player = 0;
        for (int port = 0; port < SaturnInputConstants.PhysicalPorts; port++)
        {
            var data = port == 0 ? _saturnPeripheral.Port1 : _saturnPeripheral.Port2;
            if (SegaInputTopology.Root(_configuration!, port) == PeripheralCategory.SegaSaturnMultitap)
            {
                var ids = ports.Where(item => item.Parent == port).Select(item => SaturnControllerId(item.Peripheral)).ToArray();
                foreach (var device in SaturnPeripheral.SetMultitap(data, ids))
                    if (device is not null) _saturnDevices[player++] = device;
            }
            else if (SaturnControllerId(SegaInputTopology.Root(_configuration!, port)) is { } id)
                _saturnDevices[player++] = SaturnPeripheral.AddPeripheral(data, id);
        }
    }

    private void SetSaturnController(int port, PeripheralCategory controller)
    {
        _configuration = RetroMediaLab.Emulation.Sega.Common.Functions.ControllerFunctions.WithControllerType(_configuration!, port, controller);
        InitializeSaturnControllers();
    }

    private static SaturnPeripheralId? SaturnControllerId(PeripheralCategory controller) => controller switch
        {
            PeripheralCategory.Automatic or PeripheralCategory.Joypad or PeripheralCategory.SegaSaturnController or
                PeripheralCategory.SegaSaturnVirtuaStick or PeripheralCategory.SegaSaturnTwinStick => SaturnPeripheralId.Pad,
            PeripheralCategory.SegaSaturnThreeDControlPad => SaturnPeripheralId.ThreeDimensionalPad,
            PeripheralCategory.SegaSaturnShuttleMouse => SaturnPeripheralId.Mouse,
            PeripheralCategory.SegaSaturnVirtuaGun => SaturnPeripheralId.Gun,
            PeripheralCategory.SegaSaturnArcadeRacer => SaturnPeripheralId.Wheel,
            PeripheralCategory.SegaSaturnMissionStick => SaturnPeripheralId.MissionStick,
            _ => null
        };

    private int GetSaturnAudioSpace()
    {
        lock (_saturnAudioGate)
            return _samples.Length / 2 - _saturnAudioFrames;
    }

    private void ReceiveSaturnAudio(ReadOnlySpan<int> left, ReadOnlySpan<int> right, int frames)
    {
        lock (_saturnAudioGate)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                int destination = (_saturnAudioFrames + frame) * 2;
                _samples[destination] = (short)Math.Clamp(left[frame], short.MinValue, short.MaxValue);
                _samples[destination + 1] = (short)Math.Clamp(right[frame], short.MinValue, short.MaxValue);
            }
            _saturnAudioFrames += frames;
        }
    }

    private void PollSaturnInput()
    {
        lock (_inputGate)
        {
            _polledInput = _pendingInput;
            _pendingInput = ConsumePointing(_pendingInput);
        }
        for (uint port = 0; port < _saturnDevices.Length; port++)
        {
            if (_saturnDevices[port] is not { } memory)
                continue;
            Span<byte> pad = memory.Span;
            int buttons = unchecked((ushort)ReadEmulatedInput(port, 1, 0, 256));
            SaturnPeripheralId id = SaturnPeripheral.GetId(pad);
            if (id == SaturnPeripheralId.Mouse)
            {
                EmulationPointerState pointer = Pointing(port);
                if (pointer.Left) SaturnPeripheral.MouseLeftPressed(pad);
                else SaturnPeripheral.MouseLeftReleased(pad);
                if (pointer.Middle) SaturnPeripheral.MouseMiddlePressed(pad);
                else SaturnPeripheral.MouseMiddleReleased(pad);
                if (pointer.Right) SaturnPeripheral.MouseRightPressed(pad);
                else SaturnPeripheral.MouseRightReleased(pad);
                if ((buttons & (1 << 3)) != 0) SaturnPeripheral.MouseStartPressed(pad);
                else SaturnPeripheral.MouseStartReleased(pad);
                int x = pointer.DeltaX;
                int y = pointer.DeltaY;
                SaturnPeripheral.MouseMove(pad, x, invert_mouse != 0 ? y : -y);
                continue;
            }
            if (id == SaturnPeripheralId.Gun)
            {
                EmulationPointerState pointer = Pointing(port);
                if (pointer.Left || (buttons & 1) != 0) SaturnPeripheral.GunTriggerPressed(pad);
                else SaturnPeripheral.GunTriggerReleased(pad);
                if ((buttons & (1 << 3)) != 0) SaturnPeripheral.GunStartPressed(pad);
                else SaturnPeripheral.GunStartReleased(pad);
                int x = (ReadPointingAxis((int)port, 0) + SaturnInputConstants.AxisMaximum) * (SaturnInputConstants.GunWidth - 1) / SaturnInputConstants.AxisSpan;
                int y = (ReadPointingAxis((int)port, 1) + SaturnInputConstants.AxisMaximum) * (SaturnInputConstants.GunHeight - 1) / SaturnInputConstants.AxisSpan;
                SaturnPeripheral.GunPosition(pad, x, y);
                continue;
            }
            if ((buttons & (1 << 3)) != 0) SaturnPeripheral.PadStartPressed(pad);
            else SaturnPeripheral.PadStartReleased(pad);
            if (id != SaturnPeripheralId.MissionStick)
            {
                if ((buttons & (1 << 4)) != 0) SaturnPeripheral.PadUpPressed(pad);
                else SaturnPeripheral.PadUpReleased(pad);
                if ((buttons & (1 << 5)) != 0) SaturnPeripheral.PadDownPressed(pad);
                else SaturnPeripheral.PadDownReleased(pad);
            }
            if (id != SaturnPeripheralId.Wheel && id != SaturnPeripheralId.MissionStick)
            {
                if ((buttons & (1 << 6)) != 0) SaturnPeripheral.PadLeftPressed(pad);
                else SaturnPeripheral.PadLeftReleased(pad);
                if ((buttons & (1 << 7)) != 0) SaturnPeripheral.PadRightPressed(pad);
                else SaturnPeripheral.PadRightReleased(pad);
            }
            if ((buttons & (1 << 8)) != 0) SaturnPeripheral.PadBPressed(pad);
            else SaturnPeripheral.PadBReleased(pad);
            if ((buttons & (1 << 9)) != 0) SaturnPeripheral.PadYPressed(pad);
            else SaturnPeripheral.PadYReleased(pad);
            if ((buttons & (1 << 10)) != 0) SaturnPeripheral.PadZPressed(pad);
            else SaturnPeripheral.PadZReleased(pad);
            if ((buttons & (1 << 11)) != 0) SaturnPeripheral.PadCPressed(pad);
            else SaturnPeripheral.PadCReleased(pad);
            if ((buttons & (1 << 12)) != 0) SaturnPeripheral.PadLTriggerPressed(pad);
            else SaturnPeripheral.PadLTriggerReleased(pad);
            if ((buttons & (1 << 13)) != 0) SaturnPeripheral.PadRTriggerPressed(pad);
            else SaturnPeripheral.PadRTriggerReleased(pad);
            if ((buttons & (1 << 0)) != 0) SaturnPeripheral.PadAPressed(pad);
            else SaturnPeripheral.PadAReleased(pad);
            if ((buttons & (1 << 1)) != 0) SaturnPeripheral.PadXPressed(pad);
            else SaturnPeripheral.PadXReleased(pad);

            if (id is SaturnPeripheralId.ThreeDimensionalPad or SaturnPeripheralId.Wheel or SaturnPeripheralId.MissionStick)
            {
                EmulationControllerState controller = port < _polledInput.Controllers.Count
                    ? _polledInput.Controllers[(int)port]
                    : EmulationControllerState.Empty;
                SaturnPeripheral.Axis1Value(pad, (uint)((controller.LeftX - short.MinValue) * 255 / ushort.MaxValue));
                if (id != SaturnPeripheralId.Wheel)
                    SaturnPeripheral.Axis2Value(pad, (uint)((controller.LeftY - short.MinValue) * 255 / ushort.MaxValue));
                if (id == SaturnPeripheralId.MissionStick)
                    SaturnPeripheral.Axis3Value(pad, (uint)((controller.RightY - short.MinValue) * 255 / ushort.MaxValue));
                else if (id == SaturnPeripheralId.ThreeDimensionalPad)
                {
                    int leftTrigger = (buttons & (1 << 12)) != 0 && controller.LeftTrigger == 0 ? short.MaxValue : controller.LeftTrigger;
                    int rightTrigger = (buttons & (1 << 13)) != 0 && controller.RightTrigger == 0 ? short.MaxValue : controller.RightTrigger;
                    SaturnPeripheral.Axis3Value(pad, (uint)(Math.Max(0, leftTrigger) * 255 / short.MaxValue));
                    SaturnPeripheral.Axis4Value(pad, (uint)(Math.Max(0, rightTrigger) * 255 / short.MaxValue));
                }
            }
        }
    }

    private void PublishSaturnVideo(SaturnVideoSoftware video)
    {
        const int bytesPerPixel = 4;
        int width = video.DisplayWidth;
        int pitch = width * bytesPerPixel;
        int? parity = video.DisplayFieldParity;
        int height = parity.HasValue ? video.DisplayHeight / 2 : video.DisplayHeight;
        // La trame publiée peut survivre au rendu suivant. Tous les octets sont écrits ici.
        byte[] pixels = GC.AllocateUninitializedArray<byte>(checked(pitch * height));
        ReadOnlySpan<byte> source = MemoryMarshal.AsBytes(video.DisplayBuffer);
        // R V B A → B V R 0 pour quatre pixels contigus.
        var order = Vector128.Create((byte)2, 1, 0, byte.MaxValue, 6, 5, 4, byte.MaxValue,
            10, 9, 8, byte.MaxValue, 14, 13, 12, byte.MaxValue);
        for (int y = 0; y < height; y++)
        {
            int sourceRow = parity is { } field ? y * 2 + field : y;
            var row = source.Slice(sourceRow * pitch, pitch);
            var output = pixels.AsSpan(y * pitch, pitch);
            int i = 0;
            if (Vector128.IsHardwareAccelerated)
            {
                ref byte input = ref MemoryMarshal.GetReference(row);
                ref byte target = ref MemoryMarshal.GetReference(output);
                for (; i <= pitch - Vector128<byte>.Count; i += Vector128<byte>.Count)
                {
                    var color = Vector128.LoadUnsafe(ref input, (nuint)i);
                    Vector128.Shuffle(color, order).StoreUnsafe(ref target, (nuint)i);
                }
            }
            for (; i < pitch; i += bytesPerPixel)
            {
                output[i] = row[i + 2];
                output[i + 1] = row[i + 1];
                output[i + 2] = row[i];
                output[i + 3] = 0;
            }
        }
        LatestVideoFrame = new(pixels, width, height, pitch, EmulationPixelFormat.Xrgb8888, 4f / 3f, _sequence, _timestamp)
        {
            ScanMode = parity switch
            {
                0 => EmulationVideoScanMode.InterlacedEvenField,
                1 => EmulationVideoScanMode.InterlacedOddField,
                _ => EmulationVideoScanMode.Progressive
            }
        };
    }
    private Stream? OpenMedia(string path)
    {
        _lifetime.Token.ThrowIfCancellationRequested();
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.RandomAccess) : null;
    }
    public void RunFrame() => RunFrame(null);

    void IEmulatorCore.RunFrame(Action beforeVideoCapture) => RunFrame(beforeVideoCapture);

    private void RunFrame(Action? beforeDreamcastCapture)
    {
        if (_dreamcast is null && _saturn is null && _system is null)
            throw new InvalidOperationException(ErrorMessages.CoreNotInitialized());
        bool completed = false;
        try
        {
            bool skipVideo = _dreamcast is null && _saturn is null && ShouldSkipFrame();
            short[]? samples = null;
            int count;
            if (_dreamcast is { } dreamcast)
            {
                if (!ExecuteDreamcastFrame(dreamcast))
                {
                    // A stopped producer has no new audio or video to publish.
                    completed = true;
                    return;
                }
                count = _dreamcastAudioSamples / 2;
            }
            else if (_saturn is { } saturn)
            {
                if (!_saturnScsp2) _saturnAudioFrames = 0;
                PollSaturnInput();
                saturn.ExecuteFrame();
                if (_saturnScsp2)
                {
                    lock (_saturnAudioGate)
                    {
                        count = _saturnAudioFrames;
                        samples = _samples.AsSpan(0, count * 2).ToArray();
                        _saturnAudioFrames = 0;
                    }
                }
                else count = _saturnAudioFrames;
            }
            else
                count = _system!.RunFrame(_samples, skipVideo);
            _timestamp += TimeSpan.FromSeconds(1 / FramesPerSecond);
            _sequence++;
            if (_dreamcast is null && _saturn is { } currentSaturn) PublishSaturnVideo(currentSaturn.Video);
            else if (_dreamcast is null && (!skipVideo || LatestVideoFrame is null)) PublishVideo(_system!);
            samples ??= _samples.AsSpan(0, count * 2).ToArray();
            AudioChunk chunk = new(samples, SampleRate, count, _sequence, _timestamp);
            LatestAudioChunk = chunk;
            while (_audio.Count >= 8) { _bufferedAudioFrames -= _audio.Dequeue().FrameCount; _overruns++; }
            _audio.Enqueue(chunk); _bufferedAudioFrames += count;
            if (_dreamcast is not null)
            {
                beforeDreamcastCapture?.Invoke();
                PublishDreamcastVideo();
            }
            completed = true;
        }
        finally { if (!completed) Dispose(); }
    }
    public bool TryDequeueAudio(out AudioChunk? chunk)
    {
        if (_audio.TryDequeue(out chunk)) { _bufferedAudioFrames -= chunk.FrameCount; return true; }
        return false;
    }
    private void ClearAudio()
    {
        lock (_saturnAudioGate)
            _saturnAudioFrames = 0;
        _audio.Clear();
        _bufferedAudioFrames = 0;
        LatestAudioChunk = null;
    }
    public void SetInput(EmulationInputSnapshot snapshot) { lock (_inputGate) _pendingInput = snapshot; }
    public void HardReset()
    {
        if (_dreamcast is not null) ResetDreamcast(true);
        else if (_saturn is { } saturn) saturn.Reset();
        else _system!.Reset();
        ClearAudio();
    }
    public void SoftReset()
    {
        if (_dreamcast is not null) ResetDreamcast(false);
        else if (_saturn is { } saturn) saturn.ResetButton();
        else _system!.Reset(false);
        ClearAudio();
    }
    public byte[] SaveState()
    {
        if (!SupportsSaveStates) throw new NotSupportedException();
        if (_dreamcast is not null)
            return _dreamcast!.CaptureState();
        byte[] bytes = new byte[_system!.StateSize];
        int length = _system.SaveState(bytes);
        if (length != bytes.Length) Array.Resize(ref bytes, length);
        return bytes;
    }
    public void LoadState(ReadOnlySpan<byte> state)
    {
        if (!SupportsSaveStates) throw new NotSupportedException();
        if (_dreamcast is { } dreamcast)
        {
            _dreamcastVideo?.InvalidateFrameReadbacks();
            dreamcast.RestoreState(state.ToArray());
        }
        else if (_system!.LoadState(state.ToArray()) == 0)
            throw MachineExceptions.SavedStateIncompatible();
        ClearAudio();
    }
    public DiskStatus GetDiskStatus() => new(_disks.Count, _diskIndex, _ejected,
        _disks.Select((path, index) => new DiskImageStatus(index, path, Path.GetFileNameWithoutExtension(path))).ToArray());
    public void SelectDisk(int index)
    {
        if ((uint)index >= _disks.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (!_ejected) MountDisc(_disks[index]);
        _diskIndex = index;
    }
    private void MountDisc(string path)
    {
        if (_dreamcast is not null) ChangeDreamcastDisc(path);
        else if (_system is Sf7000Machine sf7000) sf7000.SetDisk(path, Sf7000DiskWritable(path));
        else if (_saturn is { } saturn)
        {
            if (!IsSaturnDisc(path)) throw new InvalidDataException(ErrorMessages.ContentRefused());
            saturn.ChangeDisc(path);
        }
        else _system!.MountDisc(path);
    }
    private bool Sf7000DiskWritable(string path) =>
        _sf7000WriteProtected.TryGetValue(Path.GetFullPath(path), out bool protectedMedia) && !protectedMedia;

    private string? GetSelectedMasterSystemConverter() => _configuration is { } config
        ? ModelConstants.GetMasterSystemConverter(config.Model, config.Options) : null;

    private bool UsesMasterSystemMedia() => _configuration?.Model is ModelConstants.MasterSystem or ModelConstants.MasterSystemII
        || GetSelectedMasterSystemConverter() is not null;

    private bool HasSegaCardSlot() => _configuration?.Model == ModelConstants.MasterSystem
        || GetSelectedMasterSystemConverter() == ModelConstants.MasterSystemConverterI;

    private void ValidateMasterSystemMedia(MediaConfiguration media)
    {
        if (media.Category != MediaCategory.Cartridge
            || media.Slot != default && media.Slot != EmulationMediaSlot.Cartridge0 && media.Slot != EmulationMediaSlot.Cartridge1)
            throw new InvalidDataException(ErrorMessages.ContentRefused());
        if (GetSelectedMasterSystemConverter() is not null &&
            ConfigurationValidationFunctions.IsIncompatibleMedia(ModelCatalog.Get(ModelConstants.MegaDrive), media, _configuration!.Options))
            throw new InvalidDataException(ErrorMessages.MediaRefused());
    }

    private static bool IsMasterSystemSegaCard(MediaConfiguration media) => media.Slot == EmulationMediaSlot.Cartridge1
        || Path.GetExtension(media.Path).Equals(".mv", StringComparison.OrdinalIgnoreCase);

    private string GetMasterSystemSegaCard(string path) => HasSegaCardSlot()
        ? path : throw new InvalidDataException(ErrorMessages.ContentRefused());

    private void SetMasterSystemMedia(string? cartridge, string? card)
    {
        string next = cartridge ?? card ?? string.Empty;
        if (!StringComparer.OrdinalIgnoreCase.Equals(_contentPath, next))
        {
            SavePersistent();
            _contentPath = next;
            StartSystem(savePrevious: false);
        }
        _masterSystemCartridge = cartridge;
        _masterSystemSegaCard = card;
    }

    public void InsertMedia(MediaConfiguration media)
    {
        if (UsesMasterSystemMedia())
        {
            ValidateMasterSystemMedia(media);
            if (IsMasterSystemSegaCard(media))
                SetMasterSystemMedia(_masterSystemCartridge, GetMasterSystemSegaCard(media.Path));
            else
                SetMasterSystemMedia(media.Path, _masterSystemSegaCard);
        }
        else if (_system is ISegaComputer computer && media.Category == MediaCategory.Tape)
        {
            EmulationTapeSignal tape = ReadSc3000Tape(media.Path);
            computer.InsertTape(tape);
            _sc3000Tape = tape;
        }
        else if (_dreamcast is not null)
        {
            MountDisc(media.Path);
            int index = _disks.IndexOf(media.Path);
            if (index < 0) { index = _disks.Count; _disks.Add(media.Path); }
            _diskIndex = index;
            _ejected = false;
        }
        else if (IsDisc(media.Path) || (_saturn is not null && IsSaturnDisc(media.Path))
            || (_system is Sf7000Machine && (media.Category == MediaCategory.Floppy || IsSf7000Disk(media.Path))))
        {
            int index = _disks.IndexOf(media.Path);
            if (index < 0) { index = _disks.Count; _disks.Add(media.Path); }
            if (_system is Sf7000Machine) _sf7000WriteProtected[Path.GetFullPath(media.Path)] = media.IsReadOnly;
            MountDisc(media.Path);
            _diskIndex = index; _ejected = false;
        }
        else { SavePersistent(); _contentPath = media.Path; StartSystem(savePrevious: false); }
    }
    public void EjectMedia(EmulationMediaSlot slot)
    {
        if (UsesMasterSystemMedia())
        {
            if (slot == EmulationMediaSlot.Cartridge0) SetMasterSystemMedia(null, _masterSystemSegaCard);
            else if (slot == EmulationMediaSlot.Cartridge1 && HasSegaCardSlot())
                SetMasterSystemMedia(_masterSystemCartridge, null);
            else throw new InvalidDataException(ErrorMessages.ContentRefused());
        }
        else if (_system is ISegaComputer computer && slot == EmulationMediaSlot.Tape0)
        {
            computer.EjectTape();
            _sc3000Tape = null;
        }
        else if (_system is Sf7000Machine sf7000 && slot == EmulationMediaSlot.Floppy0)
        {
            sf7000.SetDisk(null);
            _ejected = true;
        }
        else if (slot.Category == EmulationMediaCategory.CompactDiscDrive)
        {
            if (_dreamcast is not null) ChangeDreamcastDisc(null);
            else if (_saturn is { } saturn) saturn.ChangeDisc(null);
            else _system!.UnmountDisc();
            _ejected = true;
        }
        else { SavePersistent(); _contentPath = string.Empty; StartSystem(savePrevious: false); }
    }
    private EmulationTapeSignal ReadSc3000Tape(string path)
    {
        if (!Path.GetExtension(path).Equals(".wav", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(ErrorMessages.ContentRefused());
        return EmulationSdk.MediaProcessing.ReadTapeAsync(path, _lifetime.Token)
            .GetAwaiter().GetResult();
    }


    public void SaveMediaChanges(EmulationMediaSlot slot)
    {
        if (_system is Sf7000Machine machine && slot == EmulationMediaSlot.Floppy0) machine.SaveDiskChanges();
        else SavePersistent();
    }
    public bool HasUnsavedMediaChanges(EmulationMediaSlot slot) =>
        _system is Sf7000Machine machine && slot == EmulationMediaSlot.Floppy0
            ? machine.DiskHasChanges : _saturn?.BackupRamWritten == true;
    public void Stop()
    {
        try { SavePersistent(); }
        finally
        {
            try { try { DisposeDreamcast(); } finally { DisposeSaturn(); } }
            finally
            {
                try { _system?.Dispose(); }
                finally { _system = null; _sc3000Tape = null; _masterSystemCartridge = _masterSystemSegaCard = null; ClearAudio(); LatestVideoFrame = null; }
            }
        }
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _lifetime.Cancel(); }
        finally { try { Stop(); } finally { _lifetime.Dispose(); _audioStatus = null; } }
    }
}
