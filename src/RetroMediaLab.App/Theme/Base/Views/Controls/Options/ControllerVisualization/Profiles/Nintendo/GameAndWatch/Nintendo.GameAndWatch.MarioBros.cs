using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMarioBrosControls() => new(ControllerArtworkFileNames.NintendoGameWatchMarioBros,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 12.75387, 72.35124, 3.82012, 7.25136),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 12.75387, 82.58845, 3.82012, 7.25136),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 82.27998, 72.35124, 3.82012, 7.25136),
        new(EmulationControllerVisualControl.SecondaryAction, ControllerVisualZoneShape.Ellipse, 82.27998, 82.58845, 3.82012, 7.25136)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMarioBrosOptions() => new(ControllerArtworkFileNames.NintendoGameWatchMarioBros,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 60.45757, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 65.32822, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 70.10336, 69.62132, 3.58136, 7.67791),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 33.19149, 69.36539, 1.52805, 2.72992),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 37.63237, 69.36539, 1.52805, 2.72992)
    ]);
}
