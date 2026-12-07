using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly byte[] _specification = new byte[C.ParameterBytes];

    private void Specify(int length)
    {
        var recordLength = _parameters[C.SpecifySectorSize] & C.SectorLengthMask;
        if (length != C.SpecifyParameterLength
            || (_parameters[C.SpecifyCylinder] >> C.SearchTimeoutShift) == 0
            || recordLength is < C.SectorLength256 or > C.MaximumSectorLength
            || (recordLength != C.SectorLength256
                && (_parameters[C.OperationModeParameter] & C.AutomaticCorrection) != 0)
            || _parameters[C.SpecifyHeads] >= C.MaximumHeads
            || _parameters[C.SpecifySectors] >= C.MaximumSectors)
        {
            Finish(C.InvalidParameter);
            return;
        }
        BeginControl(Phase.Specifying, C.SpecifyCycles);
    }
}
