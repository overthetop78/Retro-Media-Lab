using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Enums.Input;

namespace RetroMediaLab.App.Views.Controls.Options
    .ControllerVisualization;

internal static partial class ControllerArtworkCatalog
{
    private static void RegisterStandardGamepadProfiles(
        Dictionary<string, ProfileDefinition> profiles)
    {
        profiles.Add(
            PeripheralHardwareIds.Xbox360,
            CreateStandardXbox360());

        profiles.Add(
            PeripheralHardwareIds.XboxOne,
            CreateStandardXbox(
                ControllerArtworkFileNames.XboxOne));

        profiles.Add(
            PeripheralHardwareIds.XboxSeries,
            CreateStandardXboxSeries());

        profiles.Add(
            PeripheralHardwareIds.XboxRematchCore,
            CreateStandardXboxRematchCore());

        profiles.Add(
            PeripheralHardwareIds.SonyDualShock4,
            CreateStandardPlayStation(ControllerArtworkFileNames.Playstation4));

        profiles.Add(
            PeripheralHardwareIds.SonyDualSense,
            CreateStandardPlayStation(ControllerArtworkFileNames.Playstation5));
    }

    private static ProfileDefinition CreateStandardXboxSeries()
    {
        var profile = CreateStandardXbox(
            ControllerArtworkFileNames.XboxSeries);

        return profile with
        {
            Zones =
            [
                .. profile.Zones,

                CreateCenteredZone(
                    EmulationControllerVisualControl.Share,
                    50.0,
                    37.0,
                    5.4,
                    5.4)
            ]
        };
    }

    private static ProfileDefinition CreateStandardXbox360()
    {
        return new ProfileDefinition(
            ControllerArtworkFileNames.Xbox360Black,
            [
                .. CreateStandardStick(
                    24.9, 27.8, 15.6, 15.6,
                    right: false),

                .. CreateStandardStick(
                    61.0, 49.7, 15.6, 15.6,
                    right: true),

                .. CreateStandardDirectionalPad(
                    36.3, 49.8, 13.5, 13.5),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceA,
                    73.5, 38.8, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceB,
                    79.9, 28.9, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceX,
                    67.0, 28.5, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceY,
                    73.5, 17.9, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Option,
                    40.2, 28.8, 5.4, 5.4),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Start,
                    58.6, 28.7, 5.4, 5.4),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Guide,
                    49.9, 29.0, 10.4, 10.4),

