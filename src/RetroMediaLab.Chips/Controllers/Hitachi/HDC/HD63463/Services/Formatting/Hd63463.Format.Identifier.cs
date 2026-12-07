using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void WriteFormatIdentifierWord(ushort value, bool done)
    {
        var buffer = _formatDmaBytes / C.SectorBytes;
        var offset = _formatDmaBytes % C.SectorBytes;
        BinaryPrimitives.WriteUInt16LittleEndian(_buffers[buffer].AsSpan(offset), value);
        _formatDmaBytes += C.ParameterWordBytes;
        if (done || _formatDmaBytes == C.BufferCount * C.SectorBytes) BeginFormatTrack();
    }
}
