using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterComputerTvGameControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        foreach (var id in new[] { PeripheralHardwareIds.NintendoComputerTvGameLeft, PeripheralHardwareIds.NintendoComputerTvGameRight })
            definitions.Add(id, new(id, PeripheralNintendoComputerTvGameConstants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoComputerTvGameConstants.Machine)],
                Controls =
                [
                    new(PeripheralControlIds.Down, new(PeripheralNintendoComputerTvGameConstants.DownResource, false), PeripheralControlKind.Button),
                    new(PeripheralControlIds.Right, new(PeripheralNintendoComputerTvGameConstants.RightResource, false), PeripheralControlKind.Button),
                    new(PeripheralControlIds.A, new(PeripheralNintendoComputerTvGameConstants.PlaceResource, false), PeripheralControlKind.Button),
                    new(PeripheralControlIds.B, new(PeripheralNintendoComputerTvGameConstants.PassResource, false), PeripheralControlKind.Button)
                ]
            });
        definitions.Add(PeripheralHardwareIds.NintendoComputerTvGameOptions,
            new(PeripheralHardwareIds.NintendoComputerTvGameOptions, PeripheralNintendoComputerTvGameConstants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoComputerTvGameConstants.Machine)]
            });
    }
}
