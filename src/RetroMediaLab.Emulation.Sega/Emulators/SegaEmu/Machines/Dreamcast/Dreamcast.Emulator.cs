using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.Hardware.Serial;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal DreamcastStateFiles StateFiles { get; }
    internal Hardware.Arcade.DreamcastArcadeDevices ArcadeHardware { get; } = new();
    internal DreamcastHost Host { get; }
    internal DreamcastEvents Events { get; } = new();
    internal DreamcastSettings Settings { get; } = new();
    internal DreamcastOptions Options { get; }
    internal DreamcastNvMemory NvMemory { get; }
    internal DreamcastFirmwareStorage FirmwareStorage { get; }
    internal DreamcastHostStorage HostStorage { get; }
    internal DreamcastConsoleState ConsoleState { get; } = new();
    internal DreamcastAudioOutput AudioOutput { get; }
    internal DreamcastDiscDrive DiscDrive { get; }
    internal Hardware.GDROM.GdRom GdRom { get; }
    internal GdRomFirmware DriveFirmware { get; }
    internal DreamcastGdRomHle GdRomHle { get; }
    internal DreamcastReios Reios { get; }
    internal DreamcastNetwork Network { get; }
    internal Ggpo Netplay { get; } = new();
    internal MapleMachine Maple { get; }
    internal NaomiSerialIds BoardSerialIds { get; } = new();
    internal HollyChip Holly { get; private set; } = null!;
    internal Sh4Machine Sh4 { get; } = new();
    internal AicaMachine AicaChip { get; } = new();
    private readonly DreamcastMemoryMap _memoryMap;
    private readonly DreamcastAudioClock _audioClock;

    internal DreamcastEmulator()
    {
        StateFiles = new DreamcastStateFiles(this);
        Host = new DreamcastHost(this);
        HostStorage = new DreamcastHostStorage(this);
        Maple = new MapleMachine(this);
        _touchScreen = new Hks0100TouchScreen(Maple);
        Options = new DreamcastOptions(this);
        NvMemory = new DreamcastNvMemory(Sh4.Platform, AicaChip.GetRtcNow);
        FirmwareStorage = new DreamcastFirmwareStorage(NvMemory);
        AudioOutput = new DreamcastAudioOutput(AicaChip, Settings, Maple.Audio);
        GdRom = new Hardware.GDROM.GdRom(new DreamcastGdRomBus(Sh4, asserted => Holly.SetGdRomCommandInterrupt(asserted)));
        DiscDrive = new DreamcastDiscDrive(GdRom.Media);
        DriveFirmware = new GdRomFirmware(GdRom);
        GdRomHle = new DreamcastGdRomHle(this);
        Reios = new DreamcastReios(this);
        Network = new DreamcastNetwork(this);
        _audioClock = new DreamcastAudioClock(Sh4, AicaChip);
        _memoryMap = new DreamcastMemoryMap(Sh4, BoardSerialIds, AicaChip, NvMemory, Network, Options, ArcadeHardware, SynchronizeAudio);
    }



    internal void SynchronizeAudio() => _audioClock.Synchronize();
    internal void RebaseAudioClock() => _audioClock.Rebase();

    internal partial void Reset(bool hard)
    {
        if (TryRunOnExecutionOwner(() => Reset(hard))) return;
        DrainVblankProducer();
        if (hard)
        {
            Host.EndNetworkHandshake?.Invoke();
            Sh4.UnprotectWatchedMemory();
            Sh4.ResetMemoryWatch();
        }
        Sh4.ResetScheduler(hard);
        Holly.GraphicsReset(hard);
        AicaChip.Reset(hard);
        if (hard)
        {
            Maple.Audio.ResetTone();
            GdRom.Media.ResetAudioSamples();
        }
        _audioClock.Reset(hard);
        GetSh4Executor().Reset(true);
        Sh4.ResetMemory(hard);
    }

    internal partial void Init()
    {
        if (_state is not (State.Uninitialized or State.Terminated))
        {
            Sh4Machine.Verify(_state == State.Init);
            return;
        }

        ConsoleState.ResetDma();
        Sh4.BindMemoryMap(_memoryMap);
        var hollyHost = new DreamcastHollyHost(Sh4, AicaChip, Network, Maple, RequestReset);
        Holly = new HollyChip(hollyHost, Maple.Bus);
        bool initialized = false;
        try
        {
            BindHardwareEvents();
            BindHardware(hollyHost);
            Sh4.ReserveAddressSpace();
            SetPlatform(Sh4PlatformSystem.Dreamcast);
            Holly.AttachG1Device(GdRom.BusDevice);
            DiscDrive.Init();
            Holly.GraphicsInit();
            AicaChip.Init();
            Maple.Audio.ResetTone();
            GdRom.Media.ResetAudioSamples();
            AicaChip.ReadExternalAudio = GdRom.Media.ReadAudioSample;
            _audioClock.Init();
            Sh4.InitializeMemory();
            Sh4.BindExternalClockSlots(() => new Sh4SchedulerSaveSlots(
                _audioClock.SampleSchedulerId, _audioClock.RtcSchedulerId,
                Holly.G1EventId, Holly.MapleEventId, Holly.G2EventId,
                Holly.GraphicsRenderEndEventId, Holly.GraphicsVblankEventId));
            Reios.Init();

#if !SH4_DYNAREC_NONE
            _recompiler = Sh4.CreateRecompiler();
            _recompiler.Initialize();
            if (Options.DynarecEnabled.Value)
                Trace.TraceInformation("Using Recompiler");
            else
#endif
                Trace.TraceInformation("Using Interpreter");
            _interpreter = Sh4.CreateInterpreter();
            _interpreter.Initialize();
            _state = State.Init;
            initialized = true;
        }
        finally
        {
            if (!initialized)
            {
                try { Holly.Dispose(); }
                finally { UnbindHardwareEvents(); }
            }
        }
    }

    internal partial Sh4PlatformSystem GetGamePlatform(string filename)
    {
        if (Settings.Naomi.Slave)
            return Sh4PlatformSystem.Naomi;
        if (filename.Length == 0)
            return Sh4PlatformSystem.Dreamcast;
        string extension = HostStorage.GetFileExtension(filename);
        if (extension.Length == 0)
            return Sh4PlatformSystem.Dreamcast;
        if (extension is "zip" or "7z" or "bin" or "dat" or "lst")
            return Host.RequireArcadeDevices().GetPlatform(filename);
        return Sh4PlatformSystem.Dreamcast;
    }

    internal partial void Term()
    {
        try
        {
            UnloadGame();
            if (_state == State.Init)
            {
                Sh4.TerminateDebugger();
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
                Holly.GraphicsTerminateCustomTextures();
                Reios.Term();
                try { _audioClock.Term(); }
                finally
                {
                    try { AicaChip.Term(); }
                    finally { AicaChip.ReadExternalAudio = null; }
                }
                Holly.GraphicsTerm();
                Sh4.TerminateMemory();
                DiscDrive.Term();
                Host.EndNetworkSession?.Invoke();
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
                try { _audioClock.Term(); }
                finally
                {
                    AicaChip.ReadExternalAudio = null;
                    try { Holly?.Dispose(); }
                    finally
                    {
                        try { Sh4.ReleaseAddressSpace(); }
                        finally { UnbindHardwareEvents(); }
                    }
                }
            }
        }
    }

    internal partial void RequestReset()
    {
        _resetRequested = true;
        if (Options.GGPOEnable.Value)
            Host.EndNetworkHandshake?.Invoke();
        GetSh4Executor().Stop();
    }

}
