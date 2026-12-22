using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    internal static ushort Pack(int value)
    {
        int sign = (value >> 23) & 1;
        uint temporary = unchecked((uint)(value ^ (value << 1))) & 0xffffff;
        int exponent = Math.Min(BitOperations.LeadingZeroCount(temporary) - 8, 12);
        value <<= Math.Min(exponent, 11);
        value = (value >> 11) & 0x7ff;
        value |= sign << 15;
        value |= exponent << 11;
        return (ushort)value;
    }

    internal static int Unpack(ushort value) => SampleUnpackTable.Values[value];

    private static class SampleUnpackTable
    {
        internal static readonly int[] Values = Create();
        internal static nint Address
        {
            get { fixed (int* values = Values) return (nint)values; }
        }

        private static int[] Create()
        {
            var values = GC.AllocateArray<int>(ushort.MaxValue + 1, pinned: true);
            for (int value = 0; value < values.Length; value++)
                values[value] = UnpackValue((ushort)value);
            return values;
        }
    }

    private static int UnpackValue(ushort value)
    {
        int sign = (value >> 15) & 1;
        int exponent = (value >> 11) & 0xf;
        int mantissa = value & 0x7ff;
        int unpacked = mantissa << 11;
        unpacked |= sign << 22;
        if (exponent > 11)
            exponent = 11;
        else
            unpacked ^= 1 << 22;
        unpacked |= sign << 23;
        unpacked <<= 8;
        unpacked >>= 8;
        unpacked >>= exponent;
        return unpacked;
    }
}
