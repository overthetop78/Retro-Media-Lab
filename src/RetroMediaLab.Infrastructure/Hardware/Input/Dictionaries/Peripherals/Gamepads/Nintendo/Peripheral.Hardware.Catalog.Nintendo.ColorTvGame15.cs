using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterColorTvGame15Controls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoColorTvGame15Controls, PeripheralHardwareIds.NintendoColorTvGame15RightControls })
            definitions.Add(id, new(id, PeripheralNintendoColorTvGame15Constants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = false,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoColorTvGame15Constants.Machine)],
                Controls = [new(PeripheralControlIds.Steering, new(PeripheralNintendoColorTvGame15Constants.PaddleResource, false), PeripheralControlKind.Axis)
                {
                    AxisRange = PeripheralAxisRange.Bipolar,
                    Minimum = -1, Maximum = 1, Neutral = 0,
                    NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
                }]
            });
        definitions.Add(PeripheralHardwareIds.NintendoColorTvGame15Options,
            new(PeripheralHardwareIds.NintendoColorTvGame15Options, PeripheralNintendoColorTvGame15Constants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoColorTvGame15Constants.Machine)]
            });
    }
}
