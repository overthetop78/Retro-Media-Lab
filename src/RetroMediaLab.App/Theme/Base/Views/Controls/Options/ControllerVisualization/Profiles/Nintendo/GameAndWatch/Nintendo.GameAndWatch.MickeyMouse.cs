using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMickeyMouseControls() => new(ControllerArtworkFileNames.NintendoGameWatchMickeyMouse,
    [
        new(EmulationControllerVisualControl.Key1, ControllerVisualZoneShape.Ellipse, 10.38, 59.75, 8, 8),
        new(EmulationControllerVisualControl.Key2, ControllerVisualZoneShape.Ellipse, 81.62, 59.75, 8, 8),
        new(EmulationControllerVisualControl.Key3, ControllerVisualZoneShape.Ellipse, 10.38, 69.12, 8, 8),
        new(EmulationControllerVisualControl.Key4, ControllerVisualZoneShape.Ellipse, 81.62, 69.12, 8, 8)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMickeyMouseOptions() => new(ControllerArtworkFileNames.NintendoGameWatchMickeyMouse,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 88.72, 35.60, 3.8, 3.8),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 88.72, 41.85, 3.8, 3.8),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 81.31, 31.96, 5.5, 4.2),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 81.31, 38.52, 5.5, 4.2),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 81.31, 44.77, 5.5, 4.2)
    ]);
}
