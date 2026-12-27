using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly long[] _seeks = new long[Hd63463Constants.UnitCount];

    private readonly long[] _reads = new long[Hd63463Constants.UnitCount];

    private readonly long[] _writes = new long[Hd63463Constants.UnitCount];

    private int _activity;

    public bool Active(int unit) => _seekDelays[CheckedUnit(unit)] > 0 || (_selected && unit == _unit && (_activity > 0 || Busy));

    public long SeekCount(int unit) => _seeks[CheckedUnit(unit)];

    public long ReadBlocks(int unit) => _reads[CheckedUnit(unit)];

    public long WrittenBlocks(int unit) => _writes[CheckedUnit(unit)];

    private void RecordAccessCompleted()
    {
        if (_phase is Phase.Reading or Phase.Checking or Phase.Comparing) _reads[_unit]++;
        else if (_phase is Phase.Writing or Phase.Formatting) _writes[_unit]++;
        _driveSignals?.Invoke(_unit)?.Seek(_tracks[_unit], _parameters[Hd63463Constants.PhysicalHeadParameter], PhysicalRecord);
    }
}
