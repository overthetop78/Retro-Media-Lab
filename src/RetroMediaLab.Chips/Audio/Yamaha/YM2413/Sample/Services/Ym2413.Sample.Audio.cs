using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Sample
{
    private void YM2413Update(Span<int> buffer, int length)
    {
        unchecked
        {
            int i = default;
            int sampleOutput = default;
            for (i = 0; (i < length); i++) {
            output[(int)(0)] = 0;
            output[(int)(1)] = 0;
            advance_lfo();
            MixChannel(0);
            MixChannel(1);
            MixChannel(2);
            MixChannel(3);
            MixChannel(4);
            MixChannel(5);
            if ((!((unchecked((int)(ym2413.rhythm)) & 32) != 0))) {
            MixChannel(6);
            MixChannel(7);
            MixChannel(8);
            } else {
            rhythm_calc(ym2413.P_CH, ((ym2413.noise_rng >> 0) & unchecked((uint)(1))));
            }
            sampleOutput = (((output[(int)(0)] + (output[(int)(1)] * 2)) * 2) );
            buffer[i * 2] = sampleOutput;
            buffer[i * 2 + 1] = sampleOutput;
            advance();
            }
        }
    }

}
}
