
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void ResetState()
        {
            unchecked
            {
                int c = default;
                int s = default;
                int i = default;
                _state.eg_timer = 0u;
                _state.eg_cnt = 0u;
                _state.noise_rng = 1u;
                for (i = 0; (i < InstrumentRom.Length / InstrumentBytes); i++)
                {
                    for (c = 0; (c < InstrumentBytes); c++)
                    {
                        _state.inst_tab[((int)(i) * InstrumentBytes) + ((int)(c))] = InstrumentRom[((int)(i) * InstrumentBytes) + ((int)(c))];
                    }
                }
                WriteRegister(RhythmControlRegister, 0);
                for (i = LastChannelRegister; (i >= FirstChannelRegister); i--) WriteRegister(i, 0);
                for (c = 0; (c < SampleChannelCount); c++)
                {
                    ChannelState channelState = _state.Channels[(int)(c)];
                    LoadInstrument((uint)c, _state.inst_tab.AsSpan(0, InstrumentBytes));
                    for (s = 0; (s < OperatorsPerChannel); s++)
                    {
                        channelState.Operators[(int)(s)].wavetable = 0u;
                        channelState.Operators[(int)(s)].state = (byte)EnvelopePhase.Off;
                        channelState.Operators[(int)(s)].volume = EnvelopeMaximum;
                    }
                }
            }
        }
    }
}
