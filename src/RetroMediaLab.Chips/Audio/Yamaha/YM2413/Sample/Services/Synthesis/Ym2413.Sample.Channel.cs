namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void MixChannel(int channel)
        {
            int previous = _melodyOutput;
            ChannelState channelState = _state.Channels[channel];
            unchecked
            {
                OperatorState modulator = channelState.Operators[0];
                uint envelope = modulator.state != (byte)EnvelopePhase.Off
                    ? (uint)modulator.TLL + (uint)modulator.volume + (_lfoAmplitude & modulator.AMmask)
                    : SilentEnvelopeLevel;
                int feedback = modulator.FeedbackHistory[0] + modulator.FeedbackHistory[1];
                modulator.FeedbackHistory[0] = modulator.FeedbackHistory[1];
                int phaseModulation = modulator.FeedbackHistory[0];
                modulator.FeedbackHistory[1] = 0;
                if (envelope < SilentEnvelopeLevel)
                {
                    if (modulator.fb_shift == 0) feedback = 0;
                    modulator.FeedbackHistory[1] = CalculateOperatorOutput(modulator.phase, envelope,
                        feedback << modulator.fb_shift, modulator.wavetable);
                }

                OperatorState carrier = channelState.Operators[1];
                envelope = carrier.state != (byte)EnvelopePhase.Off
                    ? (uint)carrier.TLL + (uint)carrier.volume + (_lfoAmplitude & carrier.AMmask)
                    : SilentEnvelopeLevel;
                if (envelope < SilentEnvelopeLevel)
                    _melodyOutput += CalculateOperatorOutput(carrier.phase, envelope, phaseModulation << PhaseModulationShift, carrier.wavetable);
            }
            _melodyOutput = previous + (_melodyOutput - previous) * _channelVolumes[channel] / ChannelVolumeUnit;
        }
    }
}
