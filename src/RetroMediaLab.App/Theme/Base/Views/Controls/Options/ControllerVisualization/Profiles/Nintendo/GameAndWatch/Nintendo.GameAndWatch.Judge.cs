using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchJudgeControls() => new(ControllerArtworkFileNames.NintendoGameWatchJudge,
    [
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 82, 59, 9, 13),
        new(EmulationControllerVisualControl.SecondaryAction, ControllerVisualZoneShape.Ellipse, 82, 77, 9, 13)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchJudgeSecondControls() => new(ControllerArtworkFileNames.NintendoGameWatchJudge,
    [
        new(EmulationControllerVisualControl.PrimaryAction, ControllerVisualZoneShape.Ellipse, 8, 59, 9, 13),
        new(EmulationControllerVisualControl.SecondaryAction, ControllerVisualZoneShape.Ellipse, 8, 77, 9, 13)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchJudgeOptions() => new(ControllerArtworkFileNames.NintendoGameWatchJudge,
    [
        new(EmulationControllerVisualControl.Reset, ControllerVisualZoneShape.Ellipse, 32.5, 80.8, 3, 4),
        new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 47.5, 79.8, 8, 8),
        new(EmulationControllerVisualControl.Turbo, ControllerVisualZoneShape.RoundedRectangle, 57.5, 79.8, 8, 8),
        new(EmulationControllerVisualControl.Option, ControllerVisualZoneShape.RoundedRectangle, 67.6, 79.8, 7.7, 8)
    ]);
}
