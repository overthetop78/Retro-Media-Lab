using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongHockeyControls() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongHockey,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 73.2, 62.4, 2.7, 3.0),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 71.0, 65.5, 2.7, 3.0),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 70.5, 63.1, 2.7, 3.0),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 73.6, 65.5, 2.7, 3.0),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 76.8, 70.2, 3.6, 4.0)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongHockeyPlayer2() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongHockey,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 27.5, 71.2, 2.7, 3.2),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 28.1, 74.5, 2.7, 3.2),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 26.4, 73.1, 2.7, 3.2),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 29.6, 72.3, 2.7, 3.2),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 35.2, 70.2, 3.4, 3.8)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongHockeyOptions() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongHockey,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 69.7, 20.2, 2.8, 2.4),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 69.7, 23.3, 2.8, 2.4),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 69.7, 26.3, 2.8, 2.4),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 70.6, 30.1, 1.0, 1.6),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 70.6, 33.4, 1.0, 1.6)
    ]);
}
