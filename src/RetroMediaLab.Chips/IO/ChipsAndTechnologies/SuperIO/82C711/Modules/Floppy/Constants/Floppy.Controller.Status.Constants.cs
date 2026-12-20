

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const byte NotReady = 0x08;
    public const byte EquipmentCheck = 0x10;
    public const byte SeekEnd = 0x20;
    public const byte Abnormal = 0x40;
    public const byte InvalidCommand = 0x80;
    public const byte ReadyChanged = 0xc0;
    public const byte RequestForMaster = 0x80;
    public const byte DataToHost = 0x40;
    public const byte NonDmaExecution = 0x20;
    public const byte ControllerBusy = 0x10;
}
