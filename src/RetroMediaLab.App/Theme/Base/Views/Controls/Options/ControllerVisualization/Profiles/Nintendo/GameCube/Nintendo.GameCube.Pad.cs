using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameCubePad() => new(ControllerArtworkFileNames.NintendoGamecube,
            [
                new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.DirectionalPad, 24.0d, 63.0d, 13.0d, 17.0d),
                new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.DirectionalPad, 24.0d, 63.0d, 13.0d, 17.0d),
                new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.DirectionalPad, 24.0d, 63.0d, 13.0d, 17.0d),
                new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.DirectionalPad, 24.0d, 63.0d, 13.0d, 17.0d),
                .. CreateGameCubeStickZones(11d, 42d, 11d, 15d, right: false),
                .. CreateGameCubeStickZones(53d, 65.5d, 11d, 15.5d, right: true),
                new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 56.6d, 50.8d, 7.0d, 8.8d),
                new(EmulationControllerVisualControl.SecondaryAction, ControllerVisualZoneShape.Ellipse, 64.1d, 43.3d, 10.3d, 12.4d),
                new(EmulationControllerVisualControl.TertiaryAction, ControllerVisualZoneShape.Ellipse, 61.7d, 34.2d, 10.3d, 8.2d),
                new(EmulationControllerVisualControl.QuaternaryAction, ControllerVisualZoneShape.Ellipse, 75.6d, 40.6d, 6.8d, 10.7d),
                new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 41.7d, 47.5d, 4.6d, 5.8d)
            ]);
}
