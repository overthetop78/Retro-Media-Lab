using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchOilPanicControls() => new(ControllerArtworkFileNames.NintendoGameWatchOilPanic,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 15.3, 69.5, 10, 6),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 74.4, 69.5, 10, 6)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchOilPanicOptions() => new(ControllerArtworkFileNames.NintendoGameWatchOilPanic,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 72.2, 60.0, 3.5, 1.8),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 73.1, 61.9, 3.5, 1.8),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 74.1, 63.5, 3.5, 1.8),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 76.4, 61.1, 1.7, 1.2),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 77.0, 62.9, 1.7, 1.2)
    ]);
}
