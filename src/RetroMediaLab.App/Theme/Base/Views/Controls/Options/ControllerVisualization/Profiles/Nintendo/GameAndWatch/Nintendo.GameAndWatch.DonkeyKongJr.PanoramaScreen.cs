using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongJrPanoramaScreenControls() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongJrPanoramaScreen,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 16.56, 69.78, 5.47, 3.52),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 28.13, 69.78, 5.47, 3.52),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 22.20, 65.70, 5.50, 4.10),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 22.20, 73.90, 5.50, 4.10),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 68.90, 67.90, 10.80, 7.25)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongJrPanoramaScreenOptions() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongJrPanoramaScreen,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 54.50, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 63.75, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 73.43, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 61.10, 93.10, 2.00, 1.50),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 70.16, 93.10, 2.00, 1.50)
    ]);
}
