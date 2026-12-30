using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchBlackJackControls() => new(ControllerArtworkFileNames.NintendoGameWatchBlackJack,
    [
        new(EmulationControllerVisualControl.Key1, ControllerVisualZoneShape.Ellipse, 13.8643, 81.59192, 6.12682, 4.93975),
        new(EmulationControllerVisualControl.Key2, ControllerVisualZoneShape.Ellipse, 13.8643, 89.18116, 6.12682, 4.93975),
        new(EmulationControllerVisualControl.Key3, ControllerVisualZoneShape.Ellipse, 85.82654, 89.18116, 6.12682, 4.93975),
        new(EmulationControllerVisualControl.Key4, ControllerVisualZoneShape.Ellipse, 85.82654, 81.59192, 6.12682, 4.93975)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchBlackJackOptions() => new(ControllerArtworkFileNames.NintendoGameWatchBlackJack,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 85.26956, 57.6117, 4.84575, 2.73931),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 85.26956, 62.82088, 4.84575, 2.73931),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 85.26956, 68.03007, 4.84575, 2.73931),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 91.45207, 60.35101, 1.61525, 1.3023),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 91.45207, 65.51529, 1.61525, 1.3023)
    ]);
}
