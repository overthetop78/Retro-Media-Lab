using ManholeInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Constants.ManholeConstants;
using HelmetInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Constants.HelmetConstants;
using LionInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants.LionConstants;
using VerminInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Constants.VerminConstants;
using FireInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Constants.FireConstants;
using JudgeInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants.JudgeConstants;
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
using BallInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants.BallConstants;
using FlagmanInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants.FlagmanConstants;
namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Dictionaries;

/// <summary>Visuels, libellés et correspondances de commandes déclarés une fois par modèle.</summary>
internal static partial class ControllerVisualCatalog
{
    internal static ControllerVisualDefinition Default { get; } = new(
        InputSettingsFunctionsConstants.ResourceControllerJoystick,
        [PeripheralHardwareIds.QuickShot, PeripheralHardwareIds.CompetitionPro5000, PeripheralHardwareIds.ZipstikSuperPro],
        new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.A
        });
    internal static IReadOnlyDictionary<PeripheralCategory, string> CategoryResources { get; } =
        new Dictionary<PeripheralCategory, string>
        {
            [PeripheralCategory.Automatic] = InputSettingsFunctionsConstants.ResourceControllerAutomatic,
            [PeripheralCategory.None] = InputSettingsFunctionsConstants.ResourceControllerNone
        };
    internal static IReadOnlyDictionary<string, ControllerVisualDefinition> All { get; } =
        new Dictionary<string, ControllerVisualDefinition>(StringComparer.Ordinal)
        {
            [ModelConstants.GameWatchBall] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchBallControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.DirectionLeft] = BallInputs.Left,
                    [EmulationControllerVisualControl.DirectionRight] = BallInputs.Right,
                    [EmulationControllerVisualControl.Option] = BallInputs.Time,
                    [EmulationControllerVisualControl.Start] = BallInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = BallInputs.GameB,
                    [EmulationControllerVisualControl.Reset] = BallInputs.Reset
                }),
            [ModelConstants.GameWatchManhole] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchManholeControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.Key1] = "LeftUp",
                    [EmulationControllerVisualControl.Key2] = "RightUp",
                    [EmulationControllerVisualControl.Key3] = "LeftDown",
                    [EmulationControllerVisualControl.Key4] = "RightDown",
                    [EmulationControllerVisualControl.Option] = ManholeInputs.Time,
                    [EmulationControllerVisualControl.Start] = ManholeInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = ManholeInputs.GameB,
                    [EmulationControllerVisualControl.LeftShoulder] = ManholeInputs.Alarm,
                    [EmulationControllerVisualControl.Reset] = ManholeInputs.Reset
                }),
            [ModelConstants.GameWatchHelmet] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchHelmetControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.DirectionLeft] = HelmetInputs.Left,
                    [EmulationControllerVisualControl.DirectionRight] = HelmetInputs.Right,
                    [EmulationControllerVisualControl.Option] = HelmetInputs.Time,
                    [EmulationControllerVisualControl.Start] = HelmetInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = HelmetInputs.GameB,
                    [EmulationControllerVisualControl.LeftShoulder] = HelmetInputs.Alarm,
                    [EmulationControllerVisualControl.Reset] = HelmetInputs.Reset
                }),
            [ModelConstants.GameWatchLion] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchLionControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.Key1] = "LeftUp",
                    [EmulationControllerVisualControl.Key2] = "LeftDown",
                    [EmulationControllerVisualControl.Key3] = "RightUp",
                    [EmulationControllerVisualControl.Key4] = "RightDown",
                    [EmulationControllerVisualControl.Option] = LionInputs.Time,
                    [EmulationControllerVisualControl.Start] = LionInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = LionInputs.GameB,
                    [EmulationControllerVisualControl.LeftShoulder] = LionInputs.Alarm,
                    [EmulationControllerVisualControl.Reset] = LionInputs.Reset
                }),
            [ModelConstants.GameWatchVermin] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchVerminControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.DirectionLeft] = VerminInputs.Left,
                    [EmulationControllerVisualControl.DirectionRight] = VerminInputs.Right,
                    [EmulationControllerVisualControl.Option] = VerminInputs.Time,
                    [EmulationControllerVisualControl.Start] = VerminInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = VerminInputs.GameB,
                    [EmulationControllerVisualControl.Reset] = VerminInputs.Reset
                }),
            [ModelConstants.GameWatchFire] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchFireControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.DirectionLeft] = FireInputs.Left,
                    [EmulationControllerVisualControl.DirectionRight] = FireInputs.Right,
                    [EmulationControllerVisualControl.Option] = FireInputs.Time,
                    [EmulationControllerVisualControl.Start] = FireInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = FireInputs.GameB,
                    [EmulationControllerVisualControl.Reset] = FireInputs.Reset
                }),
            [ModelConstants.GameWatchJudge] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchJudgeControls, PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.PrimaryAction] = JudgeInputs.Hit,
                    [EmulationControllerVisualControl.SecondaryAction] = JudgeInputs.Dodge,
                    [EmulationControllerVisualControl.Option] = JudgeInputs.Time,
                    [EmulationControllerVisualControl.Start] = JudgeInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = JudgeInputs.GameB,
                    [EmulationControllerVisualControl.Reset] = JudgeInputs.Reset
                }),
            [ModelConstants.GameWatchFlagman] = new(InputSettingsFunctionsConstants.ResourceControllerJoystick,
                [PeripheralHardwareIds.NintendoGameWatchFlagmanControls], new Dictionary<EmulationControllerVisualControl, string>
                {
                    [EmulationControllerVisualControl.Key1] = FlagmanInputs.Number1,
                    [EmulationControllerVisualControl.Key2] = FlagmanInputs.Number2,
                    [EmulationControllerVisualControl.Key3] = FlagmanInputs.Number3,
                    [EmulationControllerVisualControl.Key4] = FlagmanInputs.Number4,
                    [EmulationControllerVisualControl.Option] = FlagmanInputs.Time,
                    [EmulationControllerVisualControl.Start] = FlagmanInputs.GameA,
                    [EmulationControllerVisualControl.Turbo] = FlagmanInputs.GameB,
                    [EmulationControllerVisualControl.Reset] = FlagmanInputs.Reset
                }),
            [ModelConstants.ComputerTvGame] = new(ComputerSettings.ResourcePrefix + "Controller",
                [PeripheralHardwareIds.NintendoComputerTvGameLeft, PeripheralHardwareIds.NintendoComputerTvGameRight], ComputerTvGameVisualCommands()),
            [ModelConstants.ColorTvGameBlockKuzushi] = new(BlockSettings.ResourceController,
                [PeripheralHardwareIds.NintendoBlockKuzushiControls], BlockKuzushiVisualCommands()),
            [ModelConstants.ColorTvGameRacing112] = new(Racing112Settings.ResourceController,
                [PeripheralHardwareIds.NintendoRacing112Wheel, PeripheralHardwareIds.NintendoRacing112Paddle], Racing112VisualCommands()),
            [ModelConstants.ColorTvGame6] = new(ColorTvGame6ConfigurationConstants.ResourceController,
                [PeripheralHardwareIds.NintendoColorTvGame6Controls, PeripheralHardwareIds.NintendoColorTvGame6RightControls], ColorTvGame6VisualCommands()),
            [ModelConstants.ColorTvGame15] = new(ColorTvGame15ConfigurationConstants.ResourceController,
                [PeripheralHardwareIds.NintendoColorTvGame15Controls, PeripheralHardwareIds.NintendoColorTvGame15RightControls], ColorTvGame15VisualCommands()),
            [ModelConstants.Nes] = new(InputSettingsFunctionsConstants.ResourceNesPad,
                [PeripheralHardwareIds.NintendoNesPad, PeripheralHardwareIds.NintendoNesMax, PeripheralHardwareIds.NintendoNesAdvantage,
                 PeripheralHardwareIds.NintendoNesDogbonePad, PeripheralHardwareIds.NintendoFamicomPad1], NintendoVisualCommandIds(false, false, true)),
            [ModelConstants.FamicomDisk] = new(InputSettingsFunctionsConstants.ResourceNesPad,
                [PeripheralHardwareIds.NintendoNesPad, PeripheralHardwareIds.NintendoNesDogbonePad, PeripheralHardwareIds.NintendoFamicomPad1], NintendoVisualCommandIds(false, false, true)),
            [ModelConstants.Snes] = new(InputSettingsFunctionsConstants.ResourceSuperNesPad,
                [PeripheralHardwareIds.NintendoSuperNesPad, PeripheralHardwareIds.NintendoSuperFamicomPad], NintendoVisualCommandIds(true, false, false)),
            [ModelConstants.GameBoy] = new(InputSettingsFunctionsConstants.ResourceGameBoy,
                [PeripheralHardwareIds.NintendoGameBoy], NintendoVisualCommandIds(false, false, false)),
            [ModelConstants.GameBoyColor] = new(InputSettingsFunctionsConstants.ResourceGameBoyColor,
                [PeripheralHardwareIds.NintendoGameBoyColor], NintendoVisualCommandIds(false, false, false)),
            [ModelConstants.GameBoyAdvance] = new(InputSettingsFunctionsConstants.ResourceGameBoyAdvance,
                [PeripheralHardwareIds.NintendoGameBoyAdvance], NintendoVisualCommandIds(false, true, false)),
            [ModelConstants.Nintendo64] = new(InputSettingsFunctionsConstants.ResourceNintendo64Pad,
                [PeripheralHardwareIds.Nintendo64Pad], Nintendo64VisualCommandIds()),
            [ModelConstants.GameCube] = new(InputSettingsFunctionsConstants.ResourceGameCubePad,
                [PeripheralHardwareIds.NintendoGameCubePad, PeripheralHardwareIds.NintendoGameCubeWaveBird], GameCubeVisualCommandIds())
        };
    internal static ControllerVisualDefinition Get(string machineId) => All.GetValueOrDefault(machineId, Default);
}
