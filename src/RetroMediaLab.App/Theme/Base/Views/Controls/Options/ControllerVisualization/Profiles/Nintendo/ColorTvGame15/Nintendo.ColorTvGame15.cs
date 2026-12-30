using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoColorTvGame15Paddle() => new(ControllerArtworkFileNames.NintendoColorTvGame15Paddle,
        [
            new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 35, 5, 17, 29),
            new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 52, 5, 17, 29)
        ]);

    private static ProfileDefinition CreateNintendoColorTvGame15Options() => new(ControllerArtworkFileNames.NintendoColorTvGame15,
        [
            new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 42, 44, 3, 5),
            new(EmulationControllerVisualControl.RightShoulder, ControllerVisualZoneShape.Ellipse, 46, 44, 3, 5),
            new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 49, 44, 3, 5),
            new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 53, 44, 3, 5),
            new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 48, 52, 4, 6),
            new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 52, 52, 4, 6),
            new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 58, 44, 3, 15)
        ]);
}
