using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly byte[] _parameters = new byte[C.ParameterBytes];

    private int _parameterRead;

    private int _parameterWrite;

    private int ParameterWord(int offset) => BinaryPrimitives.ReadUInt16BigEndian(_parameters.AsSpan(offset));
}
