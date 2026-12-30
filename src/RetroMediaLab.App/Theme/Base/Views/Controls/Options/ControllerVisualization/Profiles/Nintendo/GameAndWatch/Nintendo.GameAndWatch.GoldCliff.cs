using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchGoldCliffControls() => new(ControllerArtworkFileNames.NintendoGameWatchGoldCliff,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 13.42265, 81.00813, 4.45725, 3.81708),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 13.42265, 87.42980, 4.45725, 3.81708),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 9.13255, 84.15160, 4.45725, 3.81708),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 17.76848, 84.15160, 4.45725, 3.81708),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 86.24305, 84.15160, 6.96446, 5.61335)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchGoldCliffOptions() => new(ControllerArtworkFileNames.NintendoGameWatchGoldCliff,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 85.29589, 57.61170, 4.84726, 2.73931),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 85.29589, 62.82088, 4.84726, 2.73931),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 85.29589, 68.03007, 4.84726, 2.73931),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 91.48033, 60.35101, 1.61575, 1.30230),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 91.48033, 65.51529, 1.61575, 1.30230)
    ]);
}
