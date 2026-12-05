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
        private int LowPassFilter(int sample)
        {
            if (!Feg.Active)
                return sample;

            const int coefficientBits = 30;
            uint value = Feg.GetValue();
            if (!Feg.CoefficientsValid || Feg.CachedValue != value || Feg.CachedQ != Feg.Q)
                UpdateFilterCoefficients(value);
            if (Feg.Exponent == 0)
                Feg.Fraction = 0;

            long mac = -Feg.A0 * sample + Feg.B1 * Feg.Previous1 - Feg.B2 * Feg.Previous2 - Feg.Fraction;
            sample = (int)(mac >> coefficientBits);
            Feg.Fraction = (int)(((long)sample << coefficientBits) - mac);
            Feg.Previous2 = Feg.Previous1;
            sample = Math.Clamp(sample, -512 * 1024, 512 * 1024 - 1);
            Feg.Previous1 = sample;
            return sample;
        }
        private void UpdateFilterCoefficients(uint value)
        {
            const int coefficientBits = 30;
            int exponent = (int)(value >> 9);
            uint mantissa = (value & 0x1ff) | 0x200;
            ulong a0 = ((ulong)mantissa << 30) >> ((15 - exponent) * 2);
            a0 *= (mantissa - 1) / 8;
            a0 >>= 47 - coefficientBits;
            long f = ((long)mantissa << exponent) << (coefficientBits - 25);
            f += Feg.Q * f / 4096;
            long b1 = 128L * 1024 * (1 << (coefficientBits - 16)) - (f + (long)a0);
            long b2 = 64L * 1024 * (1 << (coefficientBits - 16)) - f;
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
