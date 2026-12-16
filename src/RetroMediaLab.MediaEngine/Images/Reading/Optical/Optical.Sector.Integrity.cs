using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

/// <summary>
/// Reports stored CD integrity fields without
/// repairing or replacing any bytes.
/// </summary>
public sealed record OpticalSectorIntegrity(
    bool? EdcValid,
    bool? EccValid,
    int? XaForm)
{
    public static OpticalSectorIntegrity Analyze(
        OpticalTrackMode mode,
        ReadOnlySpan<byte> stored)
    {
        Analyze(
            mode,
            stored,
            out bool? edc,
            out bool? ecc,
            out int? xaForm);

        return new(edc, ecc, xaForm);
    }

    public static void Analyze(
        OpticalTrackMode mode,
        ReadOnlySpan<byte> stored,
        out bool? edc,
        out bool? ecc,
        out int? xaForm)
    {
        edc = null;
        ecc = null;
        xaForm = null;

        if (mode == OpticalTrackMode.Mode1Raw2352
            && stored.Length >= 2352)
        {
            edc = OpticalSectorEdc.Verify(
                stored[..2064],
                stored.Slice(2064, 4));

            ecc = OpticalSectorEcc.Verify(stored);

            return;
        }

        if (mode is not (
            OpticalTrackMode.Mode2Raw2352
            or OpticalTrackMode.Mode2Data2336
            or OpticalTrackMode.Mode2FormMixData2336))
        {
            return;
        }

        int offset =
            mode == OpticalTrackMode.Mode2Raw2352
                ? 16
                : 0;

        if (stored.Length < offset + 2336)
            return;

        ReadOnlySpan<byte> sector =
            stored.Slice(offset, 2336);

        if (!sector[..4].SequenceEqual(
                sector.Slice(4, 4)))
        {
            return;
        }

        bool form2 = (sector[2] & 0x20) != 0;

        int edcOffset = form2 ? 2332 : 2056;

        edc = form2 &&
            BinaryPrimitives.ReadUInt32LittleEndian(
                sector[edcOffset..]) == 0
            ? null
            : OpticalSectorEdc.Verify(
                sector[..edcOffset],
                sector.Slice(edcOffset, 4));

        if (!form2)
        {
            Span<byte> raw = stackalloc byte[2352];

            raw.Clear();
            raw[15] = 2;

            sector.CopyTo(raw[16..]);

            ecc = OpticalSectorEcc.Verify(raw);
        }

        xaForm = form2 ? 2 : 1;
    }
}
