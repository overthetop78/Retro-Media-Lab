using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private DreamcastEmulator? _dreamcast;
    private DreamcastVideoOutput? _dreamcastVideo;
    private static int _dreamcastInUse;
    private int _dreamcastAudioSamples;
    private nint _dreamcastFaultHandler;

    internal bool DreamcastUseDynarec { get; set; } = true;

    private bool IsDreamcast => _configuration?.Model == ModelConstants.Dreamcast;

    private static bool IsDreamcastDisc(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".gdi" or ".cue" or ".chd";

    private string? DreamcastDiscPath => !_ejected && _diskIndex >= 0 ? _disks[_diskIndex] : null;

    private void StartDreamcast()
    {
        if (Interlocked.CompareExchange(ref _dreamcastInUse, 1, 0) != 0)
            throw new InvalidOperationException(ErrorMessages.CoreNotInitialized());

        bool ready = false;
        try
        {
            DreamcastEmulator machine = DreamcastEmulator.Instance;
            _dreamcast = machine;
            Sh4Machine.BindContent(static () =>
                (DreamcastSettings.Content.Path, DreamcastSettings.Content.GameId, DreamcastSettings.Content.FileName));
            MapleMachine.BindInputRefresh(Ggpo.GetInput);
            MapleMachine.BindArcadeSettings(static () =>
                (DreamcastSettings.Naomi.Slave, DreamcastSettings.Naomi.DrivingSimSlave));
            PvrConfiguration.BindFrameSynchronization(Ggpo.Active, Ggpo.EndOfFrame);
            DreamcastOptions.DCNetServer.Configure(GetOption("dcnet_server"));
            DreamcastOptions.EmulateBba.Configure(GetOption("emulate_bba") is "enabled" or "True");
            DreamcastNetwork.ConfigureDcNet(machine.SetNetworkState, () => DreamcastOptions.DCNetServer.Value);
            DreamcastHostStorage.Configure(_systemDirectory, _contentDirectory, _saveDirectory);
            DreamcastOptions.DynarecEnabled.Configure(DreamcastUseDynarec);
            DreamcastOptions.ThreadedRendering.Configure(false);
            DreamcastOptions.VblankPacing.Configure(true);
            DreamcastHost.RequestShutdown = _lifetime.Cancel;
            AicaAudioOutput.Bind(CollectDreamcastAudio);
            _dreamcast.LoadGame(DreamcastDiscPath);
            if (OperatingSystem.IsWindows() && DreamcastUseDynarec)
                _dreamcastFaultHandler = Sh4Machine.InstallWindowsFaultHandler();
            _dreamcastVideo = new DreamcastVideoOutput();
            if (!Enum.TryParse(GetOption(OptionConstants.DreamcastRenderer), out PvrFrameBackend renderer)
                || !Enum.IsDefined(renderer))
                renderer = PvrFrameBackend.Direct3D11;
            _dreamcastVideo.Initialize(renderer);
            _dreamcast.Start();
            ready = true;
        }
        finally
        {
            if (!ready)
                DisposeDreamcast();
        }
    }

    private void ResetDreamcast(bool hard)
    {
        DreamcastEmulator machine = _dreamcast!;
        machine.Stop();
        if (hard)
        {
            machine.UnloadGame();
            machine.LoadGame(DreamcastDiscPath);
        }
        else
        {
            machine.Reset(false);
            machine.RestartCpu();
        }
        LatestVideoFrame = null;
        machine.Start();
    }

    private void ChangeDreamcastDisc(string? path)
    {
        if (path is null)
            _dreamcast!.OpenGdRom();
        else if (IsDreamcastDisc(path))
            _dreamcast!.InsertGdRom(path);
        else
            throw new InvalidDataException(ErrorMessages.ContentRefused());
    }

    private void DisposeDreamcast()
    {
        DreamcastEmulator? machine = _dreamcast;
        if (machine is null)
            return;
        _dreamcast = null;
        try
        {
            machine.Term();
        }
        finally
        {
            try
            {
                _dreamcastVideo?.Dispose();
            }
            finally
            {
                _dreamcastVideo = null;
                DreamcastHost.RequestShutdown = null;
                AicaAudioOutput.Bind(null);
                Sh4Machine.BindContent(null);
                MapleMachine.BindInputRefresh(null);
                MapleMachine.BindArcadeSettings(null);
                PvrConfiguration.BindFrameSynchronization(null, null);
                try
                {
                    DreamcastNetwork.Release();
                }
                finally
                {
                    try
                    {
                        if (_dreamcastFaultHandler != 0)
                            Sh4Machine.UninstallWindowsFaultHandler(_dreamcastFaultHandler);
                    }
                    finally
                    {
                        _dreamcastFaultHandler = 0;
                        Volatile.Write(ref _dreamcastInUse, 0);
                    }
                }
            }
        }
    }

    private void PollDreamcastInput()
    {
        EmulationInputSnapshot input;
        lock (_inputGate)
            input = _pendingInput;
        for (int port = 0; port < MapleMachine.PortCount; port++)
        {
            EmulationControllerState state = port < input.Controllers.Count
                ? input.Controllers[port] : EmulationControllerState.Empty;
            uint buttons = state.Buttons;
            uint pressed = (buttons & 0xf8) | ((buttons & 1) << 2) | ((buttons & 2) << 9)
                | ((buttons & 0x100) >> 7) | (buttons & 0x200);
            MapleMachine.SetControllerInput(port, ~pressed, state.LeftX, state.LeftY,
                (ushort)(Math.Max(0, (int)state.LeftTrigger) * 2),
                (ushort)(Math.Max(0, (int)state.RightTrigger) * 2));
        }
    }

    private int ExecuteDreamcastFrame(DreamcastEmulator machine)
    {
        PollDreamcastInput();
        _dreamcastAudioSamples = 0;
        machine.Render();
        return _dreamcastAudioSamples / 2;
    }

    private void CollectDreamcastAudio(ReadOnlySpan<short> samples)
    {
        int sampleCount = Math.Min(samples.Length, _samples.Length - _dreamcastAudioSamples);
        samples[..sampleCount].CopyTo(_samples.AsSpan(_dreamcastAudioSamples));
        _dreamcastAudioSamples += sampleCount;
    }

    private void PublishDreamcastVideo()
    {
        if (_dreamcastVideo?.Capture(_sequence, _timestamp) is { } frame)
            LatestVideoFrame = frame;
    }
}
