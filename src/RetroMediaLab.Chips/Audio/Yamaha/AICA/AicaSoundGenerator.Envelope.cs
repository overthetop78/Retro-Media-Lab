using System.Diagnostics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private enum EgState
    {
        Attack = 0,
        Decay1 = 1,
        Decay2 = 2,
        Release = 3
    }

    private struct AegEnvelope
    {
        internal int Value;
        internal EgState State;
        internal uint AttackRate;
        internal uint Decay1Rate;
        internal uint Decay2Value;
        internal uint Decay2Rate;
        internal uint ReleaseRate;

        internal readonly int GetValue() => Value >> EgStepBits;
        internal void SetValue(uint value) => Value = (int)(value << EgStepBits);
    }

    private struct FegEnvelope
    {
        internal uint Value;
        internal EgState State;
        internal int Previous1;
        internal int Previous2;
        internal int Fraction;
        internal int Q;
        internal uint AttackRate;
        internal uint Decay1Rate;
        internal uint Decay2Rate;
        internal uint ReleaseRate;
        internal bool Active;

        internal readonly uint GetValue() => Value >> EgStepBits;
        internal void SetValue(uint value) => Value = value << EgStepBits;
    }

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
                                Debug.WriteLine($"[{ChannelNumber}]AEG_step : Switching to EG_Decay1");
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
                        Debug.WriteLine($"[{ChannelNumber}]AEG_step : Switching to EG_Decay2");
                        SetAegState(EgState.Decay2);
                    }
                    break;
                case EgState.Decay2:
                    Aeg.Value += unchecked((int)Aeg.Decay2Rate);
                    if (Aeg.GetValue() >= 0x3ff)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]AEG_step : Switching to EG_Release");
                        Aeg.SetValue(0x3ff);
                        SetAegState(EgState.Release);
                    }
                    break;
                case EgState.Release:
                    Aeg.Value += unchecked((int)Aeg.ReleaseRate);
                    if (Aeg.GetValue() >= 0x3ff)
                    {
                        Debug.WriteLine($"[{ChannelNumber}]AEG_step : EG_Release End @ {Aeg.GetValue():x}");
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
                Debug.WriteLine($"[{ChannelNumber}]FEG_step : Switching to next state: {(int)Feg.State + 1} Freq {target >> EgStepBits}");
                SetFegState((EgState)((int)Feg.State + 1));
            }
        }
    }
}
