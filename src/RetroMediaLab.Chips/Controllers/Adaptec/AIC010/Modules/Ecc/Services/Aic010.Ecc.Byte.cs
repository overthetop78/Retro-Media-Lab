using Aic010EccConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants.Aic010EccConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services;

internal sealed partial class Aic010Ecc
{
    private void EnsureByteTable()
    {
        uint polynomial = Polynomial;
        uint[] table = _byteTable ?? new uint[1 << Aic010EccConstants.BitsPerByte];
        Crc32Msb.FillTable(table, polynomial);
        _byteTable = table;
        _tablePolynomial = polynomial;
    }

    private static class Crc32Msb
    {
        public static void FillTable(uint[] table, uint polynomial)
        {
            ArgumentNullException.ThrowIfNull(table);
            if (table.Length != 1 << Aic010EccConstants.BitsPerByte) throw new ArgumentException(null, nameof(table));
            table[0] = 0;
            for (int value = 1; value < table.Length; value++)
            {
                uint residue = table[value >> 1];
                // F(2n) = step(F(n)); F(2n + 1) = F(2n) XOR polynomial.
                table[value] = (residue << 1)
                    ^ ((residue & Aic010EccConstants.HighBit) != 0 ? polynomial : 0u)
                    ^ ((value & 1) != 0 ? polynomial : 0u);
            }
        }

        public static uint AdvanceByte(uint residue, byte value, uint[] table) =>
            (residue << Aic010EccConstants.BitsPerByte) ^ table[(byte)((residue >> Aic010EccConstants.HighByteShift) ^ value)];

    }

}
