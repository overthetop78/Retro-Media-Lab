using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMariosCementFactoryTableTopControls() => new(ControllerArtworkFileNames.NintendoGameWatchMariosCementFactoryTableTop,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 12.30, 79.82, 5.52, 2.67),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 32.65, 79.82, 5.52, 2.67),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 68.30, 77.74, 12.62, 5.14)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMariosCementFactoryTableTopOptions() => new(ControllerArtworkFileNames.NintendoGameWatchMariosCementFactoryTableTop,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 52.21, 72.90, 5.36, 1.98),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 61.36, 72.90, 5.36, 1.98),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 70.50, 72.90, 5.36, 1.98),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 48.26, 78.54, 2.52, 1.58),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 48.26, 81.90, 2.52, 1.58)
    ]);
}
