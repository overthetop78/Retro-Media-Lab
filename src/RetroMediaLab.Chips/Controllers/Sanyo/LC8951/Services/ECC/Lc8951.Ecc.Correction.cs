namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static bool TryCorrectSingleSymbol(Span<byte> codeword)
        => TryCorrectSingleSymbol(codeword, out _);

    private static bool TryCorrectSingleSymbol(Span<byte> codeword, out int correctedPosition)
    {
        correctedPosition = -1;
        CalculateSyndromes(codeword, out byte s0, out byte s1);
        if ((s0 | s1) == 0) return true;
        if (s0 == 0 || s1 == 0) return false;
        byte locator = EccDivide(s1, s0);
        int position = codeword.Length - 1 - EccTables.Logarithm[locator];
        if ((uint)position >= (uint)codeword.Length) return false;
        codeword[position] ^= s0;
        CalculateSyndromes(codeword, out byte check0, out byte check1);
        if ((check0 | check1) == 0)
        {
            correctedPosition = position;
            return true;
        }
        codeword[position] ^= s0;
        return false;
    }
}
