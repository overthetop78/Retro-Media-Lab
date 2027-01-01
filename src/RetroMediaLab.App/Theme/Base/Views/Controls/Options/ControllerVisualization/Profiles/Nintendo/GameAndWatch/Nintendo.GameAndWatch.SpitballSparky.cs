using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchSpitballSparkyControls() => new(ControllerArtworkFileNames.NintendoGameWatchSpitballSparky,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.RoundedRectangle, 13.15, 78.93, 11.00, 4.50),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.RoundedRectangle, 25.29, 78.93, 11.00, 4.50),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 73.24, 78.32, 13.00, 6.20)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchSpitballSparkyOptions() => new(ControllerArtworkFileNames.NintendoGameWatchSpitballSparky,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 41.84, 92.49, 7.60, 2.50),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 54.98, 92.49, 7.60, 2.50),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 68.01, 92.49, 7.60, 2.50),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 32.90, 92.98, 2.80, 1.33),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 82.35, 92.98, 2.80, 1.33)
    ]);
}
