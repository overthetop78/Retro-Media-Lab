using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMariosBombsAwayPanoramaScreenControls() => new(ControllerArtworkFileNames.NintendoGameWatchMariosBombsAwayPanoramaScreen,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 17.20, 69.50, 8.00, 3.80),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 25.50, 69.50, 8.00, 3.80),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 68.90, 67.90, 10.80, 7.25)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMariosBombsAwayPanoramaScreenOptions() => new(ControllerArtworkFileNames.NintendoGameWatchMariosBombsAwayPanoramaScreen,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 54.50, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 63.75, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 73.43, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 61.10, 93.10, 2.00, 1.50),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 70.16, 93.10, 2.00, 1.50)
    ]);
}
