using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterColorTvGame6Controls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoColorTvGame6Controls, PeripheralHardwareIds.NintendoColorTvGame6RightControls })
            definitions.Add(id, new(id, PeripheralNintendoColorTvGame6Constants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoColorTvGame6Constants.Machine)],
                Controls = [new(PeripheralControlIds.Steering, new(PeripheralNintendoColorTvGame6Constants.PaddleResource, false), PeripheralControlKind.Axis)
                {
                    AxisRange = PeripheralAxisRange.Bipolar,
                    Minimum = -1, Maximum = 1, Neutral = 0,
                    NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
                }]
            });
        definitions.Add(PeripheralHardwareIds.NintendoColorTvGame6Options,
            new(PeripheralHardwareIds.NintendoColorTvGame6Options, PeripheralNintendoColorTvGame6Constants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoColorTvGame6Constants.Machine)]
            });
    }
}
