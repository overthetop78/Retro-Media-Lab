namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputPhysicalInputState(
    IReadOnlyList<GameInputKeyState> Keys,
    IReadOnlyList<GameInputMouseReading> Mice,
    IReadOnlyList<GameInputControllerState> Controllers,
    IReadOnlyList<GameInputDeviceDescriptor> ControllerDescriptors);