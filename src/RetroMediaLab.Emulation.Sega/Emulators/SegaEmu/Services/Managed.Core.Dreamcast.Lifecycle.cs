using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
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

    private bool IsDreamcast => _configuration?.Model == ModelConstants.Dreamcast;

    private static bool IsDreamcastDisc(string path) =>
        StorageSettingsFunctionsConstants.DreamcastDiscExtensions.Contains(Path.GetExtension(path));

    private string? DreamcastDiscPath => !_ejected && _diskIndex >= 0 ? _disks[_diskIndex] : null;

    private void StartDreamcast()
    {
        bool ready = false;
        try
        {
            DreamcastEmulator machine = new();
            _dreamcast = machine;
            machine.DiscDrive.PrecacheEnabled = () => GetOption(OptionConstants.CdPrecache) == EmulationSettingConstants.Enabled;
            machine.Sh4.BindContent(() =>
                (_dreamcast!.Settings.Content.Path, _dreamcast!.Settings.Content.GameId, _dreamcast!.Settings.Content.FileName));
            BindDreamcastInput();
            var network = ConfigureDreamcastNetwork(machine);
            ConfigureDreamcastExecution();
            machine.Host.RequestShutdown = _lifetime.Cancel;
            machine.AudioOutput.Bind(CollectDreamcastAudio);
            ConfigureDreamcastPorts();
            _dreamcast.LoadGame(DreamcastDiscPath);
            _dreamcast.Holly.GraphicsBindFrameSynchronization(_dreamcast!.Netplay.Active, _dreamcast!.Netplay.EndOfFrame);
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
            machine.Holly.GraphicsBindFrameSynchronization(_dreamcast!.Netplay.Active, _dreamcast!.Netplay.EndOfFrame);
            _dreamcast!.Network.WriteBridgeIpv4();
            _dreamcast!.Network.UpdateForwardProfile(DreamcastDiscPath is null ? null : _dreamcast!.Settings.Content.GameId);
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
        _dreamcast!.Network.UpdateForwardProfile(path is null ? null : _dreamcast!.Settings.Content.GameId);
    }

    private void DisposeDreamcast()
    {
        DreamcastEmulator? machine = _dreamcast;
        if (machine is null)
            return;
        _dreamcast = null;
        try
        {
            machine.Stop();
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
                try
                {
                    machine.Term();
                }
                finally
                {
                    machine.DiscDrive.PrecacheEnabled = null;
                    machine.Host.RequestShutdown = null;
                    machine.AudioOutput.Bind(null);
                    machine.AicaChip.ConfigureArm7(true);
                    machine.AicaChip.ConfigureDsp(false, true);
                    machine.Sh4.BindContent(null);
                    machine.Maple.BindInputRefresh(null);
                    machine.Maple.BindHostedPeripherals(null);
                    lock (_dreamcastVibrationGate)
                        Array.Clear(_dreamcastVibration);
                    machine.Maple.BindPeripherals(null);
                    machine.Maple.BindArcadeSettings(null);
                    machine.Network.Release();
                }
            }
        }
    }

    private int ExecuteDreamcastFrame(DreamcastEmulator machine)
    {
        PollDreamcastInput();
        machine.Network.Poll();
        _dreamcastAudioSamples = 0;
        var vulkan = Volatile.Read(ref _vulkanFramePresenter);
        _dreamcastVideo?.PrepareVulkanSharedPresentation(vulkan is not null && vulkan.Available?.Invoke() != false);
        machine.Render();
        return _dreamcastAudioSamples / 2;
    }
}
