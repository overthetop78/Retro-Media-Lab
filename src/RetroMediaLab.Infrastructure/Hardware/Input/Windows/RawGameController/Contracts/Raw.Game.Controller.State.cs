using RetroMediaLab.Infrastructure.Hardware.Input.SDL;
using Windows.Gaming.Input;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

internal readonly record struct RawGameControllerState(
    string DeviceId,
    bool[] Buttons,
    GameControllerSwitchPosition[] Switches,
    double[] Axes,
    ulong Timestamp,
    SdlControllerDatabaseEntry? DatabaseEntry,
    bool IsAvailable);