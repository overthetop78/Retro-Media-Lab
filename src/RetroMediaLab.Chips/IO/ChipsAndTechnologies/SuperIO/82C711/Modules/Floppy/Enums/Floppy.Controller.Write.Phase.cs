namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;

internal enum FloppyControllerWritePhase

{

    Idle,

    Sync,

    A1,

    Mark,

    Data,

    CrcHigh,

    CrcLow,

    Tail,

    FormatLead,

    FormatIndexSync,

    FormatIndexC2,

    FormatIndexMark,

    FormatGap1,

    FormatIdSync,

    FormatIdA1,

    FormatIdMark,

    FormatId,

    FormatIdCrcHigh,

    FormatIdCrcLow,

    FormatGap2,

    FormatDataSync,

    FormatDataA1,

    FormatDataMark,

    FormatFill,

    FormatDataCrcHigh,

    FormatDataCrcLow,

    FormatGap3,

    FormatTail

}
