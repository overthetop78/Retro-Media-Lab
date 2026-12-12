namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputStandardCapabilities(
    GameInputGamepadButtons GamepadLayout,
    uint GamepadExtraButtonCount,
    uint GamepadExtraAxisCount,
    bool HasArcadeStick,
    bool HasFlightStick,
    bool HasGamepad,
    bool HasRacingWheel,
    bool RacingWheelHasClutch,
    bool RacingWheelHasHandbrake,
    bool RacingWheelHasPatternShifter,
    float RacingWheelMaxAngle,
    IReadOnlyDictionary<GameInputKind, IReadOnlyList<byte>> ExtraAxisIndexes,
    IReadOnlyDictionary<GameInputKind, IReadOnlyList<byte>> ExtraButtonIndexes);
