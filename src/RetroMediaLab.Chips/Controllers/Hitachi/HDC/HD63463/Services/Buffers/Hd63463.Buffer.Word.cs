using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private ushort ReadBufferWord()
    {
        if (_bufferOffset > Hd63463Constants.SectorBytes - Hd63463Constants.ParameterWordBytes) return ushort.MaxValue;
        var value = BinaryPrimitives.ReadUInt16LittleEndian(_buffers[_buffer].AsSpan(_bufferOffset));
        _bufferOffset += Hd63463Constants.ParameterWordBytes;
        return value;
    }

    private void WriteBufferWord(ushort value)
    {
        if (_bufferOffset > Hd63463Constants.SectorBytes - Hd63463Constants.ParameterWordBytes) return;
        BinaryPrimitives.WriteUInt16LittleEndian(_buffers[_buffer].AsSpan(_bufferOffset), value);
        _bufferOffset += Hd63463Constants.ParameterWordBytes;
    }
}
