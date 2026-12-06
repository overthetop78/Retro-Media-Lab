
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private int op_calc(uint phase, uint env, uint pm, uint opmask)
    {
        unchecked
        {
            uint p = ((env << 3) + sin_tab[(int)((((phase >> 10) + (pm >> 1)) & unchecked((uint)(((1 << 10) - 1)))))]);
            if ((p >= unchecked((uint)(((13 * 2) * 256))))) return 0;
            return unchecked((int)((unchecked((uint)(tl_tab[(int)(p)])) & opmask)));
        }
    }
    private int op_calc1(uint phase, uint env, uint pm, uint opmask)
    {
        unchecked
        {
            uint p = ((env << 3) + sin_tab[(int)((((phase >> 10) + pm) & unchecked((uint)(((1 << 10) - 1)))))]);
            if ((p >= unchecked((uint)(((13 * 2) * 256))))) return 0;
            return unchecked((int)((unchecked((uint)(tl_tab[(int)(p)])) & opmask)));
        }
    }
}