                .. CreateStandardShoulders(
                    27.0, 73.0, 8.0)
            ]);
    }

    private static ProfileDefinition CreateStandardXbox(
        string fileName)
    {
        return new ProfileDefinition(
            fileName,
            [
                .. CreateStandardStick(
                    25.8, 29.8, 16, 16,
                    right: false),

                .. CreateStandardStick(
                    61.2, 50.2, 16, 16,
                    right: true),

                .. CreateStandardDirectionalPad(
                    38.2, 50.2, 12, 12),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceA,
                    73.6, 38.8, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceB,
                    79.5, 30.2, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceX,
                    67.4, 30.0, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceY,
                    73.9, 20.2, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Option,
                    43.4, 29.7, 6.4, 6.4),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Start,
                    56.5, 29.7, 6.4, 6.4),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Guide,
                    50.0, 17.3, 10, 10),

                .. CreateStandardShoulders(
                    27.5, 72.5, 15.0)
            ]);
    }

    private static ProfileDefinition
        CreateStandardXboxRematchCore()
    {
        return new ProfileDefinition(
            ControllerArtworkFileNames.XboxRematchCore,
            [
                .. CreateStandardStick(
                    25.5, 40.5, 16, 16,
                    right: false),

                .. CreateStandardStick(
                    61.5, 55.5, 16, 16,
                    right: true),

                .. CreateStandardDirectionalPad(
                    39.0, 55.5, 12, 12),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceA,
                    73.0, 45.5, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceB,
                    79.0, 36.0, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceX,
                    66.5, 36.0, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceY,
                    73.0, 27.0, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Option,
                    43.0, 33.5, 6.4, 6.4),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Start,
                    56.5, 33.5, 6.4, 6.4),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Guide,
                    50.0, 25.5, 10, 10),

                .. CreateStandardShoulders(
                    27.5, 72.5, 21.0)
            ]);
    }

    private static ProfileDefinition CreateStandardPlayStation(
        string fileName)
    {
        return new ProfileDefinition(
            fileName,
            [
                .. CreateStandardDirectionalPad(
                    21.0, 30.5, 12, 12),

                .. CreateStandardStick(
                    37.5, 51.5, 14, 14,
                    right: false),

                .. CreateStandardStick(
                    62.5, 51.5, 14, 14,
                    right: true),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceA,
                    79.0, 40.5, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceB,
                    85.5, 31.0, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceX,
                    72.5, 31.0, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.FaceY,
                    79.0, 21.5, 9, 9),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Option,
                    29.5, 13.5, 5, 5),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Start,
                    70.5, 13.5, 5, 5),

                CreateCenteredZone(
                    EmulationControllerVisualControl.Guide,
                    50.0, 52.5, 6, 6),

                .. CreateStandardShoulders(
                    22.0, 78.0, 14.5)
            ]);
    }

    private static ControllerVisualZone CreateCenteredZone(
        EmulationControllerVisualControl control,
        double centerX,
        double centerY,
        double width,
        double height,
        ControllerVisualZoneShape shape =
            ControllerVisualZoneShape.Ellipse)
    {
        return new ControllerVisualZone(
            control,
            shape,
            centerX - width / 2d,
            centerY - height / 2d,
            width,
            height);
    }

    private static ControllerVisualZone[]
        CreateStandardDirectionalPad(
            double centerX,
            double centerY,
            double width,
            double height)
    {
        return
        [
            CreateCenteredZone(
                EmulationControllerVisualControl.DirectionUp,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.DirectionalPad),

            CreateCenteredZone(
                EmulationControllerVisualControl.DirectionDown,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.DirectionalPad),

            CreateCenteredZone(
                EmulationControllerVisualControl.DirectionLeft,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.DirectionalPad),

            CreateCenteredZone(
                EmulationControllerVisualControl.DirectionRight,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.DirectionalPad)
        ];
    }

    private static ControllerVisualZone[] CreateStandardStick(
        double centerX,
        double centerY,
        double width,
        double height,
        bool right)
    {
        return
        [
            CreateCenteredZone(
                right
                    ? EmulationControllerVisualControl.RightStickUp
                    : EmulationControllerVisualControl.StickUp,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.JoystickDirection),

            CreateCenteredZone(
                right
                    ? EmulationControllerVisualControl.RightStickDown
                    : EmulationControllerVisualControl.StickDown,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.JoystickDirection),

            CreateCenteredZone(
                right
                    ? EmulationControllerVisualControl.RightStickLeft
                    : EmulationControllerVisualControl.StickLeft,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.JoystickDirection),

            CreateCenteredZone(
                right
                    ? EmulationControllerVisualControl.RightStickRight
                    : EmulationControllerVisualControl.StickRight,
                centerX, centerY, width, height,
                ControllerVisualZoneShape.JoystickDirection),

            CreateCenteredZone(
                right
                    ? EmulationControllerVisualControl.RightStick
                    : EmulationControllerVisualControl.LeftStick,
                centerX, centerY,
                width / 3d,
                height / 3d)
        ];
    }

    private static ControllerVisualZone[]
        CreateStandardShoulders(
            double leftX,
            double rightX,
            double shoulderY)
    {
        return
        [
            CreateCenteredZone(
                EmulationControllerVisualControl.LeftShoulder,
                leftX, shoulderY, 10, 10),

            CreateCenteredZone(
                EmulationControllerVisualControl.RightShoulder,
                rightX, shoulderY, 10, 10),

            new(
                EmulationControllerVisualControl.LeftTrigger,
                ControllerVisualZoneShape.RoundedRectangle,
                leftX - 8d, 7.5d, 16d, 3d),

            new(
                EmulationControllerVisualControl.RightTrigger,
                ControllerVisualZoneShape.RoundedRectangle,
                rightX - 8d, 7.5d, 16d, 3d)
        ];
    }
}
