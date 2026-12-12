namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputPendingDeviceChange(ulong Token, IntPtr Context, IGameInputDevice Device, IntPtr Lifetime, ulong Timestamp, GameInputDeviceStatus CurrentStatus, GameInputDeviceStatus PreviousStatus);
