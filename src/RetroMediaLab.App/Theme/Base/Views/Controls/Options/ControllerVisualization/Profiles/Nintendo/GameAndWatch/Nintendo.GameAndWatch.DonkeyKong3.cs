using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKong3Controls() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKong3,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 56.2, 66.0, 2.8, 3.6),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 55.0, 70.7, 2.8, 3.6),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 54.5, 67.5, 2.8, 3.6),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 57.2, 69.0, 2.8, 3.6),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 61.0, 72.4, 3.5, 5.2)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKong3Player2() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKong3,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 28.0, 64.8, 2.4, 3.2),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 28.0, 68.7, 2.4, 3.2),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 26.5, 66.7, 2.4, 3.2),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 29.2, 66.7, 2.4, 3.2),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 33.8, 66.2, 2.8, 4.4)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKong3Options() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKong3,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 61.0, 19.4, 2.5, 2.6),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 61.0, 22.7, 2.5, 2.6),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 61.0, 25.9, 2.5, 2.6),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 62.0, 29.5, 1.0, 1.8),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 62.0, 32.7, 1.0, 1.8)
    ]);
}
