using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private DreamcastEmulator? _dreamcast;
    private static int _dreamcastInUse;
    private bool IsDreamcast => _configuration?.Model == ModelConstants.Dreamcast;

    private static bool IsDreamcastDisc(string path) =>
        StorageSettingsFunctionsConstants.DreamcastDiscExtensions.Contains(Path.GetExtension(path));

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
            DreamcastDiscDrive.PrecacheEnabled = () => GetOption(OptionConstants.CdPrecache) == EmulationSettingConstants.Enabled;
            Sh4Machine.BindContent(static () =>
                (DreamcastSettings.Content.Path, DreamcastSettings.Content.GameId, DreamcastSettings.Content.FileName));
            BindDreamcastInput();
            HollyChip.GraphicsBindFrameSynchronization(Ggpo.Active, Ggpo.EndOfFrame);
            var network = ConfigureDreamcastNetwork(machine);
            ConfigureDreamcastExecution();
            DreamcastHost.RequestShutdown = _lifetime.Cancel;
            DreamcastAudioOutput.Bind(CollectDreamcastAudio);
            ConfigureDreamcastPorts();
            _dreamcast.LoadGame(DreamcastDiscPath);
            CompleteDreamcastNetwork(network);
            InitializeDreamcastVideo();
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
        _dreamcastVideo?.InvalidateFrameReadbacks();
        if (hard)
        {
            machine.UnloadGame();
            machine.LoadGame(DreamcastDiscPath);
            DreamcastNetwork.WriteBridgeIpv4();
            DreamcastNetwork.UpdateForwardProfile(DreamcastDiscPath is null ? null : DreamcastSettings.Content.GameId);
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
        DreamcastNetwork.UpdateForwardProfile(path is null ? null : DreamcastSettings.Content.GameId);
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
                DreamcastDiscDrive.PrecacheEnabled = null;
                DreamcastHost.RequestShutdown = null;
                DreamcastAudioOutput.Bind(null);
                AicaMachine.ConfigureArm7(true);
                AicaMachine.ConfigureDsp(false, true);
                Sh4Machine.BindContent(null);
                MapleMachine.BindInputRefresh(null);
                MapleMachine.BindHostedPeripherals(null);
                lock (_dreamcastVibrationGate)
                    Array.Clear(_dreamcastVibration);
                MapleMachine.BindPeripherals(null);
                MapleMachine.BindArcadeSettings(null);
                HollyChip.GraphicsBindFrameSynchronization(null, null);
                try
                {
                    DreamcastNetwork.Release();
                }
                finally
                {
                    Volatile.Write(ref _dreamcastInUse, 0);
                }
            }
        }
    }

    private int ExecuteDreamcastFrame(DreamcastEmulator machine)
    {
        PollDreamcastInput();
        DreamcastNetwork.Poll();
        _dreamcastAudioSamples = 0;
        var vulkan = Volatile.Read(ref _vulkanFramePresenter);
        _dreamcastVideo?.PrepareVulkanSharedPresentation(vulkan is not null && vulkan.Available?.Invoke() != false);
        machine.Render();
        return _dreamcastAudioSamples / 2;
    }
}
