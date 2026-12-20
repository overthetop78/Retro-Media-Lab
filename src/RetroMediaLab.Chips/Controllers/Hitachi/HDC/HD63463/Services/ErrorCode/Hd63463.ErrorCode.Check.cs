using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using Codes = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions.Hd63463ErrorCodeFunctions;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CheckEcc(int length)
    {
        if (length != 0) { Finish(Hd63463Constants.InvalidParameter); return; }
        if (!_lastEccAvailable || !Codes.Locate(_lastEccSyndrome, _lastEccLength, out var address, out var pattern))
        { Finish(Hd63463ErrorCodeConstants.Uncorrectable); return; }
        Array.Clear(_parameters);
        BinaryPrimitives.WriteUInt16BigEndian(_parameters, (ushort)address);
        for (var index = 0; index < Hd63463ErrorCodeConstants.PatternBytes; index++)
            _parameters[Hd63463ErrorCodeConstants.ResultPatternOffset + index] = (byte)(pattern >> ((Hd63463ErrorCodeConstants.PatternBytes - 1 - index) * Hd63463Constants.ByteBits));
        Finish();
    }
}
