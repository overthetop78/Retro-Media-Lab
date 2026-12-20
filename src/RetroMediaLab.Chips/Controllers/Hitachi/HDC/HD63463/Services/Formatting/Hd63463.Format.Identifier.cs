using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void WriteFormatIdentifierWord(ushort value, bool done)
    {
        var buffer = _formatDmaBytes / Hd63463Constants.SectorBytes;
        var offset = _formatDmaBytes % Hd63463Constants.SectorBytes;
        BinaryPrimitives.WriteUInt16LittleEndian(_buffers[buffer].AsSpan(offset), value);
        _formatDmaBytes += Hd63463Constants.ParameterWordBytes;
        if (done || _formatDmaBytes == Hd63463Constants.BufferCount * Hd63463Constants.SectorBytes) BeginFormatTrack();
    }
}
