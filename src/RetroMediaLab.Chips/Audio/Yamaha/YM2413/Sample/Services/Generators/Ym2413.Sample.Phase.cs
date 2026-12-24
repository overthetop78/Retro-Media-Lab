
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {

        private void AdvancePhase()
        {
            unchecked
            {
                foreach (ChannelState channelState in _state.Channels)
                {
                    foreach (OperatorState operatorState in channelState.Operators)
                    {
                        if ((operatorState.vib != 0))
                        {
                            byte block = default;
                            uint fnum_lfo = ((LfoPhaseMask + 1u) * ((channelState.block_fnum & VibratoFrequencyGroupMask) >> VibratoFrequencyGroupShift));
                            uint block_fnum = (channelState.block_fnum * 2u);
                            int lfo_fn_table_index_offset = unchecked((int)(LfoPhaseTable[(int)((unchecked((uint)(_lfoPhase)) + fnum_lfo))]));
                            if ((lfo_fn_table_index_offset != 0))
                            {
                                block_fnum += unchecked((uint)(lfo_fn_table_index_offset));
                                block = unchecked((byte)(((block_fnum & DoubledFrequencyBlockMask) >> DoubledFrequencyBits)));
                                operatorState.phase += ((((block_fnum & DoubledFrequencyMask) << FrequencyFractionBits) >> (MaximumOctaveBlock - unchecked((int)(block)))) * unchecked((uint)(operatorState.mul)));
                            }
                            else
                            {
                                operatorState.phase += operatorState.freq;
                            }
                        }
                        else
                        {
                            operatorState.phase += operatorState.freq;
                        }
                    }
                }
            }
        }
    }
}
