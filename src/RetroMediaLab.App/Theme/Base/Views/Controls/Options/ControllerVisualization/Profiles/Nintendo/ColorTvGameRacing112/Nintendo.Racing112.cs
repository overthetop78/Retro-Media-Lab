using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoRacing112Wheel() => new(ControllerArtworkFileNames.NintendoRacing112,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 29, 3, 21, 64),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 50, 3, 24, 64),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.RoundedRectangle, 11, 55, 17, 15)
    ]);
    private static ProfileDefinition CreateNintendoRacing112Paddle() => new(ControllerArtworkFileNames.NintendoRacing112Paddle,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 33, 22, 15, 37),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 48, 22, 15, 37)
    ]);
    private static ProfileDefinition CreateNintendoRacing112Options() => new(ControllerArtworkFileNames.NintendoRacing112,
    [
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 66, 47, 6, 4),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 74, 46, 6, 4),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 82, 43, 4, 5),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 74, 53, 3, 5),
        new(EmulationControllerVisualControl.RightShoulder, ControllerVisualZoneShape.Ellipse, 78, 51, 3, 5),
        new(EmulationControllerVisualControl.LeftTrigger, ControllerVisualZoneShape.Ellipse, 82, 50, 3, 5),
        new(EmulationControllerVisualControl.RightTrigger, ControllerVisualZoneShape.Ellipse, 86, 48, 3, 5)
    ]);
}
