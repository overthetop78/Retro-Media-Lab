using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static ProfileDefinition CreateDreamcastKeyboard() => new(ControllerArtworkFileNames.DreamcastKeyboard, []);

    private static ProfileDefinition CreateDreamcastMouse() => new(ControllerArtworkFileNames.DreamcastMouse,
        [
            new(EmulationControllerVisualControl.MouseLeftButton, ControllerVisualZoneShape.Ellipse, 50d, 8d, 15d, 7d),
            new(EmulationControllerVisualControl.MouseRightButton, ControllerVisualZoneShape.Ellipse, 81d, 20d, 16d, 10d)
        ]);

    private static ProfileDefinition CreateDreamcastArcadeStick() => new(ControllerArtworkFileNames.DreamcastArcadeStick,
        [
            new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.DirectionalPad, 34d, 10d, 10d, 17d),
            new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.DirectionalPad, 34d, 10d, 10d, 17d),
            new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.DirectionalPad, 34d, 10d, 10d, 17d),
            new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.DirectionalPad, 34d, 10d, 10d, 17d),
            new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 58d, 40d, 9d, 9d),
            new(EmulationControllerVisualControl.FaceB, ControllerVisualZoneShape.Ellipse, 68d, 39d, 9d, 9d),
            new(EmulationControllerVisualControl.FaceC, ControllerVisualZoneShape.Ellipse, 78d, 43d, 9d, 9d),
            new(EmulationControllerVisualControl.FaceX, ControllerVisualZoneShape.Ellipse, 63d, 32d, 9d, 9d),
            new(EmulationControllerVisualControl.FaceY, ControllerVisualZoneShape.Ellipse, 73d, 31d, 9d, 9d),
            new(EmulationControllerVisualControl.FaceZ, ControllerVisualZoneShape.Ellipse, 82d, 34d, 9d, 9d),
            new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 74d, 23d, 4d, 4d)
        ]);

    private static ProfileDefinition CreateDreamcastTwinStick() => new(ControllerArtworkFileNames.DreamcastTwinStick,
        [
            new(EmulationControllerVisualControl.LeftStick, ControllerVisualZoneShape.RoundedRectangle, 16d, 32d, 12d, 47d),
            new(EmulationControllerVisualControl.RightStick, ControllerVisualZoneShape.RoundedRectangle, 83d, 32d, 12d, 47d),
            new(EmulationControllerVisualControl.LeftTrigger, ControllerVisualZoneShape.Ellipse, 15d, 16d, 7d, 7d),
            new(EmulationControllerVisualControl.RightTrigger, ControllerVisualZoneShape.Ellipse, 84d, 17d, 7d, 7d),
            new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.Ellipse, 49d, 66d, 11d, 12d)
        ]);

    private static ProfileDefinition CreateDreamcast() => new(ControllerArtworkFileNames.Dreamcast,
            [
            new(EmulationControllerVisualControl.StickUp, ControllerVisualZoneShape.JoystickDirection, 18.5d, 21d, 13d, 13d),
            new(EmulationControllerVisualControl.StickDown, ControllerVisualZoneShape.JoystickDirection, 18.5d, 21d, 13d, 13d),
            new(EmulationControllerVisualControl.StickLeft, ControllerVisualZoneShape.JoystickDirection, 18.5d, 21d, 13d, 13d),
            new(EmulationControllerVisualControl.StickRight, ControllerVisualZoneShape.JoystickDirection, 18.5d, 21d, 13d, 13d),

                new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.DirectionalPad, 18d, 40d, 13d, 16d),
                new(EmulationControllerVisualControl.DirectionDown, ControllerVisualZoneShape.DirectionalPad, 18d, 40d, 13d, 16d),
                new(EmulationControllerVisualControl.DirectionLeft, ControllerVisualZoneShape.DirectionalPad, 18d, 40d, 13d, 16d),
                new(EmulationControllerVisualControl.DirectionRight, ControllerVisualZoneShape.DirectionalPad, 18d, 40d, 13d, 16d),
                new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 73d, 39d, 8d, 9d),
                new(EmulationControllerVisualControl.FaceB, ControllerVisualZoneShape.Ellipse, 80d, 32d, 8d, 9d),
                new(EmulationControllerVisualControl.FaceX, ControllerVisualZoneShape.Ellipse, 67d, 32d, 8d, 9d),
                new(EmulationControllerVisualControl.FaceY, ControllerVisualZoneShape.Ellipse, 73d, 25d, 8d, 9d),
                new(EmulationControllerVisualControl.Start, ControllerVisualZoneShape.RoundedRectangle, 47d, 61d, 6d, 7d),
                new(EmulationControllerVisualControl.LeftTrigger, ControllerVisualZoneShape.RoundedRectangle, 18d, 8d, 11d, 10d),
                new(EmulationControllerVisualControl.RightTrigger, ControllerVisualZoneShape.RoundedRectangle, 72d, 8d, 13d, 10d)
            ]);
}
