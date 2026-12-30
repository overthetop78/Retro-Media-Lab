using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchSnoopyTennisControls() => new(ControllerArtworkFileNames.NintendoGameWatchSnoopyTennis,
    [
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 10.38, 61.94, 8, 8),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 81.62, 57.25, 8, 8),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 81.62, 66.62, 8, 8)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchSnoopyTennisOptions() => new(ControllerArtworkFileNames.NintendoGameWatchSnoopyTennis,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 88.72, 35.60, 3.8, 3.8),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 88.72, 41.85, 3.8, 3.8),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 81.31, 31.96, 5.5, 4.2),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 81.31, 38.52, 5.5, 4.2),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 81.31, 44.77, 5.5, 4.2)
    ]);
}
