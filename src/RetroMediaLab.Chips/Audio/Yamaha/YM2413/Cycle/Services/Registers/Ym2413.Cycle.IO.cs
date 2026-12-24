
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void AdvancePortLatches(State chip)
        {
            unchecked
            {
                chip.write_a_en = (((unchecked((int)(chip.write_a)) & PortPulseHistoryMask) == 1) ? (byte)1 : (byte)0);
                chip.write_d_en = (((unchecked((int)(chip.write_d)) & PortPulseHistoryMask) == 1) ? (byte)1 : (byte)0);
                chip.write_a <<= 1;
                chip.write_d <<= 1;
            }
        }
        private void WritePort(State chip, uint port, byte data)
        {
            unchecked
            {
                chip.write_data = data;
                if (((port & DataPortSelectMask) != 0))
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
