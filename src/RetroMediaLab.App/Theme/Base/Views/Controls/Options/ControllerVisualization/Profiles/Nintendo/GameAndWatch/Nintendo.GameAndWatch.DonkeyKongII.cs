using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongIIControls()=>new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongII,
    [
        new(EmulationControllerVisualControl.DirectionLeft,ControllerVisualZoneShape.Ellipse,9.92366, 83.97531, 4.8855, 3.95062),
        new(EmulationControllerVisualControl.DirectionRight,ControllerVisualZoneShape.Ellipse,17.61832, 83.97531, 4.8855, 3.95062),
        new(EmulationControllerVisualControl.DirectionUp,ControllerVisualZoneShape.Ellipse,13.70992, 80.91358, 4.8855, 3.95062),
        new(EmulationControllerVisualControl.DirectionDown,ControllerVisualZoneShape.Ellipse,13.70992, 87.03704, 4.8855, 3.95062),
        new(EmulationControllerVisualControl.PrimaryAction,ControllerVisualZoneShape.Ellipse,86.01527, 84.37037, 7.32824, 5.92593)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchDonkeyKongIIOptions()=>new(ControllerArtworkFileNames.NintendoGameWatchDonkeyKongII,
    [
        new(EmulationControllerVisualControl.Start,ControllerVisualZoneShape.Ellipse,85.52672, 57.7037, 4.8855, 2.96296),
        new(EmulationControllerVisualControl.Turbo,ControllerVisualZoneShape.Ellipse,85.52672, 62.83951, 4.8855, 2.96296),
        new(EmulationControllerVisualControl.Option,ControllerVisualZoneShape.Ellipse,85.52672, 68.07407, 4.8855, 2.96296),
        new(EmulationControllerVisualControl.LeftShoulder,ControllerVisualZoneShape.Ellipse,91.14504, 61.85185, 2.44275, 1.97531),
        new(EmulationControllerVisualControl.Reset,ControllerVisualZoneShape.Ellipse,91.14504, 65.80247, 2.44275, 1.97531)
    ]);
}
