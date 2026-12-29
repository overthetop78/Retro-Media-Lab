using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterBlockKuzushiControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoBlockKuzushiControls,
            new(PeripheralHardwareIds.NintendoBlockKuzushiControls, PeripheralNintendoBlockKuzushiConstants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.Paddle)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoBlockKuzushiConstants.Machine)],
                Controls = [new(PeripheralControlIds.Steering, new(PeripheralNintendoBlockKuzushiConstants.PaddleResource, false), PeripheralControlKind.Axis)
                {
                    AxisRange = PeripheralAxisRange.Bipolar, Minimum = -1, Maximum = 1, Neutral = 0,
                    NegativeDirectionId = PeripheralControlIds.Up, PositiveDirectionId = PeripheralControlIds.Down
                }, new(PeripheralControlIds.A, new(PeripheralNintendoBlockKuzushiConstants.ServeResource, false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoBlockKuzushiOptions,
            new(PeripheralHardwareIds.NintendoBlockKuzushiOptions, PeripheralNintendoBlockKuzushiConstants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoBlockKuzushiConstants.Machine)]
            });
    }
}
