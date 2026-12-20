using AtomModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.AcornAtom.Constants.AtomModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Common.Machines.AcornAtom.Dictionaries;

public static class AtomModelCatalog
{
    public static IReadOnlyList<HardwareModelDefinition> All { get; } =
    [
        HardwareModelFunctions.Create(MachineModel.AcornAtom, nameof(MachineModel.AcornAtom),
            AtomModelConstants.ResourcePrefix + nameof(MachineModel.AcornAtom), Emulator.AcornEmu, AtomModelConstants.CpuClock, AtomModelConstants.DefaultMemoryBytes,
            [HardwareCpu.Mos6502], [HardwareRegion.Ntsc], [HardwareVideoCapability.Mc6847],
            [HardwareAudioCapability.Buzzer], [HardwareStorageCapability.Tape, HardwareStorageCapability.Floppy],
            [new(HardwarePortCapability.Keyboard, AtomModelConstants.KeyboardPorts)],
            [FirmwareCategory.OperatingSystem, FirmwareCategory.Basic, FirmwareCategory.Application,
                FirmwareCategory.CharacterGenerator, FirmwareCategory.DiscFilingSystem],
            [MediaCategory.Tape, MediaCategory.Floppy])
    ];
}
