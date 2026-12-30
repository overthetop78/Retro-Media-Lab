using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchManholeControls() => new(ControllerArtworkFileNames.NintendoGameWatchManhole,
    [
        new(EmulationControllerVisualControl.Key1, ControllerVisualZoneShape.Ellipse, 10.8, 62.1, 9, 9),
        new(EmulationControllerVisualControl.Key2, ControllerVisualZoneShape.Ellipse, 83.1, 62.1, 9, 9),
        new(EmulationControllerVisualControl.Key3, ControllerVisualZoneShape.Ellipse, 10.8, 73.2, 9, 9),
        new(EmulationControllerVisualControl.Key4, ControllerVisualZoneShape.Ellipse, 83.1, 73.2, 9, 9)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchManholeOptions() => new(ControllerArtworkFileNames.NintendoGameWatchManhole,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 27.9, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 36.5, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 50.3, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 60.4, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 70.9, 76.6, 5.4, 5.4)
    ]);
}
