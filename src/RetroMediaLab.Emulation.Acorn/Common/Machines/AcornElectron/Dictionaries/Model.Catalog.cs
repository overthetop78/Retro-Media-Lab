using ElectronModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.AcornElectron.Constants.ElectronModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Common.Machines.AcornElectron.Dictionaries;

public static class ElectronModelCatalog
{
    public static IReadOnlyList<HardwareModelDefinition> All { get; } =
    [
        HardwareModelFunctions.Create(MachineModel.AcornElectron, nameof(MachineModel.AcornElectron),
            ElectronModelConstants.ResourcePrefix + nameof(MachineModel.AcornElectron), Emulator.AcornEmu, ElectronModelConstants.CpuClock, ElectronModelConstants.MemoryBytes,
            [HardwareCpu.Mos6502A], [HardwareRegion.Pal], [HardwareVideoCapability.VideoUla],
            [HardwareAudioCapability.Buzzer], [HardwareStorageCapability.Tape],
            [new(HardwarePortCapability.Keyboard, ElectronModelConstants.KeyboardPorts)],
            [FirmwareCategory.OperatingSystem, FirmwareCategory.Basic], [MediaCategory.Tape])
    ];
}
