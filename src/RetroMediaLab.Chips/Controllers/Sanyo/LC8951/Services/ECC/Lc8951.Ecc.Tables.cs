using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static class EccTables
    {
        internal static readonly byte[] Exponent = new byte[EccFieldSize * EccExponentCopies];
        internal static readonly byte[] Logarithm = new byte[EccFieldSize];

        static EccTables()
        {
            int value = 1;
            for (int i = 0; i < EccFieldOrder; i++)
            {
                Exponent[i] = (byte)value;
                Logarithm[value] = (byte)i;
                value <<= 1;
                if ((value & EccFieldSize) != 0) value ^= EccPrimitivePolynomial;
            }
            for (int i = EccFieldOrder; i < Exponent.Length; i++)
                Exponent[i] = Exponent[i - EccFieldOrder];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte EccMultiply(byte a, byte b)
    {
        if (a == 0 || b == 0) return 0;
        return EccTables.Exponent[EccTables.Logarithm[a] + EccTables.Logarithm[b]];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte EccDivide(byte a, byte b)
    {
        if (b == 0) throw new DivideByZeroException();
        if (a == 0) return 0;
        return EccTables.Exponent[EccTables.Logarithm[a] - EccTables.Logarithm[b] + EccFieldOrder];
    }
}
