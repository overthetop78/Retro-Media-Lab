using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongCircusPanoramaScreenControls() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongCircusPanoramaScreen,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 19.30, 67.10, 13.00, 8.80),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 67.70, 67.10, 13.00, 8.80)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongCircusPanoramaScreenOptions() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongCircusPanoramaScreen,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 54.50, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 63.75, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 73.43, 85.70, 5.50, 2.40),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 61.10, 93.10, 2.00, 1.50),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 70.16, 93.10, 2.00, 1.50)
    ]);
}
