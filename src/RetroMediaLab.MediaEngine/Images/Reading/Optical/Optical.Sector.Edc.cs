using System.Buffers.Binary;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

internal static class OpticalSectorEdc
{
    private const uint Polynomial = 0xD8018001u;
    private static readonly uint[] Table = CreateTable();

    private static uint[] CreateTable()
    {
        var table = new uint[8 * 256];

        for (int i = 0; i < 256; i++)
        {
            uint value = (uint)i;

            for (int bit = 0; bit < 8; bit++)
            {
                value = (value >> 1) ^
                    ((value & 1) != 0 ? Polynomial : 0u);
            }

            table[i] = value;
        }

        for (int slice = 1; slice < 8; slice++)
        {
            int offset = slice << 8;
            int previous = (slice - 1) << 8;

            for (int i = 0; i < 256; i++)
            {
                uint value = table[previous + i];

                table[offset + i] =
                    (value >> 8) ^ table[value & 0xFF];
            }
        }

        return table;
    }

    internal static uint Calculate(ReadOnlySpan<byte> data)
    {
        uint crc = 0;

        while (data.Length >= 8)
        {
            uint low =
                BinaryPrimitives.ReadUInt32LittleEndian(data) ^ crc;

            uint high =
                BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);

            crc =
                Table[0x700 + (low & 0xFF)] ^
                Table[0x600 + ((low >> 8) & 0xFF)] ^
                Table[0x500 + ((low >> 16) & 0xFF)] ^
                Table[0x400 + (low >> 24)] ^
                Table[0x300 + (high & 0xFF)] ^
                Table[0x200 + ((high >> 8) & 0xFF)] ^
                Table[0x100 + ((high >> 16) & 0xFF)] ^
                Table[high >> 24];

            data = data[8..];
        }

        foreach (byte value in data)
            crc = Table[(crc ^ value) & 0xFF] ^ (crc >> 8);

        return crc;
    }

    internal static bool Verify(
        ReadOnlySpan<byte> data,
        ReadOnlySpan<byte> expected)
    {
        return Calculate(data) ==
            BinaryPrimitives.ReadUInt32LittleEndian(expected);
    }
}
