#if CLIP_WARN
#endif

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    private static void VolumePan(int value, uint volume, uint pan, ref int left, ref int right)
    {
        int temp = FPMul(value, VolumeLut[volume], 15);
        int scaled = FPMul(temp, VolumeLut[0xf - (pan & 0xf)], 15);
        if ((pan & 0x10) != 0)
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

    private struct VolumeMix
    {
        internal uint DlAtt;
        internal uint DrAtt;
        internal uint DspAtt;
        internal int* DspOut;
    }

    internal void Sample()
    {
        int mixLeft = 0;
        int mixRight = 0;
        AicaDsp.DspState* dspState = (AicaDsp.DspState*)_aica.Dsp.StateAddress;
        new Span<int>(dspState->MIXS, 16).Clear();

        Channel.StepAll(this, ref mixLeft, ref mixRight);

        int externalLeft = 0, externalRight = 0;
        _aica.ReadExternalAudio?.Invoke(out externalLeft, out externalRight);

        AicaDspOutputVolumeRegister* volume = _aica.Memory.DspOutVolume;
        VolumePan(externalLeft, volume[16].EFSDL, volume[16].EFPAN, ref mixLeft, ref mixRight);
        VolumePan(externalRight, volume[17].EFSDL, volume[17].EFPAN, ref mixLeft, ref mixRight);

        AicaDspData* dspData = _aica.Memory.DspData;
        dspData->EXTS[0] = unchecked((uint)externalLeft);
        dspData->EXTS[1] = unchecked((uint)externalRight);

        if (_aica.Configuration.DspEnabled)
        {
            _aica.Dsp.Step();

            for (int index = 0; index < 16; index++)
                VolumePan(*(short*)(dspData->EFREG + index), volume[index].EFSDL, volume[index].EFPAN,
                    ref mixLeft, ref mixRight);
        }

        AicaCommonData* common = _aica.Memory.CommonData;
        if (common->Mono != 0)
            mixLeft = mixRight = FPs(mixLeft + mixRight, 1);

        uint masterVolume = common->MVOL;
        int value = VolumeLut[masterVolume];
        mixLeft = (int)FPMul((long)mixLeft, value, 15);
        mixRight = (int)FPMul((long)mixRight, value, 15);

        if (common->DAC18B != 0)
        {
            mixLeft = FPs(mixLeft, 2);
            mixRight = FPs(mixRight, 2);
        }

#if CLIP_WARN
        if ((short)mixLeft != mixLeft || (short)mixRight != mixRight)
            Console.Write($"Clipped mixl {mixLeft} mixr {mixRight}\n");
#endif

        mixLeft = Math.Clamp(mixLeft, -32768, 32767);
        mixRight = Math.Clamp(mixRight, -32768, 32767);

        SampleOutput?.Invoke((short)mixLeft, (short)mixRight);
    }

    private sealed partial class Channel
    {
        internal void Step(ref int mixLeft, ref int mixRight)
        {
            int sample = InterpolateSample() << 4;
            sample = LowPassFilter(sample);

            uint offsetAttenuation;
            if (Ccd->VOFF == 1)
            {
                offsetAttenuation = 0;
            }
            else
            {
                offsetAttenuation = unchecked((uint)(Lfo.Alfo + (Aeg.GetValue() >> 2)));
                offsetAttenuation = Math.Min(offsetAttenuation, 255u);
            }

            uint maxAttenuation = ((16 << 4) - 1) - offsetAttenuation;
            uint dl = Math.Min(VolMix.DlAtt, maxAttenuation);
            uint dr = Math.Min(VolMix.DrAtt, maxAttenuation);
            uint ds = Math.Min(VolMix.DspAtt, maxAttenuation);

            int left = (int)FPMul((long)sample, TlLut[offsetAttenuation + dl], 19);
            int right = (int)FPMul((long)sample, TlLut[offsetAttenuation + dr], 19);
            int dsp = (int)FPMul((long)sample, TlLut[offsetAttenuation + ds], 15);

#if CLIP_WARN
            _owner._aica.Diagnostics.Verify((short)left == left);
            _owner._aica.Diagnostics.Verify((short)right == right);
            _owner._aica.Diagnostics.Verify((dsp << 12) >> 12 == dsp);
            _owner._aica.Diagnostics.Verify((long)sample * left >= 0);
            _owner._aica.Diagnostics.Verify((long)sample * right >= 0);
            _owner._aica.Diagnostics.Verify((long)sample * dsp >= 0);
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
                left = right = dsp >> 4;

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
