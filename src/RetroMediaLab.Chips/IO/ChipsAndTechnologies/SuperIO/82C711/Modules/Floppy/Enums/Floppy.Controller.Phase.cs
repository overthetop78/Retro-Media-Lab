namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;

internal enum FloppyControllerPhase

{

    Idle,

    Command,

    HeadLoad,

    SearchId,

    Reading,

    Writing,

    DataEnd,

    Result,

    FormatLead,

    FormatGap,

    FormatTail,

    DrivePrepare,

    SenseDrive

}
