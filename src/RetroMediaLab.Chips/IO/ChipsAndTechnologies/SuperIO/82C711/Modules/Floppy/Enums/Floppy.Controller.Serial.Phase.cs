namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;

internal enum FloppyControllerSerialPhase

{

    Idle,

    AwaitIndex,

    SearchId,

    Id,

    SearchData,

    Data,

    Crc,

    Write,

    Format

}
