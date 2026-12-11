namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static bool TryCorrectOneErasure(Span<byte> codeword, int position)
    {
        if ((uint)position >= (uint)codeword.Length) return false;
        CalculateSyndromes(codeword, out byte s0, out byte s1);
        byte weight = EccTables.Exponent[codeword.Length - 1 - position];
        if (s1 != EccMultiply(s0, weight)) return false;
        codeword[position] ^= s0;
        CalculateSyndromes(codeword, out byte check0, out byte check1);
        if ((check0 | check1) == 0) return true;
        codeword[position] ^= s0;
        return false;
    }

    private static bool TryCorrectTwoErasures(Span<byte> codeword, int first, int second)
    {
        if ((uint)first >= (uint)codeword.Length || (uint)second >= (uint)codeword.Length || first == second)
            return false;
        CalculateSyndromes(codeword, out byte s0, out byte s1);
        if ((s0 | s1) == 0) return true;
        byte x = EccTables.Exponent[codeword.Length - 1 - first];
        byte y = EccTables.Exponent[codeword.Length - 1 - second];
        byte denominator = (byte)(x ^ y);
        if (denominator == 0) return false;
        byte error1 = EccDivide((byte)(s1 ^ EccMultiply(s0, y)), denominator);
        byte error2 = (byte)(s0 ^ error1);
        codeword[first] ^= error1;
        codeword[second] ^= error2;
        CalculateSyndromes(codeword, out byte check0, out byte check1);
        if ((check0 | check1) == 0) return true;
        codeword[first] ^= error1;
        codeword[second] ^= error2;
        return false;
    }
}
