
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private int op_calc(uint phase, uint env, int pm, uint wave_tab)
        {
            unchecked
            {
                uint p = ((env << 5) + sin_tab[(int)((wave_tab + unchecked((uint)(((unchecked((int)(((phase & unchecked((uint)((~((1 << 16) - 1))))) + unchecked((uint)((pm << 17)))))) >> 16) & ((1 << 10) - 1))))))]);
                if ((p >= unchecked((uint)(((11 * 2) * 256))))) return 0;
                return tl_tab[(int)(p)];
            }
        }
        private int op_calc1(uint phase, uint env, int pm, uint wave_tab)
        {
            unchecked
            {
                uint p = ((env << 5) + sin_tab[(int)((wave_tab + unchecked((uint)(((unchecked((int)(((phase & unchecked((uint)((~((1 << 16) - 1))))) + unchecked((uint)(pm))))) >> 16) & ((1 << 10) - 1))))))]);
                if ((p >= unchecked((uint)(((11 * 2) * 256))))) return 0;
                return tl_tab[(int)(p)];
            }
        }
    }
}
