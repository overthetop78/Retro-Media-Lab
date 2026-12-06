
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void chan_calc(ChannelState CH)
        {
            unchecked
            {
                OperatorState SLOT = default;
                uint env = default;
                int sampleOutput = default;
                int phase_modulation = default;
                SLOT = CH.SLOT[0];
                env = ((unchecked((int)(SLOT.state)) != 0) ? ((unchecked((uint)(SLOT.TLL)) + unchecked((uint)(SLOT.volume))) + (LFO_AM & SLOT.AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
                sampleOutput = (SLOT.op1_out[0] + SLOT.op1_out[1]);
                SLOT.op1_out[0] = SLOT.op1_out[1];
                phase_modulation = SLOT.op1_out[0];
                SLOT.op1_out[1] = 0;
                if ((env < unchecked((uint)((((11 * 2) * 256) >> 5)))))
                {
                    if ((!(SLOT.fb_shift != 0))) sampleOutput = 0;
                    SLOT.op1_out[1] = op_calc1(SLOT.phase, env, (sampleOutput << unchecked((int)(SLOT.fb_shift))), SLOT.wavetable);
                }
                SLOT = CH.SLOT[1];
                env = ((unchecked((int)(SLOT.state)) != 0) ? ((unchecked((uint)(SLOT.TLL)) + unchecked((uint)(SLOT.volume))) + (LFO_AM & SLOT.AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
                if ((env < unchecked((uint)((((11 * 2) * 256) >> 5)))))
                {
                    _melodyOutput += op_calc(SLOT.phase, env, phase_modulation, SLOT.wavetable);
                }
            }
        }
        private void MixChannel(int channel)
        {
            int previous = _melodyOutput;
            chan_calc(ym2413.P_CH[channel]);
            _melodyOutput = previous + (_melodyOutput - previous) * _channelVolumes[channel] / 100;
        }
    }
}
