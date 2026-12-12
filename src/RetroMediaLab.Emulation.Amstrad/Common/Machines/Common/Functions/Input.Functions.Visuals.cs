namespace RetroMediaLab.Emulation.Amstrad.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyList<string>? CompatibleVisualIds(PeripheralCategory type) => type switch
    {
        PeripheralCategory.Joystick => [EmulationPeripheralHardwareIds.QuickShot, EmulationPeripheralHardwareIds.CompetitionPro5000, EmulationPeripheralHardwareIds.ZipstikSuperPro],
        PeripheralCategory.Gamepad => [EmulationPeripheralHardwareIds.AmstradGx4000Controller],
        _ => null
    };

    private static string? DefaultVisualId(PeripheralCategory type) => type switch
    {
        PeripheralCategory.Joystick => EmulationPeripheralHardwareIds.QuickShot,
        PeripheralCategory.Gamepad => EmulationPeripheralHardwareIds.AmstradGx4000Controller,
        _ => null
    };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>?
        VisualCommandIds(PeripheralCategory type) => type is PeripheralCategory.Joystick or PeripheralCategory.Gamepad
        ? new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.A
        } : null;

    private static string ControllerResourceKey(PeripheralCategory type) => type switch
    {
        PeripheralCategory.Joystick => InputSettingsFunctionsConstants.ResourceControllerJoystick,
        PeripheralCategory.Gamepad => InputSettingsFunctionsConstants.ResourceControllerGamepad,
        PeripheralCategory.Automatic => InputSettingsFunctionsConstants.ResourceControllerAutomatic,
        PeripheralCategory.None => InputSettingsFunctionsConstants.ResourceControllerNone,
        _ => $"{InputSettingsFunctionsConstants.EmulationController}{type}"
    };
}
