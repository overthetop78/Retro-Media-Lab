using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoBlockKuzushiControls() => new(ControllerArtworkFileNames.NintendoBlockKuzushi,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 70, 35, 7, 23),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 77, 35, 7, 23),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.RoundedRectangle, 19, 27, 11, 12)
    ]);
    private static ProfileDefinition CreateNintendoBlockKuzushiOptions() => new(ControllerArtworkFileNames.NintendoBlockKuzushi,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 38, 34, 5, 8),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 44, 37, 12, 8),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 57, 40, 8, 8)
    ]);
}
