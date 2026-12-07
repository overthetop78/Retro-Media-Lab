using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public void MediaChanged(int unit)
    {
        CheckedUnit(unit);
        if (unit == _unit)
        {
            _recordTrackSectors = null;
            _identifierTrackSectors = null;
        }
        if (_disk(unit) is not null) return;
        _validUnits &= (byte)~UnitBit(unit);
        _completedSeeks &= (byte)~UnitBit(unit);
        _seekDelays[unit] = 0;
        if (_polling && _specified[unit]) EndPolling(unit, C.NotReady);
        else if (_selected && _unit == unit && Busy) Finish(C.NotReady);
    }
}
