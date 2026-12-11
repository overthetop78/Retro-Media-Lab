namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static class EdcTables
    {
        internal static readonly uint[] Values = Create();

        private static uint[] Create()
        {
            uint[] table = new uint[EdcTableSize];
            for (uint i = 0; i < table.Length; i++)
            {
                uint value = i;
                for (int bit = 0; bit < ByteBits; bit++)
                    value = (value >> 1) ^ ((value & 1) != 0 ? EdcPolynomial : 0u);
                table[i] = value;
            }
            return table;
        }
    }
}
