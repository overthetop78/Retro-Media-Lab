using System.Globalization;
using System.Numerics;

using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.Infrastructure.Hardware.Input
    .Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    static partial void RegisterPhysicalMappings(
        Dictionary<
            (string PeripheralId,
             string BackendId,
             string? InterfaceId),
            PeripheralPhysicalMapping> mappings)
    {
        RegisterStandardGamepadMapping(
            mappings,
            PeripheralHardwareIds.Xbox360);

        RegisterStandardGamepadMapping(
            mappings,
            PeripheralHardwareIds.XboxOne);

        RegisterStandardGamepadMapping(
            mappings,
            PeripheralHardwareIds.XboxSeries);

        RegisterStandardGamepadMapping(
            mappings,
            PeripheralHardwareIds.XboxRematchCore);

        RegisterStandardGamepadMapping(
            mappings,
            PeripheralHardwareIds.SonyDualShock4);

        RegisterStandardGamepadMapping(
            mappings,
            PeripheralHardwareIds.SonyDualSense);
    }

    private static void RegisterStandardGamepadMapping(
        Dictionary<
            (string PeripheralId,
             string BackendId,
             string? InterfaceId),
            PeripheralPhysicalMapping> mappings,

        string peripheralId)
    {
        var mapping = new PeripheralPhysicalMapping(
            peripheralId,
            PeripheralPhysicalBackendIds.GameInput)
        {
            Controls =
            [
                new PeripheralPhysicalControlMapping(
                    PeripheralControlIds.Home,
                    PeripheralPhysicalSourceIds.GamepadGuide)
                {
                    Minimum = 0f
                },

                CreateGamepadButton(
                    PeripheralControlIds.A,
                    GameInputGamepadButtons.A),

                CreateGamepadButton(
                    PeripheralControlIds.B,
                    GameInputGamepadButtons.B),

                CreateGamepadButton(
                    PeripheralControlIds.X,
                    GameInputGamepadButtons.X),

                CreateGamepadButton(
                    PeripheralControlIds.Y,
                    GameInputGamepadButtons.Y),

                CreateGamepadButton(
                    PeripheralControlIds.Menu,
                    GameInputGamepadButtons.Menu),

                CreateGamepadButton(
                    PeripheralControlIds.Select,
                    GameInputGamepadButtons.View),

                CreateGamepadButton(
                    PeripheralControlIds.LeftShoulder,
                    GameInputGamepadButtons.LeftShoulder),

                CreateGamepadButton(
                    PeripheralControlIds.RightShoulder,
                    GameInputGamepadButtons.RightShoulder),

                CreateGamepadButton(
                    PeripheralControlIds.LeftStickClick,
                    GameInputGamepadButtons.LeftThumbstick),

                CreateGamepadButton(
                    PeripheralControlIds.RightStickClick,
                    GameInputGamepadButtons.RightThumbstick),

                CreateGamepadDirection(
                    PeripheralControlIds.Up,
                    GameInputGamepadButtons.DPadUp),

                CreateGamepadDirection(
                    PeripheralControlIds.Down,
                    GameInputGamepadButtons.DPadDown),

                CreateGamepadDirection(
                    PeripheralControlIds.Left,
                    GameInputGamepadButtons.DPadLeft),

                CreateGamepadDirection(
                    PeripheralControlIds.Right,
                    GameInputGamepadButtons.DPadRight),

                new(
                    PeripheralControlIds.LeftStickX,
                    PeripheralPhysicalSourceIds.GamepadLeftX),

                new(
                    PeripheralControlIds.LeftStickY,
                    PeripheralPhysicalSourceIds.GamepadLeftY),

                new(
                    PeripheralControlIds.RightStickX,
                    PeripheralPhysicalSourceIds.GamepadRightX),

                new(
                    PeripheralControlIds.RightStickY,
                    PeripheralPhysicalSourceIds.GamepadRightY),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.LeftStickX,
                    PeripheralControlIds.Left,
                    PeripheralPhysicalSourceIds.GamepadLeftX,
                    negative: true),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.LeftStickX,
                    PeripheralControlIds.Right,
                    PeripheralPhysicalSourceIds.GamepadLeftX,
                    negative: false),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.LeftStickY,
                    PeripheralControlIds.Up,
                    PeripheralPhysicalSourceIds.GamepadLeftY,
                    negative: false),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.LeftStickY,
                    PeripheralControlIds.Down,
                    PeripheralPhysicalSourceIds.GamepadLeftY,
                    negative: true),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.RightStickX,
                    PeripheralControlIds.Left,
                    PeripheralPhysicalSourceIds.GamepadRightX,
                    negative: true),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.RightStickX,
                    PeripheralControlIds.Right,
                    PeripheralPhysicalSourceIds.GamepadRightX,
                    negative: false),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.RightStickY,
                    PeripheralControlIds.Up,
                    PeripheralPhysicalSourceIds.GamepadRightY,
                    negative: false),

                CreateGamepadAxisDirection(
                    PeripheralControlIds.RightStickY,
                    PeripheralControlIds.Down,
                    PeripheralPhysicalSourceIds.GamepadRightY,
                    negative: true),

                new(
                    PeripheralControlIds.LeftTrigger,
                    PeripheralPhysicalSourceIds.GamepadLeftTrigger)
                {
                    Minimum = 0f
                },

                new(
                    PeripheralControlIds.RightTrigger,
                    PeripheralPhysicalSourceIds.GamepadRightTrigger)
                {
                    Minimum = 0f
                }
            ]
        };

        if (peripheralId == PeripheralHardwareIds.XboxSeries)
        {
            mapping = mapping with
            {
                Controls =
                [
                    .. mapping.Controls,

                    new PeripheralPhysicalControlMapping(
                        PeripheralControlIds.Share,
                        PeripheralPhysicalSourceIds.GamepadShare)
                    {
                        Minimum = 0f
                    }
                ]
            };
        }

        mappings.Add(
            (
                peripheralId,
                PeripheralPhysicalBackendIds.GameInput,
                null
            ),
            mapping);
    }

    private static PeripheralPhysicalControlMapping
        CreateGamepadAxisDirection(
            string controlId,
            string positionId,
            string sourceId,
            bool negative)
    {
        return new PeripheralPhysicalControlMapping(
            controlId,
            sourceId)
        {
            PositionId = positionId,

            Scale = negative ? -1f : 1f,

            Minimum = 0f,

            Maximum = 1f
        };
    }

    private static PeripheralPhysicalControlMapping
        CreateGamepadButton(
            string controlId,
            GameInputGamepadButtons button)
    {
        return new PeripheralPhysicalControlMapping(
            controlId,
            GetGamepadButtonSource(button))
        {
            Minimum = 0f
        };
    }

    private static PeripheralPhysicalControlMapping
        CreateGamepadDirection(
            string positionId,
            GameInputGamepadButtons button)
    {
        return new PeripheralPhysicalControlMapping(
            PeripheralControlIds.DirectionalPad,
            GetGamepadButtonSource(button))
        {
            PositionId = positionId,
            Minimum = 0f
        };
    }

    private static string GetGamepadButtonSource(
        GameInputGamepadButtons button)
    {
        int bit = BitOperations.TrailingZeroCount(
            (uint)button);

        return PeripheralPhysicalSourceIds
            .GamepadButtonPrefix

            + bit.ToString(
                CultureInfo.InvariantCulture);
    }
}
