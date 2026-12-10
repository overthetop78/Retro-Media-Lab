using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

/// <summary>Reports stored CD integrity fields without repairing or replacing any bytes.</summary>
public sealed record OpticalSectorIntegrity(bool? EdcValid, bool? EccValid, int? XaForm)
{
    public static OpticalSectorIntegrity Analyze(OpticalTrackMode mode, ReadOnlySpan<byte> stored)
    {
        if (mode == OpticalTrackMode.Mode1Raw2352 && stored.Length >= 2352)
            return new(OpticalSectorEdc.Verify(stored[..2064], stored.Slice(2064, 4)), OpticalSectorEcc.Verify(stored), null);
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
            ? null : OpticalSectorEdc.Verify(sector[..edcOffset], sector.Slice(edcOffset, 4));
        bool? ecc = null;
        if (!form2)
        {
            Span<byte> raw = stackalloc byte[2352];
            raw.Clear();
            raw[15] = 2;
            sector.CopyTo(raw[16..]);
            ecc = OpticalSectorEcc.Verify(raw);
        }
        return new(edc, ecc, form2 ? 2 : 1);
    }

}
