using RetroMediaLab.App.Services.Input.Emulation.Windows;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.App.Services.Input.Controllers;

internal sealed class WindowsControllerSource
    : IGameInputControllerSource
{
    internal static WindowsControllerSource Instance
        { get; } = new();

    private WindowsControllerSource()
    {
    }

    public void StartMonitoring()
        => WindowsEmulationInputReader.StartMonitoring();

    internal void StopMonitoring()
        => WindowsEmulationInputReader.StopMonitoring();

    public IReadOnlyList<GameInputDeviceDescriptor>
        GetConnectedDevices()
        => WindowsEmulationInputReader
            .GetConnectedControllerDetailsCached();

    public GameInputLiveState ReadState(string deviceId)
        => WindowsEmulationInputReader
            .ReadDetailedState(deviceId);

    public void Refresh()
        => WindowsEmulationInputReader
            .RefreshConnectedDevices();

    public bool SetRumble(
        string deviceId,
        float lowFrequency,
        float highFrequency,
        float leftTrigger,
        float rightTrigger)
        => WindowsEmulationInputReader.SetRumble(
            deviceId,
            lowFrequency,
            highFrequency,
            leftTrigger,
            rightTrigger);
}
