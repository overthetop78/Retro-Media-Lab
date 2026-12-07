using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using Codes = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions.Hd63463ErrorCodeFunctions;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CheckEcc(int length)
    {
        if (length != 0) { Finish(C.InvalidParameter); return; }
        if (!_lastEccAvailable || !Codes.Locate(_lastEccSyndrome, _lastEccLength, out var address, out var pattern))
        { Finish(E.Uncorrectable); return; }
        Array.Clear(_parameters);
        BinaryPrimitives.WriteUInt16BigEndian(_parameters, (ushort)address);
        for (var index = 0; index < E.PatternBytes; index++)
            _parameters[E.ResultPatternOffset + index] = (byte)(pattern >> ((E.PatternBytes - 1 - index) * C.ByteBits));
        Finish();
    }
}
