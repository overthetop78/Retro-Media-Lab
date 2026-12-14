using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyDictionary<
        string,
        IReadOnlyList<PeripheralControlBinding>>
        BuildPeripheralControlBindings(
            PeripheralCategory type)
    {
        var result = new Dictionary<
            string,
            IReadOnlyList<PeripheralControlBinding>>(
                StringComparer.Ordinal);

        var compatible = CompatibleVisualIds(type);

        if (compatible is null)
            return result;

        foreach (var peripheralId in compatible)
        {
            var bindings =
                CreatePeripheralControlBindings(
                    type);

            if (bindings.Count > 0)
            {
                result.Add(
                    peripheralId,
                    bindings);
            }
        }

        return result;
    }

    private static IReadOnlyList<PeripheralControlBinding>
        CreatePeripheralControlBindings(
            PeripheralCategory type)
    {
        var bindings =
            new List<PeripheralControlBinding>();

        switch (type)
        {
            case PeripheralCategory.SegaMegaDriveThreeButton:

            case PeripheralCategory.SegaMegaDriveSixButton:

            case PeripheralCategory.SegaArcadePowerStick:

            case PeripheralCategory.SegaArcadePowerStickSixButton:

                AddDirectionalPad(bindings);

                bindings.AddRange(
                [
                    new(
                        PeripheralControlIds.A,
                        EmulationControllerCommandIds.Y),

                    new(
                        PeripheralControlIds.B,
                        EmulationControllerCommandIds.B),

                    new(
                        PeripheralControlIds.C,
                        EmulationControllerCommandIds.A),

                    new(
                        PeripheralControlIds.Start,
                        EmulationControllerCommandIds.Start)
                ]);

                if (type is
                    PeripheralCategory.SegaMegaDriveSixButton
                    or PeripheralCategory.SegaArcadePowerStickSixButton)
                {
                    bindings.AddRange(
                    [
                        new(
                            PeripheralControlIds.X,
                            EmulationControllerCommandIds.L),

                        new(
                            PeripheralControlIds.Y,
                            EmulationControllerCommandIds.X),

                        new(
                            PeripheralControlIds.Z,
                            EmulationControllerCommandIds.R),

                        new(
                            PeripheralControlIds.Mode,
                            EmulationControllerCommandIds.Select)
                    ]);
                }

                break;

            case PeripheralCategory.SegaDreamcastController:

                AddDirectionalPad(bindings);

                bindings.AddRange(
                [
                    new(
                        PeripheralControlIds.A,
                        EmulationControllerCommandIds.B),

                    new(
                        PeripheralControlIds.B,
                        EmulationControllerCommandIds.A),

                    new(
                        PeripheralControlIds.X,
                        EmulationControllerCommandIds.Y),

                    new(
                        PeripheralControlIds.Y,
                        EmulationControllerCommandIds.X),

                    new(
                        PeripheralControlIds.Start,
                        EmulationControllerCommandIds.Start),

                    new(
                        PeripheralControlIds.LeftTrigger,
                        EmulationControllerCommandIds.L2),

                    new(
                        PeripheralControlIds.RightTrigger,
                        EmulationControllerCommandIds.R2)
                ]);

                AddLeftAnalogStick(bindings);

                break;

            case PeripheralCategory.SegaSaturnController:

            case PeripheralCategory.SegaSaturnThreeDControlPad:

            case PeripheralCategory.SegaSaturnVirtuaStick:

                AddDirectionalPad(bindings);

                bindings.AddRange(
                [
                    new(
                        PeripheralControlIds.A,
                        EmulationControllerCommandIds.B),

                    new(
                        PeripheralControlIds.B,
                        EmulationControllerCommandIds.A),

                    new(
                        PeripheralControlIds.C,
                        EmulationControllerCommandIds.R),

                    new(
                        PeripheralControlIds.X,
                        EmulationControllerCommandIds.Y),

                    new(
                        PeripheralControlIds.Y,
                        EmulationControllerCommandIds.X),

                    new(
                        PeripheralControlIds.Z,
                        EmulationControllerCommandIds.L),

                    new(
                        PeripheralControlIds.Start,
                        EmulationControllerCommandIds.Start),

                    new(
                        PeripheralControlIds.LeftTrigger,
                        EmulationControllerCommandIds.L2),

                    new(
                        PeripheralControlIds.RightTrigger,
                        EmulationControllerCommandIds.R2)
                ]);

                if (type == PeripheralCategory.SegaSaturnThreeDControlPad)
                {
                    AddLeftAnalogStick(bindings);
                }

                break;
        }

        return bindings.AsReadOnly();
    }

    private static void AddLeftAnalogStick(
        List<PeripheralControlBinding> bindings)
    {
        bindings.AddRange(
        [
            new(
                PeripheralControlIds.LeftStickX,
                EmulationControllerCommandIds.LeftStickLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.LeftStickX,
                EmulationControllerCommandIds.LeftStickRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickY,
                EmulationControllerCommandIds.LeftStickUp)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.LeftStickY,
                EmulationControllerCommandIds.LeftStickDown)
            {
                PositionId = PeripheralControlIds.Down
            }
        ]);
    }

    private static void AddDirectionalPad(
        List<PeripheralControlBinding> bindings)
    {
        bindings.AddRange(
        [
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
            }
        ]);
    }
}
