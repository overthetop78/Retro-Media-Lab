using C = RetroMediaLab.Emulation.Acorn.Common.Machines.Archimedes.Constants.ArchimedesModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Common.Machines.Archimedes.Dictionaries;

/// <summary>Assemblage configurable des premières cartes ARM2/ARM3 à IOC, MEMC et VIDC10.</summary>
public static class ArchimedesModelCatalog
{
    public static IReadOnlyList<HardwareModelDefinition> All { get; } =
    [
        Create(MachineModel.AcornArchimedes, C.ModelResource, hardDisk: true),
        Create(MachineModel.AcornA3000, C.A3000ModelResource, hardDisk: false),
        CreateIntegrated(MachineModel.AcornA3010,C.A3010ModelResource,1024,false),
        CreateIntegrated(MachineModel.AcornA3020,C.A3020ModelResource,2048,true),
        CreateIntegrated(MachineModel.AcornA4000,C.A4000ModelResource,2048,true)
    ];

    private static HardwareModelDefinition CreateIntegrated(MachineModel model,string resource,int memoryKib,bool ide)=>
        HardwareModelFunctions.Create(model,model.ToString(),resource,Emulator.AcornEmu,C.Arm250ClockHz,memoryKib*C.Kibibyte,
            [HardwareCpu.Arm250],[HardwareRegion.Pal],[HardwareVideoCapability.Vidc1A],[HardwareAudioCapability.VidcStereo],
            ide?[HardwareStorageCapability.Floppy,HardwareStorageCapability.HardDisk]:[HardwareStorageCapability.Floppy],
            model == MachineModel.AcornA3010
                ? [new(HardwarePortCapability.Keyboard,C.OnePort),new(HardwarePortCapability.Mouse,C.OnePort),new(HardwarePortCapability.DigitalJoystick,2)]
                : [new(HardwarePortCapability.Keyboard,C.OnePort),new(HardwarePortCapability.Mouse,C.OnePort)],
            [FirmwareCategory.OperatingSystem],ide?[MediaCategory.Floppy,MediaCategory.HardDisk]:[MediaCategory.Floppy]);

    private static HardwareModelDefinition Create(MachineModel model, string resource, bool hardDisk) =>
        HardwareModelFunctions.Create(model, model.ToString(),
            resource, Emulator.AcornEmu, C.Arm2ClockHz, C.DefaultMemoryKib * C.Kibibyte,
            [HardwareCpu.Arm2, HardwareCpu.Arm3], [HardwareRegion.Pal], [HardwareVideoCapability.Vidc10],
            [HardwareAudioCapability.VidcStereo], hardDisk
                ? [HardwareStorageCapability.Floppy, HardwareStorageCapability.HardDisk] : [HardwareStorageCapability.Floppy],
            [new(HardwarePortCapability.Keyboard, C.OnePort), new(HardwarePortCapability.Mouse, C.OnePort)],
            [FirmwareCategory.OperatingSystem], hardDisk ? [MediaCategory.Floppy, MediaCategory.HardDisk] : [MediaCategory.Floppy]);
}
