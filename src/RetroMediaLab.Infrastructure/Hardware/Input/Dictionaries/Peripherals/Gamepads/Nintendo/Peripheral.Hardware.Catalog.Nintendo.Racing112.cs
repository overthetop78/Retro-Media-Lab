using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterRacing112Controls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoRacing112Wheel, PeripheralHardwareIds.NintendoRacing112Paddle })
        {
            var wheel = id == PeripheralHardwareIds.NintendoRacing112Wheel;
            List<PeripheralControlDefinition> controls =
            [new(PeripheralControlIds.Steering, new(PeripheralNintendoRacing112Constants.SteeringResource, false), PeripheralControlKind.Axis)
            {
                AxisRange = PeripheralAxisRange.Bipolar, Minimum = -1, Maximum = 1, Neutral = 0,
                NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
            }];
            if (wheel) controls.Add(new(PeripheralControlIds.GearShift, new(PeripheralNintendoRacing112Constants.GearResource, false), PeripheralControlKind.Switch));
            definitions.Add(id, new(id, PeripheralNintendoRacing112Constants.Name, PeripheralGamepadIdentificationConstants.NintendoManufacturer,
                wheel ? PeripheralHardwareCategory.RacingWheel : PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = wheel,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoRacing112Constants.Machine)],
                Controls = controls
            });
        }
        definitions.Add(PeripheralHardwareIds.NintendoRacing112Options,
            new(PeripheralHardwareIds.NintendoRacing112Options, PeripheralNintendoRacing112Constants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoRacing112Constants.Machine)]
            });
    }
}
