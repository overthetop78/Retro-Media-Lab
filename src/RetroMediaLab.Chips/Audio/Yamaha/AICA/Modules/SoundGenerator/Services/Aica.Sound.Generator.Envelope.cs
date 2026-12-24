using System.Diagnostics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void AegStep(EgState state)
        {
            switch (state)
            {
                case EgState.Attack:
                    if (Aeg.AttackRate != 0)
                    {
                        Aeg.Value = unchecked((int)((ulong)Aeg.Value - ((((ulong)Aeg.Value << AegAttackShift) / Aeg.AttackRate) + 1)));
                        if (Aeg.GetValue() <= 0)
                        {
                            if (Ccd->LPSLNK == 0)
                            {
                                Debug.WriteLine($"[{ChannelNumber}]AEG_step : AEG {(int)EgState.Decay1}");
                                SetAegState(EgState.Decay1);
                            }
                            Aeg.SetValue(0);
                        }
                    }
                    break;
                case EgState.Decay1:
                    Aeg.Value += unchecked((int)Aeg.Decay1Rate);
                    if (unchecked((uint)Aeg.GetValue()) >= Aeg.Decay2Value)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]AEG_step : AEG {(int)EgState.Decay2}");
                        SetAegState(EgState.Decay2);
                    }
                    break;
                case EgState.Decay2:
                    Aeg.Value += unchecked((int)Aeg.Decay2Rate);
                    if (Aeg.GetValue() >= AegMaximumAttenuation)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]AEG_step : AEG {(int)EgState.Release}");
                        Aeg.SetValue(AegMaximumAttenuation);
                        SetAegState(EgState.Release);
                    }
                    break;
                case EgState.Release:
                    Aeg.Value += unchecked((int)Aeg.ReleaseRate);
                    if (Aeg.GetValue() >= AegMaximumAttenuation)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]AEG_step : AEG {(int)EgState.Release} @ {Aeg.GetValue():x}");
                        Disable();
                    }
                    break;
            }
        }

        internal void FegStep(EgState state)
        {
            if (!Feg.Active)
                return;

            uint delta = 0;
            uint target = 0;
            switch (state)
            {
                case EgState.Attack:
                    delta = Feg.AttackRate;
                    target = Ccd->FLV1;
                    break;
                case EgState.Decay1:
                    delta = Feg.Decay1Rate;
                    target = Ccd->FLV2;
                    break;
                case EgState.Decay2:
                    delta = Feg.Decay2Rate;
                    target = Ccd->FLV3;
                    break;
                case EgState.Release:
                    delta = Feg.ReleaseRate;
                    target = Ccd->FLV4;
                    break;
            }

            target <<= EgStepBits;
            if (Feg.Value < target)
            {
                uint maximum = target - Feg.Value;
                if (delta > maximum)
                    delta = maximum;
                Feg.Value += delta;
            }
            else if (Feg.Value > target)
            {
                uint maximum = Feg.Value - target;
                if (delta > maximum)
                    delta = maximum;
                Feg.Value -= delta;
            }
            else if ((int)Feg.State < (int)EgState.Decay2)
            {
                Debug.WriteLine($"[{ChannelNumber}]FEG_step : FEG {(int)Feg.State + 1} FLV {target >> EgStepBits}");
                SetFegState((EgState)((int)Feg.State + 1));
            }
        }
        private uint EffectiveEnvelopeRate(uint rate)
        {
            uint effectiveRate = rate * 2;
            if (Ccd->KRS < EnvelopeKeyRateDisabled)
            {
                effectiveRate += (Ccd->FNS >> 9) & 1;
                effectiveRate += (uint)Math.Max(0, ((int)Ccd->KRS + ((int)Ccd->OCT ^ OctaveSignBit) - OctaveSignBit) * 2);
            }
            return Math.Min(effectiveRate, EnvelopeRateMaximum);
        }

        internal void UpdateAeg()
        {
            Aeg.AttackRate = AegAttackSamples[EffectiveEnvelopeRate(Ccd->AR)];
            Aeg.Decay1Rate = AegDsrSamples[EffectiveEnvelopeRate(Ccd->D1R)];
            Aeg.Decay2Value = Ccd->DL << EnvelopeDecayLevelShift;
            Aeg.Decay2Rate = AegDsrSamples[EffectiveEnvelopeRate(Ccd->D2R)];
            Aeg.ReleaseRate = AegDsrSamples[EffectiveEnvelopeRate(Ccd->RR)];
        }

        internal void UpdateFeg()
        {
            Feg.Active = Ccd->LPOFF == 0
                && (Ccd->FLV0 < FilterBypassLevel || Ccd->FLV1 < FilterBypassLevel
                    || Ccd->FLV2 < FilterBypassLevel || Ccd->FLV3 < FilterBypassLevel
                    || Ccd->FLV4 < FilterBypassLevel || Ccd->Q != FilterBypassResonance);
            if (!Feg.Active)
                return;
            if (!Quiet)
                Debug.WriteLine($"FEG {ChannelNumber} Q {Ccd->Q} FLV: {Ccd->FLV0:D4} {Ccd->FLV1:D4} {Ccd->FLV2:D4} {Ccd->FLV3:D4} {Ccd->FLV4:D4} AR {Ccd->FAR:D2} FD1R {Ccd->FD1R:D2} FD2R {Ccd->FD2R:D2} FRR {Ccd->FRR:D2}");
            Feg.Q = QTable[Ccd->Q];
            Feg.AttackRate = FegSamples[EffectiveEnvelopeRate(Ccd->FAR)];
            Feg.Decay1Rate = FegSamples[EffectiveEnvelopeRate(Ccd->FD1R)];
            Feg.Decay2Rate = FegSamples[EffectiveEnvelopeRate(Ccd->FD2R)];
            Feg.ReleaseRate = FegSamples[EffectiveEnvelopeRate(Ccd->FRR)];
        }

        internal void SetAegState(EgState state, bool initialize = true)
        {
            _stepAeg = AegStepLut[(int)state];
            Aeg.State = state;
            if (initialize && state == EgState.Release)
                Ccd->KYONB = 0;
        }

        internal void SetFegState(EgState state, bool initialize = true)
        {
            _stepFeg = FegStepLut[(int)state];
            Feg.State = state;
            if (initialize && state == EgState.Attack)
            {
                Feg.SetValue(Ccd->FLV0);
                Feg.Previous1 = 0;
                Feg.Previous2 = 0;
                Feg.Fraction = 0;
            }
        }
    }
}
