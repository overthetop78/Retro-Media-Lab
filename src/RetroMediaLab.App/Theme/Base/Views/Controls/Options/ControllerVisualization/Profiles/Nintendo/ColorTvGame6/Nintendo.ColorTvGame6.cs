using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoColorTvGame6(bool right) => new(ControllerArtworkFileNames.NintendoColorTvGame6,
        right ?
        [
            new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 77, 29, 11, 12),
            new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 77, 41, 11, 12)
        ] :
        [
            new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 11, 29, 11, 12),
            new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 11, 41, 11, 12)
        ]);

    private static ProfileDefinition CreateNintendoColorTvGame6Options() => new(ControllerArtworkFileNames.NintendoColorTvGame6,
        [
            new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.RoundedRectangle, 41, 34, 3, 8),
            new(EmulationControllerVisualControl.RightShoulder, ControllerVisualZoneShape.RoundedRectangle, 46, 34, 3, 8),
            new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 51, 34, 3, 8),
            new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 56, 34, 3, 8),
            new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 45, 47, 4, 8),
            new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 52, 48, 7, 5)
        ]);
}
