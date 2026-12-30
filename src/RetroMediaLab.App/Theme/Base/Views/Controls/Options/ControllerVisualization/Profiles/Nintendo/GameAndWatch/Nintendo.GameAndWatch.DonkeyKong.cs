using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongControls() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKong,
    [
        new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.Ellipse, 12.83657, 65.97825, 4.92537, 5.53812),
        new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.Ellipse, 19.54739, 65.97825, 4.92537, 5.53812),
        new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.Ellipse, 16.56754, 63.2978, 4.92537, 5.53812),
        new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.Ellipse, 15.81642, 69.10175, 4.92537, 5.53812),
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 79.53843, 73.80915, 11.08209, 7.75336)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongOptions() => new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKong,
    [
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 82.35821, 55.07924, 4.6791, 2.32601),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.Ellipse, 82.35821, 58.65686, 4.6791, 2.32601),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.Ellipse, 82.35821, 61.78036, 4.6791, 2.32601),
        new(EmulationControllerVisualControl.LeftShoulder, ControllerVisualZoneShape.Ellipse, 88.63806, 57.81507, 2.58582, 2.21525),
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 88.63806, 61.39269, 2.58582, 2.21525)
    ]);
}
