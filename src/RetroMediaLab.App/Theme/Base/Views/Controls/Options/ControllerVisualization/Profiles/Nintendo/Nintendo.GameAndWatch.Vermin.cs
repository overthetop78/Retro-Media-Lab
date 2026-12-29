using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchVerminControls() => new(ControllerArtworkFileNames.NintendoGameWatchVermin,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 11, 63, 10, 14),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 80, 63, 10, 14)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchVerminOptions() => new(ControllerArtworkFileNames.NintendoGameWatchVermin,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 32.5, 80.8, 3, 4),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 47.5, 79.8, 8, 8),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 57.5, 79.8, 8, 8),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 67.6, 79.8, 7.7, 8)
    ]);
}
