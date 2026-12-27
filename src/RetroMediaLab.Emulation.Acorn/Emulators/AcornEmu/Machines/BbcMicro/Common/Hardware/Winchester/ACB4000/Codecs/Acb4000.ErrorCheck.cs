using System.Buffers.Binary;
using System.Numerics;
using Acb4000ErrorCheckConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ErrorCheckConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Contrôle de champ et correction de rafale, sans modifier les pistes ni posséder le tampon du contrôleur.</summary>
public static partial class Acb4000ErrorCheck
{
    private static readonly uint[] Table = CreateTable();

    public static uint Compute(ReadOnlySpan<byte> bytes, uint polynomial = Acb4000ErrorCheckConstants.Polynomial)
    {
        var residue = Acb4000ErrorCheckConstants.InitialValue;
        if (polynomial == Acb4000ErrorCheckConstants.Polynomial)
        {
            foreach (var value in bytes) residue = Crc32Msb.AdvanceByte(residue, value, Table);
        }
        else
        {
            foreach (var value in bytes) residue = Crc32Msb.AdvanceByte(residue, value, polynomial);
        }
        return residue;
    }

    /// <summary>Complète les quatre derniers octets réservés au contrôle, fort d'abord.</summary>
    public static void Write(Span<byte> record, uint polynomial = Acb4000ErrorCheckConstants.Polynomial)
    {
        if (record.Length < Acb4000ErrorCheckConstants.CheckByteCount) throw new ArgumentException(nameof(record));
        BinaryPrimitives.WriteUInt32BigEndian(record[^Acb4000ErrorCheckConstants.CheckByteCount..], Compute(record[..^Acb4000ErrorCheckConstants.CheckByteCount], polynomial));
    }

    /// <summary>Vrai pour un champ intact ou corrigé ; un échec conserve exactement les octets reçus.</summary>
    public static bool TryCorrect(Span<byte> record, out Acb4000ErrorCorrection correction, uint polynomial = Acb4000ErrorCheckConstants.Polynomial)
    {
        if (record.Length < Acb4000ErrorCheckConstants.CheckByteCount || record.Length > Acb4000ErrorCheckConstants.MaximumRecordLength)
            throw new ArgumentOutOfRangeException(nameof(record));
        correction = default;
        var residue = Compute(record, polynomial);
        if (residue == Acb4000ErrorCheckConstants.InitialValue) return true;
        // Compute inclut les 32 décalages de l'augmentation du message par le contrôle.
        var shifted = residue;
        for (var bit = 0; bit < Acb4000ErrorCheckConstants.CheckBitCount; bit++) shifted = ReverseShift(shifted, polynomial);
        var recordBits = record.Length * Acb4000ErrorCheckConstants.BitsPerByte;
        var found = false;
        var foundTail = 0;
        uint foundPattern = 0;
        for (var tail = 0; tail < recordBits; tail++)
        {
            if (shifted is > 0 and <= Acb4000ErrorCheckConstants.BurstMask)
            {
                var trailing = BitOperations.TrailingZeroCount(shifted);
                var pattern = shifted >> trailing;
                var normalizedTail = tail + trailing;
                var width = BitOperations.Log2(pattern) + 1;
                if (normalizedTail + width <= recordBits)
                {
                    if (found && (foundTail != normalizedTail || foundPattern != pattern)) return false;
                    found = true;
                    foundTail = normalizedTail;
                    foundPattern = pattern;
                }
            }
            shifted = ReverseShift(shifted, polynomial);
        }
        if (!found) return false;
        Apply(record, foundTail, foundPattern);
        if (Compute(record, polynomial) != Acb4000ErrorCheckConstants.InitialValue)
        {
            Apply(record, foundTail, foundPattern);
            return false;
        }
        var bitCount = BitOperations.Log2(foundPattern) + 1;
        correction = new(recordBits - foundTail - bitCount, bitCount, (byte)foundPattern);
        return true;
    }

    private static uint ReverseShift(uint value, uint polynomial) => (value & 1) == 0 ? value >> 1
        : ((value ^ polynomial) >> 1) | Acb4000ErrorCheckConstants.HighBit;

    private static void Apply(Span<byte> record, int tail, uint pattern)
    {
        for (var bit = 0; bit < Acb4000ErrorCheckConstants.MaximumBurstBits; bit++)
        {
            if ((pattern & (1U << bit)) == 0) continue;
            var position = record.Length * Acb4000ErrorCheckConstants.BitsPerByte - 1 - tail - bit;
            record[position / Acb4000ErrorCheckConstants.BitsPerByte] ^= (byte)(1 << (Acb4000ErrorCheckConstants.BitsPerByte - 1 - position % Acb4000ErrorCheckConstants.BitsPerByte));
        }
    }

    private static uint[] CreateTable()
    {
        var table = new uint[1 << Acb4000ErrorCheckConstants.BitsPerByte];
        Crc32Msb.FillTable(table, Acb4000ErrorCheckConstants.Polynomial);
        return table;
    }
    private static partial class Crc32Msb
    {
        public static void FillTable(uint[] table, uint polynomial)
        {
            ArgumentNullException.ThrowIfNull(table);
            if (table.Length != 1 << BitsPerByte) throw new ArgumentException(null, nameof(table));
            table[0] = 0;
            for (int value = 1; value < table.Length; value++)
            {
                uint residue = table[value >> 1];
                // F(2n) = step(F(n)); F(2n + 1) = F(2n) XOR polynomial.
                table[value] = (residue << 1)
                    ^ ((residue & HighBit) != 0 ? polynomial : 0u)
                    ^ ((value & 1) != 0 ? polynomial : 0u);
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

}
