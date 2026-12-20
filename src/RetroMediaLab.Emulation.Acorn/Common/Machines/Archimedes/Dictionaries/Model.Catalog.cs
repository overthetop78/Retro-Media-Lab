using ArchimedesModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.Archimedes.Constants.ArchimedesModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Common.Machines.Archimedes.Dictionaries;

/// <summary>Assemblage configurable des premières cartes ARM2/ARM3 à IOC, MEMC et VIDC10.</summary>
public static class ArchimedesModelCatalog
{
    public static IReadOnlyList<HardwareModelDefinition> All { get; } =
    [
        Create(MachineModel.AcornArchimedes, ArchimedesModelConstants.ModelResource, hardDisk: true),
        Create(MachineModel.AcornA3000, ArchimedesModelConstants.A3000ModelResource, hardDisk: false),
        CreateIntegrated(MachineModel.AcornA3010,ArchimedesModelConstants.A3010ModelResource,1024,false),
        CreateIntegrated(MachineModel.AcornA3020,ArchimedesModelConstants.A3020ModelResource,2048,true),
        CreateIntegrated(MachineModel.AcornA4000,ArchimedesModelConstants.A4000ModelResource,2048,true)
    ];

    private static HardwareModelDefinition CreateIntegrated(MachineModel model,string resource,int memoryKib,bool ide)=>
        HardwareModelFunctions.Create(model,model.ToString(),resource,Emulator.AcornEmu,ArchimedesModelConstants.Arm250ClockHz,memoryKib*ArchimedesModelConstants.Kibibyte,
            [HardwareCpu.Arm250],[HardwareRegion.Pal],[HardwareVideoCapability.Vidc1A],[HardwareAudioCapability.VidcStereo],
            ide?[HardwareStorageCapability.Floppy,HardwareStorageCapability.HardDisk]:[HardwareStorageCapability.Floppy],
            model == MachineModel.AcornA3010
                ? [new(HardwarePortCapability.Keyboard,ArchimedesModelConstants.OnePort),new(HardwarePortCapability.Mouse,ArchimedesModelConstants.OnePort),new(HardwarePortCapability.DigitalJoystick,2)]
                : [new(HardwarePortCapability.Keyboard,ArchimedesModelConstants.OnePort),new(HardwarePortCapability.Mouse,ArchimedesModelConstants.OnePort)],
            [FirmwareCategory.OperatingSystem],ide?[MediaCategory.Floppy,MediaCategory.HardDisk]:[MediaCategory.Floppy]);

    private static HardwareModelDefinition Create(MachineModel model, string resource, bool hardDisk) =>
        HardwareModelFunctions.Create(model, model.ToString(),
            resource, Emulator.AcornEmu, ArchimedesModelConstants.Arm2ClockHz, ArchimedesModelConstants.DefaultMemoryKib * ArchimedesModelConstants.Kibibyte,
            [HardwareCpu.Arm2, HardwareCpu.Arm3], [HardwareRegion.Pal], [HardwareVideoCapability.Vidc10],
            [HardwareAudioCapability.VidcStereo], hardDisk
                ? [HardwareStorageCapability.Floppy, HardwareStorageCapability.HardDisk] : [HardwareStorageCapability.Floppy],
            [new(HardwarePortCapability.Keyboard, ArchimedesModelConstants.OnePort), new(HardwarePortCapability.Mouse, ArchimedesModelConstants.OnePort)],
            [FirmwareCategory.OperatingSystem], hardDisk ? [MediaCategory.Floppy, MediaCategory.HardDisk] : [MediaCategory.Floppy]);
}
