using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchZeldaControls() => new(ControllerArtworkFileNames.NintendoGameWatchZelda,
    [
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 13.81266, 80.55906, 6.68588, 4.49068),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 13.81266, 87.74415, 6.68588, 4.49068),
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 8.85397, 84.15160, 6.68588, 4.49068),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 18.71564, 84.15160, 6.68588, 4.49068),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 85.35160, 84.60067, 10.58598, 8.08322)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchZeldaOptions() => new(ControllerArtworkFileNames.NintendoGameWatchZelda,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 85.29589, 57.79133, 6.96446, 2.91894),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 85.29589, 63.04542, 6.96446, 2.91894),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 85.29589, 68.20970, 6.96446, 2.91894),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 91.48033, 60.35101, 2.50721, 1.34720),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 91.48033, 65.51529, 2.50721, 1.34720)
    ]);
}
