using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    internal static ushort Pack(int value)
    {
        int sign = (value >> (DspSampleBits - 1)) & 1;
        uint temporary = unchecked((uint)(value ^ (value << 1))) & DspSampleMask;
        int exponent = Math.Min(BitOperations.LeadingZeroCount(temporary) - DspSamplePaddingBits, (int)DspFloatMaximumExponent);
        value <<= Math.Min(exponent, (int)DspFloatMaximumShift);
        value = (value >> (int)DspFloatMantissaBits) & (int)DspFloatMantissaMask;
        value |= sign << (int)DspFloatSignShift;
        value |= exponent << (int)DspFloatMantissaBits;
        return (ushort)value;
    }

    internal static int Unpack(ushort value) => SampleUnpackTable.Values[value];

    private static int UnpackValue(ushort value)
    {
        int sign = (value >> (int)DspFloatSignShift) & 1;
        int exponent = (value >> (int)DspFloatMantissaBits) & (int)DspFloatExponentMask;
        int mantissa = value & (int)DspFloatMantissaMask;
        int unpacked = mantissa << (int)DspFloatMantissaBits;
        unpacked |= sign << (DspSampleBits - 2);
        if (exponent > (int)DspFloatMaximumShift)
            exponent = (int)DspFloatMaximumShift;
        else
            unpacked ^= 1 << (DspSampleBits - 2);
        unpacked |= sign << (DspSampleBits - 1);
        unpacked <<= DspSamplePaddingBits;
        unpacked >>= DspSamplePaddingBits;
        unpacked >>= exponent;
        return unpacked;
    }
}
