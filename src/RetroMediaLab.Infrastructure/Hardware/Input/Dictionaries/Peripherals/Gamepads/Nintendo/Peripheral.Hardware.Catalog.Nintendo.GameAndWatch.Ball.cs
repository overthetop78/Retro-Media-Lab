using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;
public static partial class PeripheralHardwareCatalog
{
    private static void RegisterGameWatchBallControls(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBallControls,
            new(PeripheralHardwareIds.NintendoGameWatchBallControls, PeripheralNintendoGameWatchBallConstants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.Gamepad)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoGameWatchBallConstants.Machine)],
                Controls = [new(PeripheralControlIds.Left, new("Emulation.Controller.Action.Left", false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Right, new("Emulation.Controller.Action.Right", false), PeripheralControlKind.Button)]
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameWatchBallOptions,
            new(PeripheralHardwareIds.NintendoGameWatchBallOptions, PeripheralNintendoGameWatchBallConstants.Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralHardwareCategory.ControlPanel)
            {
                IsIntegrated = true,
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralNintendoGameWatchBallConstants.Machine)],
                Controls = [new(PeripheralControlIds.Select, new(PeripheralNintendoGameWatchBallConstants.TimeResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.A, new(PeripheralNintendoGameWatchBallConstants.GameAResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.B, new(PeripheralNintendoGameWatchBallConstants.GameBResource, false), PeripheralControlKind.Button),
                            new(PeripheralControlIds.Mode, new(PeripheralNintendoGameWatchBallConstants.ResetResource, false), PeripheralControlKind.Button)]
            });
    }
}
