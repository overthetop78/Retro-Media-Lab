namespace RetroMediaLab.Chips.Common.Checksums;

/// <summary>Division polynomiale 32 bits, bit de poids fort en premier, sans reflexion ni XOR final.</summary>
public static class Crc32Msb
{
    private const int BitsPerByte = 8;
    private const int HighByteShift = 24;
    private const uint HighBit = 0x80000000u;

    public static void FillTable(uint[] table, uint polynomial)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (table.Length != 1 << BitsPerByte) throw new ArgumentException(nameof(table));
        for (int value = 0; value < table.Length; value++)
        {
            uint residue = (uint)value << HighByteShift;
            for (int bit = 0; bit < BitsPerByte; bit++)
                residue = (residue << 1) ^ ((residue & HighBit) != 0 ? polynomial : 0u);
            table[value] = residue;
        }
    }

    public static uint AdvanceByte(uint residue, byte value, uint[] table) =>
        (residue << BitsPerByte) ^ table[(byte)((residue >> HighByteShift) ^ value)];

    public static uint AdvanceByte(uint residue, byte value, uint polynomial)
    {
        residue ^= (uint)value << HighByteShift;
        for (int bit = 0; bit < BitsPerByte; bit++)
            residue = (residue << 1) ^ ((residue & HighBit) != 0 ? polynomial : 0u);
        return residue;
    }
}
