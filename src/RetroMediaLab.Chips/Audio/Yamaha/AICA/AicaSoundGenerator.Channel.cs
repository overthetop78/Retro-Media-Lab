using System.Diagnostics;
using System.Runtime.InteropServices;
#if CLIP_WARN
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
#endif

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct ChannelCommonData
    {
        private uint _word0;
        private uint _word1;
        private uint _word2;
        private uint _word3;
        private uint _word4;
        private uint _word5;
        private uint _word6;
        private uint _word7;
        private uint _word8;
        private uint _word9;
        private uint _word10;
        private uint _word11;
        private uint _word12;
        private uint _word13;
        private uint _word14;
        private uint _word15;
        private uint _word16;
        private uint _word17;

        internal uint SA_hi
        {
            readonly get => (_word0 >> 0) & 0x7fu;
            set => _word0 = (_word0 & ~(0x7fu << 0)) | ((value & 0x7fu) << 0);
        }

        internal uint PCMS
        {
            readonly get => (_word0 >> 7) & 0x3u;
            set => _word0 = (_word0 & ~(0x3u << 7)) | ((value & 0x3u) << 7);
        }

        internal uint LPCTL
        {
            readonly get => (_word0 >> 9) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 9)) | ((value & 0x1u) << 9);
        }

        internal uint SSCTL
        {
            readonly get => (_word0 >> 10) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 10)) | ((value & 0x1u) << 10);
        }

        internal uint KYONB
        {
            readonly get => (_word0 >> 14) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 14)) | ((value & 0x1u) << 14);
        }

        internal uint KYONEX
        {
            readonly get => (_word0 >> 15) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 15)) | ((value & 0x1u) << 15);
        }

        internal uint SA_low
        {
            readonly get => (_word1 >> 0) & 0xffffu;
            set => _word1 = (_word1 & ~(0xffffu << 0)) | ((value & 0xffffu) << 0);
        }

        internal uint LSA
        {
            readonly get => (_word2 >> 0) & 0xffffu;
            set => _word2 = (_word2 & ~(0xffffu << 0)) | ((value & 0xffffu) << 0);
        }

        internal uint LEA
        {
            readonly get => (_word3 >> 0) & 0xffffu;
            set => _word3 = (_word3 & ~(0xffffu << 0)) | ((value & 0xffffu) << 0);
        }

        internal uint AR
        {
            readonly get => (_word4 >> 0) & 0x1fu;
            set => _word4 = (_word4 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint D1R
        {
            readonly get => (_word4 >> 6) & 0x1fu;
            set => _word4 = (_word4 & ~(0x1fu << 6)) | ((value & 0x1fu) << 6);
        }

        internal uint D2R
        {
            readonly get => (_word4 >> 11) & 0x1fu;
            set => _word4 = (_word4 & ~(0x1fu << 11)) | ((value & 0x1fu) << 11);
        }

        internal uint RR
        {
            readonly get => (_word5 >> 0) & 0x1fu;
            set => _word5 = (_word5 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint DL
        {
            readonly get => (_word5 >> 5) & 0x1fu;
            set => _word5 = (_word5 & ~(0x1fu << 5)) | ((value & 0x1fu) << 5);
        }

        internal uint KRS
        {
            readonly get => (_word5 >> 10) & 0xfu;
            set => _word5 = (_word5 & ~(0xfu << 10)) | ((value & 0xfu) << 10);
        }

        internal uint LPSLNK
        {
            readonly get => (_word5 >> 14) & 0x1u;
            set => _word5 = (_word5 & ~(0x1u << 14)) | ((value & 0x1u) << 14);
        }

        internal uint FNS
        {
            readonly get => (_word6 >> 0) & 0x3ffu;
            set => _word6 = (_word6 & ~(0x3ffu << 0)) | ((value & 0x3ffu) << 0);
        }

        internal uint OCT
        {
            readonly get => (_word6 >> 11) & 0xfu;
            set => _word6 = (_word6 & ~(0xfu << 11)) | ((value & 0xfu) << 11);
        }

        internal uint ALFOS
        {
            readonly get => (_word7 >> 0) & 0x7u;
            set => _word7 = (_word7 & ~(0x7u << 0)) | ((value & 0x7u) << 0);
        }

        internal uint ALFOWS
        {
            readonly get => (_word7 >> 3) & 0x3u;
            set => _word7 = (_word7 & ~(0x3u << 3)) | ((value & 0x3u) << 3);
        }

        internal uint PLFOS
        {
            readonly get => (_word7 >> 5) & 0x7u;
            set => _word7 = (_word7 & ~(0x7u << 5)) | ((value & 0x7u) << 5);
        }

        internal uint PLFOWS
        {
            readonly get => (_word7 >> 8) & 0x3u;
            set => _word7 = (_word7 & ~(0x3u << 8)) | ((value & 0x3u) << 8);
        }

        internal uint LFOF
        {
            readonly get => (_word7 >> 10) & 0x1fu;
            set => _word7 = (_word7 & ~(0x1fu << 10)) | ((value & 0x1fu) << 10);
        }

        internal uint LFORE
        {
            readonly get => (_word7 >> 15) & 0x1u;
            set => _word7 = (_word7 & ~(0x1u << 15)) | ((value & 0x1u) << 15);
        }

        internal uint ISEL
        {
            readonly get => (_word8 >> 0) & 0xfu;
            set => _word8 = (_word8 & ~(0xfu << 0)) | ((value & 0xfu) << 0);
        }

        internal uint IMXL
        {
            readonly get => (_word8 >> 4) & 0xfu;
            set => _word8 = (_word8 & ~(0xfu << 4)) | ((value & 0xfu) << 4);
        }

        internal uint DIPAN
        {
            readonly get => (_word9 >> 0) & 0x1fu;
            set => _word9 = (_word9 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint DISDL
        {
            readonly get => (_word9 >> 8) & 0xfu;
            set => _word9 = (_word9 & ~(0xfu << 8)) | ((value & 0xfu) << 8);
        }

        internal uint Q
        {
            readonly get => (_word10 >> 0) & 0x1fu;
            set => _word10 = (_word10 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint LPOFF
        {
            readonly get => (_word10 >> 5) & 0x1u;
            set => _word10 = (_word10 & ~(0x1u << 5)) | ((value & 0x1u) << 5);
        }

        internal uint VOFF
        {
            readonly get => (_word10 >> 6) & 0x1u;
            set => _word10 = (_word10 & ~(0x1u << 6)) | ((value & 0x1u) << 6);
        }

        internal uint TL
        {
            readonly get => (_word10 >> 8) & 0xffu;
            set => _word10 = (_word10 & ~(0xffu << 8)) | ((value & 0xffu) << 8);
        }

        internal uint FLV0
        {
            readonly get => (_word11 >> 0) & 0x1fffu;
            set => _word11 = (_word11 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV1
        {
            readonly get => (_word12 >> 0) & 0x1fffu;
            set => _word12 = (_word12 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV2
        {
            readonly get => (_word13 >> 0) & 0x1fffu;
            set => _word13 = (_word13 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV3
        {
            readonly get => (_word14 >> 0) & 0x1fffu;
            set => _word14 = (_word14 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV4
        {
            readonly get => (_word15 >> 0) & 0x1fffu;
            set => _word15 = (_word15 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FD1R
        {
            readonly get => (_word16 >> 0) & 0x1fu;
            set => _word16 = (_word16 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint FAR
        {
            readonly get => (_word16 >> 8) & 0x1fu;
            set => _word16 = (_word16 & ~(0x1fu << 8)) | ((value & 0x1fu) << 8);
        }

        internal uint FRR
        {
            readonly get => (_word17 >> 0) & 0x1fu;
            set => _word17 = (_word17 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint FD2R
        {
            readonly get => (_word17 >> 8) & 0x1fu;
            set => _word17 = (_word17 & ~(0x1fu << 8)) | ((value & 0x1fu) << 8);
        }
    }

    private enum PcmType
    {
        Pcm16 = 0,
        Pcm8 = 1,
        Adpcm = 2,
        AdpcmStream = 3,
        Noise = 4
    }

    private struct LoopState
    {
        internal uint Lsa;
        internal uint Lea;
        internal uint AlignedLea;
        internal byte Looped;
    }

    private sealed partial class Channel
    {
        internal ChannelCommonData* Ccd;
        internal uint Sa;
        internal uint Ca;
        internal Fp22_10 StepPosition;
        internal uint UpdateRate;
        internal int S0;
        internal int S1;
        internal LoopState Loop;
        internal AdpcmState Adpcm;
        internal uint NoiseState;
        internal VolumeMix VolMix;
        private Action<Channel> _stepAeg = null!;
        private Action<Channel> _stepFeg = null!;
        private Action<Channel> _stepStream = null!;
        private Action<Channel> _stepStreamInitial = null!;
        internal AegEnvelope Aeg;
        internal FegEnvelope Feg;
        internal readonly Lfo Lfo = new();
        internal bool Enabled;
        internal bool Quiet;
        internal int ChannelNumber;

        internal static readonly Action<Channel>[,,] StreamStepLut = new Action<Channel>[5, 2, 2];
        internal static readonly Action<Channel>[] StreamInitialStepLut = new Action<Channel>[5];
        internal static readonly Action<Channel>[] AegStepLut = new Action<Channel>[4];
        internal static readonly Action<Channel>[] FegStepLut = new Action<Channel>[4];

        internal void Init(int channel, byte* registers)
        {
            Ccd = (ChannelCommonData*)(registers + channel * 0x80);
            ChannelNumber = channel;
            Quiet = true;
            for (uint offset = 0; offset < 0x80; offset += 2)
                RegWrite(offset, 2);
            Quiet = false;
            Disable();
        }

        internal void Disable()
        {
            Enabled = false;
            SetAegState(EgState.Release);
            Aeg.SetValue(0x3ff);
            Ca = 0;
        }

        private void Enable() => Enabled = true;

        private int InterpolateSample()
        {
            int fraction = (int)StepPosition.Fp;
            int sample = FPMul(S0, 1024 - fraction, 10);
            sample += FPMul(S1, fraction, 10);
            return sample;
        }

        private int LowPassFilter(int sample)
        {
            if (!Feg.Active)
                return sample;

            const int coefficientBits = 30;
            uint value = Feg.GetValue();
            int exponent = (int)(value >> 9);
            uint mantissa = (value & 0x1ff) | 0x200;
            ulong a0 = ((ulong)mantissa << 30) >> ((15 - exponent) * 2);
            a0 *= (mantissa - 1) / 8;
            a0 >>= 47 - coefficientBits;
            long f = ((long)mantissa << exponent) << (coefficientBits - 25);
            f += Feg.Q * f / 4096;
            long b1 = 128L * 1024 * (1 << (coefficientBits - 16)) - (f + (long)a0);
            long b2 = 64L * 1024 * (1 << (coefficientBits - 16)) - f;
            if (exponent == 0)
                Feg.Fraction = 0;

            long mac = -(long)a0 * sample + b1 * Feg.Previous1 - b2 * Feg.Previous2 - Feg.Fraction;
            sample = (int)(mac >> coefficientBits);
            Feg.Fraction = (int)(((long)sample << coefficientBits) - mac);
            Feg.Previous2 = Feg.Previous1;
            sample = Math.Clamp(sample, -512 * 1024, 512 * 1024 - 1);
            Feg.Previous1 = sample;
            return sample;
        }

        private bool Step(out int left, out int right, out int dsp)
        {
            if (!Enabled)
            {
                left = right = dsp = 0;
                return false;
            }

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

            left = (int)FPMul((long)sample, TlLut[offsetAttenuation + dl], 19);
            right = (int)FPMul((long)sample, TlLut[offsetAttenuation + dr], 19);
            dsp = (int)FPMul((long)sample, TlLut[offsetAttenuation + ds], 15);

#if CLIP_WARN
            Sh4HostRuntime.Verify((short)left == left);
            Sh4HostRuntime.Verify((short)right == right);
            Sh4HostRuntime.Verify((dsp << 12) >> 12 == dsp);
            Sh4HostRuntime.Verify((long)sample * left >= 0);
            Sh4HostRuntime.Verify((long)sample * right >= 0);
            Sh4HostRuntime.Verify((long)sample * dsp >= 0);
#endif

            _stepAeg(this);
            if (Enabled)
            {
                _stepFeg(this);
                _stepStream(this);
                Lfo.Step();
            }
            return true;
        }

        internal void Step(ref int mixLeft, ref int mixRight)
        {
            if (!Step(out int left, out int right, out int dsp))
                return;

            *VolMix.DspOut += dsp;
            if (left + right == 0 && !AicaConfiguration.DspEnabled)
                left = right = dsp >> 4;

            mixLeft += left;
            mixRight += right;
        }

        internal static void StepAll(ref int mixLeft, ref int mixRight)
        {
            foreach (Channel channel in Channels)
                channel.Step(ref mixLeft, ref mixRight);
        }

        internal void SetAegState(EgState state)
        {
            _stepAeg = AegStepLut[(int)state];
            Aeg.State = state;
            if (state == EgState.Release)
                Ccd->KYONB = 0;
        }

        internal void SetFegState(EgState state)
        {
            _stepFeg = FegStepLut[(int)state];
            Feg.State = state;
            if (state == EgState.Attack)
            {
                Feg.SetValue(Ccd->FLV0);
                Feg.Previous1 = 0;
                Feg.Previous2 = 0;
                Feg.Fraction = 0;
            }
        }

        private void KeyOn()
        {
            if (Aeg.State != EgState.Release)
                return;

            Enable();
            SetAegState(EgState.Attack);
            Aeg.SetValue(0x280);
            SetFegState(EgState.Attack);
            Ca = 0;
            StepPosition.Full = 0;
            Loop.Looped = 0;
            Adpcm.Reset(this);
            _stepStreamInitial(this);
            Debug.WriteLine($"[{ChannelNumber}] KEY_ON {StreamNames[Ccd->PCMS]} @ {44100.0 * UpdateRate / 1024:g} Hz, loop {Ccd->LPCTL} - AEG AR {Ccd->AR} DC1R {Ccd->D1R} DC2V {Ccd->DL << 5} DC2R {Ccd->D2R} RR {Ccd->RR} - KRS {Ccd->KRS} OCT {Ccd->OCT} FNS {Ccd->FNS} - SA {Sa:x} LSA {Ccd->LSA:x} LEA {Ccd->LEA:x}");
        }

        private void KeyOff()
        {
            if (Aeg.State == EgState.Release)
                return;
            Debug.WriteLine($"[{ChannelNumber}] KEY_OFF -> Release");
            SetAegState(EgState.Release);
            SetFegState(EgState.Release);
        }

        internal void UpdateStreamStep()
        {
            PcmType format = (PcmType)Ccd->PCMS;
            if (Ccd->SSCTL != 0)
                format = PcmType.Noise;

            _stepStream = StreamStepLut[(int)format, (int)Ccd->LPCTL, (int)Ccd->LPSLNK];
            _stepStreamInitial = StreamInitialStepLut[(int)format];
        }

        private void UpdateSa()
        {
            Sa = (Ccd->SA_hi << 16) | Ccd->SA_low;
            if (Ccd->PCMS == (uint)PcmType.Pcm16)
                Sa &= ~1u;
        }

        internal void UpdateLoop()
        {
            Loop.Lsa = Ccd->LSA;
            Loop.Lea = Ccd->LEA;
            Loop.AlignedLea = (Loop.Lea + 3) & ~3u;
        }

        private uint EffectiveEnvelopeRate(uint rate)
        {
            uint effectiveRate = rate * 2;
            if (Ccd->KRS < 0xf)
            {
                effectiveRate += (Ccd->FNS >> 9) & 1;
                effectiveRate += (uint)Math.Max(0, ((int)Ccd->KRS + ((int)Ccd->OCT ^ 8) - 8) * 2);
            }
            return Math.Min(effectiveRate, 0x3fu);
        }

        internal void UpdateAeg()
        {
            Aeg.AttackRate = AegAttackSamples[EffectiveEnvelopeRate(Ccd->AR)];
            Aeg.Decay1Rate = AegDsrSamples[EffectiveEnvelopeRate(Ccd->D1R)];
            Aeg.Decay2Value = Ccd->DL << 5;
            Aeg.Decay2Rate = AegDsrSamples[EffectiveEnvelopeRate(Ccd->D2R)];
            Aeg.ReleaseRate = AegDsrSamples[EffectiveEnvelopeRate(Ccd->RR)];
        }

        internal void UpdatePitch()
        {
            int octave = (int)Ccd->OCT;
            uint rate = 1024 | Ccd->FNS;
            if ((octave & 8) != 0)
                rate >>= 16 - octave;
            else
                rate <<= octave;
            UpdateRate = rate;
        }

        internal void UpdateLfo(bool derivedState)
        {
            Lfo.AlfoType = (LfoType)Ccd->ALFOWS;
            Lfo.PlfoType = (LfoType)Ccd->PLFOWS;
            if (Lfo.AlfoType == LfoType.Random && Lfo.PlfoType == LfoType.Random)
            {
                Lfo.SetStartValue(1);
                Lfo.Counter = 1;
            }
            else
            {
                int n = (int)Ccd->LFOF;
                int s = n >> 2;
                int m = (~n) & 3;
                int g = 128 >> s;
                int l = (g - 1) << 2;
                int o = l + g * (m + 1);
                Lfo.SetStartValue((uint)o);
                if (!derivedState)
                    Lfo.Counter = (uint)o;
            }

            Lfo.AlfoShift = (byte)(8 - Ccd->ALFOS);
            Lfo.AlfoCalc = AicaSoundGenerator.Lfo.AlfoWaveCalc[Ccd->ALFOWS];
            Lfo.PlfoCalc = AicaSoundGenerator.Lfo.PlfoWaveCalc[Ccd->PLFOWS];
            Lfo.PlfoScale = Ccd->PLFOS;

            if (Ccd->LFORE != 0 && !derivedState)
                Lfo.Reset();
            else
            {
                Lfo.AlfoCalc(Lfo);
                Lfo.PlfoCalc(Lfo);
            }
            if (Ccd->ALFOS != 0)
                Debug.WriteLine($"[{ChannelNumber}] ALFO LFOF {Ccd->LFOF} wave {Ccd->ALFOWS} scale {Ccd->ALFOS}");
            if (Ccd->PLFOS != 0)
                Debug.WriteLine($"[{ChannelNumber}] PLFO LFOF {Ccd->LFOF} wave {Ccd->PLFOWS} scale {Ccd->PLFOS}");
        }

        internal void UpdateDspMix()
        {
            VolMix.DspOut = ((AicaDsp.DspState*)AicaDsp.StateAddress)->MIXS + Ccd->ISEL;
        }

        internal void UpdateAttenuations()
        {
            uint total = Ccd->VOFF != 0 ? 0 : Ccd->TL;
            uint full = total + SendLevel[Ccd->DISDL];
            uint pan = full + SendLevel[(~Ccd->DIPAN) & 0xf];
            if ((Ccd->DIPAN & 0x10) != 0)
            {
                VolMix.DlAtt = full;
                VolMix.DrAtt = pan;
            }
            else
            {
                VolMix.DlAtt = pan;
                VolMix.DrAtt = full;
            }
            VolMix.DspAtt = total + SendLevel[Ccd->IMXL];
        }

        internal void UpdateFeg()
        {
            Feg.Active = Ccd->LPOFF == 0
                && (Ccd->FLV0 < 0x1ff8 || Ccd->FLV1 < 0x1ff8
                    || Ccd->FLV2 < 0x1ff8 || Ccd->FLV3 < 0x1ff8
                    || Ccd->FLV4 < 0x1ff8 || Ccd->Q != 4);
            if (!Feg.Active)
                return;
            if (!Quiet)
                Debug.WriteLine($"FEG active channel {ChannelNumber} Q {Ccd->Q} FLV: {Ccd->FLV0:D4} {Ccd->FLV1:D4} {Ccd->FLV2:D4} {Ccd->FLV3:D4} {Ccd->FLV4:D4} AR {Ccd->FAR:D2} FD1R {Ccd->FD1R:D2} FD2R {Ccd->FD2R:D2} FRR {Ccd->FRR:D2}");
            Feg.Q = QTable[Ccd->Q];
            Feg.AttackRate = FegSamples[EffectiveEnvelopeRate(Ccd->FAR)];
            Feg.Decay1Rate = FegSamples[EffectiveEnvelopeRate(Ccd->FD1R)];
            Feg.Decay2Rate = FegSamples[EffectiveEnvelopeRate(Ccd->FD2R)];
            Feg.ReleaseRate = FegSamples[EffectiveEnvelopeRate(Ccd->FRR)];
        }

        internal void RegWrite(uint offset, int size)
        {
            switch (offset)
            {
                case 0x00:
                case 0x01:
                    UpdateStreamStep();
                    if (offset == 0 || size == 2)
                        UpdateSa();
                    if ((offset == 1 || size == 2) && Ccd->KYONEX != 0)
                    {
                        Ccd->KYONEX = 0;
                        foreach (Channel channel in Channels)
                        {
                            if (channel.Ccd->KYONB != 0)
                                channel.KeyOn();
                            else
                                channel.KeyOff();
                        }
                    }
                    break;

                case 0x04:
                case 0x05:
                    UpdateSa();
                    break;

                case 0x08:
                case 0x09:
                case 0x0C:
                case 0x0D:
                    UpdateLoop();
                    break;

                case 0x10:
                case 0x11:
                    UpdateAeg();
                    break;

                case 0x14:
                case 0x15:
                    UpdateStreamStep();
                    UpdateAeg();
                    break;

                case 0x18:
                case 0x19:
                    UpdatePitch();
                    UpdateAeg();
                    UpdateFeg();
                    break;

                case 0x1C:
                case 0x1D:
                    UpdateLfo(false);
                    break;

                case 0x20:
                    UpdateDspMix();
                    UpdateAttenuations();
                    break;

                case 0x24:
                case 0x25:
                    UpdateAttenuations();
                    break;

                case 0x28:
                case 0x29:
                    if (size == 2 || offset == 0x28)
                        UpdateFeg();
                    UpdateAttenuations();
                    break;

                case 0x2C:
                case 0x2D:
                case 0x30:
                case 0x31:
                case 0x34:
                case 0x35:
                case 0x38:
                case 0x39:
                case 0x3C:
                case 0x3D:
                case 0x40:
                case 0x41:
                case 0x44:
                case 0x45:
                    UpdateFeg();
                    break;
            }
        }

        internal static void InitAll()
        {
            for (int index = 0; index < Channels.Length; index++)
                Channels[index].Init(index, AicaMemory.Registers);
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
