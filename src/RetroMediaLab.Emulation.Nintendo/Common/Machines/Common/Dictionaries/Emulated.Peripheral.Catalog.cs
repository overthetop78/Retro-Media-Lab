using RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using System.Collections.Frozen;
using static RetroMediaLab.Emulation.Functions.PeripheralControlDefinitionFunctions;
namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Dictionaries;
/// <summary>Descriptions des commandes émulées Nintendo ; aucune identification de périphérique hôte.</summary>
internal static class EmulatedPeripheralCatalog
{
    internal static IReadOnlyDictionary<string, PeripheralHardwareDefinition> All { get; } = Create();
    private static IReadOnlyDictionary<string, PeripheralHardwareDefinition> Create()
    {
        var definitions = new Dictionary<string, PeripheralHardwareDefinition>(StringComparer.Ordinal);
        RegisterNintendoGamepads(definitions);
        return definitions.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static void RegisterBlockKuzushiControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoBlockKuzushiControls,
            new(PeripheralHardwareIds.NintendoBlockKuzushiControls, EmulatedPeripheralConstants.BlockKuzushiName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.BlockKuzushiMachine)],
                Controls = [new(PeripheralControlIds.Steering, new(EmulatedPeripheralConstants.BlockKuzushiPaddleResource, false), PeripheralControlKind.Axis)
                {
                    AxisRange = PeripheralAxisRange.Bipolar, Minimum = -1, Maximum = 1, Neutral = 0,
                    NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
                }, new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.BlockKuzushiServeResource, false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoBlockKuzushiOptions,
            new(PeripheralHardwareIds.NintendoBlockKuzushiOptions, EmulatedPeripheralConstants.BlockKuzushiName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.BlockKuzushiMachine)]
            });
    }


    private static void RegisterColorTvGame15Controls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoColorTvGame15Controls, PeripheralHardwareIds.NintendoColorTvGame15RightControls })
            definitions.Add(id, new(id, EmulatedPeripheralConstants.ColorTvGame15Name,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = false,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.ColorTvGame15Machine)],
                Controls = [new(PeripheralControlIds.Steering, new(EmulatedPeripheralConstants.ColorTvGame15PaddleResource, false), PeripheralControlKind.Axis)
                {
                    AxisRange = PeripheralAxisRange.Bipolar,
                    Minimum = -1, Maximum = 1, Neutral = 0,
                    NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
                }]
            });
        definitions.Add(PeripheralHardwareIds.NintendoColorTvGame15Options,
            new(PeripheralHardwareIds.NintendoColorTvGame15Options, EmulatedPeripheralConstants.ColorTvGame15Name,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.ColorTvGame15Machine)]
            });
    }


    private static void RegisterColorTvGame6Controls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoColorTvGame6Controls, PeripheralHardwareIds.NintendoColorTvGame6RightControls })
            definitions.Add(id, new(id, EmulatedPeripheralConstants.ColorTvGame6Name,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.ColorTvGame6Machine)],
                Controls = [new(PeripheralControlIds.Steering, new(EmulatedPeripheralConstants.ColorTvGame6PaddleResource, false), PeripheralControlKind.Axis)
                {
                    AxisRange = PeripheralAxisRange.Bipolar,
                    Minimum = -1, Maximum = 1, Neutral = 0,
                    NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
                }]
            });
        definitions.Add(PeripheralHardwareIds.NintendoColorTvGame6Options,
            new(PeripheralHardwareIds.NintendoColorTvGame6Options, EmulatedPeripheralConstants.ColorTvGame6Name,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.ColorTvGame6Machine)]
            });
    }


    private static void RegisterComputerTvGameControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoComputerTvGameLeft, PeripheralHardwareIds.NintendoComputerTvGameRight })
            definitions.Add(id, new(id, EmulatedPeripheralConstants.ComputerTvGameName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.ComputerTvGameMachine)],
                Controls =
                [
                    new(PeripheralControlIds.Down, new(EmulatedPeripheralConstants.ComputerTvGameDownResource, false), PeripheralControlKind.Button),
                    new(PeripheralControlIds.Right, new(EmulatedPeripheralConstants.ComputerTvGameRightResource, false), PeripheralControlKind.Button),
                    new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.ComputerTvGamePlaceResource, false), PeripheralControlKind.Button),
                    new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.ComputerTvGamePassResource, false), PeripheralControlKind.Button)
                ]
            });
        definitions.Add(PeripheralHardwareIds.NintendoComputerTvGameOptions,
            new(PeripheralHardwareIds.NintendoComputerTvGameOptions, EmulatedPeripheralConstants.ComputerTvGameName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.ComputerTvGameMachine)]
            });
    }


    private static void RegisterGameWatchBallControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBallControls,
            new(PeripheralHardwareIds.NintendoGameWatchBallControls, EmulatedPeripheralConstants.GameAndWatchBallName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchBallMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBallOptions,
            new(PeripheralHardwareIds.NintendoGameWatchBallOptions, EmulatedPeripheralConstants.GameAndWatchBallName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchBallMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchBallTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchBallGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchBallGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchBallResetResource, false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchManholeControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchManholeControls,
            new(PeripheralHardwareIds.NintendoGameWatchManholeControls, EmulatedPeripheralConstants.GameAndWatchManholeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchManholeMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.LeftUp", false), PeripheralControlKind.Button), new(PeripheralControlIds.B, new("Controllers.RightUp", false), PeripheralControlKind.Button), new(PeripheralControlIds.X, new("Controllers.LeftDown", false), PeripheralControlKind.Button), new(PeripheralControlIds.Y, new("Controllers.RightDown", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchManholeOptions,
            new(PeripheralHardwareIds.NintendoGameWatchManholeOptions, EmulatedPeripheralConstants.GameAndWatchManholeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchManholeMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchManholeTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchManholeGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchManholeGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchManholeResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchHelmetControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchHelmetControls,
            new(PeripheralHardwareIds.NintendoGameWatchHelmetControls, EmulatedPeripheralConstants.GameAndWatchHelmetName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchHelmetMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchHelmetOptions,
            new(PeripheralHardwareIds.NintendoGameWatchHelmetOptions, EmulatedPeripheralConstants.GameAndWatchHelmetName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchHelmetMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchHelmetTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchHelmetGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchHelmetGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchHelmetResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchLionControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchLionControls,
            new(PeripheralHardwareIds.NintendoGameWatchLionControls, EmulatedPeripheralConstants.GameAndWatchLionName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchLionMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.LeftUp", false), PeripheralControlKind.Button), new(PeripheralControlIds.B, new("Controllers.LeftDown", false), PeripheralControlKind.Button), new(PeripheralControlIds.X, new("Controllers.RightUp", false), PeripheralControlKind.Button), new(PeripheralControlIds.Y, new("Controllers.RightDown", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchLionOptions,
            new(PeripheralHardwareIds.NintendoGameWatchLionOptions, EmulatedPeripheralConstants.GameAndWatchLionName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchLionMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchLionTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchLionGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchLionGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchLionResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchVerminControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchVerminControls,
            new(PeripheralHardwareIds.NintendoGameWatchVerminControls, EmulatedPeripheralConstants.GameAndWatchVerminName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchVerminMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchVerminOptions,
            new(PeripheralHardwareIds.NintendoGameWatchVerminOptions, EmulatedPeripheralConstants.GameAndWatchVerminName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchVerminMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchVerminTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchVerminGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchVerminGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchVerminResetResource, false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchFireControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFireControls,
            new(PeripheralHardwareIds.NintendoGameWatchFireControls, EmulatedPeripheralConstants.GameAndWatchFireName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFireMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFireOptions,
            new(PeripheralHardwareIds.NintendoGameWatchFireOptions, EmulatedPeripheralConstants.GameAndWatchFireName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFireMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchFireTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchFireGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchFireGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchFireResetResource, false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchJudgeControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchJudgeControls,
            new(PeripheralHardwareIds.NintendoGameWatchJudgeControls, EmulatedPeripheralConstants.GameAndWatchJudgeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchJudgeMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.Hit", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.Dodge", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls, definitions[PeripheralHardwareIds.NintendoGameWatchJudgeControls] with { Id = PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchJudgeOptions,
            new(PeripheralHardwareIds.NintendoGameWatchJudgeOptions, EmulatedPeripheralConstants.GameAndWatchJudgeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchJudgeMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchJudgeTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchJudgeGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchJudgeGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchJudgeResetResource, false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterGameWatchFlagmanControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFlagmanControls,
            new(PeripheralHardwareIds.NintendoGameWatchFlagmanControls, EmulatedPeripheralConstants.GameAndWatchFlagmanName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFlagmanMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.Number1", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.Number2", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Number3", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Y, new("Controllers.Number4", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFlagmanOptions,
            new(PeripheralHardwareIds.NintendoGameWatchFlagmanOptions, EmulatedPeripheralConstants.GameAndWatchFlagmanName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFlagmanMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchFlagmanTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchFlagmanGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchFlagmanGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchFlagmanResetResource, false), PeripheralControlKind.Button)]
            });
    }


    private static void RegisterNintendoGamepads(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        RegisterColorTvGame6Controls(definitions);
        RegisterColorTvGame15Controls(definitions);
        RegisterRacing112Controls(definitions);
        RegisterComputerTvGameControls(definitions);
        RegisterBlockKuzushiControls(definitions);
        RegisterGameWatchBallControls(definitions);
        RegisterGameWatchManholeControls(definitions);
        RegisterGameWatchHelmetControls(definitions);
        RegisterGameWatchLionControls(definitions);
        RegisterGameWatchVerminControls(definitions);
        RegisterGameWatchFireControls(definitions);
        RegisterGameWatchJudgeControls(definitions);

        RegisterGameWatchFlagmanControls(definitions);
        definitions.Add(PeripheralHardwareIds.Nintendo64Pad,
            new PeripheralHardwareDefinition(PeripheralHardwareIds.Nintendo64Pad,
                EmulatedPeripheralConstants.Nintendo64Name,
                EmulatedPeripheralConstants.NintendoManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.Nintendo64Machine)],
                Controls = CreateNintendo64Controls()
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameCubePad,
            new PeripheralHardwareDefinition(PeripheralHardwareIds.NintendoGameCubePad,
                EmulatedPeripheralConstants.GameCubeName,
                EmulatedPeripheralConstants.NintendoManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameCubeMachine)],
                Controls = CreateGameCubeControls()
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameCubeWaveBird,
            new PeripheralHardwareDefinition(PeripheralHardwareIds.NintendoGameCubeWaveBird,
                EmulatedPeripheralConstants.WaveBirdName,
                EmulatedPeripheralConstants.NintendoManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameCubeMachine)],
                Controls = CreateGameCubeControls()
            });
    }

    private static IReadOnlyList<PeripheralControlDefinition>
        CreateGameCubeControls()
    {
        return
        [
            CreateDirectionalPad(),

            CreateButton(PeripheralControlIds.A, PeripheralControlNames.A),
            CreateButton(PeripheralControlIds.B, PeripheralControlNames.B),
            CreateButton(PeripheralControlIds.X, PeripheralControlNames.X),
            CreateButton(PeripheralControlIds.Y, PeripheralControlNames.Y),
            CreateButton(PeripheralControlIds.Z, PeripheralControlNames.Z),

            CreateButton(
                PeripheralControlIds.Start,
                PeripheralControlNames.StartPause),

            CreateStickAxis(
                PeripheralControlIds.LeftStickX,
                PeripheralControlIds.LeftStick,
                PeripheralControlNames.ControlStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.LeftStickY,
                PeripheralControlIds.LeftStick,
                PeripheralControlNames.ControlStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateStickAxis(
                PeripheralControlIds.RightStickX,
                PeripheralControlIds.RightStick,
                PeripheralControlNames.CStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.RightStickY,
                PeripheralControlIds.RightStick,
                PeripheralControlNames.CStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateAnalogTrigger(
                PeripheralControlIds.LeftTrigger,
                PeripheralControlNames.L),

            CreateAnalogTrigger(
                PeripheralControlIds.RightTrigger,
                PeripheralControlNames.R),

            CreateButton(
                PeripheralControlIds.LeftTriggerClick,
                PeripheralControlNames.LeftTriggerClickName),

            CreateButton(
                PeripheralControlIds.RightTriggerClick,
                PeripheralControlNames.RightTriggerClickName)
        ];
    }

    private static IReadOnlyList<PeripheralControlDefinition> CreateNintendo64Controls()
    {
        return
        [
            CreateDirectionalPad(),
            CreateButton(PeripheralControlIds.A, PeripheralControlNames.A),
            CreateButton(PeripheralControlIds.B, PeripheralControlNames.B),
            CreateButton(PeripheralControlIds.Z, PeripheralControlNames.Z),
            CreateButton(PeripheralControlIds.Start, PeripheralControlNames.StartUpper),
            CreateButton(PeripheralControlIds.LeftShoulder, PeripheralControlNames.L),
            CreateButton(PeripheralControlIds.RightShoulder, PeripheralControlNames.R),
            CreateButton(PeripheralControlIds.CUp, PeripheralControlNames.CUp),
            CreateButton(PeripheralControlIds.CDown, PeripheralControlNames.CDown),
            CreateButton(PeripheralControlIds.CLeft, PeripheralControlNames.CLeft),
            CreateButton(PeripheralControlIds.CRight, PeripheralControlNames.CRight),
            CreateStickAxis(PeripheralControlIds.LeftStickX, PeripheralControlIds.LeftStick,
                PeripheralControlNames.ControlStickX, PeripheralControlIds.Left, PeripheralControlIds.Right),
            CreateStickAxis(PeripheralControlIds.LeftStickY, PeripheralControlIds.LeftStick,
                PeripheralControlNames.ControlStickY, PeripheralControlIds.Down, PeripheralControlIds.Up)
        ];
    }


    private static void RegisterRacing112Controls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoRacing112Wheel, PeripheralHardwareIds.NintendoRacing112Paddle })
        {
            var wheel = id == PeripheralHardwareIds.NintendoRacing112Wheel;
            List<PeripheralControlDefinition> controls =
            [new(PeripheralControlIds.Steering, new(EmulatedPeripheralConstants.Racing112SteeringResource, false), PeripheralControlKind.Axis)
            {
                AxisRange = PeripheralAxisRange.Bipolar, Minimum = -1, Maximum = 1, Neutral = 0,
                NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
            }];
            if (wheel) controls.Add(new(PeripheralControlIds.GearShift, new(EmulatedPeripheralConstants.Racing112GearResource, false), PeripheralControlKind.Switch));
            definitions.Add(id, new(id, EmulatedPeripheralConstants.Racing112Name, EmulatedPeripheralConstants.NintendoManufacturer,
                wheel ? PeripheralHardwareCategory.RacingWheel : PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = wheel,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.Racing112Machine)],
                Controls = controls
            });
        }
        definitions.Add(PeripheralHardwareIds.NintendoRacing112Options,
            new(PeripheralHardwareIds.NintendoRacing112Options, EmulatedPeripheralConstants.Racing112Name,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.Racing112Machine)]
            });
    }
}
