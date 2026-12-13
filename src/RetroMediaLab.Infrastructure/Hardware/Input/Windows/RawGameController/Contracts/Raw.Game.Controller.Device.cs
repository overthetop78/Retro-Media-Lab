using RetroMediaLab.Infrastructure.Hardware.Input.SDL;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using NativeRawGameController = Windows.Gaming.Input.RawGameController;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

internal sealed record RawGameControllerDevice(
    NativeRawGameController Controller,
    GameInputDeviceDescriptor Descriptor,
    SdlControllerDatabaseEntry? DatabaseEntry);