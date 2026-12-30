using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoComputerTvGame(bool right) => new(ControllerArtworkFileNames.NintendoComputerTvGame,
        right ?
        [
            new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.RoundedRectangle, 79.7, 50, 4, 5.5),
            new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.RoundedRectangle, 83.4, 48.5, 4, 5.5),
            new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.RoundedRectangle, 81.5, 55, 8, 6.3),
            new(EmulationControllerVisualControl.SecondaryAction, ControllerVisualZoneShape.RoundedRectangle, 80.8, 42.7, 5.1, 6.2)
        ] :
        [
            new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.RoundedRectangle, 21.4, 62, 4.7, 6.1),
            new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.RoundedRectangle, 26.4, 60.4, 4.7, 6.3),
            new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.RoundedRectangle, 23.1, 68.4, 8.5, 6.4),
            new(EmulationControllerVisualControl.SecondaryAction, ControllerVisualZoneShape.RoundedRectangle, 20.7, 56.1, 6, 6)
        ]);

    private static ProfileDefinition CreateNintendoComputerTvGameOptions() => new(ControllerArtworkFileNames.NintendoComputerTvGame,
    [
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 61.5, 47.6, 5, 5.8),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 55.1, 49.2, 5, 5.8),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.RoundedRectangle, 48.1, 51, 5, 5.8),
        new(EmulationControllerVisualControl.RightShoulder, ControllerVisualZoneShape.RoundedRectangle, 41.2, 52.2, 5, 5.8),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.RoundedRectangle, 45.1, 64.9, 5.2, 6.4),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 66.5, 59.9, 5.2, 6.4)
    ]);
}
