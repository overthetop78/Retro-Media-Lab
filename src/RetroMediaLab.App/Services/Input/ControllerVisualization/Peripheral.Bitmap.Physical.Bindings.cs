using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralBitmapPhysicalBindings
{
    private static readonly IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>
            StandardGamepadBindings = CreateStandardGamepadBindings();

    private static readonly IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>
            XboxSeriesBindings = CreateXboxSeriesBindings();

    internal static IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>?
            Resolve(string? peripheralId)
    {
        return peripheralId switch
        {
            PeripheralHardwareIds.Xbox360
            or PeripheralHardwareIds.XboxOne
            or PeripheralHardwareIds.XboxRematchCore
            or PeripheralHardwareIds.SonyDualShock4
            or PeripheralHardwareIds.SonyDualSense
                => StandardGamepadBindings,

            PeripheralHardwareIds.XboxSeries
                => XboxSeriesBindings,

            _ => null
        };
    }

    private static IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>
            CreateStandardGamepadBindings()
    {
        return new Dictionary<
            EmulationControllerVisualControl,
            PeripheralControlBinding>
        {
            [EmulationControllerVisualControl.FaceA] =
                Control(PeripheralControlIds.A),

            [EmulationControllerVisualControl.FaceB] =
                Control(PeripheralControlIds.B),

            [EmulationControllerVisualControl.FaceX] =
                Control(PeripheralControlIds.X),

            [EmulationControllerVisualControl.FaceY] =
                Control(PeripheralControlIds.Y),

            [EmulationControllerVisualControl.Start] =
                Control(PeripheralControlIds.Menu),

            [EmulationControllerVisualControl.Option] =
                Control(PeripheralControlIds.Select),

            [EmulationControllerVisualControl.Guide] =
                Control(PeripheralControlIds.Home),

            [EmulationControllerVisualControl.LeftShoulder] =
                Control(PeripheralControlIds.LeftShoulder),

            [EmulationControllerVisualControl.RightShoulder] =
                Control(PeripheralControlIds.RightShoulder),

            [EmulationControllerVisualControl.LeftTrigger] =
                Control(PeripheralControlIds.LeftTrigger),

            [EmulationControllerVisualControl.RightTrigger] =
                Control(PeripheralControlIds.RightTrigger),

            [EmulationControllerVisualControl.LeftStick] =
                Control(PeripheralControlIds.LeftStickClick),

            [EmulationControllerVisualControl.RightStick] =
                Control(PeripheralControlIds.RightStickClick),

            [EmulationControllerVisualControl.DirectionUp] =
                Direction(
                    PeripheralControlIds.DirectionalPad,
                    PeripheralControlIds.Up),

            [EmulationControllerVisualControl.DirectionDown] =
                Direction(
                    PeripheralControlIds.DirectionalPad,
                    PeripheralControlIds.Down),

            [EmulationControllerVisualControl.DirectionLeft] =
                Direction(
                    PeripheralControlIds.DirectionalPad,
                    PeripheralControlIds.Left),

            [EmulationControllerVisualControl.DirectionRight] =
                Direction(
                    PeripheralControlIds.DirectionalPad,
                    PeripheralControlIds.Right),

            [EmulationControllerVisualControl.StickUp] =
                Direction(
                    PeripheralControlIds.LeftStickY,
                    PeripheralControlIds.Up),

            [EmulationControllerVisualControl.StickDown] =
                Direction(
                    PeripheralControlIds.LeftStickY,
                    PeripheralControlIds.Down),

            [EmulationControllerVisualControl.StickLeft] =
                Direction(
                    PeripheralControlIds.LeftStickX,
                    PeripheralControlIds.Left),

            [EmulationControllerVisualControl.StickRight] =
                Direction(
                    PeripheralControlIds.LeftStickX,
                    PeripheralControlIds.Right),

            [EmulationControllerVisualControl.RightStickUp] =
                Direction(
                    PeripheralControlIds.RightStickY,
                    PeripheralControlIds.Up),

            [EmulationControllerVisualControl.RightStickDown] =
                Direction(
                    PeripheralControlIds.RightStickY,
                    PeripheralControlIds.Down),

            [EmulationControllerVisualControl.RightStickLeft] =
                Direction(
                    PeripheralControlIds.RightStickX,
                    PeripheralControlIds.Left),

            [EmulationControllerVisualControl.RightStickRight] =
                Direction(
                    PeripheralControlIds.RightStickX,
                    PeripheralControlIds.Right)
        };
    }

    private static IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>
            CreateXboxSeriesBindings()
    {
        return new Dictionary<
            EmulationControllerVisualControl,
            PeripheralControlBinding>(StandardGamepadBindings)
        {
            [EmulationControllerVisualControl.Share] =
                Control(PeripheralControlIds.Share)
        };
    }

    private static PeripheralControlBinding Control(
        string controlId)
    {
        return new PeripheralControlBinding(
            controlId,
            controlId);
    }

    private static PeripheralControlBinding Direction(
        string controlId,
        string positionId)
    {
        return new PeripheralControlBinding(
            controlId,
            controlId)
        {
            PositionId = positionId
        };
    }
}
