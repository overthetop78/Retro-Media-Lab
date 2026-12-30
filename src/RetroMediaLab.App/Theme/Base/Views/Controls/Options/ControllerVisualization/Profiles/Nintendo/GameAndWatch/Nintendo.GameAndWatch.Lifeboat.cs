using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchLifeboatControls() => new(ControllerArtworkFileNames.NintendoGameWatchLifeboat,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 14.71168, 77.46985, 5.25266, 9.38411),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 80.84744, 77.46985, 5.25266, 9.38411)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchLifeboatOptions() => new(ControllerArtworkFileNames.NintendoGameWatchLifeboat,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 60.45757, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 65.32822, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 70.10336, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 33.19149, 69.36539, 1.52805, 2.72992),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 37.63237, 69.36539, 1.52805, 2.72992)
    ]);
}
