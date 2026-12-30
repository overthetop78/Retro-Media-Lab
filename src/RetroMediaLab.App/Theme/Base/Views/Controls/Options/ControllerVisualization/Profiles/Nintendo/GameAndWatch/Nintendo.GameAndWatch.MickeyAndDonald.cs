using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateNintendoGameWatchMickeyAndDonaldControls()=>new(ControllerArtworkFileNames.NintendoGameWatchMickeyAndDonald,
    [
        new(EmulationControllerVisualControl.DirectionUp,ControllerVisualZoneShape.Ellipse,13.70992, 81.60494, 6.10687, 3.95062),
        new(EmulationControllerVisualControl.DirectionDown,ControllerVisualZoneShape.Ellipse,13.70992, 86.54321, 6.10687, 3.95062),
        new(EmulationControllerVisualControl.DirectionLeft,ControllerVisualZoneShape.Ellipse,81.98473, 84.07407, 6.10687, 3.95062),
        new(EmulationControllerVisualControl.DirectionRight,ControllerVisualZoneShape.Ellipse,89.92366, 84.07407, 6.10687, 3.95062)
    ]);
    private static ProfileDefinition CreateNintendoGameWatchMickeyAndDonaldOptions()=>new(ControllerArtworkFileNames.NintendoGameWatchMickeyAndDonald,
    [
        new(EmulationControllerVisualControl.Start,ControllerVisualZoneShape.Ellipse,85.52672, 57.7037, 4.8855, 2.96296),
        new(EmulationControllerVisualControl.Turbo,ControllerVisualZoneShape.Ellipse,85.52672, 62.83951, 4.8855, 2.96296),
        new(EmulationControllerVisualControl.Option,ControllerVisualZoneShape.Ellipse,85.52672, 68.07407, 4.8855, 2.96296),
        new(EmulationControllerVisualControl.LeftShoulder,ControllerVisualZoneShape.Ellipse,91.14504, 61.85185, 2.44275, 1.97531),
        new(EmulationControllerVisualControl.Reset,ControllerVisualZoneShape.Ellipse,91.14504, 65.80247, 2.44275, 1.97531)
    ]);
}
