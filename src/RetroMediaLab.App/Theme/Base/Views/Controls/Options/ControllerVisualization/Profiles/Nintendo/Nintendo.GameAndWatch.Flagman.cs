using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchFlagmanControls() => new(ControllerArtworkFileNames.NintendoGameWatchFlagman,
    [
        new(EmulationControllerVisualControl.Key1, ControllerVisualZoneShape.Ellipse, 10.8, 55, 9.3, 14),
        new(EmulationControllerVisualControl.Key2, ControllerVisualZoneShape.Ellipse, 81.1, 55, 9.3, 14),
        new(EmulationControllerVisualControl.Key3, ControllerVisualZoneShape.Ellipse, 10.8, 73, 9.3, 14),
        new(EmulationControllerVisualControl.Key4, ControllerVisualZoneShape.Ellipse, 81.1, 73, 9.3, 14)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchFlagmanOptions() => new(ControllerArtworkFileNames.NintendoGameWatchFlagman,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 32, 80, 3.3, 5),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 47.3, 77.7, 8, 9),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 57.2, 77.7, 8, 9),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 67.4, 77.7, 8, 9)
    ]);
}
