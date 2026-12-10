namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;

internal enum Upd765SerialPhase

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
