using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Constants;
using System.IO;
using System.Collections.ObjectModel;
using RetroMediaLab.MediaEngine.Contracts;
using static RetroMediaLab.MediaEngine.Constants.OpticalCdTextConstants;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public static partial class OpticalCdTextDecoder
{

    private static OpticalCdTextToc DecodeToc(
        OpticalCdTextPack[] packs)
    {
        if (packs[0].TrackNumber != 0)
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.MissingTocHeader);

        ReadOnlySpan<byte> header = packs[0].Payload.Span;

        int firstTrack = header[0];
        int lastTrack = header[1];

        if (firstTrack is < 1 or > MaximumTrackNumber ||
            lastTrack < firstTrack ||
            lastTrack > MaximumTrackNumber)
        {
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidTocTrackRange);
        }

        int leadOut = DecodeAbsoluteFrame(header[3..6]);

        var tracks = new Dictionary<int, int>();

        for (int i = 1; i < packs.Length; i++)
        {
            OpticalCdTextPack pack = packs[i];

            int track = pack.TrackNumber;
            ReadOnlySpan<byte> payload = pack.Payload.Span;

            for (int offset = 0;
                 offset < payload.Length;
                 offset += 3, track++)
            {
                if (track > lastTrack)
                    break;

                if (track < firstTrack ||
                    !tracks.TryAdd(
                        track,
                        DecodeAbsoluteFrame(payload[offset..])))
                {
                    throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidTocTrack);
                }
            }
        }

        return new OpticalCdTextToc(
            firstTrack,
            lastTrack,
            leadOut,
            new ReadOnlyDictionary<int, int>(tracks));
    }

    private static IReadOnlyList<OpticalCdTextInterval> DecodeIntervals(
        OpticalCdTextPack[] packs)
    {
        var intervals = new List<OpticalCdTextInterval>(packs.Length);

        foreach (OpticalCdTextPack pack in packs)
        {
            ReadOnlySpan<byte> data = pack.Payload.Span;

            int start = DecodeAbsoluteFrame(data[6..9]);
            int end = DecodeAbsoluteFrame(data[9..12]);

            if (pack.TrackNumber is < 1 or > MaximumTrackNumber ||
                data[0] == 0 ||
                data[1] == 0 ||
                data[0] > data[1] ||
                end < start)
            {
                throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidTocInterval);
            }

            intervals.Add(new OpticalCdTextInterval(
                pack.TrackNumber,
                data[0],
                data[1],
                start,
                end));
        }

        return intervals.AsReadOnly();
    }

    private static int DecodeAbsoluteFrame(
        ReadOnlySpan<byte> msf)
    {
        if (msf[1] >= SecondsPerMinute ||
            msf[2] >= FramesPerSecond)
        {
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidMsfAddress);
        }

        return (msf[0] * SecondsPerMinute + msf[1])
            * FramesPerSecond + msf[2];
    }
}
