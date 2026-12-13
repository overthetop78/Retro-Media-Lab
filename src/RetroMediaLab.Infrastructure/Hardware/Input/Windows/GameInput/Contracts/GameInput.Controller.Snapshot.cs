namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal readonly record struct GameInputControllerSnapshot(
    IReadOnlyList<GameInputControllerState> States,
    IReadOnlyList<GameInputDeviceDescriptor> Descriptors);