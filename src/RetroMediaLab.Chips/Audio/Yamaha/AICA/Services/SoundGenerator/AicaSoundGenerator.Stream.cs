using System.Diagnostics;
using System.Runtime.InteropServices;
#if CLIP_WARN
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
#endif

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void UpdateStreamStep()
        {
            PcmType format = (PcmType)Ccd->PCMS;
            if (Ccd->SSCTL != 0)
                format = PcmType.Noise;

            _stepStream = StreamStepLut[(int)format, (int)Ccd->LPCTL, (int)Ccd->LPSLNK];
            _stepStreamInitial = StreamInitialStepLut[(int)format];
        }

        internal void StepDecodeSampleInitial(PcmType format) => StepDecodeSample(format, true, 0);

        private void StepDecodeSample(PcmType format, bool last, uint address)
        {
            if (!last && (format is PcmType.Pcm16 or PcmType.Pcm8 or PcmType.Noise))
                return;

            uint nextAddress = address + 1;
            uint lea = format == PcmType.AdpcmStream ? Loop.AlignedLea : Loop.Lea;
            if (nextAddress >= lea && lea > Loop.Lsa)
                nextAddress = Loop.Lsa;

            int current = 0;
            int next = 0;
            switch (format)
            {
                case PcmType.Noise:
                    NoiseState = NoiseState * RandomFactor + RandomTerm;
                    current = (int)NoiseState;
                    current >>= 16;
                    NoiseState = NoiseState * RandomFactor + RandomTerm;
                    next = (int)NoiseState;
                    next >>= 16;
                    break;

                case PcmType.Pcm16:
                    current = ReadAicaRam<short>(Sa + address * 2);
                    next = ReadAicaRam<short>(Sa + nextAddress * 2);
                    break;

                case PcmType.Pcm8:
                    current = ReadAicaRam<sbyte>(Sa + address) << 8;
                    next = ReadAicaRam<sbyte>(Sa + nextAddress) << 8;
                    break;

                case PcmType.Adpcm:
                case PcmType.AdpcmStream:
                {
                    byte ad1 = ReadAicaRam<byte>(Sa + (address >> 1));
                    byte ad2 = ReadAicaRam<byte>(Sa + (nextAddress >> 1));

                    ad1 >>= (int)((address & 1) * 4);
                    ad2 >>= (int)((nextAddress & 1) * 4);

                    ad1 &= 0xf;
                    ad2 &= 0xf;

                    int q = Adpcm.LastQuant;
                    if (address == Loop.Lsa)
                    {
                        if (!Adpcm.InLoop)
                        {
                            Adpcm.InLoop = true;
                            Adpcm.LoopStartQuant = q;
                            Adpcm.LoopStartPreviousSample = S0;
                        }
                        else if (format == PcmType.Adpcm)
                        {
                            q = Adpcm.LoopStartQuant;
                            S0 = Adpcm.LoopStartPreviousSample;
                        }
                    }
                    current = DecodeAdpcm(ad1, S0, ref q);
                    Adpcm.LastQuant = q;
                    if (last)
                    {
                        int previous = current;
                        if (format == PcmType.Adpcm && nextAddress == Loop.Lsa && Adpcm.InLoop)
                        {
                            q = Adpcm.LoopStartQuant;
                            previous = Adpcm.LoopStartPreviousSample;
                        }
                        next = DecodeAdpcm(ad2, previous, ref q);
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

        internal void StreamStep(PcmType format, bool loopControl, bool loopLink)
        {
            StepPosition.Full += FPMul(UpdateRate, Lfo.PlfoStep.Full, 10);
            Fp22_10 position = StepPosition;
            StepPosition.Ip = 0;

            uint advance = position.Ip;
            if (advance == 0)
                return;
            if (advance > 1 && (format == PcmType.Pcm16 || format == PcmType.Pcm8) &&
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
                uint lea = format == PcmType.AdpcmStream ? Loop.AlignedLea : Loop.Lea;

                if (loopLink)
                {
                    if (Aeg.State == EgState.Attack && address >= Loop.Lsa)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]LPSLNK : Switching to EG_Decay1 {Aeg.GetValue():X}");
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
                            Debug.WriteLine($"[{ChannelNumber}]LPCTL : Looping LSA {Loop.Lsa:x} LEA {Loop.Lea:x} AEG {Aeg.GetValue():x}");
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
