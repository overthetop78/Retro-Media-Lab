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


    private static void RegisterGameWatchChefControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchChefControls,
            new(PeripheralHardwareIds.NintendoGameWatchChefControls, EmulatedPeripheralConstants.GameAndWatchChefName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchChefMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchChefOptions,
            new(PeripheralHardwareIds.NintendoGameWatchChefOptions, EmulatedPeripheralConstants.GameAndWatchChefName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchChefMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchChefTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchChefGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchChefGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchChefResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchEggControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchEggControls,
            new(PeripheralHardwareIds.NintendoGameWatchEggControls, EmulatedPeripheralConstants.GameAndWatchEggName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchEggMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.LeftUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.RightUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.LeftDown", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Y, new("Controllers.RightDown", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchEggOptions,
            new(PeripheralHardwareIds.NintendoGameWatchEggOptions, EmulatedPeripheralConstants.GameAndWatchEggName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchEggMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchEggTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchEggGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchEggGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchEggResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchFireWideScreenControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFireWideScreenControls,
            new(PeripheralHardwareIds.NintendoGameWatchFireWideScreenControls, EmulatedPeripheralConstants.GameAndWatchFireWideScreenName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFireWideScreenMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFireWideScreenOptions,
            new(PeripheralHardwareIds.NintendoGameWatchFireWideScreenOptions, EmulatedPeripheralConstants.GameAndWatchFireWideScreenName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFireWideScreenMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchFireWideScreenTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchFireWideScreenGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchFireWideScreenGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchFireWideScreenResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchFireAttackControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFireAttackControls,
            new(PeripheralHardwareIds.NintendoGameWatchFireAttackControls, EmulatedPeripheralConstants.GameAndWatchFireAttackName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFireAttackMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.LeftUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.RightUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.LeftDown", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Y, new("Controllers.RightDown", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchFireAttackOptions,
            new(PeripheralHardwareIds.NintendoGameWatchFireAttackOptions, EmulatedPeripheralConstants.GameAndWatchFireAttackName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchFireAttackMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchFireAttackTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchFireAttackGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchFireAttackGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchFireAttackResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchMickeyMouseControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMickeyMouseControls,
            new(PeripheralHardwareIds.NintendoGameWatchMickeyMouseControls, EmulatedPeripheralConstants.GameAndWatchMickeyMouseName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMickeyMouseMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.LeftUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.RightUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.LeftDown", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Y, new("Controllers.RightDown", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMickeyMouseOptions,
            new(PeripheralHardwareIds.NintendoGameWatchMickeyMouseOptions, EmulatedPeripheralConstants.GameAndWatchMickeyMouseName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMickeyMouseMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchMickeyMouseTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchMickeyMouseGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchMickeyMouseGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchMickeyMouseResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchOctopusControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchOctopusControls,
            new(PeripheralHardwareIds.NintendoGameWatchOctopusControls, EmulatedPeripheralConstants.GameAndWatchOctopusName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchOctopusMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchOctopusOptions,
            new(PeripheralHardwareIds.NintendoGameWatchOctopusOptions, EmulatedPeripheralConstants.GameAndWatchOctopusName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchOctopusMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchOctopusTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchOctopusGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchOctopusGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchOctopusResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchMickeyAndDonaldControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldControls,
            new(PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldControls, EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldOptions,
            new(PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldOptions, EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchMickeyAndDonaldResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchGreenHouseControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchGreenHouseControls,
            new(PeripheralHardwareIds.NintendoGameWatchGreenHouseControls, EmulatedPeripheralConstants.GameAndWatchGreenHouseName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchGreenHouseMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Spray", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchGreenHouseOptions,
            new(PeripheralHardwareIds.NintendoGameWatchGreenHouseOptions, EmulatedPeripheralConstants.GameAndWatchGreenHouseName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchGreenHouseMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchGreenHouseTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchGreenHouseGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchGreenHouseGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchGreenHouseResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchDonkeyKongIIControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongIIControls,
            new(PeripheralHardwareIds.NintendoGameWatchDonkeyKongIIControls, EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Jump", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongIIOptions,
            new(PeripheralHardwareIds.NintendoGameWatchDonkeyKongIIOptions, EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongIITimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongIIResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchPinballControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchPinballControls,
            new(PeripheralHardwareIds.NintendoGameWatchPinballControls, EmulatedPeripheralConstants.GameAndWatchPinballName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchPinballMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchPinballOptions,
            new(PeripheralHardwareIds.NintendoGameWatchPinballOptions, EmulatedPeripheralConstants.GameAndWatchPinballName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchPinballMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchPinballTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchPinballGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchPinballGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchPinballResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchSafebusterControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchSafebusterControls,
            new(PeripheralHardwareIds.NintendoGameWatchSafebusterControls, EmulatedPeripheralConstants.GameAndWatchSafebusterName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchSafebusterMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchSafebusterOptions,
            new(PeripheralHardwareIds.NintendoGameWatchSafebusterOptions, EmulatedPeripheralConstants.GameAndWatchSafebusterName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchSafebusterMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchSafebusterTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchSafebusterGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchSafebusterGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchSafebusterResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchSquishControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchSquishControls,
            new(PeripheralHardwareIds.NintendoGameWatchSquishControls, EmulatedPeripheralConstants.GameAndWatchSquishName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchSquishMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchSquishOptions,
            new(PeripheralHardwareIds.NintendoGameWatchSquishOptions, EmulatedPeripheralConstants.GameAndWatchSquishName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchSquishMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchSquishTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchSquishGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchSquishGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchSquishResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchMarioBrosControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMarioBrosControls,
            new(PeripheralHardwareIds.NintendoGameWatchMarioBrosControls, EmulatedPeripheralConstants.GameAndWatchMarioBrosName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMarioBrosMachine)],
                Controls = [new(PeripheralControlIds.Up, new("Controllers.Luigi.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Controllers.Luigi.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Mario.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.Mario.Down", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMarioBrosOptions,
            new(PeripheralHardwareIds.NintendoGameWatchMarioBrosOptions, EmulatedPeripheralConstants.GameAndWatchMarioBrosName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMarioBrosMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchMarioBrosTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchMarioBrosGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchMarioBrosGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchMarioBrosResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchRainShowerControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchRainShowerControls,
            new(PeripheralHardwareIds.NintendoGameWatchRainShowerControls, EmulatedPeripheralConstants.GameAndWatchRainShowerName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchRainShowerMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.RopeMove", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchRainShowerOptions,
            new(PeripheralHardwareIds.NintendoGameWatchRainShowerOptions, EmulatedPeripheralConstants.GameAndWatchRainShowerName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchRainShowerMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchRainShowerTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchRainShowerGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchRainShowerGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchRainShowerResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }
    private static void RegisterGameWatchDonkeyKongJrControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrControls,
            new(PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrControls, EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Jump", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrOptions,
            new(PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrOptions, EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongJrResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }
    private static void RegisterGameWatchMariosCementFactoryControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryControls,
            new(PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryControls, EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Open", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryOptions,
            new(PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryOptions, EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchMariosCementFactoryResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }
    private static void RegisterGameWatchTropicalFishControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchTropicalFishControls,
            new(PeripheralHardwareIds.NintendoGameWatchTropicalFishControls, EmulatedPeripheralConstants.GameAndWatchTropicalFishName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchTropicalFishMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchTropicalFishOptions,
            new(PeripheralHardwareIds.NintendoGameWatchTropicalFishOptions, EmulatedPeripheralConstants.GameAndWatchTropicalFishName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchTropicalFishMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchTropicalFishTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchTropicalFishGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchTropicalFishGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchTropicalFishResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }
    private static void RegisterGameWatchManholeNewWideScreenControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenControls,
            new(PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenControls, EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.LeftUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.RightUp", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.LeftDown", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Y, new("Controllers.RightDown", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenOptions,
            new(PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenOptions, EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchManholeNewWideScreenResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchLifeboatControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchLifeboatControls,
            new(PeripheralHardwareIds.NintendoGameWatchLifeboatControls, EmulatedPeripheralConstants.GameAndWatchLifeboatName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchLifeboatMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchLifeboatOptions,
            new(PeripheralHardwareIds.NintendoGameWatchLifeboatOptions, EmulatedPeripheralConstants.GameAndWatchLifeboatName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchLifeboatMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchLifeboatTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchLifeboatGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchLifeboatGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchLifeboatResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchBombSweeperControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBombSweeperControls,
            new(PeripheralHardwareIds.NintendoGameWatchBombSweeperControls, EmulatedPeripheralConstants.GameAndWatchBombSweeperName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchBombSweeperMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBombSweeperOptions,
            new(PeripheralHardwareIds.NintendoGameWatchBombSweeperOptions, EmulatedPeripheralConstants.GameAndWatchBombSweeperName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchBombSweeperMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchBombSweeperTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchBombSweeperGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchBombSweeperGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchBombSweeperResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchGoldCliffControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchGoldCliffControls,
            new(PeripheralHardwareIds.NintendoGameWatchGoldCliffControls, EmulatedPeripheralConstants.GameAndWatchGoldCliffName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchGoldCliffMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Jump", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchGoldCliffOptions,
            new(PeripheralHardwareIds.NintendoGameWatchGoldCliffOptions, EmulatedPeripheralConstants.GameAndWatchGoldCliffName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchGoldCliffMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchGoldCliffTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchGoldCliffGameResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchGoldCliffContinueResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchGoldCliffResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchZeldaControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchZeldaControls,
            new(PeripheralHardwareIds.NintendoGameWatchZeldaControls, EmulatedPeripheralConstants.GameAndWatchZeldaName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchZeldaMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Attack", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchZeldaOptions,
            new(PeripheralHardwareIds.NintendoGameWatchZeldaOptions, EmulatedPeripheralConstants.GameAndWatchZeldaName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchZeldaMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchZeldaTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchZeldaGameResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchZeldaContinueResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchZeldaResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchBlackJackControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBlackJackControls,
            new(PeripheralHardwareIds.NintendoGameWatchBlackJackControls, EmulatedPeripheralConstants.GameAndWatchBlackJackName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchBlackJackMachine)],
                Controls = [new(PeripheralControlIds.A, new("Controllers.DoubleDown", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new("Controllers.BetHit", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.BetStand", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Y, new("Controllers.Enter", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBlackJackOptions,
            new(PeripheralHardwareIds.NintendoGameWatchBlackJackOptions, EmulatedPeripheralConstants.GameAndWatchBlackJackName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchBlackJackMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchBlackJackTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchBlackJackGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchBlackJackGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchBlackJackResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchDonkeyKongControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongControls,
            new(PeripheralHardwareIds.NintendoGameWatchDonkeyKongControls, EmulatedPeripheralConstants.GameAndWatchDonkeyKongName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchDonkeyKongMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new("Controllers.Jump", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongOptions,
            new(PeripheralHardwareIds.NintendoGameWatchDonkeyKongOptions, EmulatedPeripheralConstants.GameAndWatchDonkeyKongName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchDonkeyKongMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchDonkeyKongResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchOilPanicControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchOilPanicControls,
            new(PeripheralHardwareIds.NintendoGameWatchOilPanicControls, EmulatedPeripheralConstants.GameAndWatchOilPanicName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchOilPanicMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchOilPanicOptions,
            new(PeripheralHardwareIds.NintendoGameWatchOilPanicOptions, EmulatedPeripheralConstants.GameAndWatchOilPanicName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchOilPanicMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchOilPanicTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchOilPanicGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchOilPanicGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchOilPanicResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchParachuteControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchParachuteControls,
            new(PeripheralHardwareIds.NintendoGameWatchParachuteControls, EmulatedPeripheralConstants.GameAndWatchParachuteName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchParachuteMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchParachuteOptions,
            new(PeripheralHardwareIds.NintendoGameWatchParachuteOptions, EmulatedPeripheralConstants.GameAndWatchParachuteName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchParachuteMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchParachuteTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchParachuteGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchParachuteGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchParachuteResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchPopeyeControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchPopeyeControls,
            new(PeripheralHardwareIds.NintendoGameWatchPopeyeControls, EmulatedPeripheralConstants.GameAndWatchPopeyeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchPopeyeMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchPopeyeOptions,
            new(PeripheralHardwareIds.NintendoGameWatchPopeyeOptions, EmulatedPeripheralConstants.GameAndWatchPopeyeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchPopeyeMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchPopeyeTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchPopeyeGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchPopeyeGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchPopeyeResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchSnoopyTennisControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchSnoopyTennisControls,
            new(PeripheralHardwareIds.NintendoGameWatchSnoopyTennisControls, EmulatedPeripheralConstants.GameAndWatchSnoopyTennisName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchSnoopyTennisMachine)],
                Controls = [new(PeripheralControlIds.Up, new("Emulation.Controller.Action.Up", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Down, new("Emulation.Controller.Action.Down", false), PeripheralControlKind.Button), new(PeripheralControlIds.A, new("Controllers.Hit", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchSnoopyTennisOptions,
            new(PeripheralHardwareIds.NintendoGameWatchSnoopyTennisOptions, EmulatedPeripheralConstants.GameAndWatchSnoopyTennisName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchSnoopyTennisMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchSnoopyTennisTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchSnoopyTennisGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchSnoopyTennisGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchSnoopyTennisResetResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.X, new("Controllers.Alarm", false), PeripheralControlKind.Button)]
            });
    }

    private static void RegisterGameWatchTurtleBridgeControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchTurtleBridgeControls,
            new(PeripheralHardwareIds.NintendoGameWatchTurtleBridgeControls, EmulatedPeripheralConstants.GameAndWatchTurtleBridgeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchTurtleBridgeMachine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchTurtleBridgeOptions,
            new(PeripheralHardwareIds.NintendoGameWatchTurtleBridgeOptions, EmulatedPeripheralConstants.GameAndWatchTurtleBridgeName,
                EmulatedPeripheralConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(EmulatedPeripheralConstants.NintendoManufacturer, EmulatedPeripheralConstants.GameAndWatchTurtleBridgeMachine)],
                Controls = [new(PeripheralControlIds.Select, new(EmulatedPeripheralConstants.GameAndWatchTurtleBridgeTimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(EmulatedPeripheralConstants.GameAndWatchTurtleBridgeGameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(EmulatedPeripheralConstants.GameAndWatchTurtleBridgeGameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(EmulatedPeripheralConstants.GameAndWatchTurtleBridgeResetResource, false), PeripheralControlKind.Button),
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
        RegisterGameWatchChefControls(definitions);
        RegisterGameWatchEggControls(definitions);
        RegisterGameWatchFireWideScreenControls(definitions);
        RegisterGameWatchFireAttackControls(definitions);
        RegisterGameWatchMickeyMouseControls(definitions);
        RegisterGameWatchOctopusControls(definitions);
        RegisterGameWatchMickeyAndDonaldControls(definitions);
        RegisterGameWatchGreenHouseControls(definitions);
        RegisterGameWatchDonkeyKongIIControls(definitions);
        RegisterGameWatchPinballControls(definitions);
        RegisterGameWatchSafebusterControls(definitions);
        RegisterGameWatchSquishControls(definitions);
        RegisterGameWatchMarioBrosControls(definitions);
        RegisterGameWatchRainShowerControls(definitions);
        RegisterGameWatchDonkeyKongJrControls(definitions);
        RegisterGameWatchMariosCementFactoryControls(definitions);
        RegisterGameWatchTropicalFishControls(definitions);
        RegisterGameWatchManholeNewWideScreenControls(definitions);
        RegisterGameWatchLifeboatControls(definitions);
        RegisterGameWatchBombSweeperControls(definitions);
        RegisterGameWatchGoldCliffControls(definitions);
        RegisterGameWatchZeldaControls(definitions);
        RegisterGameWatchBlackJackControls(definitions);
        RegisterGameWatchDonkeyKongControls(definitions);
        RegisterGameWatchOilPanicControls(definitions);
        RegisterGameWatchParachuteControls(definitions);
        RegisterGameWatchPopeyeControls(definitions);
        RegisterGameWatchSnoopyTennisControls(definitions);
        RegisterGameWatchTurtleBridgeControls(definitions);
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
