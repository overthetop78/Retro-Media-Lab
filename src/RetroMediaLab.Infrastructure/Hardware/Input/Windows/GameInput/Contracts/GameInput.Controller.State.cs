namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal readonly record struct GameInputControllerState(
    string DeviceId,
    GameInputGamepadState? Gamepad,
    byte[] Buttons,
    float[] Axes,
    int[] Switches,
    GameInputSystemButtons SystemButtons)
{
    internal static GameInputControllerState Empty(string deviceId)
        => new(
            deviceId,
            null,
            [],
            [],
            [],
            GameInputSystemButtons.None);
}
