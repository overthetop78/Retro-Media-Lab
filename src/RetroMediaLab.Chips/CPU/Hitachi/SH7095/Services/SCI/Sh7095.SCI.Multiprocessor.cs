using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private const byte SciMp = 0x04, SciMpie = 0x08, SciMpb = 0x02, SciMpbt = 0x01;

    private bool SerialMultiprocessorTransmitBit => (_io[4] & SciMpbt) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool AcceptMultiprocessorFrame(bool multiprocessorBit)
    {
        if ((_io[2] & SciMpie) != 0)
        {
            if (!multiprocessorBit) return false;
            _io[2] &= unchecked((byte)~SciMpie);
        }
        _io[4] = (byte)((_io[4] & ~SciMpb) | (multiprocessorBit ? SciMpb : 0));
        return true;
    }
}
