using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchManholeNewWideScreenControls() => new(ControllerArtworkFileNames.NintendoGameWatchManholeNewWideScreen,
    [
        new(EmulationControllerVisualControl.Key1, ControllerVisualZoneShape.Ellipse, 11.70694, 66.75775, 3.18194, 5.25090),
        new(EmulationControllerVisualControl.Key2, ControllerVisualZoneShape.Ellipse, 87.63472, 66.75775, 3.18194, 5.25090),
        new(EmulationControllerVisualControl.Key3, ControllerVisualZoneShape.Ellipse, 11.70694, 83.05365, 3.18194, 5.25090),
        new(EmulationControllerVisualControl.Key4, ControllerVisualZoneShape.Ellipse, 87.63472, 83.05365, 3.18194, 5.25090)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchManholeNewWideScreenOptions() => new(ControllerArtworkFileNames.NintendoGameWatchManholeNewWideScreen,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 86.64722, 14.42978, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 86.64722, 25.47479, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 86.64722, 37.06299, 2.85278, 3.07812),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 93.34028, 30.90676, 0.87778, 1.44852),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 93.34028, 20.04282, 0.87778, 1.44852)
    ]);
}
