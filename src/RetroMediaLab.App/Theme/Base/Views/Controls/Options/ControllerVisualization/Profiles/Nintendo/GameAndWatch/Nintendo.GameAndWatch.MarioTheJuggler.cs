using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMarioTheJugglerControls() => new(ControllerArtworkFileNames.NintendoGameWatchMarioTheJuggler,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 11.57, 72.30, 3.56, 6.02),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 88.68, 72.30, 3.56, 6.02)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMarioTheJugglerOptions() => new(ControllerArtworkFileNames.NintendoGameWatchMarioTheJuggler,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 87.19, 13.47, 2.41, 2.39),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 87.19, 24.93, 2.41, 2.39),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 87.19, 36.49, 2.41, 2.39),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 93.85, 19.29, 1.03, 1.72),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 93.85, 30.55, 1.03, 1.72)
    ]);
}
