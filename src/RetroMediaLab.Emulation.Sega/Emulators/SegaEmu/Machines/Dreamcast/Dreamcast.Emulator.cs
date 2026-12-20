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
    internal NaomiSerialIds BoardSerialIds { get; } = new();
    internal HollyChip Holly { get; private set; } = null!;
    internal Sh4Machine Sh4 { get; } = new();
    internal AicaMachine AicaChip { get; } = new();
    private readonly DreamcastMemoryMap _memoryMap;
    private readonly DreamcastAudioClock _audioClock;

    private DreamcastEmulator()
    {
        _audioClock = new DreamcastAudioClock(Sh4, AicaChip);
        _memoryMap = new DreamcastMemoryMap(Sh4, BoardSerialIds, AicaChip);
    }

    private readonly GdRomMedia _gdRomMedia = new();
    internal static readonly DreamcastEmulator Instance = new();

    internal partial void Reset(bool hard)
    {
        if (TryRunOnExecutionOwner(() => Reset(hard))) return;
        DrainVblankProducer();
        if (hard)
        {
            DreamcastHost.EndNetworkHandshake?.Invoke();
            Sh4.UnprotectWatchedMemory();
            Sh4.ResetMemoryWatch();
        }
        Sh4.ResetScheduler(hard);
        Holly.GraphicsReset(hard);
        AicaChip.Reset(hard);
        if (hard)
        {
            DreamcastMapleVmu.ResetTone();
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

        DreamcastConsoleState.ResetDma();
        Sh4.BindMemoryMap(_memoryMap);
        var hollyHost = new DreamcastHollyHost(Sh4, AicaChip, RequestReset);
        Holly = new HollyChip(hollyHost, MapleMachine.Bus);
        bool initialized = false;
        try
        {
            BindHardwareEvents();
            BindHardware(hollyHost);
            Sh4.ReserveAddressSpace();
            SetPlatform(Sh4PlatformSystem.Dreamcast);
            Hardware.GDROM.GdRom.Media = _gdRomMedia;
            Holly.AttachG1Device(Hardware.GDROM.GdRom.BusDevice);
            DreamcastDiscDrive.Init();
            Holly.GraphicsInit();
            AicaChip.Init();
            DreamcastMapleVmu.ResetTone();
            GdRom.Media.ResetAudioSamples();
            AicaChip.ReadExternalAudio = GdRom.Media.ReadAudioSample;
            _audioClock.Init();
            Sh4.InitializeMemory();
            Sh4.BindExternalClockSlots(() => new Sh4SchedulerSaveSlots(
                _audioClock.SampleSchedulerId, _audioClock.RtcSchedulerId,
                Holly.G1EventId, Holly.MapleEventId, Holly.G2EventId,
                Holly.GraphicsRenderEndEventId, Holly.GraphicsVblankEventId));
            DreamcastReios.Init();

#if !SH4_DYNAREC_NONE
            _recompiler = Sh4.CreateRecompiler();
            _recompiler.Initialize();
            if (DreamcastOptions.DynarecEnabled.Value)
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
                DreamcastReios.Term();
                try { _audioClock.Term(); }
                finally
                {
                    try { AicaChip.Term(); }
                    finally { AicaChip.ReadExternalAudio = null; }
                }
                Holly.GraphicsTerm();
                Sh4.TerminateMemory();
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
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastHost.EndNetworkHandshake?.Invoke();
        GetSh4Executor().Stop();
    }

}
