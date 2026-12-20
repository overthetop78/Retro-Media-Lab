using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public ushort ReadParameter()
    {
        if (_phase == Phase.OpenReadBuffer) return ReadBufferWord();
        if (_phase == Phase.OpenWriteBuffer) return ushort.MaxValue;
        if (_parameterRead > Hd63463Constants.ParameterBytes - Hd63463Constants.ParameterWordBytes) return ushort.MaxValue;
        var value = BinaryPrimitives.ReadUInt16BigEndian(_parameters.AsSpan(_parameterRead));
        _parameterRead += Hd63463Constants.ParameterWordBytes;
        return value;
    }
}
