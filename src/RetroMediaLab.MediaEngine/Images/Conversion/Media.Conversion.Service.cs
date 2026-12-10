using System.IO;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Images.Models.Sectors;
using RetroMediaLab.MediaEngine.Images.Writing;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Conversion;

/// <summary>Coordinates an in-memory representation conversion and the target image writer.</summary>
public sealed class MediaConversionService
{
    private readonly MediaRepresentationConverterRegistry converters;
    private readonly MediaImageWriterRegistry writers;
    private readonly MediaImageWritingService writingService;

    public MediaConversionService(MediaRepresentationConverterRegistry converters, MediaImageWriterRegistry writers, MediaImageWritingService writingService)
    {
        ArgumentNullException.ThrowIfNull(converters);
        ArgumentNullException.ThrowIfNull(writers);
        ArgumentNullException.ThrowIfNull(writingService);
        this.converters = converters;
        this.writers = writers;
        this.writingService = writingService;
    }

    internal static Task<SectorImage> ReadSectorSourceAsync(string sourcePath,
        Func<Task<SectorImage>> readScp, Func<Task<SectorImage>> readImage)
        => Path.GetExtension(sourcePath).Equals(DiskImageFileExtensions.Scp, StringComparison.OrdinalIgnoreCase)
            ? readScp() : readImage();

    public IReadOnlyList<MediaConversionDestination> GetAvailableDestinations(MediaImageDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return writers.Writers.SelectMany(writer => writer.FormatIds.SelectMany(formatId => writer.ProducedFileExtensions.Select(extension => (Writer: writer, FormatId: formatId, Extension: extension))))
            .Where(candidate => candidate.Writer.SupportsTarget(candidate.FormatId, candidate.Extension))
            .Where(candidate =>
                candidate.Writer.CanWrite(document, candidate.FormatId, candidate.Extension) ||
                candidate.Writer.RepresentationKinds.Any(targetKind => converters.Resolve(document, candidate.FormatId, targetKind) is not null))
            .Select(candidate => new MediaConversionDestination(candidate.FormatId, candidate.Extension, candidate.Writer.Id, candidate.Writer.ProducesMultipleFiles))
            .Distinct()
            .OrderBy(destination => destination.FormatId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(destination => destination.Extension, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<MediaConversionResult> ConvertAsync(MediaConversionRequest request, CancellationToken cancellationToken = default)
    {
        var plan = await PlanAsync(request, cancellationToken).ConfigureAwait(false);
        var producedFiles = await writingService.WriteAsync(plan.Document, request.OutputPath, request.TargetFormatId, request.Progress, cancellationToken).ConfigureAwait(false);
        request.Progress?.Invoke(new(MediaExplorationProgressStage.ReadingMedia, request.TargetFormatId, 100, plan.Document.MediaKind));
        return new MediaConversionResult(producedFiles, plan.Diagnostics, plan.Losses);
    }

    /// <summary>Prepares the same conversion used by Write, exposing losses before publishing an output.</summary>
    public async Task<MediaRepresentationConversionResult> PlanAsync(MediaConversionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        using var activity = new RetroMediaLab.MediaEngine.Services.MediaDriveOperationScope(request.Source.Source.Drive);
        request.Progress?.Invoke(new(MediaExplorationProgressStage.ReadingMedia, Path.GetFileName(request.Source.Source.PrimaryPath), 0, request.Source.MediaKind));

        var extension = Path.GetExtension(request.OutputPath);
        if (string.IsNullOrWhiteSpace(extension))
            throw new ArgumentException("The media output path requires a file extension.", nameof(request));

        var document = request.Source;
        if (request.TargetFormatId == RetroMediaLab.MediaEngine.Constants.TapeImageFormatIds.Raw && request.Options.Count > 0)
            document = new MediaImageDocument(document.Source with { Parameters = request.Options }, document.FormatId, document.MediaKind, document.Representation, document.FileSystemVolumes, document.Diagnostics, document.Metadata);
        var diagnostics = new List<string>(document.Diagnostics);
        var losses = new List<string>();

        if (!writers.CanWrite(document, request.TargetFormatId, extension))
        {
            var targetRepresentationKinds = writers.FindTargetCandidates(request.TargetFormatId, extension).SelectMany(writer => writer.RepresentationKinds).Distinct().ToArray();
            if (targetRepresentationKinds.Length == 0)
                throw new NotSupportedException($"No media image writer is registered for target '{request.TargetFormatId}' and extension '{extension}'.");

            MediaRepresentationConversionResult? conversion = null;
            foreach (var targetRepresentationKind in targetRepresentationKinds)
            {
                var converter = converters.Resolve(document, request.TargetFormatId, targetRepresentationKind);
                if (converter is null) continue;

                conversion = await converter.ConvertAsync(document, request.TargetFormatId, targetRepresentationKind, request.Options, request.Progress, cancellationToken).ConfigureAwait(false);
                if (writers.CanWrite(conversion.Document, request.TargetFormatId, extension)) break;
                conversion = null;
            }

            if (conversion is null)
                throw new NotSupportedException($"No representation converter can prepare '{document.Representation.RepresentationKind}' for target '{request.TargetFormatId}' and extension '{extension}'.");

            document = conversion.Document;
            diagnostics.AddRange(conversion.Diagnostics);
            diagnostics.AddRange(document.Diagnostics);
            losses.AddRange(conversion.Losses);
        }

        return new MediaRepresentationConversionResult(document, diagnostics.Distinct(StringComparer.Ordinal).ToArray(), losses.Distinct(StringComparer.Ordinal).ToArray());
    }
}
