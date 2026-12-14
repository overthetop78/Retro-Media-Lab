using RetroMediaLab.Emulation.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyList<string>? CompatibleVisualIds(PeripheralCategory type, Model model) => type != PeripheralCategory.Joystick ? null : model.Id switch
        {
            ModelConstants.Nes =>
                [PeripheralHardwareIds.NintendoNesPad,
                    PeripheralHardwareIds.NintendoNesMax,
                    PeripheralHardwareIds.NintendoNesAdvantage,
                    PeripheralHardwareIds.NintendoNesDogbonePad,
                    PeripheralHardwareIds.NintendoFamicomPad1],
            ModelConstants.FamicomDisk =>
                [PeripheralHardwareIds.NintendoNesPad,
                    PeripheralHardwareIds.NintendoNesDogbonePad,
                    PeripheralHardwareIds.NintendoFamicomPad1],
            ModelConstants.Snes => [PeripheralHardwareIds.NintendoSuperNesPad,
                PeripheralHardwareIds.NintendoSuperFamicomPad],
            ModelConstants.GameBoy => [PeripheralHardwareIds.NintendoGameBoy],
            ModelConstants.GameBoyColor => [PeripheralHardwareIds.NintendoGameBoyColor],
            ModelConstants.GameBoyAdvance => [PeripheralHardwareIds.NintendoGameBoyAdvance],
            ModelConstants.Nintendo64 => [PeripheralHardwareIds.Nintendo64Pad],
            ModelConstants.GameCube => [PeripheralHardwareIds.NintendoGameCubePad,
                PeripheralHardwareIds.NintendoGameCubeWaveBird],
            _ => [PeripheralHardwareIds.QuickShot,
                PeripheralHardwareIds.CompetitionPro5000,
                PeripheralHardwareIds.ZipstikSuperPro]
        };

    private static string? DefaultVisualId(PeripheralCategory type, Model model) => CompatibleVisualIds(type, model)?.FirstOrDefault();

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>?
        VisualCommandIds(PeripheralCategory type, Model model) => type != PeripheralCategory.Joystick
            ? null : model.Id == ModelConstants.Nintendo64
            ? Nintendo64VisualCommandIds() : model.Id == ModelConstants.GameCube
            ? GameCubeVisualCommandIds() : model.Id is ModelConstants.Nes or ModelConstants.FamicomDisk
                or ModelConstants.Snes or ModelConstants.GameBoy
                or ModelConstants.GameBoyColor or ModelConstants.GameBoyAdvance
            ? NintendoVisualCommandIds(model.Id == ModelConstants.Snes, model.Id == ModelConstants.GameBoyAdvance, model.Id is ModelConstants.Nes or ModelConstants.FamicomDisk)
            : new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.A
        };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>
        NintendoVisualCommandIds(bool superNintendo, bool gameBoyAdvance, bool nes)
    {
        var commands = new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.A,
            [EmulationControllerVisualControl.Option] = EmulationControllerCommandIds.Select,
            [EmulationControllerVisualControl.Start] = EmulationControllerCommandIds.Start
        };
        if (nes)
        {
            commands[EmulationControllerVisualControl.TertiaryAction] = InputSettingsFunctionsConstants.NesTurboB;
            commands[EmulationControllerVisualControl.QuaternaryAction] = InputSettingsFunctionsConstants.NesTurboA;
        }
        if (superNintendo)
        {
            commands[EmulationControllerVisualControl.TertiaryAction] = EmulationControllerCommandIds.Y;
            commands[EmulationControllerVisualControl.QuaternaryAction] = EmulationControllerCommandIds.X;
        }
        if (superNintendo || gameBoyAdvance)
        {
            commands[EmulationControllerVisualControl.LeftShoulder] = EmulationControllerCommandIds.L;
            commands[EmulationControllerVisualControl.RightShoulder] = EmulationControllerCommandIds.R;
        }
        return commands;
    }

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>
        GameCubeVisualCommandIds() => new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.StickUp] = InputSettingsFunctionsConstants.GameCubeStickUp,
            [EmulationControllerVisualControl.StickDown] = InputSettingsFunctionsConstants.GameCubeStickDown,
            [EmulationControllerVisualControl.StickLeft] = InputSettingsFunctionsConstants.GameCubeStickLeft,
            [EmulationControllerVisualControl.StickRight] = InputSettingsFunctionsConstants.GameCubeStickRight,
            [EmulationControllerVisualControl.RightStickUp] = InputSettingsFunctionsConstants.GameCubeCUp,
            [EmulationControllerVisualControl.RightStickDown] = InputSettingsFunctionsConstants.GameCubeCDown,
            [EmulationControllerVisualControl.RightStickLeft] = InputSettingsFunctionsConstants.GameCubeCLeft,
            [EmulationControllerVisualControl.RightStickRight] = InputSettingsFunctionsConstants.GameCubeCRight,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.A,
            [EmulationControllerVisualControl.TertiaryAction] = EmulationControllerCommandIds.Y,
            [EmulationControllerVisualControl.QuaternaryAction] = EmulationControllerCommandIds.X,
            [EmulationControllerVisualControl.Start] = EmulationControllerCommandIds.Start,
            [EmulationControllerVisualControl.LeftTrigger] = InputSettingsFunctionsConstants.GameCubeL,
            [EmulationControllerVisualControl.RightTrigger] = InputSettingsFunctionsConstants.GameCubeR,
            [EmulationControllerVisualControl.ZButton] = InputSettingsFunctionsConstants.GameCubeZ
        };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>
        Nintendo64VisualCommandIds() => new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.StickUp] = InputSettingsFunctionsConstants.Nintendo64StickUp,
            [EmulationControllerVisualControl.StickDown] = InputSettingsFunctionsConstants.Nintendo64StickDown,
            [EmulationControllerVisualControl.StickLeft] = InputSettingsFunctionsConstants.Nintendo64StickLeft,
            [EmulationControllerVisualControl.StickRight] = InputSettingsFunctionsConstants.Nintendo64StickRight,
            [EmulationControllerVisualControl.PrimaryAction] = InputSettingsFunctionsConstants.Nintendo64A,
            [EmulationControllerVisualControl.SecondaryAction] = InputSettingsFunctionsConstants.Nintendo64B,
            [EmulationControllerVisualControl.CUp] = InputSettingsFunctionsConstants.Nintendo64CUp,
            [EmulationControllerVisualControl.CDown] = InputSettingsFunctionsConstants.Nintendo64CDown,
            [EmulationControllerVisualControl.CLeft] = InputSettingsFunctionsConstants.Nintendo64CLeft,
            [EmulationControllerVisualControl.CRight] = InputSettingsFunctionsConstants.Nintendo64CRight,
            [EmulationControllerVisualControl.LeftShoulder] = EmulationControllerCommandIds.L,
            [EmulationControllerVisualControl.RightShoulder] = EmulationControllerCommandIds.R,
            [EmulationControllerVisualControl.ZButton] = EmulationControllerCommandIds.L2,
            [EmulationControllerVisualControl.Start] = EmulationControllerCommandIds.Start
        };

    private static string ControllerResourceKey(PeripheralCategory type, Model model) =>
        type == PeripheralCategory.Joystick ? model.Id switch
        {
            ModelConstants.Nes or ModelConstants.FamicomDisk =>
                InputSettingsFunctionsConstants.ResourceNesPad,
            ModelConstants.Snes => InputSettingsFunctionsConstants.ResourceSuperNesPad,
            ModelConstants.GameBoy => InputSettingsFunctionsConstants.ResourceGameBoy,
            ModelConstants.GameBoyColor => InputSettingsFunctionsConstants.ResourceGameBoyColor,
            ModelConstants.GameBoyAdvance => InputSettingsFunctionsConstants.ResourceGameBoyAdvance,
            ModelConstants.Nintendo64 => InputSettingsFunctionsConstants.ResourceNintendo64Pad,
            ModelConstants.GameCube => InputSettingsFunctionsConstants.ResourceGameCubePad,
            _ => InputSettingsFunctionsConstants.ResourceControllerJoystick
        } : type switch
    {
        PeripheralCategory.Automatic => InputSettingsFunctionsConstants.ResourceControllerAutomatic,
        PeripheralCategory.None => InputSettingsFunctionsConstants.ResourceControllerNone,
        _ => $"Emulation.Controller.{type}"
    };
}
