using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.Hardware.Serial;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;
using System.Diagnostics;
using System.IO;
using System.Text;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Chips.Memory.Flash;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal NaomiSerialIds BoardSerialIds { get; } = new();
    internal HollyChip Holly { get; private set; } = null!;
    internal Sh4Machine Sh4 { get; } = new();
    internal AicaMachine AicaChip { get; } = new();
    private readonly DreamcastMemoryMap _memoryMap;

    private DreamcastEmulator()
    {
        _memoryMap = new DreamcastMemoryMap(Sh4, BoardSerialIds, AicaChip);
    }

    private readonly GdRomMedia _gdRomMedia = new();
    private DreamcastExecutionWorker? _vblankProducer;
    private const string Hks0100ProductId = "HDR-0094";
    private readonly Hks0100TouchScreen _touchScreen = new();
    internal static readonly DreamcastEmulator Instance = new();
    private const string BiosTitle = "Dreamcast BIOS";

    private static void LoadSpecialSettings()
    {
        string productId = DreamcastSettings.Content.GameId;
        Trace.TraceInformation($"Game ID is [{productId}]");
        if (Instance.Sh4.Platform.IsConsole)
        {
            if (productId == "T13008D 05" || productId == "T13006N"
                    || productId == "T40205N"
                    || productId == "T40204D 50"
                    || productId == "MK-51052"
                    || productId == "HDR-0076"
                    || productId == "MK-51007"
                    || productId == "HDR-0013"
                    || productId == "6108099"
                    || productId == "T2106M"
                    || productId == "T18702M"
                    || productId == "T40401N"
                    || productId == "T-45001D05"
                    || productId == "MK-51058"
                    || productId == "HDR-0078"
                    || productId == "MK-5105850"
                    || productId == "T22904N"
                    || productId == "T7016D  50"
                    || productId == "MK-51059"
                    || productId == "MK-5105950"
                    || productId == "HDR-0016"
                    || productId == "T46902M"
                    || productId == "HDR-0115"
                    || productId == "T17716N"
                    || productId == "T17715D"
                    || productId == "T4503M"
                    || productId == "T20108M"
                    || productId == "T47101M"
                    || productId == "T16801M"
                    || productId == "T18704M"
                    || productId == "T20133M"
                    || productId == "HDR-0072"
                    || productId == "HDR-0152"
                    || productId == "HDR-0124"
                    || productId == "T23203M"
                    || productId == "T27802M"
                    || productId == "T20128M"
                    || productId == "T20104M"
                    || productId == "T20105M"
                    || productId == "T20130M"
                    || productId == "T20112M"
                    || productId == "T36901M"
                    || productId == "T46901M"
                    || productId == "T9507N"
                    || productId == "T9505D"
                    || productId == "T9513M"
                    || productId == "T30701D 50"
                    || productId == "T9507M"
                    || productId == "T20109M"
                    || productId == "T38701M")
            {
                Trace.TraceInformation($"Enabling RTT Copy to VRAM for game {productId}");
                DreamcastOptions.RenderToTextureBuffer.Override(true);
            }
            if (productId == "HDR-0176" || productId == "RDC-0057")
            {
                Trace.TraceInformation($"Enabling translucent depth multipass for game {productId}");
                DreamcastOptions.TranslucentPolygonDepthMask.Override(true);
            }
            if (productId == "MK-51182")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(1e8f);
            }
            else if (productId == "T-8109N"
                    || productId == "T8107D  50"
                    || productId == "T-8101M"
                    || productId ==  "DR001")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(100f);
            }
            else if (productId == "T15110N"
                    || productId == "T15105D 50")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(0.1f);
            }
            else if (productId == "T-8116N"
                    || productId == "T-8112D-50")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(1000f);
            }
            else if (productId == "T1247M")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(10000f);
            }
            ReadOnlySpan<byte> areas = DreamcastReios.IpMetadata.AreaSymbols;
            bool regionUsa = areas.Contains((byte)'U');
            bool regionEurope = areas.Contains((byte)'E');
            bool regionJapan = areas.Contains((byte)'J');
            if (regionUsa || regionEurope || regionJapan)
            {
                switch (DreamcastOptions.Region.Value)
                {
                case 0:
                    if (!regionJapan)
                    {
                        Trace.TraceInformation($"Japan region not supported. Using {(regionUsa ? "USA" : "Europe")} instead");
                        DreamcastOptions.Region.Override(regionUsa ? 1 : 2);
                    }
                    break;
                case 1:
                    if (!regionUsa)
                    {
                        Trace.TraceInformation($"USA region not supported. Using {(regionEurope ? "Europe" : "Japan")} instead");
                        DreamcastOptions.Region.Override(regionEurope ? 2 : 0);
                    }
                    break;
                case 2:
                    if (!regionEurope)
                    {
                        Trace.TraceInformation($"Europe region not supported. Using {(regionUsa ? "USA" : "Japan")} instead");
                        DreamcastOptions.Region.Override(regionUsa ? 1 : 0);
                    }
                    break;
                case 3:
                    if (regionUsa)
                        DreamcastOptions.Region.Override(1);
                    else if (regionEurope)
                        DreamcastOptions.Region.Override(2);
                    else
                        DreamcastOptions.Region.Override(0);
                    break;
                }
            }
            else
                Trace.TraceWarning("No region specified in IP.BIN");
            if (DreamcastOptions.Broadcast.Value == 4)
                DreamcastOptions.Broadcast.Override(DreamcastOptions.Region.Value == 2 ? 1 : 0);
            if (DreamcastOptions.Cable.Value <= 1 && (!DreamcastReios.IpMetadata.SupportsVga()
                    || productId == "T-12504N"
                    || productId == "12502D-50"))
            {
                Trace.TraceInformation("Game doesn't support VGA. Using TV Composite instead");
                DreamcastOptions.Cable.Override(3);
            }
            if (DreamcastOptions.Cable.Value == 2 &&
                    (productId == "T40602N"
                    || productId == "T9710N"
                    || productId == "MK-51152"
                    || productId == "T-9701N"
                    || productId == "T1203N"
                    || productId == "T1203M"
                    || productId == "T13002N"
                    || productId == "T13003N"
                    || productId == "T1209N"
                    || productId == "T1208M"
                    || productId == "T1235M"
                    || productId == "T22901N"
                    || productId == "T28202M"
                    || productId == "T9512N"))
            {
                Trace.TraceInformation("Game doesn't support RGB. Using TV Composite instead");
                DreamcastOptions.Cable.Override(3);
            }
            if (productId == "T7001D  50"
                || productId == "T40505D 50"
                || productId == "T18702M"
                || productId == "T0019M"
                || productId == "T0020M"
                || productId == "HDR-0187"
                || productId == "T15104D 50"
                || productId == "MK-51152"
                || DreamcastReios.IpMetadata.IsMilCd())
            {
                Trace.TraceInformation("Forcing real BIOS");
                DreamcastOptions.UseReios.Override(false);
            }
            else if (productId == "T17708N"
                || productId == "T17711D"
                || productId == "T46509M"
                || productId == "T36901M")
            {
                Trace.TraceInformation("Forcing HLE BIOS");
                DreamcastOptions.UseReios.Override(true);
            }
            if (productId == "T-9707N"
                || productId == "MK-51146"
                || productId == "T-9702D-50"
                || productId == "T41601N"
                || productId == "T-8116N"
                || productId == "T1206N")
            {
                Trace.TraceInformation("Forcing NTSC broadcasting");
                DreamcastOptions.Broadcast.Override(0);
            }
            else if (productId == "T-9709D-50"
                || productId == "T-8112D-50"
                || productId == "T7014D  50"
                || productId == "T10001D 50"
                || productId == "MK-5101050"
                || productId == "12502D-50"
                || productId == "T46605D 80")
            {
                Trace.TraceInformation("Forcing PAL broadcasting");
                DreamcastOptions.Broadcast.Override(1);
            }
            if (productId == "T1102M"
                    || productId == "T00000A"
                    || productId == "T15124N 00"
                    || productId == "T9503M"
                    || productId == "T5202M"
                    || productId == "T5301M")
            {
                Trace.TraceInformation("Forcing Full Framebuffer Emulation");
                DreamcastOptions.EmulateFramebuffer.Override(true);
            }
            if (productId == "T-8102N")
            {
                Trace.TraceInformation("Forcing English Language");
                DreamcastOptions.Language.Override(1);
            }
            if (productId == "T-9701N"
                    || productId == "T9701D")
            {
                Trace.TraceInformation("Disabling Native Depth Interpolation");
                DreamcastOptions.NativeDepthInterpolation.Override(false);
            }
            int layers = 0;
            if (productId == "MK-51011"
                    || productId == "MK-5101153")
                layers = 72;
            else if (productId == "T13001N"
                    || productId == "HDR-0003"
                    || productId == "T13001D-05"
                    || productId == "T13001D 18")
                layers = 80;
            else if (productId == "T2102M"
                    || productId == "T-8118N"
                    || productId == "T-8117D-50"
                    || productId == "T13002N"
                    || productId == "T13002D")
                layers = 64;
            else if (productId == "T2106M")
                layers = 48;
            else if (productId == "T1212M")
                layers = 96;
            else if (productId == "T-9707N"
                    || productId == "T-9709D-50"
                    || productId == "T17721N"
                    || productId == "T46604D")
                layers = 152;
            else if (productId == "MK-51033"
                    || productId == "MK-5103350"
                    || productId == "HDR-0103")
                layers = 96;
            else if (productId == "T40203N")
                layers = 80;
            else if (productId == "T40212N"
                    || productId == "T17726D 50")
                layers = 86;
            else if (productId == "T44102N")
                layers = 100;
            else if (productId == "T12502N"
                    || productId == "T12501D 50")
                layers = 200;
            else if (productId == "T9708D  50")
                layers = 173;
            else if (productId == "MK-51038"
                    || productId == "MK-5103850"
                    || productId == "HDR-0026"
                    || productId == "36801N"
                    || productId == "36802D 80"
                    || productId == "36802D 18")
                layers = 116;
            else if (productId == "T15112N")
                layers = 44;
            else if (productId == "T1208N"
                    || productId == "T7009D50")
                layers = 56;
            if (layers != 0) {
                Trace.TraceInformation($"Forcing {layers} transparent layers");
                DreamcastOptions.PerPixelLayers.Override(layers);
            }
            if (productId == "HDR-0113"
                    || productId == "HDR-0091")
            {
                Trace.TraceInformation("Forcing DCNet use");
                DreamcastOptions.UseDCNet.Override(true);
            }
            if ((productId == "HDR-0164"
                    || productId == "MK-5118450")
                    && DreamcastReios.IpMetadata.DiscNumber[..5].SequenceEqual("4/4  "u8))
                DreamcastOptions.WidescreenGameHacks.Override(false);
        }
        else if (Instance.Sh4.Platform.IsArcade)
        {
            if (productId == "COSMIC SMASH IN JAPAN"
                    || productId == "MONKEY BALL JAPAN VERSION")
            {
                Trace.TraceInformation($"Enabling translucent depth multipass for game {productId}");
                DreamcastOptions.TranslucentPolygonDepthMask.Override(true);
            }
            if (productId == "BEACH SPIKERS JAPAN"
                    || productId == "CHOCO MARKER"
                    || productId == "LOVE AND BERRY USA VER1.003"
                    || productId == "LOVE AND BERRY USA VER2.000")
            {
                Trace.TraceInformation($"Enabling RTT Copy to VRAM for game {productId}");
                DreamcastOptions.RenderToTextureBuffer.Override(true);
            }
            if (productId == "RADIRGY NOA")
            {
                Trace.TraceInformation($"Disabling Free Play for game {productId}");
                DreamcastOptions.ForceFreePlay.Override(false);
            }
            if (productId == "VIRTUAL-ON ORATORIO TANGRAM") {
                Trace.TraceInformation($"Forcing Japan region for game {productId}");
                DreamcastOptions.Region.Override(0);
            }
            if (productId == "CAPCOM VS SNK PRO  JAPAN")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(10000f);
            }
            if (productId == "SEGA STRIKE FIGHTER IN JPN-SLAVE")
                DreamcastSettings.Aica.MuteAudio = true;
        }
    }

    internal partial void Reset(bool hard)
    {
        if (TryRunOnExecutionOwner(() => Reset(hard))) return;
        DrainVblankProducer();
        if (hard)
        {
            DreamcastHost.EndNetworkHandshake?.Invoke();
            Instance.Sh4.UnprotectWatchedMemory();
            Instance.Sh4.ResetMemoryWatch();
        }
        Instance.Sh4.ResetScheduler(hard);
        Holly.GraphicsReset(hard);
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.Reset(hard);
        if (hard)
        {
            DreamcastMapleVmu.ResetTone();
            GdRom.Media.ResetAudioSamples();
        }
        DreamcastAudioClock.Reset(hard);
        GetSh4Executor().Reset(true);
        Instance.Sh4.ResetMemory(hard);
    }

    private static void SetPlatform(Sh4PlatformSystem system)
    {
        const uint KiB = 1024;
        const uint MiB = 1024 * KiB;
        var platform = Instance.Sh4.Platform;
        if (platform.VramSize != 0)
            _memoryMap.UnprotectVram(0, platform.VramSize);
        switch (system)
        {
            case Sh4PlatformSystem.Dreamcast:
                platform.RamSize = DreamcastOptions.RamMod32MB.Value ? 32 * MiB : 16 * MiB;
                platform.VramSize = 8 * MiB;
                platform.AramSize = 2 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 128 * KiB;
                break;
            case Sh4PlatformSystem.Naomi:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 32 * KiB;
                break;
            case Sh4PlatformSystem.Naomi2:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 32 * KiB;
                break;
            case Sh4PlatformSystem.Atomiswave:
                platform.RamSize = 16 * MiB;
                platform.VramSize = 8 * MiB;
                platform.AramSize = 2 * MiB;
                platform.BiosSize = 128 * KiB;
                platform.FlashSize = 128 * KiB;
                break;
            case Sh4PlatformSystem.SystemSp:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 128 * KiB;
                break;
            default:
                Sh4Machine.Die("Unsupported platform");
                break;
        }
        platform.System = system;
        platform.RamMask = platform.RamSize - 1;
        platform.VramMask = platform.VramSize - 1;
        platform.AramMask = platform.AramSize - 1;
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.ConfigureRam(platform.AramSize, platform.AramMask);
        Instance.Holly.GraphicsConfigureHardware(new HollyGraphicsHardware(
            platform.VramSize, platform.VramMask, platform.IsArcade,
            platform.System == Sh4PlatformSystem.Naomi2));
        Instance.Sh4.InitializeMappings();
    }

    internal partial void Init()
    {
        if (_state is not (State.Uninitialized or State.Terminated))
        {
            Sh4Machine.Verify(_state == State.Init);
            return;
        }

        DreamcastConsoleState.ResetDma();
        Instance.Sh4.BindMemoryMap(_memoryMap);
        var hollyHost = new DreamcastHollyHost(Sh4, AicaChip, RequestReset);
        Holly = new HollyChip(hollyHost, MapleMachine.Bus);
        bool initialized = false;
        try
        {
            DreamcastOptions.ApplyGraphicsOptions();
            _memoryMap.BindHolly(Holly);
            global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.BindHostInputs(new AicaHostInputs(
                static () => Instance.Sh4.RollbackEnabled,
                static version => Instance.Sh4.Platform.System == Sh4PlatformSystem.Atomiswave &&
                    version < DreamcastStateCompatibilityConstants.AtomiswaveAudioRamLayoutVersion
                    ? DreamcastStateCompatibilityConstants.LegacyAtomiswaveAudioRamPadding : 0,
                static (condition, expression, function, file, line) =>
                    Sh4Machine.Verify(condition, expression, function, file, line)));
            Instance.Sh4.BindMachine(
                BoardSerialIds.WriteBoardId, BoardSerialIds.ReadBoardId, GetSh4Executor,
                static () => DreamcastSettings.Aica.MuteAudio,
                static () => DreamcastSettings.Input.FastForwardMode,
                RequestReset, RestartCpu, DreamcastHost.Exit, DreamcastReios.Trap);
            Holly.GraphicsBind(VBlank, () => GetSh4Executor().Stop());
            Holly.GraphicsBindClock(hollyHost, Instance.Sh4.GetClockCycles);
            DreamcastHostStorage.BindGraphicsStorage(Holly);
            MapleSettings.BindGraphicsPointingInput(Holly);
            Holly.GraphicsBindHostInputs(new HollyGraphicsHostInputs(
                static () => DreamcastSettings.Input.FastForwardMode,
                static () => Instance.Sh4.Content.GameId,
                static () => Instance.Sh4.Content.Path,
                Instance.Sh4.GetWritableDataPath,
                Sh4HostNotifications.Translate,
                Sh4Machine.EnterHostFloatingPointMode,
                Instance.Sh4.RestoreGuestFloatingPointMode));
            Holly.GraphicsBindDiagnostics(
                static (condition, expression, function, file, line) =>
                    Sh4Machine.Verify(condition, expression, function, file, line),
                static (reason, function, file, line) => Sh4Machine.Die(reason, function, file, line));
            DreamcastFirmwareStorage.Bind(new(
                static () => new(
                    DreamcastOptions.Region.Value, DreamcastOptions.Language.Value, DreamcastOptions.Broadcast.Value,
                    DreamcastOptions.IspUsername.Value, DreamcastSettings.Content.FileName, DreamcastSettings.Content.GameId,
                    DreamcastOptions.MultiboardSlaves.Value, DreamcastSettings.Naomi.Slave,
                    DreamcastSettings.Naomi.DrivingSimSlave != 0, DreamcastOptions.GGPOEnable.Value,
                    DreamcastSettings.Network.Md5.Bios, DreamcastSettings.Network.Md5.NvMemory,
                    DreamcastSettings.Network.Md5.NvMemory2),
                DreamcastHostStorage.FindFlash, DreamcastHostStorage.GetFlashSavePath,
                DreamcastHostStorage.GetArcadeFlashPath, DreamcastHostStorage.GetFileBasename, DreamcastResources.Load,
                DreamcastReios.SetFlash, DreamcastReios.Reset));
            MapleMachine.BindHost(static () => DreamcastOptions.UsePhysicalVmuMemory.Value, Run);
            Instance.Sh4.ReserveAddressSpace();
            SetPlatform(Sh4PlatformSystem.Dreamcast);
            Hardware.GDROM.GdRom.Media = _gdRomMedia;
            DreamcastEmulator.Instance.Holly.AttachG1Device(Hardware.GDROM.GdRom.BusDevice);
            DreamcastDiscDrive.Init();
            Holly.GraphicsInit();
            global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.Init();
            DreamcastMapleVmu.ResetTone();
            GdRom.Media.ResetAudioSamples();
            global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.ReadExternalAudio = GdRom.Media.ReadAudioSample;
            DreamcastAudioClock.Init();
            Instance.Sh4.InitializeMemory();
            Instance.Sh4.BindExternalClockSlots(() => new Sh4SchedulerSaveSlots(
                DreamcastAudioClock.SampleSchedulerId, DreamcastAudioClock.RtcSchedulerId,
                Holly.G1EventId, Holly.MapleEventId, Holly.G2EventId,
                Holly.GraphicsRenderEndEventId, Holly.GraphicsVblankEventId));
            DreamcastReios.Init();

#if !SH4_DYNAREC_NONE
            _recompiler = Instance.Sh4.CreateRecompiler();
            _recompiler.Initialize();
            if (DreamcastOptions.DynarecEnabled.Value)
                Trace.TraceInformation("Using Recompiler");
            else
#endif
                Trace.TraceInformation("Using Interpreter");
            _interpreter = Instance.Sh4.CreateInterpreter();
            _interpreter.Initialize();
            _state = State.Init;
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Holly.Dispose();
        }
    }

    internal partial Sh4Execution GetSh4Executor()
    {
#if !SH4_DYNAREC_NONE
        if (DreamcastOptions.DynarecEnabled.Value)
            return _recompiler!;
#endif
        return _interpreter!;
    }

    internal static partial Sh4PlatformSystem GetGamePlatform(string filename)
    {
        if (DreamcastSettings.Naomi.Slave)
            return Sh4PlatformSystem.Naomi;
        if (filename.Length == 0)
            return Sh4PlatformSystem.Dreamcast;
        string extension = DreamcastHostStorage.GetFileExtension(filename);
        if (extension.Length == 0)
            return Sh4PlatformSystem.Dreamcast;
        if (extension is "zip" or "7z" or "bin" or "dat" or "lst")
            return DreamcastHost.RequireArcadeDevices().GetPlatform(filename);
        return Sh4PlatformSystem.Dreamcast;
    }

    internal partial void LoadGame(string? path, DreamcastLoadProgress? progress)
    {
        Init();
        try
        {
            Debug.WriteLine($"Loading game {path ?? "(nil)"}");

            if (!string.IsNullOrEmpty(path))
            {
                DreamcastSettings.Content.Path = path;
                try
                {
                    var file = DreamcastHostStorage.GetFileInfo(DreamcastSettings.Content.Path);
                    DreamcastSettings.Content.FileName = file.Name;
                    if (DreamcastSettings.Content.Title.Length == 0)
                        DreamcastSettings.Content.Title = DreamcastHostStorage.GetFileBasename(file.Name);
                }
                catch (DreamcastStorageException)
                {
                    if (!DreamcastSettings.Naomi.Slave)
                        throw;
                    DreamcastSettings.Content.FileName = path;
                }
            }
            else
            {
                DreamcastSettings.Content.Path = string.Empty;
                DreamcastSettings.Content.FileName = string.Empty;
            }

            SetPlatform(GetGamePlatform(DreamcastSettings.Content.FileName));
            Instance.Sh4.MapDefaultMemory();
            DreamcastOptions.Reset();
            DreamcastOptions.Load(false);
            Reset(true);
            DreamcastSettings.Network.Md5.Clear();
            MapleMachine.ClearDigests();

            if (Instance.Sh4.Platform.IsConsole)
            {
                if (DreamcastSettings.Content.Path.Length == 0)
                {
                    if (!DreamcastFirmwareStorage.LoadFiles())
                        throw new DreamcastException(string.Format(Sh4HostNotifications.Translate("No BIOS file found in {0}"),
                            DreamcastHostStorage.GetFlashSavePath("", "")));
                    DreamcastDiscDrive.InitDrive("");
                }
                else
                {
                    string extension = DreamcastHostStorage.GetFileExtension(DreamcastSettings.Content.Path);
                    if (extension != "elf")
                    {
                        if (DreamcastDiscDrive.InitDrive(DreamcastSettings.Content.Path))
                        {
                            LoadGameSpecificSettings();
                            if (DreamcastOptions.UseReios.Value || !DreamcastFirmwareStorage.LoadFiles())
                            {
                                DreamcastFirmwareStorage.LoadHle();
                                Trace.TraceInformation("Did not load BIOS, using reios");
                                if (!DreamcastOptions.UseReios.Value && DreamcastOptions.UseReios.IsReadOnly)
                                    Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("This game requires a real BIOS"), 15000);
                            }
                        }
                        else
                        {
                            DreamcastSettings.Content.Path = string.Empty;
                            if (!DreamcastFirmwareStorage.LoadFiles())
                                throw new DreamcastException(Sh4HostNotifications.Translate("This media cannot be loaded"));
                            DreamcastDiscDrive.InitDrive("");
                        }
                    }
                    else
                    {
                        DreamcastFirmwareStorage.LoadHle();
                        DreamcastDiscDrive.InitDrive("");
                    }
                }

                if (DreamcastSettings.Content.Path.Length == 0)
                    DreamcastSettings.Content.Title = BiosTitle;
                if (progress is not null)
                    progress.Progress = 1.0f;
            }
            else if (Instance.Sh4.Platform.IsArcade)
            {
                DreamcastHost.RequireArcadeDevices().LoadRom(DreamcastSettings.Content.Path, DreamcastSettings.Content.FileName, progress);
                DreamcastFirmwareStorage.LoadFiles();
                LoadGameSpecificSettings();
                DreamcastHost.RequireArcadeDevices().LoadBios(path);
            }

            MapleMachine.DestroyDevices();
            MapleMachine.CreateDevices();
            if (Instance.Sh4.Platform.IsConsole && DreamcastSettings.Content.GameId == Hks0100ProductId)
            {
                _touchScreen.Reset();
                Instance.Sh4.AttachSerialFifoPeripheral(_touchScreen);
            }
            if (Instance.Sh4.Platform.IsNaomi)
                DreamcastHost.RequireArcadeDevices().ConfigureEeprom();

#if USE_RACHIEVEMENTS
            if (DreamcastOptions.GGPOEnable.Value)
                DreamcastOptions.EnableAchievements.Override(false);
            DreamcastSettings.RaHardcoreMode = DreamcastOptions.EnableAchievements.Value
                && DreamcastOptions.AchievementsHardcoreMode.Value && DreamcastHost.ArcadeDevices?.NetworkSupported != true;
#endif
            if (DreamcastHost.ResetCheats?.Invoke(DreamcastSettings.Content.GameId) == true)
            {
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Widescreen cheat activated"), 2000);
                DreamcastOptions.ScreenStretching.Override(134);
            }
            LoadGameSpecificSettings();
            DreamcastHost.BeginNetworkHandshake?.Invoke();
            DreamcastSettings.Input.FastForwardMode = false;
            DreamcastEvents.Broadcast(DreamcastEvent.Start);
            if (DreamcastSettings.Content.Path.Length != 0)
            {
#if !LIBRETRO
                if (DreamcastOptions.GGPOEnable.Value)
                    DreamcastStateFiles.Load(-1);
                else if (DreamcastOptions.AutoLoadState.Value
                    && DreamcastHost.ArcadeDevices?.NetworkSupported != true && !DreamcastSettings.Naomi.Multiboard)
                    DreamcastStateFiles.Load(DreamcastOptions.SavestateSlot.Value);
#endif
            }
            if (progress is not null)
            {
#if GDB_SERVER
                if (DreamcastOptions.GDB.Value && DreamcastOptions.GDBWaitForConnection.Value)
                    progress.Label = "Waiting for debugger...";
                else
#endif
                    progress.Label = Sh4HostNotifications.Translate("Starting...");
            }
            _state = State.Loaded;
        }
        catch
        {
            _state = State.Error;
            throw;
        }
    }

    private partial void RunInternal()
    {
        _runner.Init();
        try
        {
            if (_singleStep)
            {
                GetSh4Executor().Step();
                _singleStep = false;
            }
            else if (_stepRangeTo != 0)
            {
                while (Instance.Sh4.ProgramCounter >= _stepRangeFrom
                    && Instance.Sh4.ProgramCounter < _stepRangeTo)
                {
                    GetSh4Executor().Step();
                }
                _stepRangeFrom = 0;
                _stepRangeTo = 0;
            }
            else
            {
                do
                {
                    _resetRequested = false;
                    GetSh4Executor().Run();
                    if (_resetRequested)
                    {
                        DreamcastFirmwareStorage.SaveFiles();
                        Reset(false);
                        if (!RestartCpu())
                            _resetRequested = false;
                    }
                }
                while (_resetRequested);
            }
        }
        catch
        {
            _runner.Term();
            throw;
        }
    }

    internal partial void UnloadGame()
    {
        try
        {
            Stop();
        }
        catch (Exception)
        {
        }

        if (_state is State.Loaded or State.Error)
        {
#if !LIBRETRO
            if (_state == State.Loaded && DreamcastOptions.AutoSaveState.Value
                && DreamcastSettings.Content.Path.Length != 0 && !DreamcastSettings.Naomi.Multiboard
                && !DreamcastOptions.GGPOEnable.Value && DreamcastHost.ArcadeDevices?.NetworkSupported != true)
                DreamcastStateFiles.SaveAutomatic(false);
#endif
            try
            {
                Reset(true);
            }
            catch (DreamcastException error)
            {
                Trace.TraceError(error.Message);
            }
            finally
            {
                Instance.Sh4.DetachSerialFifoPeripheral(_touchScreen);
            }
            MapleMachine.DestroyDevices(true);
            DreamcastOptions.Reset();
            DreamcastOptions.Load(false);
            DreamcastSettings.Content.Reset();
            Instance.Sh4.Platform.System = Sh4PlatformSystem.Dreamcast;
            Instance.Holly.GraphicsTerminateCustomTextures();
            _state = State.Init;
            DreamcastEvents.Broadcast(DreamcastEvent.Terminate);
        }
    }

    internal partial void Term()
    {
        try
        {
            UnloadGame();
            if (_state == State.Init)
            {
                Instance.Sh4.TerminateDebugger();
                if (_interpreter is { } interpreter)
                {
                    try { interpreter.Terminate(); }
                    finally { _interpreter = null; }
                }
                if (_recompiler is { } recompiler)
                {
                    try { recompiler.Terminate(); }
                    finally { _recompiler = null; }
                }
                Instance.Holly.GraphicsTerminateCustomTextures();
                DreamcastReios.Term();
                try { DreamcastAudioClock.Term(); }
                finally
                {
                    try { global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.Term(); }
                    finally { global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.ReadExternalAudio = null; }
                }
                Holly.GraphicsTerm();
                Instance.Sh4.TerminateMemory();
                DreamcastDiscDrive.Term();
                DreamcastHost.EndNetworkSession?.Invoke();
                _state = State.Terminated;
            }
        }
        finally
        {
            try
            {
                try { StopVblankProducer(); }
                finally
                {
                    try { StopContinuousProducer(); }
                    finally { _runner.Term(); }
                }
            }
            finally
            {
                try { DreamcastAudioClock.Term(); }
                finally
                {
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.ReadExternalAudio = null;
                    try { Holly?.Dispose(); }
                    finally { Instance.Sh4.ReleaseAddressSpace(); }
                }
            }
        }
    }

    internal partial void Stop()
    {
        if (_state != State.Running)
        {
            try { StopVblankProducer(); }
            finally { StopContinuousProducer(); }
            return;
        }
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastHost.EndNetworkHandshake?.Invoke();

        try
        {
            lock (_mutex)
            {
                _state = State.Loaded;
                GetSh4Executor().Stop();
            }
        }
        finally
        {
            try { StopVblankProducer(); }
            finally { StopContinuousProducer(); }
        }
        if (DreamcastOptions.ThreadedRendering.Value && !DreamcastOptions.VblankPacing.Value)
        {
            if (_continuousProducer?.IsWorkerThread == true)
            {
                StopContinuousProducer();
                return;
            }
            try
            {
                Instance.Holly.GraphicsCancelEmulationWait();
            }
            finally
            {
                try
                {
                    CheckStatus(true);
                }
                catch (DreamcastException error)
                {
                    Trace.TraceWarning(error.Message);
                    throw;
                }
            }
            DreamcastFirmwareStorage.SaveFiles();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
        }
        else
        {
#if ANDROID
            _stopRequested = true;
#else
            DreamcastAudioOutput.Reset();
            DreamcastFirmwareStorage.SaveFiles();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
#endif
        }
    }

    internal partial void RequestReset()
    {
        _resetRequested = true;
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastHost.EndNetworkHandshake?.Invoke();
        GetSh4Executor().Stop();
    }

    internal static partial void LoadGameSpecificSettings()
    {
        if (Instance.Sh4.Platform.IsConsole)
        {
            DreamcastReios.DiskId();
            string gameId = Encoding.Latin1.GetString(DreamcastReios.IpMetadata.ProductNumber).TrimEnd();
            int terminator = gameId.IndexOf('\0');
            if (terminator >= 0)
                gameId = gameId[..terminator];
            DreamcastSettings.Content.GameId = gameId;
            if (gameId.Length == 0)
                return;
        }

        LoadSpecialSettings();
        DreamcastOptions.SetGameId(DreamcastSettings.Content.GameId);
        Instance.Holly.GraphicsInitCustomTextures();
        DreamcastOptions.Load(true);

        if (DreamcastOptions.GGPOEnable.Value || DreamcastSettings.RaHardcoreMode)
            DreamcastOptions.Sh4Clock.Override(200);
        if (DreamcastSettings.RaHardcoreMode)
        {
            DreamcastOptions.WidescreenGameHacks.Override(false);
            DreamcastOptions.DynarecEnabled.Override(true);
        }
    }

    internal partial void Step()
    {
        _singleStep = true;
        Start();
        Stop();
    }

    internal partial void StepRange(uint from, uint to)
    {
        _stepRangeFrom = from;
        _stepRangeTo = to;
        Start();
        Stop();
    }

    internal partial void LoadState(DreamcastStateDeserializer reader)
    {
        if (TryRunOnExecutionOwner(() => LoadState(reader))) return;
        DrainVblankProducer();
        if (!Instance.Holly.GraphicsHasPreloadedCustomTextures())
        {
            Instance.Holly.GraphicsTerminateCustomTextures();
            Instance.Holly.GraphicsInitCustomTextures();
        }
        Instance.Sh4.FlushMmuTable();
#if !SH4_DYNAREC_NONE
        _recompiler!.ResetCompiledBlocks();
#endif
        Instance.Sh4.UnprotectWatchedMemory();
        Instance.Sh4.ResetMemoryWatch();

        DreamcastAudioOutput.Reset();
        DreamcastStateSerializer.Deserialize(reader);

        Instance.Sh4.SetMmuState();
        GetSh4Executor().ResetCache();
        DreamcastEvents.Broadcast(DreamcastEvent.LoadState);
    }

    internal partial void SetNetworkState(bool online)
    {
        if (TryRunOnExecutionOwner(() => SetNetworkState(online))) return;
        if (DreamcastSettings.Network.Online != online)
        {
            DreamcastSettings.Network.Online = online;
            Debug.WriteLine($"Network state {(online ? 1 : 0)}");
            if (online && Instance.Sh4.Platform.IsConsole && DreamcastOptions.Sh4Clock.Value != 200)
            {
                DreamcastOptions.Sh4Clock.Override(200);
                GetSh4Executor().ResetCache();
            }
            DreamcastEvents.Broadcast(DreamcastEvent.Network);
        }
        DreamcastSettings.Input.FastForwardMode &= !online;
    }

    internal partial void Run()
    {
        Sh4Machine.Verify(_state == State.Running);
        _startTime = Instance.Sh4.GetClockCycles();
        if (!_singleStep && _stepRangeTo == 0)
            GetSh4Executor().Start();
        try
        {
            RunInternal();
            if (Ggpo.Active())
                Ggpo.NextFrame();
        }
        catch (Exception error)
        {
            Trace.TraceError($"Exception: {error.Message}");
            SetNetworkState(false);
            _state = State.Error;
            GetSh4Executor().Stop();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
            throw;
        }
    }

    internal partial void Start()
    {
        if (!DreamcastOptions.ThreadedRendering.Value || !DreamcastOptions.VblankPacing.Value)
            StopVblankProducer();
        if (_state == State.Running)
            return;
        if (_state != State.Loaded)
        {
            Trace.TraceWarning($"Unexpected emu state {(int)_state}");
            return;
        }

        _state = State.Running;
        Instance.Sh4.SetMemoryHandlers();
        if (DreamcastOptions.GGPOEnable.Value && DreamcastOptions.ThreadedRendering.Value)
            DreamcastOptions.EmulateFramebuffer.Override(false);
        Instance.Sh4.SetUpSerialPort();
        Instance.Sh4.ProtectWatchedMemory();

        if (DreamcastOptions.ThreadedRendering.Value && !DreamcastOptions.VblankPacing.Value)
        {
            lock (_mutex)
            {
                ReleaseCpuExecutionOwner();
                GetSh4Executor().Start();
                _continuousProducer = new DreamcastExecutionWorker(
                    RunThread, CancelVblankExecution, Instance.Holly.GraphicsWakeRenderConsumer,
                    ReleaseCpuExecutionOwner);
                try { _continuousGeneration = _continuousProducer.Request(); }
                catch
                {
                    try { _continuousProducer.Dispose(); }
                    finally { _continuousProducer = null; }
                    throw;
                }
            }
        }
        else
        {
            _stopRequested = false;
            DreamcastAudioOutput.Reset();
        }

        DreamcastEvents.Broadcast(DreamcastEvent.Resume);
    }

    private void RunThread()
    {
        Thread.CurrentThread.Name ??= "SegaEmu-emu";
        DreamcastAudioOutput.Reset();
        try
        {
            while ((_state == State.Running || _singleStep || _stepRangeTo != 0)
                && _continuousProducer?.ExitRequested != true)
            {
                _startTime = Instance.Sh4.GetClockCycles();
                RunInternal();
                if (!Ggpo.NextFrame())
                    break;
            }
        }
        catch
        {
            SetNetworkState(false);
            GetSh4Executor().Stop();
            throw;
        }
        finally
        {
            DreamcastAudioOutput.Reset();
        }
    }

    private partial bool CheckStatus(bool wait)
    {
        try
        {
            DreamcastExecutionWorker? result;
            long generation;
            lock (_mutex)
            {
                result = _continuousProducer;
                generation = _continuousGeneration;
            }
            if (result is not null)
            {
                if (!wait && !result.IsCompleted(generation))
                    return true;
                try { result.Complete(generation); }
                finally { StopContinuousProducer(); }
            }
            return false;
        }
        catch
        {
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
            _state = State.Error;
            throw;
        }
    }

    internal partial bool Render()
    {
        if (!DreamcastOptions.ThreadedRendering.Value || !DreamcastOptions.VblankPacing.Value)
            StopVblankProducer();
        if (!DreamcastOptions.ThreadedRendering.Value)
        {
            StopContinuousProducer();
            if (_stopRequested)
            {
                _stopRequested = false;
                DreamcastAudioOutput.Reset();
                DreamcastFirmwareStorage.SaveFiles();
                DreamcastEvents.Broadcast(DreamcastEvent.Pause);
                return false;
            }
            if (_state != State.Running)
                return false;
            Run();
            return true;
        }
        if (DreamcastOptions.VblankPacing.Value)
            return RenderVblankBudget();
        if (!CheckStatus())
            return false;
        if (_state != State.Running)
            return false;
        return Holly.GraphicsSingleFrame(true);
    }

    private bool RenderVblankBudget()
    {
        DreamcastExecutionWorker producer;
        long generation;
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            if (_vblankProducer is { IsAlive: false } finished)
            {
                finished.Dispose();
                _vblankProducer = null;
            }
            if (_vblankProducer is null)
            {
                ReleaseCpuExecutionOwner();
                _vblankProducer = new DreamcastExecutionWorker(
                    Run, CancelVblankExecution, Instance.Holly.GraphicsWakeRenderConsumer,
                    ReleaseCpuExecutionOwner);
            }
            producer = _vblankProducer;
            generation = producer.Request();
        }
        Exception? renderFailure = null;
        try
        {
            Instance.Holly.GraphicsRenderUntilProducerStops(() => producer.IsCompleted(generation));
        }
        catch (Exception error)
        {
            renderFailure = error;
            _state = State.Error;
            CancelVblankExecution();
            throw;
        }
        finally
        {
            bool producerFailed = true;
            try
            {
                producer.Complete(generation);
                producerFailed = false;
            }
            catch (Exception executionFailure) when (renderFailure is not null)
            {
                throw new AggregateException(renderFailure, executionFailure);
            }
            finally
            {
                if (producerFailed || renderFailure is not null || _state == State.Error)
                {
                    _state = State.Error;
                    StopVblankProducer();
                }
            }
        }

        return true;
    }

    private void CancelVblankExecution()
    {
        try { GetSh4Executor().Stop(); }
        finally
        {
            try { AicaChip.RequestExecutionExit(); }
            finally { Holly.GraphicsCancelEmulationWait(); }
        }
    }

    private void StopVblankProducer()
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex)
            producer = _vblankProducer;
        if (producer is null)
            return;
        try
        {
            producer.Dispose();
        }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(_vblankProducer, producer) && !producer.IsAlive)
                    _vblankProducer = null;
        }
    }

    private void StopContinuousProducer()
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex) producer = _continuousProducer;
        if (producer is null) return;
        try { producer.Dispose(); }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(_continuousProducer, producer) && !producer.IsAlive)
                    _continuousProducer = null;
        }
    }

    private bool TryRunOnExecutionOwner(Action action)
    {
        DreamcastExecutionWorker? producer;
        long generation;
        bool continuous;
        lock (_mutex)
        {
            continuous = _continuousProducer is not null;
            producer = _continuousProducer ?? _vblankProducer;
            generation = _continuousGeneration;
        }
        if (producer is null || producer.IsWorkerThread) return false;
        try
        {
            if (!continuous)
            {
                producer.InvokeOwner(action);
                return true;
            }
            producer.InvokeOwner(() =>
            {
                action();
                if (_state == State.Running) GetSh4Executor().Start();
            });
            producer.Complete(generation);
            lock (_mutex)
                if (_state == State.Running && ReferenceEquals(_continuousProducer, producer))
                    _continuousGeneration = producer.Request();
            return true;
        }
        catch
        {
            if (continuous) StopContinuousProducer();
            else StopVblankProducer();
            throw;
        }
    }

    private void DrainVblankProducer()
    {
        if (_vblankProducer?.IsWorkerThread == true) return;
        try { _vblankProducer?.Drain(); }
        finally { StopVblankProducer(); }
    }

    private void ReleaseCpuExecutionOwner()
    {
        try { _recompiler?.ReleaseExecutionResources(); }
        finally
        {
            try { global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.ReleaseExecutionResources(); }
            finally { _runner.Term(); }
        }
    }

    internal partial void VBlank()
    {
        DreamcastEvents.Broadcast(DreamcastEvent.VBlank);
        _runner.ExecuteTasks();
        if (!DreamcastOptions.VblankPacing.Value
            && unchecked(Instance.Sh4.GetClockCycles() - _startTime) <= 50ul * (Sh4Machine.MainClock / 1000))
            return;
        if (Ggpo.Active())
            Ggpo.EndOfFrame();
        else if (!DreamcastOptions.ThreadedRendering.Value || DreamcastOptions.VblankPacing.Value)
            GetSh4Executor().Stop();
    }

    internal partial bool RestartCpu()
    {
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            GetSh4Executor().Start();
            return true;
        }
    }

    internal partial void InsertGdRom(string path)
    {
        if (Instance.Sh4.Platform.IsArcade)
            return;
        DreamcastDiscDrive.InsertDisk(path);
        DreamcastSettings.Content.Path = path;
        DiscChange();
    }

    internal partial void OpenGdRom()
    {
        if (Instance.Sh4.Platform.IsArcade)
            return;
        DreamcastDiscDrive.OpenLid();
        DreamcastSettings.Content.Path = string.Empty;
        DiscChange();
    }

    private static partial void DiscChange()
    {
        DreamcastOptions.Reset();
        DreamcastOptions.Load(false);
        Instance.Holly.GraphicsTerminateCustomTextures();
        if (DreamcastSettings.Content.Path.Length != 0)
        {
            var file = DreamcastHostStorage.GetFileInfo(DreamcastSettings.Content.Path);
            DreamcastSettings.Content.FileName = file.Name;
            LoadGameSpecificSettings();
        }
        else
        {
            DreamcastSettings.Content.Reset();
            DreamcastSettings.Content.Title = BiosTitle;
        }

        if (DreamcastHost.ResetCheats?.Invoke(DreamcastSettings.Content.GameId) == true)
            DreamcastOptions.ScreenStretching.Override(134);
        DreamcastEvents.Broadcast(DreamcastEvent.DiscChange);
    }
}

internal sealed partial class DreamcastEvents
{
    private partial void Register(DreamcastEvent kind, Callback callback, nint argument)
    {
        Unregister(kind, callback, argument);
        _callbacks[(int)kind].Add((callback, argument));
    }

    private partial void Unregister(DreamcastEvent kind, Callback callback, nint argument)
    {
        var callbacks = _callbacks[(int)kind];
        int index = callbacks.IndexOf((callback, argument));
        if (index >= 0)
            callbacks.RemoveAt(index);
    }

    private partial void BroadcastInternal(DreamcastEvent kind)
    {
        switch (kind)
        {
            case DreamcastEvent.Start:
                MapleMachine.NotifyStart();
                break;
            case DreamcastEvent.Terminate:
                MapleMachine.NotifyTerminate();
                DreamcastAudioOutput.Reset();
                break;
            case DreamcastEvent.LoadState:
                MapleMachine.NotifyLoadState();
                break;
        }
        Holly?.GraphicsBroadcast((PvrMachineEvent)kind);
        foreach ((Callback callback, nint argument) in _callbacks[(int)kind])
            callback(kind, argument);
    }
}
