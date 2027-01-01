using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchCrabGrabControls() => new(ControllerArtworkFileNames.NintendoGameWatchCrabGrab,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.RoundedRectangle, 13.15, 78.93, 11.00, 4.50),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.RoundedRectangle, 25.29, 78.93, 11.00, 4.50),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.RoundedRectangle, 75.40, 76.20, 8.90, 4.80),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.RoundedRectangle, 75.40, 81.70, 8.90, 4.80)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchCrabGrabOptions() => new(ControllerArtworkFileNames.NintendoGameWatchCrabGrab,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 41.84, 92.49, 7.60, 2.50),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 54.98, 92.49, 7.60, 2.50),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 68.01, 92.49, 7.60, 2.50),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 32.90, 92.98, 2.80, 1.33),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 82.35, 92.98, 2.80, 1.33)
    ]);
}
