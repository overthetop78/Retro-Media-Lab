using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record ControllerDeviceChoice(
    GameInputDeviceDescriptor Device,
    string DisplayName)
{
    internal string Id => Device.Id;
}
