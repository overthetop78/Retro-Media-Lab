namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        private int LowPassFilter(int sample)
        {
            if (!Feg.Active)
                return sample;

            uint value = Feg.GetValue();
            if (!Feg.CoefficientsValid || Feg.CachedValue != value || Feg.CachedQ != Feg.Q)
                UpdateFilterCoefficients(value);
            if (Feg.Exponent == 0)
                Feg.Fraction = 0;

            long mac = -Feg.A0 * sample + Feg.B1 * Feg.Previous1 - Feg.B2 * Feg.Previous2 - Feg.Fraction;
            sample = (int)(mac >> FilterCoefficientBits);
            Feg.Fraction = (int)(((long)sample << FilterCoefficientBits) - mac);
            Feg.Previous2 = Feg.Previous1;
            sample = Math.Clamp(sample, FilterSampleMinimum, FilterSampleMaximum);
            Feg.Previous1 = sample;
            return sample;
        }
        private void UpdateFilterCoefficients(uint value)
        {
            int exponent = (int)(value >> FilterMantissaBits);
            uint mantissa = (value & FilterMantissaMask) | FilterMantissaImplicitBit;
            ulong a0 = ((ulong)mantissa << FilterCoefficientBits) >> ((FilterExponentMaximum - exponent) * 2);
            a0 *= (mantissa - 1) / FilterMantissaScaleDivisor;
            a0 >>= FilterSquaredCoefficientShift - FilterCoefficientBits;
            long f = ((long)mantissa << exponent) << (FilterCoefficientBits - FilterFrequencyInputBits);
            f += Feg.Q * f / FilterResonanceScale;
            long b1 = FilterFeedback1Unity - (f + (long)a0);
            long b2 = FilterFeedback2Unity - f;
            Feg.A0 = (long)a0;
            Feg.B1 = b1;
            Feg.B2 = b2;
            Feg.Exponent = exponent;
            Feg.CachedValue = value;
            Feg.CachedQ = Feg.Q;
            Feg.CoefficientsValid = true;
        }
    }
}
