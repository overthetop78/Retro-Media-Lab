using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CompleteSpecify()
    {
        var recordLength = _parameters[Hd63463Constants.SpecifySectorSize] & Hd63463Constants.SectorLengthMask;
        _initialized = true;
        _parameters.CopyTo(_specification, 0);
        _interruptMode = _specification[Hd63463Constants.ModeParameter];
        for (var unit = 0; unit < Hd63463Constants.UnitCount; unit++)
        {
            if ((_specification[Hd63463Constants.SpecifyUnits] & (1 << (unit + Hd63463Constants.UnitMaskFirstBit))) == 0) continue;
            _cylinders[unit] = ((_specification[Hd63463Constants.SpecifyCylinder] & Hd63463Constants.SpecifyCylinderMask) << Hd63463Constants.ByteBits
                | _specification[Hd63463Constants.SpecifyCylinder + 1]) + 1;
            _heads[unit] = _specification[Hd63463Constants.SpecifyHeads] + 1;
            _sectors[unit] = _specification[Hd63463Constants.SpecifySectors] + 1;
            _recordLengths[unit] = Hd63463Constants.MinimumRecordBytes << (recordLength - Hd63463Constants.SectorLength256);
            _specified[unit] = true;
        }
        _validUnits = _specification[Hd63463Constants.SpecifyUnits];
        for (var unit = 0; unit < Hd63463Constants.UnitCount; unit++)
            if (_seekDelays[unit] > 0) _validUnits &= (byte)~UnitBit(unit);
        _completedSeeks = 0;
        Array.Clear(_parameters);
        _status = Hd63463Constants.ParameterReject;
        _phase = Phase.Idle;
        UpdateInterrupt();
    }
}
