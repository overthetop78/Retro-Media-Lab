using System.Runtime.ExceptionServices;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private volatile State _state = State.Uninitialized;
    private DreamcastExecutionWorker? _continuousProducer;
    private long _continuousGeneration;
    private bool _resetRequested;
    private ulong _startTime;
    private bool _stopRequested;
    private readonly object _mutex = new();
    private Sh4Execution? _interpreter;
    private Sh4Execution? _recompiler;
    private readonly DreamcastThreadRunner _runner = new();
    private bool _hardwareInitializationStarted;
    private bool _graphicsInitializationStarted;
    private bool _aicaInitializationStarted;
    private bool _memoryInitializationStarted;

    internal bool Running => _state == State.Running;

    internal void Run(Action action) => _runner.RunOnThread(action);

    internal DreamcastHost Host { get; }
    internal DreamcastEvents Events { get; } = new();
    internal DreamcastSettings Settings { get; } = new();
    internal DreamcastOptions Options { get; }
    internal DreamcastNvMemory NvMemory { get; }
    internal DreamcastHostStorage HostStorage { get; }
    internal DreamcastAudioOutput AudioOutput { get; }
    internal DreamcastDiscSession DiscSession { get; }
    internal Hardware.GDROM.GdRom GdRom { get; }
    internal DreamcastGdRomHle GdRomHle { get; }
    internal DreamcastReios Reios { get; }
    internal DreamcastNetwork Network { get; }
    internal MapleMachine Maple { get; }
    internal HollyChip Holly { get; private set; } = null!;
    internal Sh4Machine Sh4 { get; } = new();
    internal AicaChip AicaChip { get; } = new();
    private readonly DreamcastMemoryMap _memoryMap;
    private readonly DreamcastAudioClock _audioClock;

    internal DreamcastEmulator()
    {
        Host = new DreamcastHost(this);
        HostStorage = new DreamcastHostStorage(this);
        Maple = new MapleMachine(this);
        _touchScreen = new Hks0100TouchScreen(Maple);
        Options = new DreamcastOptions(this);
        NvMemory = new DreamcastNvMemory(Sh4.Platform, AicaChip.GetRtcNow);
        AudioOutput = new DreamcastAudioOutput(AicaChip, Settings, Maple.Audio);
        GdRom = new Hardware.GDROM.GdRom(new DreamcastGdRomBus(Sh4, asserted => Holly.SetGdRomCommandInterrupt(asserted)));
        DiscSession = new DreamcastDiscSession(GdRom.Media);
        GdRomHle = new DreamcastGdRomHle(this);
        Reios = new DreamcastReios(this);
        Network = new DreamcastNetwork(this);
        _audioClock = new DreamcastAudioClock(Sh4, AicaChip);
        _memoryMap = new DreamcastMemoryMap(Sh4, AicaChip, NvMemory, Network, Options, SynchronizeAudio);
    }

    internal void SynchronizeAudio() => _audioClock.Synchronize();
    internal void RebaseAudioClock() => _audioClock.Rebase();

    internal void Reset(bool hard)
    {
        if (TryRunOnExecutionOwner(() => Reset(hard))) return;
        DrainVblankProducer();
        if (hard)
        {
            Sh4.UnprotectWatchedMemory();
            Sh4.ResetMemoryWatch();
        }
        Sh4.ResetScheduler(hard);
        Holly.GraphicsReset(hard);
        var rtc = HostStorage.ReadRtc();
        AicaChip.Reset(hard);
        if (hard) HostStorage.WriteRtc(rtc);
        if (hard)
        {
            Maple.Audio.ResetTone();
            GdRom.Media.ResetAudioSamples();
        }
        _audioClock.Reset(hard);
        GetSh4Executor().Reset(true);
        Sh4.ResetMemory(hard);
    }

    internal void Init()
    {
        if (_state is not (State.Uninitialized or State.Terminated))
        {
            Sh4Machine.Verify(_state == State.Init);
            return;
        }

        Sh4.BindMemoryMap(_memoryMap);
        var hollyHost = new DreamcastHollyHost(Sh4, AicaChip, Network, Maple, RequestReset);
        Holly = new HollyChip(hollyHost, Maple.Bus);
        _hardwareInitializationStarted = true;
        bool initialized = false;
        Exception? failure = null;
        try
        {
            BindHardwareEvents();
            BindHardware(hollyHost);
            Sh4.ReserveAddressSpace();
            ConfigurePlatform();
            Holly.AttachG1Device(GdRom.BusDevice);
            GdRom.Media.Init();
            _graphicsInitializationStarted = true;
            Holly.GraphicsInit();
            _aicaInitializationStarted = true;
            AicaChip.Init();
            HostStorage.LoadRtc();
            Maple.Audio.ResetTone();
            GdRom.Media.ResetAudioSamples();
            AicaChip.ReadExternalAudio = GdRom.Media.ReadAudioSample;
            _audioClock.Init();
            _memoryInitializationStarted = true;
            Sh4.InitializeMemory();
            Sh4.BindExternalClockSlots(() => new Sh4SchedulerSaveSlots(
                _audioClock.SampleSchedulerId, _audioClock.RtcSchedulerId,
                Holly.G1EventId, Holly.MapleEventId, Holly.G2EventId,
                Holly.GraphicsRenderEndEventId, Holly.GraphicsVblankEventId));
            GdRomHle.Init();

#if !SH4_DYNAREC_NONE
            _recompiler = Sh4.CreateRecompiler();
            _recompiler.Initialize();
#endif
            _interpreter = Sh4.CreateInterpreter();
            _interpreter.Initialize();
            _state = State.Init;
            initialized = true;
        }
        catch (Exception error) { failure = error; }
        finally
        {
            if (!initialized)
                Release(ref failure, TerminateHardware);
        }
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    internal void Term()
    {
        Exception? failure = null;
        try { UnloadGame(); }
        catch (Exception error) { failure = error; }
        finally
        {
            Release(ref failure, () => StopProducer(ref _vblankProducer));
            Release(ref failure, () => StopProducer(ref _continuousProducer));
            Release(ref failure, _runner.Term);
            Release(ref failure, TerminateHardware);
        }
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static void Release(ref Exception? failure, Action action)
    {
        try { action(); }
        catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
    }

    private void TerminateHardware()
    {
        Exception? failure = null;
        try
        {
            if (_hardwareInitializationStarted)
            {
                Release(ref failure, Sh4.TerminateDebugger);
                Sh4Execution? interpreter = _interpreter;
                _interpreter = null;
                if (interpreter is not null) Release(ref failure, interpreter.Terminate);
                Sh4Execution? recompiler = _recompiler;
                _recompiler = null;
                if (recompiler is not null) Release(ref failure, recompiler.Terminate);
                Release(ref failure, Holly.GraphicsTerminateCustomTextures);
                Release(ref failure, GdRomHle.Term);
                Release(ref failure, _audioClock.Term);
                AicaChip.ReadExternalAudio = null;
                if (_aicaInitializationStarted)
                {
                    _aicaInitializationStarted = false;
                    Release(ref failure, AicaChip.Term);
                }
                if (_graphicsInitializationStarted)
                {
                    _graphicsInitializationStarted = false;
                    Release(ref failure, Holly.GraphicsTerm);
                }
                if (_memoryInitializationStarted)
                {
                    _memoryInitializationStarted = false;
                    Release(ref failure, Sh4.TerminateMemory);
                }
            }
        }
        finally
        {
            Release(ref failure, DiscSession.Dispose);
            Release(ref failure, GdRom.Media.Term);
            if (_hardwareInitializationStarted)
            {
                Release(ref failure, Holly.Dispose);
                Release(ref failure, Sh4.ReleaseAddressSpace);
            }
            _hardwareInitializationStarted = false;
            Release(ref failure, UnbindHardwareEvents);
            _resetRequested = false;
            _stopRequested = false;
            _state = State.Terminated;
        }
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    internal void RequestReset()
    {
        _resetRequested = true;
        GetSh4Executor().Stop();
    }

}
