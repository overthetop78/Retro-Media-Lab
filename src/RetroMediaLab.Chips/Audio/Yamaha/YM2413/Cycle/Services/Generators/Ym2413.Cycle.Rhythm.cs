using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Cycle
{
    private void OPLL_DoRhythm(State chip)
    {
        unchecked
        {
            byte nbit = default;
            nbit = unchecked((byte)(((chip.rm_noise ^ (chip.rm_noise >> 14)) & unchecked((uint)(1)))));
            nbit |= unchecked((byte)((((chip.rm_noise == unchecked((uint)(0))) ? (int)1 : (int)0) | ((unchecked((int)(chip.testmode)) >> 1) & 1))));
            chip.rm_noise = (unchecked((uint)((unchecked((int)(nbit)) << 22))) | (chip.rm_noise >> 1));
        }
    }
}
}
