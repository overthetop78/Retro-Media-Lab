using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchTropicalFishControls() => new(ControllerArtworkFileNames.NintendoGameWatchTropicalFish,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 11.59722, 72.18972, 3.84028, 6.33730),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 88.18333, 72.18972, 3.84028, 6.33730)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchTropicalFishOptions() => new(ControllerArtworkFileNames.NintendoGameWatchTropicalFish,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 86.64722, 14.42978, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 86.64722, 25.47479, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 86.64722, 37.06299, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 93.34028, 30.90676, 0.87778, 1.44852),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 93.34028, 20.04282, 0.87778, 1.44852)
    ]);
}
