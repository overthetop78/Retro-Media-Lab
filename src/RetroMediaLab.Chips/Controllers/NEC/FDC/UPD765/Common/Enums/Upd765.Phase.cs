namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;

public enum Upd765Phase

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
