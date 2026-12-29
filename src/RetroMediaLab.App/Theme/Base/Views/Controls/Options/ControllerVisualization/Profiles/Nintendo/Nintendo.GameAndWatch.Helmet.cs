using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchHelmetControls() => new(ControllerArtworkFileNames.NintendoGameWatchHelmet,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 10.8, 66.5, 9, 9),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 83.1, 66.5, 9, 9)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchHelmetOptions() => new(ControllerArtworkFileNames.NintendoGameWatchHelmet,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 27.9, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 36.5, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 50.3, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 60.4, 76.6, 5.4, 5.4),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 70.9, 76.6, 5.4, 5.4)
    ]);
}
