using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows;

internal readonly record struct WindowsControllerSnapshot(
    IReadOnlyList<GameInputControllerState> GameInputControllers,
    IReadOnlyList<RawGameControllerState> RawControllers);
