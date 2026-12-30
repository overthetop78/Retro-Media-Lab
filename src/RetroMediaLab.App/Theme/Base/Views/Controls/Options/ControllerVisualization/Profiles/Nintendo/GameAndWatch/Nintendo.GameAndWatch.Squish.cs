using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchSquishControls() => new(ControllerArtworkFileNames.NintendoGameWatchSquish,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 13.8643, 81.36738, 5.01285, 4.04161),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 13.8643, 86.7562, 5.01285, 4.04161),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 82.48464, 84.37614, 5.01285, 3.14347),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 89.16844, 84.37614, 5.01285, 3.14347)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchSquishOptions() => new(ControllerArtworkFileNames.NintendoGameWatchSquish,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 85.26956, 57.6117, 4.84575, 2.73931),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 85.26956, 62.82088, 4.84575, 2.73931),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 85.26956, 68.03007, 4.84575, 2.73931),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 91.45207, 60.35101, 1.61525, 1.3023),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 91.45207, 65.51529, 1.61525, 1.3023)
    ]);
}
