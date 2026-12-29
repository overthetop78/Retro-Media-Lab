using ComputerInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameInputConstants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyList<PeripheralControlBinding>
        CreateNintendo64PeripheralControlBindings()
    {
        return
        [
            new(
                PeripheralControlIds.A,
                InputSettingsFunctionsConstants.Nintendo64A),

            new(
                PeripheralControlIds.B,
                InputSettingsFunctionsConstants.Nintendo64B),

            new(
                PeripheralControlIds.CUp,
                InputSettingsFunctionsConstants.Nintendo64CUp),

            new(
                PeripheralControlIds.CDown,
                InputSettingsFunctionsConstants.Nintendo64CDown),

            new(
                PeripheralControlIds.CLeft,
                InputSettingsFunctionsConstants.Nintendo64CLeft),

            new(
                PeripheralControlIds.CRight,
                InputSettingsFunctionsConstants.Nintendo64CRight),

            new(
                PeripheralControlIds.LeftShoulder,
                EmulationControllerCommandIds.L),

            new(
                PeripheralControlIds.RightShoulder,
                EmulationControllerCommandIds.R),

            new(
                PeripheralControlIds.Z,
                EmulationControllerCommandIds.L2),

            new(
                PeripheralControlIds.Start,
                EmulationControllerCommandIds.Start),

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Up)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Down)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Left)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Right)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.Nintendo64StickLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.Nintendo64StickRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.Nintendo64StickDown)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.Nintendo64StickUp)
            {
                PositionId = PeripheralControlIds.Up
            }
        ];
    }

    private static IReadOnlyList<PeripheralControlBinding>
        CreateGameCubePeripheralControlBindings()
    {
        return
        [
            new(
                PeripheralControlIds.A,
                EmulationControllerCommandIds.B),

            new(
                PeripheralControlIds.B,
                EmulationControllerCommandIds.Y),

            new(
                PeripheralControlIds.X,
                EmulationControllerCommandIds.A),

            new(
                PeripheralControlIds.Y,
                EmulationControllerCommandIds.X),

            new(
                PeripheralControlIds.Z,
                InputSettingsFunctionsConstants.GameCubeZ),

            new(
                PeripheralControlIds.Start,
                EmulationControllerCommandIds.Start),

            new(
                PeripheralControlIds.LeftTrigger,
                InputSettingsFunctionsConstants.GameCubeL),

            new(
                PeripheralControlIds.RightTrigger,
                InputSettingsFunctionsConstants.GameCubeR),

            new(
                PeripheralControlIds.LeftTrigger,
                InputSettingsFunctionsConstants.GameCubeLHalf)
            {
                Scale = InputSettingsFunctionsConstants.GameCubeHalfPressureScale
            },

            new(
                PeripheralControlIds.RightTrigger,
                InputSettingsFunctionsConstants.GameCubeRHalf)
            {
                Scale = InputSettingsFunctionsConstants.GameCubeHalfPressureScale
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Up)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Down)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Left)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Right)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.GameCubeStickLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.GameCubeStickRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.GameCubeStickUp)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.GameCubeStickDown)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.RightStickX,
                InputSettingsFunctionsConstants.GameCubeCLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.RightStickX,
                InputSettingsFunctionsConstants.GameCubeCRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.RightStickY,
                InputSettingsFunctionsConstants.GameCubeCUp)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.RightStickY,
                InputSettingsFunctionsConstants.GameCubeCDown)
            {
                PositionId = PeripheralControlIds.Down
            }
        ];
    }

    private static IReadOnlyDictionary<
        string,
        IReadOnlyList<PeripheralControlBinding>>
            BuildPeripheralControlBindings(
                PeripheralCategory type,
                Model model)
    {
        var bindings = new Dictionary<
            string,
            IReadOnlyList<PeripheralControlBinding>>(
                StringComparer.Ordinal);

        if (type != PeripheralCategory.Joystick)
            return bindings;

        switch (model.Id)
        {
            case ModelConstants.GameWatchFlagman:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFlagmanControls, [new(PeripheralControlIds.A, "Number1"), new(PeripheralControlIds.B, "Number2"), new(PeripheralControlIds.X, "Number3"), new(PeripheralControlIds.Y, "Number4")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFlagmanOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchBall:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBallControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBallOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchManhole:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchManholeControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "RightUp"), new(PeripheralControlIds.X, "LeftDown"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchManholeOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchHelmet:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchHelmetControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchHelmetOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchLion:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchLionControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "LeftDown"), new(PeripheralControlIds.X, "RightUp"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchLionOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchVermin:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchVerminControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchVerminOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchFire:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchJudge:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchJudgeControls, [new(PeripheralControlIds.A, "Hit"), new(PeripheralControlIds.B, "Dodge")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchJudgeOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls, [new(PeripheralControlIds.A, "Hit"), new(PeripheralControlIds.B, "Dodge")]);
                break;
            case ModelConstants.ComputerTvGame:
                IReadOnlyList<PeripheralControlBinding> computerControls =
                [
                    new(PeripheralControlIds.Down, ComputerInputs.Down),
                    new(PeripheralControlIds.Right, ComputerInputs.Right),
                    new(PeripheralControlIds.A, ComputerInputs.Place),
                    new(PeripheralControlIds.B, ComputerInputs.Pass)
                ];
                bindings.Add(PeripheralHardwareIds.NintendoComputerTvGameLeft, computerControls);
                bindings.Add(PeripheralHardwareIds.NintendoComputerTvGameRight, computerControls);
                break;
            case ModelConstants.ColorTvGameBlockKuzushi:
                bindings.Add(PeripheralHardwareIds.NintendoBlockKuzushiControls,
                [
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Up) { PositionId = PeripheralControlIds.Up },
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Down) { PositionId = PeripheralControlIds.Down },
                    new(PeripheralControlIds.A, RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiInputConstants.Serve)
                ]);
                break;
            case ModelConstants.ColorTvGameRacing112:
                IReadOnlyList<PeripheralControlBinding> racingSteering =
                [
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Up) { PositionId = PeripheralControlIds.Up },
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Down) { PositionId = PeripheralControlIds.Down }
                ];
                bindings.Add(PeripheralHardwareIds.NintendoRacing112Wheel,
                    [.. racingSteering, new(PeripheralControlIds.GearShift,
                        RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112InputConstants.Gear)]);
                bindings.Add(PeripheralHardwareIds.NintendoRacing112Paddle, racingSteering);
                break;
            case ModelConstants.ColorTvGame6:
            case ModelConstants.ColorTvGame15:
                IReadOnlyList<PeripheralControlBinding> paddle =
                [
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Up) { PositionId = PeripheralControlIds.Up },
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Down) { PositionId = PeripheralControlIds.Down }
                ];
                bindings.Add(model.Id == ModelConstants.ColorTvGame15 ? PeripheralHardwareIds.NintendoColorTvGame15Controls : PeripheralHardwareIds.NintendoColorTvGame6Controls, paddle);
                bindings.Add(model.Id == ModelConstants.ColorTvGame15 ? PeripheralHardwareIds.NintendoColorTvGame15RightControls : PeripheralHardwareIds.NintendoColorTvGame6RightControls, paddle);
                break;
            case ModelConstants.Nintendo64:

                bindings.Add(
                    PeripheralHardwareIds.Nintendo64Pad,
                    CreateNintendo64PeripheralControlBindings());

                break;

            case ModelConstants.GameCube:

                var gameCubeBindings =
                    CreateGameCubePeripheralControlBindings();

                bindings.Add(
                    PeripheralHardwareIds.NintendoGameCubePad,
                    gameCubeBindings);

                bindings.Add(
                    PeripheralHardwareIds.NintendoGameCubeWaveBird,
                    gameCubeBindings);

                break;
        }

        return bindings;
    }
}
