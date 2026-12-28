using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;
namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private static void VolumePan(int value, uint volume, uint pan, ref int left, ref int right)
    {
        int temp = FPMul(value, VolumeLut[volume], MixerVolumeFractionBits);
        int scaled = FPMul(temp, VolumeLut[PanLevelMask - (pan & PanLevelMask)], MixerVolumeFractionBits);
        if ((pan & PanDirectionMask) != 0)
        {
            left += temp;
            right += scaled;
        }
        else
        {
            left += scaled;
            right += temp;
        }
    }

#if RML_DYNAREC_COUNTERS
    internal Action<long, long, long, long>? ObserveMixCosts { get; set; }
#endif

    internal void Sample()
    {
#if RML_DYNAREC_COUNTERS
        var observe = ObserveMixCosts;
        long start = observe is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        int mixLeft = 0;
        int mixRight = 0;
        AicaDsp.DspState* dspState = (AicaDsp.DspState*)_aica.Dsp.StateAddress;
        new Span<int>(dspState->MIXS, MixerDspInputCount).Clear();

        Channel.StepAll(this, ref mixLeft, ref mixRight);

#if RML_DYNAREC_COUNTERS
        long external = observe is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        int externalLeft = 0, externalRight = 0;
        _aica.ReadExternalAudio?.Invoke(out externalLeft, out externalRight);

        AicaDspOutputVolumeRegister* volume = _aica.Memory.DspOutVolume;
        VolumePan(externalLeft, volume[MixerEffectOutputCount].EFSDL, volume[MixerEffectOutputCount].EFPAN, ref mixLeft, ref mixRight);
        VolumePan(externalRight, volume[MixerEffectOutputCount + 1].EFSDL, volume[MixerEffectOutputCount + 1].EFPAN, ref mixLeft, ref mixRight);

        AicaDspData* dspData = _aica.Memory.DspData;
        dspData->EXTS[0] = unchecked((uint)externalLeft);
        dspData->EXTS[1] = unchecked((uint)externalRight);

#if RML_DYNAREC_COUNTERS
        long effects = observe is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        if (_aica.Configuration.DspEnabled)
        {
            _aica.Dsp.Step();

            for (int index = 0; index < MixerEffectOutputCount; index++)
                VolumePan(*(short*)(dspData->EFREG + index), volume[index].EFSDL, volume[index].EFPAN,
                    ref mixLeft, ref mixRight);
        }

#if RML_DYNAREC_COUNTERS
        long output = observe is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        AicaCommonData* common = _aica.Memory.CommonData;
        if (common->Mono != 0)
            mixLeft = mixRight = FPs(mixLeft + mixRight, MixerMonoAverageShift);

        uint masterVolume = common->MVOL;
        int value = VolumeLut[masterVolume];
        mixLeft = (int)FPMul((long)mixLeft, value, MixerVolumeFractionBits);
        mixRight = (int)FPMul((long)mixRight, value, MixerVolumeFractionBits);

        if (common->DAC18B != 0)
        {
            mixLeft = FPs(mixLeft, MixerDacReductionShift);
            mixRight = FPs(mixRight, MixerDacReductionShift);
        }

#if CLIP_WARN
        if ((short)mixLeft != mixLeft || (short)mixRight != mixRight)
            Console.Write($"AICA PCM L {mixLeft} R {mixRight}\n");
#endif

        mixLeft = Math.Clamp(mixLeft, short.MinValue, short.MaxValue);
        mixRight = Math.Clamp(mixRight, short.MinValue, short.MaxValue);

        SampleOutput?.Invoke((short)mixLeft, (short)mixRight);
#if RML_DYNAREC_COUNTERS
        observe?.Invoke(external - start, effects - external, output - effects,
            System.Diagnostics.Stopwatch.GetTimestamp() - output);
#endif
    }

    private sealed partial class Channel
    {
        private int InterpolateSample()
        {
            int fraction = (int)StepPosition.Fp;
            int sample = FPMul(S0, SamplePositionUnit - fraction, SamplePositionFractionBits);
            sample += FPMul(S1, fraction, SamplePositionFractionBits);
            return sample;
        }

        internal void Step(ref int mixLeft, ref int mixRight)
        {
            int sample = InterpolateSample() << MixerChannelSampleShift;
            sample = LowPassFilter(sample);

            uint offsetAttenuation;
            if (Ccd->VOFF == 1)
            {
                offsetAttenuation = 0;
            }
            else
            {
                offsetAttenuation = unchecked((uint)(Lfo.Alfo + (Aeg.GetValue() >> MixerEnvelopeLevelShift)));
                offsetAttenuation = Math.Min(offsetAttenuation, TotalLevelMaximumAttenuation);
            }

            uint maxAttenuation = TotalLevelMaximumAttenuation - offsetAttenuation;
            uint dl = Math.Min(VolMix.DlAtt, maxAttenuation);
            uint dr = Math.Min(VolMix.DrAtt, maxAttenuation);
            uint ds = Math.Min(VolMix.DspAtt, maxAttenuation);

            int left = (int)FPMul((long)sample, TlLut[offsetAttenuation + dl], MixerDirectOutputShift);
            int right = (int)FPMul((long)sample, TlLut[offsetAttenuation + dr], MixerDirectOutputShift);
            int dsp = (int)FPMul((long)sample, TlLut[offsetAttenuation + ds], MixerVolumeFractionBits);

#if CLIP_WARN
            _owner._aica.VerifyClip((short)left == left);
            _owner._aica.VerifyClip((short)right == right);
            _owner._aica.VerifyClip((dsp << MixerDspSignExtensionShift) >> MixerDspSignExtensionShift == dsp);
            _owner._aica.VerifyClip((long)sample * left >= 0);
            _owner._aica.VerifyClip((long)sample * right >= 0);
            _owner._aica.VerifyClip((long)sample * dsp >= 0);
#endif

            _stepAeg(this);
            if (Enabled)
            {
                _stepFeg(this);
                _stepStream(this);
                Lfo.Step();
            }
            *VolMix.DspOut += dsp;
            // Compatibility mix when effects are explicitly disabled, not a hardware path.
            if (left == 0 && right == 0 && !_owner._aica.Configuration.DspEnabled)
                left = right = dsp >> MixerChannelSampleShift;

            mixLeft += left;
            mixRight += right;
        }

        internal static void StepAll(AicaSoundGenerator owner,
            ref int mixLeft, ref int mixRight)
        {
            ulong active = owner._activeChannels;
            while (active != 0)
            {
                int channel = System.Numerics.BitOperations.TrailingZeroCount(active);
                active &= active - 1;
                owner.Channels[channel].Step(ref mixLeft, ref mixRight);
            }
        }
    }
}
