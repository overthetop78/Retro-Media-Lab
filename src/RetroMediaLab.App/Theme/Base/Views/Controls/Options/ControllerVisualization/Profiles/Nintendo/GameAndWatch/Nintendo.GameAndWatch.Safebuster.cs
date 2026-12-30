using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchSafebusterControls() => new(ControllerArtworkFileNames.NintendoGameWatchSafebuster,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 13.75695, 84.15160, 6.96446, 5.61335),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 86.24305, 84.15160, 6.96446, 5.61335)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchSafebusterOptions() => new(ControllerArtworkFileNames.NintendoGameWatchSafebuster,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 85.29589, 57.61170, 4.84726, 2.73931),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 85.29589, 62.82088, 4.84726, 2.73931),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 85.29589, 68.03007, 4.84726, 2.73931),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 91.48033, 60.35101, 1.61575, 1.30230),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 91.48033, 65.51529, 1.61575, 1.30230)
    ]);
}
