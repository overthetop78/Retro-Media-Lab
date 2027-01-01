using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchSuperMarioBrosControls() => new(ControllerArtworkFileNames.NintendoGameWatchSuperMarioBros,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 6.78, 72.49, 2.35, 3.92),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 16.08, 72.49, 2.35, 3.92),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 11.49, 64.76, 2.35, 3.92),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 11.49, 80.32, 2.35, 3.92),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 88.68, 72.30, 3.56, 6.02)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchSuperMarioBrosOptions() => new(ControllerArtworkFileNames.NintendoGameWatchSuperMarioBros,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 87.19, 36.49, 2.41, 2.39),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 87.19, 24.93, 2.41, 2.39),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 93.85, 19.29, 1.03, 1.72),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 87.19, 13.47, 2.41, 2.39)
    ]);
}
