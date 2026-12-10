using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

internal static class OpticalSectorEcc
{
    private const int Gf8PrimitivePolynomial = 0x11D;
    private const int HeaderOffset = 12;
    private const int PParityOffset = 2076;
    private const int QParityOffset = 2248;
    private static readonly ushort[] CoefficientProducts = CreateCoefficientProducts();
    private static readonly byte[] Backward = CreateBackward();

    private static byte[] CreateBackward()
    {
        var backward = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            int value = i << 1;
            if ((value & 0x100) != 0) value ^= Gf8PrimitivePolynomial;
            backward[i ^ value] = (byte)i;
        }
        return backward;
    }

    private static ushort[] CreateCoefficientProducts()
    {
        Span<byte> logarithms = stackalloc byte[256];
        Span<byte> inverseLogarithms = stackalloc byte[256];
        logarithms.Clear();
        inverseLogarithms.Clear();
        int value = 1;
        for (int log = 0; log < 255; log++)
        {
            logarithms[value] = (byte)log;
            inverseLogarithms[log] = (byte)value;
            value <<= 1;
            if ((value & 0x100) != 0)
                value ^= Gf8PrimitivePolynomial;
        }

        Span<byte> coefficient0 = stackalloc byte[45];
        Span<byte> coefficient1 = stackalloc byte[45];
        for (int j = 0; j < 45; j++)
            coefficient1[j] = (byte)(inverseLogarithms[44 - j] ^ 1);
        for (int j = 0; j < 45; j++)
            coefficient1[j] = Divide(coefficient1[j], coefficient1[43], logarithms, inverseLogarithms);
        for (int j = 0; j < 45; j++)
            coefficient0[j] = (byte)(1 ^ Divide(inverseLogarithms[44 - j], inverseLogarithms[1], logarithms, inverseLogarithms));
        for (int j = 0; j < 45; j++)
            coefficient0[j] = Divide(coefficient0[j], coefficient0[44], logarithms, inverseLogarithms);

        var products = new ushort[43 * 256];
        for (int j = 0; j < 43; j++)
        {
            for (int i = 1; i < 256; i++)
            {
                int c = logarithms[i] + logarithms[coefficient0[j]];
                if (c >= 255) c -= 255;
                products[(j << 8) + i] = inverseLogarithms[c];

                c = logarithms[i] + logarithms[coefficient1[j]];
                if (c >= 255) c -= 255;
                products[(j << 8) + i] |= (ushort)(inverseLogarithms[c] << 8);
            }
        }

        return products;
    }

    private static byte Divide(byte a, byte b, ReadOnlySpan<byte> logarithms, ReadOnlySpan<byte> inverseLogarithms)
    {
        if (a == 0)
            return 0;

        int difference = logarithms[a] - logarithms[b];
        if (difference < 0)
            difference += 255;
        return inverseLogarithms[difference];
    }

    internal static void Generate(Span<byte> sector)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(
            sector.Length, 2352);

        bool xa = sector[15] == 2;

        Span<byte> header = stackalloc byte[4];

        if (xa)
        {
            sector.Slice(12, 4).CopyTo(header);
            sector.Slice(12, 4).Clear();
        }

        try
        {
            if (Avx2.IsSupported)
                GeneratePAvx2(sector);
            else
                GeneratePScalar(sector, 0);

            GenerateQ(sector);
        }
        finally
        {
            if (xa)
                header.CopyTo(sector[12..]);
        }
    }

    private static void GeneratePScalar(Span<byte> sector, int firstColumn)
    {
        int sourceStart = HeaderOffset + firstColumn;
        int parity1 = PParityOffset + firstColumn;
        int parity0 = PParityOffset + 2 * 43 + firstColumn;
        for (int i = firstColumn / 2; i <= 42; i++)
        {
            int source = sourceStart;
            int low = 0;
            int high = 0;
            for (int j = 19; j <= 42; j++)
            {
                int row = j << 8;
                low ^= CoefficientProducts[row + sector[source]];
                high ^= CoefficientProducts[row + sector[source + 1]];
                source += 2 * 43;
            }

            sector[parity0] = unchecked((byte)low);
            sector[parity0 + 1] = unchecked((byte)high);
            sector[parity1] = (byte)(low >> 8);
            sector[parity1 + 1] = (byte)(high >> 8);
            parity0 += 2;
            parity1 += 2;
            sourceStart += 2;
        }
    }

    private static void GenerateQ(Span<byte> sector)
    {
        int sourceStart = HeaderOffset;
        int parity1 = QParityOffset;
        int parity0 = QParityOffset + 2 * 26;
        for (int i = 0; i <= 25; i++)
        {
            int source = sourceStart;
            int low = 0;
            int high = 0;
            for (int j = 0; j <= 42; j++)
            {
                int row = j << 8;
                low ^= CoefficientProducts[row + sector[source]];
                high ^= CoefficientProducts[row + sector[source + 1]];
                source += 2 * 44;
                if (source >= QParityOffset)
                    source -= 2 * 1118;
            }

            sector[parity0] = unchecked((byte)low);
            sector[parity0 + 1] = unchecked((byte)high);
            sector[parity1] = (byte)(low >> 8);
            sector[parity1 + 1] = (byte)(high >> 8);
            parity0 += 2;
            parity1 += 2;
            sourceStart += 2 * 43;
        }
    }

    private static Vector256<byte> MultiplyByTwo(
        Vector256<byte> value)
    {
        Vector256<byte> mask = Avx2.CompareGreaterThan(
            Vector256<sbyte>.Zero,
            value.AsSByte()).AsByte();

        return Avx2.Xor(
            Avx2.Add(value, value),
            Avx2.And(mask, Vector256.Create((byte)0x1D)));
    }

    private static void GeneratePAvx2(Span<byte> sector)
    {
        Span<byte> temporary = stackalloc byte[32];

        for (int block = 0; block < 3; block++)
        {
            int column = block == 2 ? 54 : block * 32;
            Vector256<byte> a = Vector256<byte>.Zero;
            Vector256<byte> b = Vector256<byte>.Zero;

            for (int row = 0; row < 24; row++)
            {
                Vector256<byte> value =
                    Vector256.LoadUnsafe(
                        ref sector[12 + row * 86 + column]);

                a = MultiplyByTwo(Avx2.Xor(a, value));
                b = Avx2.Xor(b, value);
            }

            Vector256<byte> result =
                Avx2.Xor(MultiplyByTwo(a), b);

            result.CopyTo(temporary);

            for (int i = 0; i < 32; i++)
                temporary[i] = Backward[temporary[i]];

            a = Vector256.LoadUnsafe(ref temporary[0]);

            a.CopyTo(sector.Slice(2076 + column, 32));

            Avx2.Xor(a, b).CopyTo(
                sector.Slice(2162 + column, 32));
        }

    }

    internal static bool Verify(ReadOnlySpan<byte> sector)
    {
        if (sector.Length < 2352)
            return false;

        Span<byte> reconstructed = stackalloc byte[2352];

        sector[..2352].CopyTo(reconstructed);

        Generate(reconstructed);

        return sector.Slice(2076, 276).SequenceEqual(
            reconstructed.Slice(2076, 276));
    }
}
