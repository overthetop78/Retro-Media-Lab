using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Infrastructure.Hardware.Input
    .Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterSegaGamepads(
        Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(
            PeripheralHardwareIds.Dreamcast,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Dreamcast,
                PeripheralGamepadIdentificationConstants.DreamcastName,
                PeripheralGamepadIdentificationConstants.SegaManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.SegaManufacturer, PeripheralGamepadIdentificationConstants.DreamcastMachine)
                ],

                Controls = CreateDreamcastControls()
            });

        definitions.Add(
            PeripheralHardwareIds.Saturn,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Saturn,
                PeripheralGamepadIdentificationConstants.SaturnName,
                PeripheralGamepadIdentificationConstants.SegaManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.SegaManufacturer, PeripheralGamepadIdentificationConstants.SaturnMachine)
                ],

                Controls = CreateSaturnControls(
                    analog: false)
            });

        definitions.Add(
            PeripheralHardwareIds.Saturn3D,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Saturn3D,
                PeripheralGamepadIdentificationConstants.Saturn3DName,
                PeripheralGamepadIdentificationConstants.SegaManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines =
                [
                    new(PeripheralGamepadIdentificationConstants.SegaManufacturer, PeripheralGamepadIdentificationConstants.SaturnMachine)
                ],

                Controls = CreateSaturnControls(
                    analog: true)
            });
    }

    private static IReadOnlyList<PeripheralControlDefinition>
        CreateDreamcastControls()
    {
        return
        [
            CreateDirectionalPad(),

            CreateButton(PeripheralControlIds.A, PeripheralGamepadControlConstants.A),
            CreateButton(PeripheralControlIds.B, PeripheralGamepadControlConstants.B),
            CreateButton(PeripheralControlIds.X, PeripheralGamepadControlConstants.X),
            CreateButton(PeripheralControlIds.Y, PeripheralGamepadControlConstants.Y),

            CreateButton(
                PeripheralControlIds.Start,
                PeripheralGamepadControlConstants.Start),

            CreateStickAxis(
                PeripheralControlIds.LeftStickX,
                PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.AnalogStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.LeftStickY,
                PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.AnalogStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateAnalogTrigger(
                PeripheralControlIds.LeftTrigger,
                PeripheralGamepadControlConstants.L),

            CreateAnalogTrigger(
                PeripheralControlIds.RightTrigger,
                PeripheralGamepadControlConstants.R)
        ];
    }

    private static IReadOnlyList<PeripheralControlDefinition>
        CreateSaturnControls(bool analog)
    {
        var controls =
            new List<PeripheralControlDefinition>
        {
            CreateDirectionalPad(),

            CreateButton(PeripheralControlIds.A, PeripheralGamepadControlConstants.A),
            CreateButton(PeripheralControlIds.B, PeripheralGamepadControlConstants.B),
            CreateButton(PeripheralControlIds.C, PeripheralGamepadControlConstants.C),

            CreateButton(PeripheralControlIds.X, PeripheralGamepadControlConstants.X),
            CreateButton(PeripheralControlIds.Y, PeripheralGamepadControlConstants.Y),
            CreateButton(PeripheralControlIds.Z, PeripheralGamepadControlConstants.Z),

            CreateButton(
                PeripheralControlIds.Start,
                PeripheralGamepadControlConstants.Start)
        };

        if (analog)
        {
            controls.AddRange(
            [
                CreateStickAxis(
                    PeripheralControlIds.LeftStickX,
                    PeripheralControlIds.LeftStick,
                    PeripheralGamepadControlConstants.AnalogStickX,
                    PeripheralControlIds.Left,
                    PeripheralControlIds.Right),

                CreateStickAxis(
                    PeripheralControlIds.LeftStickY,
                    PeripheralControlIds.LeftStick,
                    PeripheralGamepadControlConstants.AnalogStickY,
                    PeripheralControlIds.Down,
                    PeripheralControlIds.Up),

                CreateAnalogTrigger(
                    PeripheralControlIds.LeftTrigger,
                    PeripheralGamepadControlConstants.L),

                CreateAnalogTrigger(
                    PeripheralControlIds.RightTrigger,
                    PeripheralGamepadControlConstants.R)
            ]);
        }
        else
        {
            controls.AddRange(
            [
                CreateButton(
                    PeripheralControlIds.LeftTrigger,
                    PeripheralGamepadControlConstants.L),

                CreateButton(
                    PeripheralControlIds.RightTrigger,
                    PeripheralGamepadControlConstants.R)
            ]);
        }

        return controls.AsReadOnly();
    }
}
