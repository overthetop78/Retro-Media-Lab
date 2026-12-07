using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public long ReadBlocks(int unit) => _drives[CheckedUnit(unit)].Reads;

    public long WrittenBlocks(int unit) => _drives[CheckedUnit(unit)].Writes;

    public long SeekCount(int unit) => _drives[CheckedUnit(unit)].Seeks;

    public bool Active(int unit) => CheckedUnit(unit) == _unit && _phase is not (AtaPhase.Idle or AtaPhase.Reset);

    public bool Writing => Active(_unit) && _command is AtaCommand.WriteSectors or AtaCommand.WriteSectorsNoRetry or AtaCommand.WriteMultiple;
}
