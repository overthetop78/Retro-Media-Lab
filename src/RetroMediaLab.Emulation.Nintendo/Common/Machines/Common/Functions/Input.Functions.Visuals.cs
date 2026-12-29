using ComputerInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameInputConstants;
using ComputerSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;
using BlockInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiInputConstants;
using BlockSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;
using Racing112Inputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112InputConstants;
using Racing112Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;
using RetroMediaLab.Emulation.Constants;
using ColorTvGame6InputConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6InputConstants;
using ColorTvGame6ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6ConfigurationConstants;
using ColorTvGame15InputConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15InputConstants;
using ColorTvGame15ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;
namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyList<string>? CompatibleVisualIds(PeripheralCategory type, Model model) => type != PeripheralCategory.Joystick ? null : model.Id switch
        {
            ModelConstants.GameWatchBall => [PeripheralHardwareIds.NintendoGameWatchBallControls],
            ModelConstants.ComputerTvGame => [PeripheralHardwareIds.NintendoComputerTvGameLeft, PeripheralHardwareIds.NintendoComputerTvGameRight],
            ModelConstants.ColorTvGameBlockKuzushi => [PeripheralHardwareIds.NintendoBlockKuzushiControls],
            ModelConstants.ColorTvGameRacing112 => [PeripheralHardwareIds.NintendoRacing112Wheel, PeripheralHardwareIds.NintendoRacing112Paddle],
            ModelConstants.ColorTvGame6 => [PeripheralHardwareIds.NintendoColorTvGame6Controls, PeripheralHardwareIds.NintendoColorTvGame6RightControls],
            ModelConstants.ColorTvGame15 => [PeripheralHardwareIds.NintendoColorTvGame15Controls, PeripheralHardwareIds.NintendoColorTvGame15RightControls],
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
            ? null : model.Id == ModelConstants.GameWatchBall ? new Dictionary<EmulationControllerVisualControl, string>
            {
                [EmulationControllerVisualControl.DirectionLeft] = "Left", [EmulationControllerVisualControl.DirectionRight] = "Right",
                [EmulationControllerVisualControl.Option] = "Time", [EmulationControllerVisualControl.Start] = "GameA",
                [EmulationControllerVisualControl.Turbo] = "GameB", [EmulationControllerVisualControl.Reset] = "Reset"
            } : model.Id == ModelConstants.ComputerTvGame ? ComputerTvGameVisualCommands() : model.Id == ModelConstants.ColorTvGameBlockKuzushi ? BlockKuzushiVisualCommands() : model.Id == ModelConstants.ColorTvGameRacing112 ? Racing112VisualCommands() : model.Id == ModelConstants.ColorTvGame15
            ? ColorTvGame15VisualCommands() : model.Id == ModelConstants.ColorTvGame6
            ? ColorTvGame6VisualCommands() : model.Id == ModelConstants.Nintendo64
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

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> ComputerTvGameVisualCommands() =>
        new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionDown] = ComputerInputs.Down,
            [EmulationControllerVisualControl.DirectionRight] = ComputerInputs.Right,
            [EmulationControllerVisualControl.PrimaryAction] = ComputerInputs.Place,
            [EmulationControllerVisualControl.SecondaryAction] = ComputerInputs.Pass,
            [EmulationControllerVisualControl.Reset] = ComputerInputs.Reset,
            [EmulationControllerVisualControl.Option] = ComputerInputs.ModeA,
            [EmulationControllerVisualControl.Turbo] = ComputerInputs.ModeB,
            [EmulationControllerVisualControl.LeftShoulder] = ComputerInputs.ModeC,
            [EmulationControllerVisualControl.RightShoulder] = ComputerInputs.ModeD,
            [EmulationControllerVisualControl.Start] = ComputerInputs.Judge
        };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> BlockKuzushiVisualCommands() =>
        new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = BlockInputs.Up,
            [EmulationControllerVisualControl.DirectionDown] = BlockInputs.Down,
            [EmulationControllerVisualControl.PrimaryAction] = BlockInputs.Serve,
            [EmulationControllerVisualControl.Reset] = BlockInputs.Reset,
            [EmulationControllerVisualControl.Option] = BlockInputs.NextGame,
            [EmulationControllerVisualControl.Turbo] = BlockInputs.NextBalls
        };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> Racing112VisualCommands() =>
        new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = Racing112Inputs.Up,
            [EmulationControllerVisualControl.DirectionDown] = Racing112Inputs.Down,
            [EmulationControllerVisualControl.PrimaryAction] = Racing112Inputs.Gear,
            [EmulationControllerVisualControl.Reset] = Racing112Inputs.Reset,
            [EmulationControllerVisualControl.Option] = Racing112Inputs.NextCourse,
            [EmulationControllerVisualControl.Turbo] = Racing112Inputs.NextSpeed,
            [EmulationControllerVisualControl.LeftShoulder] = Racing112Inputs.Zigzag,
            [EmulationControllerVisualControl.RightShoulder] = Racing112Inputs.GuardRail,
            [EmulationControllerVisualControl.LeftTrigger] = Racing112Inputs.BadRoad,
            [EmulationControllerVisualControl.RightTrigger] = Racing112Inputs.Traffic
        };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> ColorTvGame6VisualCommands() =>
        new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = ColorTvGame6InputConstants.Up,
            [EmulationControllerVisualControl.DirectionDown] = ColorTvGame6InputConstants.Down,
            [EmulationControllerVisualControl.Reset] = ColorTvGame6InputConstants.Reset,
            [EmulationControllerVisualControl.Option] = ColorTvGame6InputConstants.NextGame,
            [EmulationControllerVisualControl.Start] = ColorTvGame6InputConstants.Doubles,
            [EmulationControllerVisualControl.LeftShoulder] = ColorTvGame6InputConstants.SmallLeft,
            [EmulationControllerVisualControl.RightShoulder] = ColorTvGame6InputConstants.SmallRight,
            [EmulationControllerVisualControl.Turbo] = ColorTvGame6InputConstants.FastBall
        };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> ColorTvGame15VisualCommands()
    {
        var commands = new Dictionary<EmulationControllerVisualControl, string>(ColorTvGame6VisualCommands())
        {
            [EmulationControllerVisualControl.PrimaryAction] = ColorTvGame15InputConstants.Fire
        };
        return commands;
    }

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
            ModelConstants.ComputerTvGame => ComputerSettings.ResourcePrefix + "Controller",
            ModelConstants.ColorTvGameBlockKuzushi => BlockSettings.ResourceController,
            ModelConstants.ColorTvGameRacing112 => Racing112Settings.ResourceController,
            ModelConstants.ColorTvGame6 => ColorTvGame6ConfigurationConstants.ResourceController,
            ModelConstants.ColorTvGame15 => ColorTvGame15ConfigurationConstants.ResourceController,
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
