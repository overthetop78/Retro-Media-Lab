using System.Diagnostics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private T ReadAicaRam<T>(uint address) where T : unmanaged =>
        *(T*)(_aica.Port.Ram + (address & _aica.Port.RamMask & ~((uint)sizeof(T) - 1)));

    private sealed partial class Channel
    {
        internal void UpdateStreamStep()
        {
            SampleFormat format = (SampleFormat)Ccd->PCMS;
            if (Ccd->SSCTL != 0)
                format = SampleFormat.Noise;

            _stepStream = StreamStepLut[(int)format, (int)Ccd->LPCTL, (int)Ccd->LPSLNK];
            _stepStreamInitial = StreamInitialStepLut[(int)format];
        }

        internal void StepDecodeSampleInitial(SampleFormat format) => StepDecodeSample(format, true, 0);

        private void StepDecodeSample(SampleFormat format, bool last, uint address)
        {
            if (!last && (format is SampleFormat.Pcm16 or SampleFormat.Pcm8 or SampleFormat.Noise))
                return;

            uint nextAddress = address + 1;
            uint lea = format == SampleFormat.AdpcmStream ? Loop.AlignedLea : Loop.Lea;
            if (nextAddress >= lea && lea > Loop.Lsa)
                nextAddress = Loop.Lsa;

            int current = 0;
            int next = 0;
            switch (format)
            {
                case SampleFormat.Noise:
                    NoiseState = NoiseState * RandomFactor + RandomTerm;
                    current = (int)NoiseState;
                    current >>= NoiseSampleShift;
                    NoiseState = NoiseState * RandomFactor + RandomTerm;
                    next = (int)NoiseState;
                    next >>= NoiseSampleShift;
                    break;

                case SampleFormat.Pcm16:
                    current = _owner.ReadAicaRam<short>(Sa + address * sizeof(short));
                    next = _owner.ReadAicaRam<short>(Sa + nextAddress * sizeof(short));
                    break;

                case SampleFormat.Pcm8:
                    current = _owner.ReadAicaRam<sbyte>(Sa + address) << Pcm8ExpansionShift;
                    next = _owner.ReadAicaRam<sbyte>(Sa + nextAddress) << Pcm8ExpansionShift;
                    break;

                case SampleFormat.Adpcm:
                case SampleFormat.AdpcmStream:
                {
                    byte ad1 = _owner.ReadAicaRam<byte>(Sa + (address >> 1));
                    byte ad2 = _owner.ReadAicaRam<byte>(Sa + (nextAddress >> 1));

                    ad1 >>= (int)((address & 1) * AdpcmNibbleBits);
                    ad2 >>= (int)((nextAddress & 1) * AdpcmNibbleBits);

                    ad1 &= AdpcmNibbleMask;
                    ad2 &= AdpcmNibbleMask;

                    int step = Adpcm.Step;
                    if (address == Loop.Lsa)
                    {
                        if (!Adpcm.InLoop)
                        {
                            Adpcm.InLoop = true;
                            Adpcm.LoopStartStep = step;
                            Adpcm.LoopStartPreviousSample = S0;
                        }
                        else if (format == SampleFormat.Adpcm)
                        {
                            step = Adpcm.LoopStartStep;
                            S0 = Adpcm.LoopStartPreviousSample;
                        }
                    }
                    current = DecodeAdpcm(ad1, S0, ref step);
                    Adpcm.Step = step;
                    if (last)
                    {
                        int previous = current;
                        if (format == SampleFormat.Adpcm && nextAddress == Loop.Lsa && Adpcm.InLoop)
                        {
                            step = Adpcm.LoopStartStep;
                            previous = Adpcm.LoopStartPreviousSample;
                        }
                        next = DecodeAdpcm(ad2, previous, ref step);
                    }
                    else
                    {
                        next = 0;
                    }
                    break;
                }
            }
            S0 = current;
            S1 = next;
        }

        internal void StreamStep(SampleFormat format, bool loopControl, bool loopLink)
        {
            StepPosition.Full += FPMul(UpdateRate, Lfo.PlfoStep.Full, SamplePositionFractionBits);
            Fp22_10 position = StepPosition;
            StepPosition.Ip = 0;

            uint advance = position.Ip;
            if (advance == 0)
                return;
            if (advance > 1 && (format == SampleFormat.Pcm16 || format == SampleFormat.Pcm8) &&
                !loopLink && Loop.Lea >= Loop.Lsa && Ca < Loop.Lea && advance < Loop.Lea - Ca)
            {
                Ca += advance;
                StepDecodeSample(format, true, Ca);
                return;
            }

            while (position.Ip > 0)
            {
                position.Ip--;

                uint address = Ca + 1;
                uint lea = format == SampleFormat.AdpcmStream ? Loop.AlignedLea : Loop.Lea;

                if (loopLink)
                {
                    if (Aeg.State == EgState.Attack && address >= Loop.Lsa)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]LPSLNK : AEG {(int)EgState.Decay1} {Aeg.GetValue():X}");
                        SetAegState(EgState.Decay1);
                    }
                }

                if (address >= lea)
                {
                    if (Loop.Lsa > lea)
                    {
                        if (address >= Loop.Lsa)
                        {
                            Loop.Looped = 1;
                            address = 0;
                            Disable();
                        }
                    }
                    else
                    {
                        Loop.Looped = 1;
                        if (!loopControl)
                        {
                            address = 0;
                            Disable();
                        }
                        else
                        {
                            address = Loop.Lsa;
                            Debug.WriteLine($"[{ChannelNumber}]LPCTL : LSA {Loop.Lsa:x} LEA {Loop.Lea:x} AEG {Aeg.GetValue():x}");
                        }
                    }
                }

                Ca = address;

                if (position.Ip == 0)
                    StepDecodeSample(format, true, address);
                else
                    StepDecodeSample(format, false, address);
            }
        }
    }
}
