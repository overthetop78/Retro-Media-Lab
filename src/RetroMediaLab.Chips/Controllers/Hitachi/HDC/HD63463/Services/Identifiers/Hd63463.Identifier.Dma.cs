using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private ushort ReadIdentifierWord()
    {
        var buffer = _identifierDmaBytes / Hd63463Constants.SectorBytes;
        var offset = _identifierDmaBytes % Hd63463Constants.SectorBytes;
        var value = BinaryPrimitives.ReadUInt16LittleEndian(_buffers[buffer].AsSpan(offset));
        _identifierDmaBytes += Hd63463Constants.ParameterWordBytes;
        if (_identifierDmaBytes == Hd63463Constants.BufferCount * Hd63463Constants.SectorBytes) Finish();
        return value;
    }
}
