using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchBoxingControls() => new(ControllerArtworkFileNames.NintendoGameWatchBoxing,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 79.0, 65.0, 3.5, 3.6),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 79.0, 71.2, 3.5, 3.6),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 77.3, 67.7, 3.2, 4.0),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 82.0, 67.7, 3.2, 4.0),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 79.5, 77.6, 4.0, 5.2)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchBoxingPlayer2() => new(ControllerArtworkFileNames.NintendoGameWatchBoxing,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 13.0, 65.3, 3.2, 3.4),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 13.8, 70.7, 3.3, 3.4),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 11.5, 68.7, 3.2, 3.6),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 16.0, 67.3, 3.2, 3.6),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 21.3, 63.3, 3.6, 4.8)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchBoxingOptions() => new(ControllerArtworkFileNames.NintendoGameWatchBoxing,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 76.6, 14.3, 3.2, 2.8),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 76.6, 18.6, 3.2, 2.8),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 76.6, 22.6, 3.2, 2.8),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 78.0, 27.3, 1.0, 1.8),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 78.0, 31.6, 1.0, 1.8)
    ]);
}
