using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchPinballControls() => new(ControllerArtworkFileNames.NintendoGameWatchPinball,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 13.68297, 84.08987, 7.13521, 5.74524),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 85.81535, 84.08987, 7.13521, 5.74524)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchPinballOptions() => new(ControllerArtworkFileNames.NintendoGameWatchPinball,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 85.8711, 57.6079, 4.84972, 2.73796),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 85.8711, 62.63501, 4.84972, 2.73796),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 85.8711, 68.02119, 4.84972, 2.73796),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 91.66852, 60.16634, 1.61657, 1.30165),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 91.66852, 65.50764, 1.61657, 1.30165)
    ]);
}
