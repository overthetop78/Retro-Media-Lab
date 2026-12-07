using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CompleteSpecify()
    {
        var recordLength = _parameters[C.SpecifySectorSize] & C.SectorLengthMask;
        _initialized = true;
        _parameters.CopyTo(_specification, 0);
        _interruptMode = _specification[C.ModeParameter];
        for (var unit = 0; unit < C.UnitCount; unit++)
        {
            if ((_specification[C.SpecifyUnits] & (1 << (unit + C.UnitMaskFirstBit))) == 0) continue;
            _cylinders[unit] = ((_specification[C.SpecifyCylinder] & C.SpecifyCylinderMask) << C.ByteBits
                | _specification[C.SpecifyCylinder + 1]) + 1;
            _heads[unit] = _specification[C.SpecifyHeads] + 1;
            _sectors[unit] = _specification[C.SpecifySectors] + 1;
            _recordLengths[unit] = C.SectorBytes << (recordLength - C.SectorLength256);
            _specified[unit] = true;
        }
        _validUnits = _specification[C.SpecifyUnits];
        for (var unit = 0; unit < C.UnitCount; unit++)
            if (_seekDelays[unit] > 0) _validUnits &= (byte)~UnitBit(unit);
        _completedSeeks = 0;
        Array.Clear(_parameters);
        _status = C.ParameterReject;
        _phase = Phase.Idle;
        UpdateInterrupt();
    }
}
