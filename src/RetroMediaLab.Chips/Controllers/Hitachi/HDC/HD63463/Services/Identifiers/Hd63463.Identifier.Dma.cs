using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private ushort ReadIdentifierWord()
    {
        var buffer = _identifierDmaBytes / C.SectorBytes;
        var offset = _identifierDmaBytes % C.SectorBytes;
        var value = BinaryPrimitives.ReadUInt16LittleEndian(_buffers[buffer].AsSpan(offset));
        _identifierDmaBytes += C.ParameterWordBytes;
        if (_identifierDmaBytes == C.BufferCount * C.SectorBytes) Finish();
        return value;
    }
}
