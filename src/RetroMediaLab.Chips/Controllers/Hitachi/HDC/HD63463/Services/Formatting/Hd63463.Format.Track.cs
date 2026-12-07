using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void BeginFormatTrack()
    {
        SetDrq(false);
        for (var sector = 0; sector < _formatRecordCount; sector++)
        {
            var offset = sector * C.IdentifierBytes;
            var identifier = _buffers[offset / C.SectorBytes].AsSpan(offset % C.SectorBytes, C.IdentifierBytes);
            if (BinaryPrimitives.ReadUInt16BigEndian(identifier) != _cylinder
                || identifier[C.ParameterWordBytes] != _head
                || identifier[C.ParameterWordBytes + 1] != sector)
            { Finish(C.DataError); return; }
        }
        _phase = Phase.WaitingFormatIndex;
        _delay = TicksToIndex();
    }
}
