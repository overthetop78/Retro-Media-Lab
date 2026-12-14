using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options
    .ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ControllerVisualZone[]
        CreateGameCubeStickZones(
            double x,
            double y,
            double width,
            double height,
            bool right)
    {
        return
        [
            new(
                right
                    ? EmulationControllerVisualControl.RightStickUp
                    : EmulationControllerVisualControl.StickUp,

                ControllerVisualZoneShape.JoystickDirection,

                x, y, width, height),

            new(
                right
                    ? EmulationControllerVisualControl.RightStickDown
                    : EmulationControllerVisualControl.StickDown,

                ControllerVisualZoneShape.JoystickDirection,

                x, y, width, height),

            new(
                right
                    ? EmulationControllerVisualControl.RightStickLeft
                    : EmulationControllerVisualControl.StickLeft,

                ControllerVisualZoneShape.JoystickDirection,

                x, y, width, height),

            new(
                right
                    ? EmulationControllerVisualControl.RightStickRight
                    : EmulationControllerVisualControl.StickRight,

                ControllerVisualZoneShape.JoystickDirection,

                x, y, width, height)
        ];
    }
}
