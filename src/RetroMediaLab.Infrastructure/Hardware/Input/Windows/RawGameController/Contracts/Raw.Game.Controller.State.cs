using RetroMediaLab.Infrastructure.Hardware.Input.SDL;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

internal readonly record struct RawGameControllerState(
    string DeviceId,
    bool[] Buttons,
    GameInputSwitchPosition[] Switches,
    double[] Axes,
    ulong Timestamp,
    SdlControllerDatabaseEntry? DatabaseEntry,
    bool IsAvailable);
