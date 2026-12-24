
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void GenerateRhythm(uint noise)
        {
            unchecked
            {
                ChannelState[] channels = _state.Channels;
                OperatorState operatorState;
                int sampleOutput = default;
                uint env = default;
                int phase_modulation = default;
                operatorState = channels[BassDrumChannel].Operators[0];
                env = ((unchecked((int)(operatorState.state)) != (int)EnvelopePhase.Off) ? ((unchecked((uint)(operatorState.TLL)) + unchecked((uint)(operatorState.volume))) + (_lfoAmplitude & operatorState.AMmask)) : SilentEnvelopeLevel);
                sampleOutput = (operatorState.FeedbackHistory[0] + operatorState.FeedbackHistory[1]);
                operatorState.FeedbackHistory[0] = operatorState.FeedbackHistory[1];
                phase_modulation = operatorState.FeedbackHistory[0];
                operatorState.FeedbackHistory[1] = 0;
                if ((env < SilentEnvelopeLevel))
                {
                    if ((!(operatorState.fb_shift != 0))) sampleOutput = 0;
                    operatorState.FeedbackHistory[1] = CalculateOperatorOutput(operatorState.phase, env, (sampleOutput << unchecked((int)(operatorState.fb_shift))), operatorState.wavetable);
                }
                operatorState = channels[BassDrumChannel].Operators[1];
                env = ((unchecked((int)(operatorState.state)) != (int)EnvelopePhase.Off) ? ((unchecked((uint)(operatorState.TLL)) + unchecked((uint)(operatorState.volume))) + (_lfoAmplitude & operatorState.AMmask)) : SilentEnvelopeLevel);
                if ((env < SilentEnvelopeLevel)) _rhythmOutput += (CalculateOperatorOutput(operatorState.phase, env, phase_modulation << PhaseModulationShift, operatorState.wavetable)) * _channelVolumes[BassDrumChannel] / ChannelVolumeUnit;
                env = ((unchecked((int)(channels[HiHatSnareChannel].Operators[0].state)) != (int)EnvelopePhase.Off) ? ((unchecked((uint)(channels[HiHatSnareChannel].Operators[0].TLL)) + unchecked((uint)(channels[HiHatSnareChannel].Operators[0].volume))) + (_lfoAmplitude & channels[HiHatSnareChannel].Operators[0].AMmask)) : SilentEnvelopeLevel);
                if ((env < SilentEnvelopeLevel))
                {
                    byte bit7 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 7) & 1u)));
                    byte bit3 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 3) & 1u)));
                    byte bit2 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 2) & 1u)));
                    byte res1 = unchecked((byte)(((unchecked((int)(bit2)) ^ unchecked((int)(bit7))) | unchecked((int)(bit3)))));
                    uint phase = unchecked((uint)(((res1 != 0) ? (RhythmPhaseHalfCycle | (HiHatPhaseOffset >> 2)) : HiHatPhaseOffset)));
                    byte bit5e = unchecked((byte)((((channels[TomCymbalChannel].Operators[1].phase >> PhaseFractionBits) >> 5) & 1u)));
                    byte bit3e = unchecked((byte)((((channels[TomCymbalChannel].Operators[1].phase >> PhaseFractionBits) >> 3) & 1u)));
                    byte res2 = unchecked((byte)((unchecked((int)(bit3e)) | unchecked((int)(bit5e)))));
                    if ((res2 != 0)) phase = unchecked((uint)((RhythmPhaseHalfCycle | (HiHatPhaseOffset >> 2))));
                    if (((phase & RhythmPhaseHalfCycle) != 0))
                    {
                        if ((noise != 0)) phase = unchecked((uint)((RhythmPhaseHalfCycle | HiHatPhaseOffset)));
                    }
                    else
                    {
                        if ((noise != 0)) phase = unchecked((uint)((HiHatPhaseOffset >> 2)));
                    }
                    _rhythmOutput += (CalculateOperatorOutput((phase << PhaseFractionBits), env, 0, channels[HiHatSnareChannel].Operators[0].wavetable)) * _channelVolumes[HiHatSnareChannel] / ChannelVolumeUnit;
                }
                env = ((unchecked((int)(channels[HiHatSnareChannel].Operators[1].state)) != (int)EnvelopePhase.Off) ? ((unchecked((uint)(channels[HiHatSnareChannel].Operators[1].TLL)) + unchecked((uint)(channels[HiHatSnareChannel].Operators[1].volume))) + (_lfoAmplitude & channels[HiHatSnareChannel].Operators[1].AMmask)) : SilentEnvelopeLevel);
                if ((env < SilentEnvelopeLevel))
                {
                    byte bit8 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 8) & 1u)));
                    uint phase = unchecked((uint)(((bit8 != 0) ? RhythmPhaseHalfCycle : RhythmPhaseQuarterCycle)));
                    if ((noise != 0)) phase ^= RhythmPhaseQuarterCycle;
                    _rhythmOutput += (CalculateOperatorOutput((phase << PhaseFractionBits), env, 0, channels[HiHatSnareChannel].Operators[1].wavetable)) * _channelVolumes[HiHatSnareChannel] / ChannelVolumeUnit;
                }
                env = ((unchecked((int)(channels[TomCymbalChannel].Operators[0].state)) != (int)EnvelopePhase.Off) ? ((unchecked((uint)(channels[TomCymbalChannel].Operators[0].TLL)) + unchecked((uint)(channels[TomCymbalChannel].Operators[0].volume))) + (_lfoAmplitude & channels[TomCymbalChannel].Operators[0].AMmask)) : SilentEnvelopeLevel);
                if ((env < SilentEnvelopeLevel)) _rhythmOutput += (CalculateOperatorOutput(channels[TomCymbalChannel].Operators[0].phase, env, 0, channels[TomCymbalChannel].Operators[0].wavetable)) * _channelVolumes[TomCymbalChannel] / ChannelVolumeUnit;
                env = ((unchecked((int)(channels[TomCymbalChannel].Operators[1].state)) != (int)EnvelopePhase.Off) ? ((unchecked((uint)(channels[TomCymbalChannel].Operators[1].TLL)) + unchecked((uint)(channels[TomCymbalChannel].Operators[1].volume))) + (_lfoAmplitude & channels[TomCymbalChannel].Operators[1].AMmask)) : SilentEnvelopeLevel);
                if ((env < SilentEnvelopeLevel))
                {
                    byte bit7 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 7) & 1u)));
                    byte bit3 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 3) & 1u)));
                    byte bit2 = unchecked((byte)((((channels[HiHatSnareChannel].Operators[0].phase >> PhaseFractionBits) >> 2) & 1u)));
                    byte res1 = unchecked((byte)(((unchecked((int)(bit2)) ^ unchecked((int)(bit7))) | unchecked((int)(bit3)))));
                    uint phase = unchecked((uint)(((res1 != 0) ? (RhythmPhaseHalfCycle | RhythmPhaseQuarterCycle) : RhythmPhaseQuarterCycle)));
                    byte bit5e = unchecked((byte)((((channels[TomCymbalChannel].Operators[1].phase >> PhaseFractionBits) >> 5) & 1u)));
                    byte bit3e = unchecked((byte)((((channels[TomCymbalChannel].Operators[1].phase >> PhaseFractionBits) >> 3) & 1u)));
                    byte res2 = unchecked((byte)((unchecked((int)(bit3e)) | unchecked((int)(bit5e)))));
                    if ((res2 != 0)) phase = (RhythmPhaseHalfCycle | RhythmPhaseQuarterCycle);
                    _rhythmOutput += (CalculateOperatorOutput((phase << PhaseFractionBits), env, 0, channels[TomCymbalChannel].Operators[1].wavetable)) * _channelVolumes[TomCymbalChannel] / ChannelVolumeUnit;
                }
            }
        }
    }
}
