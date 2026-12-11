namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static void CalculateSyndromes(ReadOnlySpan<byte> codeword, out byte s0, out byte s1)
    {
        byte a = 0, b = 0;
        foreach (byte value in codeword)
        {
            a ^= value;
            b = (byte)(EccMultiply(b, EccGenerator) ^ value);
        }
        s0 = a;
        s1 = b;
    }
}
