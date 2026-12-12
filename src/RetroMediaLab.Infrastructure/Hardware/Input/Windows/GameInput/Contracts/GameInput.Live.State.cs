namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputLiveState(
    string DeviceId,
    ulong Timestamp,
    GameInputKind InputKind,
    IReadOnlyList<GameInputControlValue> Controls,
    IReadOnlyList<byte> RawReport,
    GameInputSystemButtons SystemButtons,
    GameInputArcadeStickState? ArcadeStick,
    GameInputFlightStickState? FlightStick,
    GameInputGamepadState? Gamepad,
    GameInputRacingWheelState? RacingWheel,
    bool ControlsUseNormalizedAxes = false)
{
    internal static GameInputLiveState Empty(string deviceId) => new(deviceId, 0, GameInputKind.Unknown, [], [], GameInputSystemButtons.None, null, null, null, null);
}
