using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows;

internal sealed record WindowsPhysicalInputState(
    IReadOnlyList<GameInputKeyState> Keys,
    IReadOnlyList<GameInputMouseReading> Mice,
    IReadOnlyList<GameInputControllerState> GameInputControllers,
    IReadOnlyList<RawGameControllerState> RawControllers);
