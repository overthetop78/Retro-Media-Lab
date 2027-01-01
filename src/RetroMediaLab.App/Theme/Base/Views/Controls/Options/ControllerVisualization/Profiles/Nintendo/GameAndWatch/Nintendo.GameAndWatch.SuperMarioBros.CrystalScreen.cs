using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchSuperMarioBrosCrystalControls() => new(ControllerArtworkFileNames.NintendoGameWatchSuperMarioBrosCrystal,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 7.55, 62.45, 3.24, 7.58),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 17.45, 62.30, 3.30, 7.73),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 12.59, 52.65, 3.30, 7.73),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 12.59, 72.17, 3.30, 7.73),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 84.33, 67.10, 3.67, 8.58)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchSuperMarioBrosCrystalOptions() => new(ControllerArtworkFileNames.NintendoGameWatchSuperMarioBrosCrystal,
    [
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 10.20, 32.62, 2.26, 5.29),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 15.80, 32.62, 2.26, 5.29),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 9.68, 17.95, 2.99, 7.01),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 15.37, 17.95, 2.99, 7.01)
    ]);
}
