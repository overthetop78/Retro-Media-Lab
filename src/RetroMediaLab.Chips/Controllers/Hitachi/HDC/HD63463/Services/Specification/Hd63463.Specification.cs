using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly byte[] _specification = new byte[Hd63463Constants.ParameterBytes];

    private void Specify(int length)
    {
        var recordLength = _parameters[Hd63463Constants.SpecifySectorSize] & Hd63463Constants.SectorLengthMask;
        if (length != Hd63463Constants.SpecifyParameterLength
            || (_parameters[Hd63463Constants.SpecifyCylinder] >> Hd63463Constants.SearchTimeoutShift) == 0
            || recordLength is < Hd63463Constants.SectorLength256 or > Hd63463Constants.MaximumSectorLength
            || (recordLength != Hd63463Constants.SectorLength256
                && (_parameters[Hd63463Constants.OperationModeParameter] & Hd63463Constants.AutomaticCorrection) != 0)
            || _parameters[Hd63463Constants.SpecifyHeads] >= Hd63463Constants.MaximumHeads
            || _parameters[Hd63463Constants.SpecifySectors] >= Hd63463Constants.MaximumSectors)
        {
            Finish(Hd63463Constants.InvalidParameter);
            return;
        }
        BeginControl(Phase.Specifying, Hd63463Constants.SpecifyCycles);
    }
}
