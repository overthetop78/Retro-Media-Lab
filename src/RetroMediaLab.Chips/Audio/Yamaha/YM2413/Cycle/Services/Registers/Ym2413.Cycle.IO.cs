
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void OPLL_DoIO(State chip)
        {
            unchecked
            {
                chip.write_a_en = (((unchecked((int)(chip.write_a)) & 3) == 1) ? (byte)1 : (byte)0);
                chip.write_d_en = (((unchecked((int)(chip.write_d)) & 3) == 1) ? (byte)1 : (byte)0);
                chip.write_a <<= 1;
                chip.write_d <<= 1;
            }
        }
        private void OPLL_Write(State chip, uint port, byte data)
        {
            unchecked
            {
                chip.write_data = data;
                if (((port & 1u) != 0))
                {
                    chip.write_d |= 1;
                }
                else
                {
                    chip.write_a |= 1;
                }
            }
        }
    }
}
