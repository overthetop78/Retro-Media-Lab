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
