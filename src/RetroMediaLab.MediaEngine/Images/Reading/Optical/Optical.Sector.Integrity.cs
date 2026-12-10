using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Formats.Common.Chd;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

/// <summary>Reports stored CD integrity fields without repairing or replacing any bytes.</summary>
public sealed record OpticalSectorIntegrity(bool? EdcValid, bool? EccValid, int? XaForm)
{
    private static readonly uint[] EdcTable = CreateEdcTable();

    public static OpticalSectorIntegrity Analyze(OpticalTrackMode mode, ReadOnlySpan<byte> stored)
    {
        if (mode == OpticalTrackMode.Mode1Raw2352 && stored.Length >= 2352)
            return new(CheckEdc(stored[..2064], stored.Slice(2064, 4)), ChdContainer.VerifyEcc(stored), null);
        if (mode is not (OpticalTrackMode.Mode2Raw2352 or OpticalTrackMode.Mode2Data2336 or OpticalTrackMode.Mode2FormMixData2336))
            return new(null, null, null);
        int offset = mode == OpticalTrackMode.Mode2Raw2352 ? 16 : 0;
        if (stored.Length < offset + 2336)
            return new(null, null, null);
        var sector = stored.Slice(offset, 2336);
        if (!sector[..4].SequenceEqual(sector.Slice(4, 4)))
            return new(null, null, null); // Formless Mode 2 has no XA integrity fields.
        bool form2 = (sector[2] & 0x20) != 0;
        int edcOffset = form2 ? 2332 : 2056;
        bool? edc = form2 && BinaryPrimitives.ReadUInt32LittleEndian(sector[edcOffset..]) == 0
            ? null : CheckEdc(sector[..edcOffset], sector.Slice(edcOffset, 4));
        bool? ecc = null;
        if (!form2)
        {
            Span<byte> raw = stackalloc byte[2352];
            raw.Clear();
            raw[15] = 2;
            sector.CopyTo(raw[16..]);
            ecc = ChdContainer.VerifyEcc(raw);
        }
        return new(edc, ecc, form2 ? 2 : 1);
    }

    private static bool CheckEdc(ReadOnlySpan<byte> data, ReadOnlySpan<byte> expected)
    {
        uint edc = 0;
        foreach (byte value in data)
            edc = (edc >> 8) ^ EdcTable[(edc ^ value) & 0xff];
        return edc == BinaryPrimitives.ReadUInt32LittleEndian(expected);
    }

    private static uint[] CreateEdcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
                value = (value >> 1) ^ ((value & 1) != 0 ? 0xd8018001u : 0);
            table[i] = value;
        }
        return table;
    }
}
