namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal readonly record struct GameInputMouseReading(
    string DeviceId, long DeltaX, long DeltaY, long WheelX, long WheelY,
    GameInputMouseButtons Buttons);