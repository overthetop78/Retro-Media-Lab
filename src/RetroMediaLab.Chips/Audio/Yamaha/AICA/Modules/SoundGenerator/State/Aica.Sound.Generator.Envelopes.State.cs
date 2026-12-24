namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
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
        internal bool CoefficientsValid;
        internal uint CachedValue;
        internal int CachedQ;
        internal long A0, B1, B2;
        internal int Exponent;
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
}
