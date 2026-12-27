using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void WriteFormatIdentifierWord(ushort value, bool done)
    {
        var buffer = _formatDmaBytes / Hd63463Constants.BufferBytes;
        var offset = _formatDmaBytes % Hd63463Constants.BufferBytes;
        BinaryPrimitives.WriteUInt16LittleEndian(_buffers[buffer].AsSpan(offset), value);
        _formatDmaBytes += Hd63463Constants.ParameterWordBytes;
        if (done || _formatDmaBytes == Hd63463Constants.BufferCount * Hd63463Constants.BufferBytes) BeginFormatTrack();
    }

    private void BeginFormatTrack()
    {
        SetDrq(false);
        for (var sector = 0; sector < _formatRecordCount; sector++)
        {
            var offset = sector * Hd63463Constants.IdentifierBytes;
            var identifier = _buffers[offset / Hd63463Constants.BufferBytes].AsSpan(offset % Hd63463Constants.BufferBytes, Hd63463Constants.IdentifierBytes);
            if (BinaryPrimitives.ReadUInt16BigEndian(identifier) != _cylinder
                || identifier[Hd63463Constants.ParameterWordBytes] != _head
                || identifier[Hd63463Constants.ParameterWordBytes + 1] != sector)
            { Finish(Hd63463Constants.DataError); return; }
        }
        _phase = Phase.WaitingFormatIndex;
        _delay = TicksToIndex();
    }
}
