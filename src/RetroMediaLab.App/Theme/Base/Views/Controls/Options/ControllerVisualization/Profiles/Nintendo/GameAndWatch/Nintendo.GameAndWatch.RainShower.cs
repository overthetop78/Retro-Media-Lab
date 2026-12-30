using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchRainShowerControls() => new(ControllerArtworkFileNames.NintendoGameWatchRainShower,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 9.93653, 77.46985, 3.72461, 6.65419),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 15.42795, 77.46985, 3.72461, 6.65419),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 12.56286, 72.52186, 3.72461, 6.65419),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 12.56286, 82.67376, 3.72461, 6.65419),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 80.84744, 77.46985, 5.25266, 9.38411)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchRainShowerOptions() => new(ControllerArtworkFileNames.NintendoGameWatchRainShower,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 60.45757, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 65.32822, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 70.10336, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 33.19149, 69.36539, 1.52805, 2.72992),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 37.63237, 69.36539, 1.52805, 2.72992)
    ]);
}
