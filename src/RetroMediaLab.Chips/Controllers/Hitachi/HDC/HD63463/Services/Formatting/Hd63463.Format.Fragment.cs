using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void WriteFormatFragment()
    {
        Span<byte> data = stackalloc byte[Hd63463Constants.SectorBytes];
        data.Fill(Hd63463Constants.FormatDataPattern);
        StoreFragment(data);
        _recordOffset += Hd63463Constants.SectorBytes;
        if (_recordOffset == RecordBytes)
        {
            RecordAccessCompleted();
            _recordOffset = 0;
            _sector++;
            _remaining--;
            BinaryPrimitives.WriteUInt16BigEndian(_parameters.AsSpan(Hd63463Constants.FormatCountParameter), (ushort)_remaining);
            if (_remaining == 0)
            {
                _phase = Phase.FinishingFormatTrack;
                _delay = (int)Math.Min(int.MaxValue, (long)TicksToIndex() + ByteTransferTicks(Hd63463Constants.FormatTrailingBytes));
                return;
            }
        }
        ScheduleDataFragment();
    }
}
