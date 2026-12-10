using RetroMediaLab.Infrastructure.Commands;
using RetroMediaLab.Infrastructure.Commands.Execution;
using ConversionOutput = RetroMediaLab.MediaEngine.Images.Conversion.ConversionOutput;
using RetroMediaLab.App.Parity;
using RetroMediaLab.Infrastructure.Settings.Engines;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Services.Logging;
using RetroMediaLab.App.Services.Parity;
using System.Diagnostics;
using System.IO;
using MediaSourceDescriptor = RetroMediaLab.MediaEngine.Contracts.MediaSourceDescriptor;
using RetroMediaLab.MediaEngine.Images.Conversion;
using RetroMediaLab.MediaEngine.Images.Conversion.Sequential;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Reading;
using RetroMediaLab.App.Functions.Localization;

namespace RetroMediaLab.App.Services.Conversion;

public sealed class ConversionBatchExecutor(IGreaseweazleRunner runner, MediaImageReadingService mediaReader, MediaConversionService conversionService, SequentialMediaConversionService sequentialConversionService)
{
    internal static string LocalizeDiagnostic(string diagnostic) => diagnostic.StartsWith("Conversion.OpticalLoss.", StringComparison.Ordinal)
        ? LocExtension.Get(diagnostic) : diagnostic;
    private readonly MediaImageReadingService mediaReader = mediaReader ?? throw new ArgumentNullException(nameof(mediaReader));
    private readonly MediaConversionService conversionService = conversionService ?? throw new ArgumentNullException(nameof(conversionService));
    private readonly SequentialMediaConversionService sequentialConversionService = sequentialConversionService ?? throw new ArgumentNullException(nameof(sequentialConversionService));

    public static bool IsInternal(ConversionOutput output) =>
        MediaEngineParityCatalog.Matrix.Rows.Any(row =>
            row.FormatId.Equals(output.FormatId, StringComparison.OrdinalIgnoreCase) &&
            row.TargetContainer.Equals(output.Extension, StringComparison.OrdinalIgnoreCase) &&
            row.IsValidatedFor(MediaParityOperation.Conversion));

    public static bool IsInternal(string sourcePath, ConversionOutput output) => MediaEngineParityCatalog.Matrix.IsValidated(Path.GetExtension(sourcePath), output.FormatId, output.Extension, MediaParityOperation.Conversion);

    public async Task<GwBatchExecutionResult> RunAsync(
        string sourcePath,
        IReadOnlyList<(ConversionOutput Output, GwCommand Command)> items,
        IProgress<GwOutputLine>? progress = null,
        Action<GwBatchItem>? itemStarting = null,
        CancellationToken cancellationToken = default,
        OperationEngine engine = OperationEngine.Internal,
        bool acceptSequentialLosses = false,
        IReadOnlyDictionary<string, string>? sourceParameters = null,
        IReadOnlyDictionary<string, string>? targetParameters = null)
    {
        var completed = new List<GwBatchItemResult>(items.Count);
        MediaImageDocument? sourceDocument = null;
        Action<MediaExplorationProgress>? conversionProgress = progress is null ? null : item => Report(progress, GwOutputStream.Standard, item.Detail);
        foreach (var (output, command) in items)
        {
            if (cancellationToken.IsCancellationRequested) break;
            var item = new GwBatchItem(Path.GetFileName(output.OutputPath), command);
            itemStarting?.Invoke(item);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                if (engine == OperationEngine.GreaseweazleHostTools)
                {
                    Report(progress, GwOutputStream.Standard, LocExtension.Get("Conversion.EngineExternal", item.Label));
                    completed.Add(new(item, await runner.RunAsync(command, progress, cancellationToken).ConfigureAwait(false)));
                    continue;
                }

                sourceDocument ??= await mediaReader.ReadAsync(new MediaSourceDescriptor(sourcePath, [], RequestedFormatId: sourceParameters is not null && Path.GetExtension(sourcePath).Equals(".raw", StringComparison.OrdinalIgnoreCase) ? RetroMediaLab.MediaEngine.Constants.TapeImageFormatIds.Raw : null) { Parameters = sourceParameters }, cancellationToken).ConfigureAwait(false);
                var isDirectMediaEngineDestination = conversionService.GetAvailableDestinations(sourceDocument).Any(destination =>
                    destination.FormatId.Equals(output.FormatId, StringComparison.OrdinalIgnoreCase)
                    && destination.Extension.Equals(output.Extension, StringComparison.OrdinalIgnoreCase));
                var isSequentialDestination = false;
                if (!isDirectMediaEngineDestination)
                {
                    var sequentialDestinations = await sequentialConversionService.GetAvailableDestinationsAsync(sourceDocument, parameters: targetParameters, cancellationToken: cancellationToken).ConfigureAwait(false);
                    isSequentialDestination = sequentialDestinations.Any(destination => destination.FormatId.Equals(output.FormatId, StringComparison.OrdinalIgnoreCase) && destination.Extension.Equals(output.Extension, StringComparison.OrdinalIgnoreCase));
                }
                if (!isDirectMediaEngineDestination && !isSequentialDestination)
                {
                    var line = Report(progress, GwOutputStream.Error, LocExtension.Get("Conversion.EngineInternalUnavailable", item.Label));
                    completed.Add(new(item, new(1, false, stopwatch.Elapsed, [line])));
                    continue;
                }
                Report(progress, GwOutputStream.Standard, LocExtension.Get("Conversion.EngineInternalStart", Path.GetFileName(sourcePath), item.Label));
                if (isSequentialDestination)
                {
                    var parameters = new Dictionary<string, string>(targetParameters ?? new Dictionary<string, string>());
                    foreach (var pair in sourceParameters ?? new Dictionary<string, string>()) parameters["source." + pair.Key] = pair.Value;
                    await sequentialConversionService.ConvertAsync(sourcePath, output.OutputPath, output.FormatId, parameters: parameters, acceptLosses: acceptSequentialLosses, progress: conversionProgress, cancellationToken: cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    var result = await conversionService.ConvertAsync(new MediaConversionRequest(sourceDocument, output.OutputPath, output.FormatId, options: targetParameters, progress: conversionProgress), cancellationToken).ConfigureAwait(false);
                    foreach (string diagnostic in result.Diagnostics.Concat(result.Losses))
                        Report(progress, GwOutputStream.Standard, LocalizeDiagnostic(diagnostic));
                }
                Report(progress, GwOutputStream.Standard, LocExtension.Get("Conversion.EngineInternalComplete", item.Label));
                completed.Add(new(item, new(0, false, stopwatch.Elapsed, [])));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                completed.Add(new(item, new(-1, true, stopwatch.Elapsed, [])));
                break;
            }
            catch (Exception exception)
            {
                ErrorLog.WriteWithoutPublishing(exception, $"Converting image to {output.FormatId}");
                var line = Report(progress, GwOutputStream.Error, LocExtension.Get("Conversion.Failed", item.Label, ExceptionDescriptionFunctions.Describe(exception)));
                completed.Add(new(item, new(1, false, stopwatch.Elapsed, [line])));
            }
        }
        return new(completed, cancellationToken.IsCancellationRequested || completed.Any(result => result.Result.WasCancelled));
    }

    private static GwOutputLine Report(IProgress<GwOutputLine>? progress, GwOutputStream stream, string text)
    {
        var line = new GwOutputLine(DateTimeOffset.Now, stream, text);
        progress?.Report(line);
        return line;
    }
}
