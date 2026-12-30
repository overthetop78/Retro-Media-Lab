using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMariosCementFactoryControls() => new(ControllerArtworkFileNames.NintendoGameWatchMariosCementFactory,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 7.20833, 72.18972, 2.74306, 4.52664),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 16.53472, 72.18972, 2.74306, 4.52664),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 88.18333, 72.18972, 3.84028, 6.33730)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMariosCementFactoryOptions() => new(ControllerArtworkFileNames.NintendoGameWatchMariosCementFactory,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 86.64722, 14.42978, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 86.64722, 25.47479, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 86.64722, 37.06299, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 93.34028, 30.90676, 0.87778, 1.44852),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 93.34028, 20.04282, 0.87778, 1.44852)
    ]);
}
