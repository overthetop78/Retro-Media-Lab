using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public void WriteDma(ushort value, bool done = false)
    {
        if (!_drq || _phase is not (Phase.Writing or Phase.Comparing or Phase.ReceivingFormatIdentifiers or Phase.WriteBuffer)) return;
        var cycleSteal = (_specification[Hd63463Constants.ModeParameter] & Hd63463Constants.DmaBurst) == 0;
        if (cycleSteal) SetDrq(false);
        try
        {
            if (_phase == Phase.ReceivingFormatIdentifiers)
            {
                WriteFormatIdentifierWord(value, done);
                return;
            }
            if (_phase == Phase.WriteBuffer)
            {
                WriteBufferWord(value);
                if (done) CompleteBufferDma();
                return;
            }
            BinaryPrimitives.WriteUInt16LittleEndian(_buffers[_buffer].AsSpan(_bufferOffset), value);
            _bufferOffset += Hd63463Constants.ParameterWordBytes;
            if (_bufferOffset == Hd63463Constants.SectorBytes || done) QueueWriteBuffer(done);
        }
        finally
        {
            if (cycleSteal && DmaRequestPending) SetDrq(true);
        }
    }
}
