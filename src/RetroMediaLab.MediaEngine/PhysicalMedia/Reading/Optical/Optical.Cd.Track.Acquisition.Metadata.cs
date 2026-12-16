using System.IO;
using System.ComponentModel;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using RetroMediaLab.MediaEngine.Interfaces;

namespace RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;

public sealed partial class OpticalCdTrackAcquisition
{
    private static (IReadOnlyList<OpticalCdTextPack> Packs, string? Catalog,
        IReadOnlyDictionary<int, string> Isrc, List<OpticalMetadataAcquisition> Results)
        ReadAcquisitionMetadata(IOpticalCdTrackReader drive, TocTrack[] tracks, CancellationToken token)
    {
        var results = new List<OpticalMetadataAcquisition>();
        var packs = ReadCdTextMetadata(drive, results, token);
        string? catalog = ReadOptionalMetadata(drive.ReadMediaCatalogNumber,
            OpticalCdAcquisitionConstants.CatalogMetadata, null, value => value is null, results, token);
        var isrc = new Dictionary<int, string>();
        foreach (var track in tracks.Take(tracks.Length - 1).Where(track => track.IsAudio))
        {
            string? value = ReadOptionalMetadata(() => drive.ReadTrackIsrc(track.Number),
                OpticalCdAcquisitionConstants.IsrcMetadata, track.Number, value => value is null, results, token);
            if (value is not null) isrc.Add(track.Number, value);
        }
        return (packs, catalog, isrc, results);
    }

    private static IReadOnlyList<OpticalCdTextPack> ReadCdTextMetadata(IOpticalCdTrackReader drive,
        List<OpticalMetadataAcquisition> results, CancellationToken token)
    {
        var packs = ReadOptionalMetadata(() => OpticalCdTextReader.ParseMmcResponse(drive.ReadCdText()),
            OpticalCdAcquisitionConstants.CdTextMetadata, null, value => value.Count == 0, results, token) ?? [];
        if (packs.Any(pack => OpticalCdTextReader.IsChecksumValid(pack) is false))
            results[^1] = results[^1] with { Diagnostic = OpticalCdAcquisitionConstants.InvalidCdTextChecksum };
        return packs;
    }

    private static T? ReadOptionalMetadata<T>(Func<T> read, string kind, int? track,
        Func<T, bool> absent, List<OpticalMetadataAcquisition> results, CancellationToken token) where T : class?
    {
        token.ThrowIfCancellationRequested();
        try
        {
            T value = read();
            results.Add(new(kind, track, absent(value) ? OpticalMetadataAcquisitionState.Absent : OpticalMetadataAcquisitionState.Acquired));
            return value;
        }
        catch (NotSupportedException error)
        { results.Add(new(kind, track, OpticalMetadataAcquisitionState.NotSupported, error.Message)); }
        catch (Exception error) when (error is IOException or InvalidDataException or Win32Exception)
        { results.Add(new(kind, track, OpticalMetadataAcquisitionState.ReadError, error.Message)); }
        return default;
    }

    private static void VerifyCdText(IOpticalCdTrackReader drive, IReadOnlyList<OpticalCdTextPack> initial,
        List<OpticalMetadataAcquisition> results, CancellationToken token)
    {
        int index = results.FindIndex(item => item.Kind == OpticalCdAcquisitionConstants.CdTextMetadata);
        if (results[index].State is OpticalMetadataAcquisitionState.NotSupported or OpticalMetadataAcquisitionState.ReadError)
            return;
        var current = new List<OpticalMetadataAcquisition>();
        var packs = ReadCdTextMetadata(drive, current, token);
        if (current[0].State is OpticalMetadataAcquisitionState.NotSupported or OpticalMetadataAcquisitionState.ReadError)
        {
            results[index] = results[index] with
            {
                VerificationState = current[0].State,
                VerificationDiagnostic = current[0].Diagnostic
            };
            return;
        }
        if (!CdTextMatches(initial, packs)) throw new IOException(OpticalCdAcquisitionConstants.DiscChanged);
        results[index] = results[index] with
        {
            VerificationState = current[0].State,
            VerificationDiagnostic = current[0].Diagnostic
        };
    }

    private static bool CdTextMatches(IReadOnlyList<OpticalCdTextPack> first, IReadOnlyList<OpticalCdTextPack> second)
        => first.Count == second.Count && first.Zip(second).All(pair =>
            pair.First.RecordedChecksum == pair.Second.RecordedChecksum &&
            pair.First.BinaryData.Span.SequenceEqual(pair.Second.BinaryData.Span));

    private static CueTrackDeclaration WithIsrc(CueTrackDeclaration track, IReadOnlyDictionary<int, string> values)
        => new(track.Number, track.Mode, track.Indexes, track.PregapSectors, track.PostgapSectors, track.Flags,
            values.GetValueOrDefault(track.Number) ?? track.Isrc, track.Metadata) { GdRomSession = track.GdRomSession };
}
