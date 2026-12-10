using RetroMediaLab.Infrastructure.Commands;
using RetroMediaLab.Infrastructure.Commands.Building;
using RetroMediaLab.Infrastructure.Commands.Execution;
using EnabledOption = RetroMediaLab.MediaEngine.Contracts.Options.EnabledOption;
using GwOptionValidator = RetroMediaLab.Infrastructure.Commands.Options.GwOptionValidator;
using ConversionOutput = RetroMediaLab.MediaEngine.Images.Conversion.ConversionOutput;
using ConversionPlanner = RetroMediaLab.MediaEngine.Images.Conversion.ConversionPlanner;
using RetroMediaLab.MediaEngine.Images.Formats;
using RetroMediaLab.MediaEngine.Images.Formats.Detection;
using RetroMediaLab.App.Profiles;
using RetroMediaLab.Infrastructure.Settings;
using RetroMediaLab.Infrastructure.Settings.Engines;
using RetroMediaLab.App.Functions.ViewModels.Conversion;
using RetroMediaLab.App.Enums.Services.Dialogs;
using RetroMediaLab.App.Contracts.ViewModels.Conversion;
using RetroMediaLab.App.Interfaces.Services.Dialogs;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Presenters.Conversion;
using RetroMediaLab.App.Services.Conversion;
using RetroMediaLab.App.Services.DiskImages;
using RetroMediaLab.App.Services.Logging;
using RetroMediaLab.App.Services.Operations;
using RetroMediaLab.App.Services.Profiles;
using RetroMediaLab.App.ViewModels.Main;
using RetroMediaLab.App.Views.Controls.Conversion;
using RetroMediaLab.App.Views.Windows.Conversion;
using RetroMediaLab.App.Views.Windows.Shell;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using RetroMediaLab.Infrastructure.Processes;
using RetroMediaLab.MediaEngine.Images.Conversion;
using RetroMediaLab.MediaEngine.Images.Conversion.Sequential;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Reading;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.App.Views.Dialogs.Emulation.Storage;

namespace RetroMediaLab.App.Controllers.MainWindow;

internal sealed class ConversionTabController(
    Window owner,
    ConversionTabSection view,
    MainWindowViewModel viewModel,
    OperationProfileController profileController,
    ConversionFormatPresenter formatPresenter,
    Func<IImageFormatCatalog> formatCatalog,
    Func<ImageFormatDetector> formatDetector,
    Func<AppSettings> settings,
    IGwCommandBuilder commandBuilder,
    IGreaseweazleRunner runner,
    MediaImageReadingService mediaReader,
    MediaConversionService mediaConversion,
    SequentialMediaConversionService sequentialMediaConversion,
    Func<string?> selectSource,
    IBusinessDialogService businessDialogs,
    IMessageDialogService dialogs,
    DiskDefinitionsController diskDefinitionsController,
    OperationRuntimeController operation,
    ConsoleLogSession consoleLog,
    DiskImageWorkspaceController diskImageWorkspace,
    TextBox commandPreview,
    RichTextBox logOutput,
    Func<int> selectedMainTab,
    Action<int> selectMainTab,
    Func<string, Task> loadImage,
    Action confirmAndRequestStop,
    Action<Exception, string> appendAnalysisFailure,
    Action updateProfileStatus,
    Dispatcher dispatcher,
    Func<string?, bool>? fileExists = null,
    Func<string, DetectedImageFormat>? detectSource = null,
    Func<string, Task>? analyzeSource = null)
{
    private readonly Func<string?, bool> exists = fileExists ?? File.Exists;
    private string? sourceExtension;
    private DetectedImageFormat? sourceDetection;
    private IReadOnlyList<MediaConversionDestination>? engineDestinations;
    private MediaImageDocument? engineSourceDocument;
    private IReadOnlyDictionary<string, string>? sourcePcmParameters;
    private IReadOnlyDictionary<string, string>? targetPcmParameters;
    private bool UsesInternal => settings().Engines.Conversion == OperationEngine.Internal;
    private ComboBox ProfileCombo => view.ProfileBlock.ProfileCombo;

    internal void RefreshProfiles(string? selectedId = null) => profileController.Refresh(ProfileCombo, OperationKind.Convert, selectedId);

    internal void RefreshSourceFormats(string source)
    {
        var extension = string.IsNullOrWhiteSpace(source) ? null : Path.GetExtension(source);
        var detection = File.Exists(source) ? formatDetector().Detect(source, new FileInfo(source).Length) : null;
        BuildFormats(extension, detection);
    }

    internal void BuildFormats(string? extension, DetectedImageFormat? detection = null)
    {
        sourceExtension = extension; sourceDetection = detection;
        var items = formatPresenter.Build(CurrentFormatCatalog(), extension, UsesInternal && engineDestinations is not null ? null : detection, viewModel.Conversion.SelectedFormats, viewModel.Conversion.ExplicitExtensions);
        foreach (var item in items)
            if (!item.IsCompatible && viewModel.Conversion.SelectedFormats.Contains(item.Format.Id))
                viewModel.Conversion.SetFormat(item.Format.Id, false, item.ExplicitExtensions);
        view.FormatsBlock.SetItems(items, extension);
    }

    internal void ProfileChanged()
    {
        if (ProfileCombo.SelectedItem is not OperationProfile profile) return;
        ApplyProfile(profile); updateProfileStatus();
    }

    private void ApplyProfile(OperationProfile profile)
    { viewModel.Conversion.ApplyProfile(profile.EnabledOptions, profile.Values); BuildFormats(sourceExtension, sourceDetection); UpdateCommand(); }

    internal void ResetProfile() { if (ProfileCombo.SelectedItem is OperationProfile profile) ApplyProfile(profile); }

    internal void SaveProfile()
    {
        var enabled = viewModel.Conversion.CaptureProfileEnabled(); var values = viewModel.Conversion.CaptureProfileValues();
        var profile = profileController.Save(OperationKind.Convert, name => new OperationProfile(Guid.NewGuid().ToString("N"), OperationKind.Convert, name, values, enabled));
        if (profile is not null) RefreshProfiles(profile.Id);
    }

    internal void SelectionChanged(object? sender)
    {
        if (sender is not ConversionFormatPresentation selection) return;
        viewModel.Conversion.SetFormat(selection.Format.Id, selection.IsSelected, selection.ExplicitExtensions);
        BuildFormats(sourceExtension, sourceDetection); UpdateCommand();
    }

    internal async Task BrowseSourceAsync()
    {
        var path = selectSource();
        if (path is null) return;
        sourcePcmParameters = null;
        if (UsesInternal && Path.GetExtension(path).Equals(".raw", StringComparison.OrdinalIgnoreCase) && formatDetector().Detect(path, new FileInfo(path).Length).Format is null)
        {
            sourcePcmParameters = SelectPcmProfile("Emulation.Tape.Pcm.Input");
            if (sourcePcmParameters is null) return;
        }
        viewModel.Conversion.SourcePath = path; viewModel.Conversion.OutputName = Path.GetFileNameWithoutExtension(path);
        var detection = detectSource is null ? formatDetector().Detect(path, new FileInfo(path).Length) : detectSource(path);
        view.OutputBlock.SourceInformation.Text = detection.Format?.DisplayName ?? LocExtension.Get("Conversion.SourceAmbiguous");
        view.SourceBlock.ActionButton.Visibility = Path.GetExtension(path).Equals(".scp", StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
        try { await (analyzeSource is null ? diskImageWorkspace.AnalyzeAsync(path) : analyzeSource(path)); }
        catch (Exception exception) when (exception is InvalidDataException or NotSupportedException)
        { appendAnalysisFailure(exception, $"Analyzing conversion source: {path}"); }
        if (UsesInternal)
        {
            try
            {
                var document = await mediaReader.ReadAsync(new RetroMediaLab.MediaEngine.Contracts.MediaSourceDescriptor(path, [], RequestedFormatId: sourcePcmParameters is null ? null : TapeImageFormatIds.Raw) { Parameters = sourcePcmParameters });
                engineSourceDocument = document;
                var directDestinations = mediaConversion.GetAvailableDestinations(document);
                var sequentialDestinations = await sequentialMediaConversion.GetAvailableDestinationsAsync(document);
                engineDestinations = directDestinations.Concat(sequentialDestinations).Distinct().ToArray();
            }
            catch (Exception exception) when (exception is InvalidDataException or NotSupportedException)
            {
                engineDestinations = [];
                engineSourceDocument = null;
                appendAnalysisFailure(exception, $"Finding conversion destinations: {path}");
            }
        }
        else
        {
            engineDestinations = null;
            engineSourceDocument = null;
        }
        BuildFormats(Path.GetExtension(path), detection); UpdateCommand();
    }

    internal async Task VisualizeSourceAsync()
    {
        var source = viewModel.Conversion.SourcePath;
        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source) || !Path.GetExtension(source).Equals(".scp", StringComparison.OrdinalIgnoreCase)) return;
        selectMainTab(3); await loadImage(source);
    }

    internal void OpenMigration()
    {
        var sourcePath = File.Exists(view.SourceBlock.Input.Text) ? view.SourceBlock.Input.Text : null;
        RetroMediaLab.App.Services.Windows.WpfWindowNavigationService.ShowOwnedDialog(owner, new FileMigrationWindow(sourcePath));
    }

    internal IReadOnlyList<ConversionOutput> Plan()
    {
        if (string.IsNullOrWhiteSpace(viewModel.Conversion.SourcePath)) return [];
        var catalog = CurrentFormatCatalog();
        return new ConversionPlanner(catalog).Plan(viewModel.Conversion.SourcePath, viewModel.Conversion.OutputName.Trim(), viewModel.Conversion.BuildSelections(catalog.Formats), viewModel.Conversion.AddTags, settings().Conversion.TagPattern);
    }

    private IImageFormatCatalog CurrentFormatCatalog()
    {
        var curated = formatCatalog();
        if (!UsesInternal || engineDestinations is null) return curated;
        var source = sourceExtension ?? string.Empty;
        var formats = engineDestinations.GroupBy(destination => destination.FormatId, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var presentation = curated.Formats.FirstOrDefault(format => format.Id.Equals(group.Key, StringComparison.OrdinalIgnoreCase));
                var destinations = group.ToArray();
                var extensions = destinations.Select((destination, index) => new ImageExtension(destination.Extension, destination.Extension.TrimStart('.').ToUpperInvariant(), index == 0)).ToArray();
                return new DiskFormat(
                    group.Key,
                    presentation?.Family ?? string.Empty,
                    presentation?.DisplayName ?? LocExtension.Get("Format." + group.Key),
                    extensions,
                    true,
                    string.IsNullOrWhiteSpace(source) ? new HashSet<string>(StringComparer.OrdinalIgnoreCase) : new HashSet<string>([source], StringComparer.OrdinalIgnoreCase),
                    group.Key.ToUpperInvariant());
            });
        return new RuntimeImageFormatCatalog(curated, formats);
    }

    private bool IsInternalOutput(ConversionOutput output) =>
        ConversionBatchExecutor.IsInternal(viewModel.Conversion.SourcePath, output)
        || engineDestinations?.Any(destination => destination.FormatId.Equals(output.FormatId, StringComparison.OrdinalIgnoreCase) && destination.Extension.Equals(output.Extension, StringComparison.OrdinalIgnoreCase)) == true;

    private EnabledOption[] Options() => viewModel.Conversion.BuildOptions().ToArray();

    internal void UpdateCommand()
    {
        if (selectedMainTab() != 2) return;
        try
        {
            var outputs = Plan();
            if (outputs.Count == 0) { commandPreview.Text = LocExtension.Get("Conversion.SelectOutput"); return; }
            if (UsesInternal && !IsInternalOutput(outputs[0]))
            { commandPreview.Text = LocExtension.Get("Conversion.EngineInternalUnavailable", outputs[0].OutputPath); return; }
            var first = UsesInternal
                ? new GwCommand("Retro Media Lab", "encode", ["--codec", outputs[0].FormatId, viewModel.Conversion.SourcePath, outputs[0].OutputPath])
                : commandBuilder.BuildConversion(settings().GwExecutablePath ?? "gw.exe", viewModel.Conversion.SourcePath, outputs[0], Options(), viewModel.Conversion.ExpertArguments);
            commandPreview.Text = first.ToDisplayString() + (outputs.Count > 1 ? LocExtension.Get("Conversion.More", outputs.Count - 1) : "");
        }
        catch (ConversionOutputCollisionException exception)
        {
            commandPreview.Text = $"⚠ {LocExtension.Get("Conversion.OutputCollision", Path.GetFileName(exception.OutputPath), LocExtension.Get("Conversion.AddTags"))}";
        }
        catch (Exception exception) { ErrorLog.Write(exception, "Building conversion preview"); commandPreview.Text = $"⚠ {LocExtension.Get("Advanced.Invalid", LocExtension.Get("Common.Unknown"))}"; }
    }

    internal async Task ExecuteAsync()
    {
        if (operation.IsRunning) { confirmAndRequestStop(); return; }
        if (!diskDefinitionsController.Validate(view.AdvancedBlock.DiskDefinitionsEnabled, view.AdvancedBlock.DiskDefinitionsValue, LocExtension.Get("Conversion.Title"))) return;
        if (!exists(view.SourceBlock.Input.Text)) { dialogs.Show(LocExtension.Get("Conversion.SourceRequired"), LocExtension.Get("Conversion.Title")); return; }
        if (string.IsNullOrWhiteSpace(view.OutputBlock.OutputNameTextBox.Text)) { dialogs.Show(LocExtension.Get("Conversion.NameRequired"), LocExtension.Get("Conversion.Title")); return; }
        IReadOnlyList<ConversionOutput> outputs;
        try { outputs = Plan(); GwOptionValidator.Validate(Options()); }
        catch (ConversionOutputCollisionException exception)
        {
            dialogs.Show(LocExtension.Get("Conversion.OutputCollision", Path.GetFileName(exception.OutputPath), LocExtension.Get("Conversion.AddTags")), LocExtension.Get("Conversion.Title"), icon: UserDialogIcon.Warning);
            return;
        }
        catch { diskDefinitionsController.ShowInvalid(LocExtension.Get("Conversion.Title")); return; }
        if (outputs.Count == 0) { dialogs.Show(LocExtension.Get("Conversion.CheckOutput"), LocExtension.Get("Conversion.Title")); return; }
        if (UsesInternal && outputs.Any(x => !IsInternalOutput(x)))
        { dialogs.Show(LocExtension.Get("Conversion.EngineInternalUnavailable", outputs.First(x => !IsInternalOutput(x)).OutputPath), LocExtension.Get("Conversion.Title")); return; }
        var acceptSequentialLosses = false;
        targetPcmParameters = null;
        if (UsesInternal && outputs.Any(output => output.FormatId == TapeImageFormatIds.Raw))
        {
            targetPcmParameters = SelectPcmProfile("Emulation.Tape.Pcm.Output");
            if (targetPcmParameters is null) return;
        }
        if (UsesInternal)
        {
            engineSourceDocument ??= await mediaReader.ReadAsync(new RetroMediaLab.MediaEngine.Contracts.MediaSourceDescriptor(viewModel.Conversion.SourcePath, []));
            var losses = new List<string>();
            foreach (var output in outputs)
            {
                var direct = mediaConversion.GetAvailableDestinations(engineSourceDocument).Any(destination =>
                    destination.FormatId.Equals(output.FormatId, StringComparison.OrdinalIgnoreCase)
                    && destination.Extension.Equals(output.Extension, StringComparison.OrdinalIgnoreCase));
                if (direct)
                {
                    if (engineSourceDocument.FormatId == RetroMediaLab.MediaEngine.Constants.OpticalImageFormatIds.DiscJugglerCdi)
                    {
                        var opticalPlan = await mediaConversion.PlanAsync(new(engineSourceDocument, output.OutputPath, output.FormatId));
                        losses.AddRange(opticalPlan.Losses);
                    }
                    continue;
                }
                var plan = await sequentialMediaConversion.PlanAsync(engineSourceDocument, output.FormatId, parameters: targetPcmParameters);
                losses.AddRange(plan.Losses);
            }
            var distinctLosses = losses.Distinct(StringComparer.Ordinal).ToArray();
            if (distinctLosses.Length > 0)
            {
                var detail = string.Join(Environment.NewLine, distinctLosses.Select(loss => $"• {ConversionBatchExecutor.LocalizeDiagnostic(loss)}"));
                if (dialogs.Show(LocExtension.Get("Conversion.SequentialLossesConfirm", detail), LocExtension.Get("Conversion.SequentialLossesTitle"), UserDialogButtons.YesNo, UserDialogIcon.Warning) != UserDialogResult.Yes)
                    return;
                acceptSequentialLosses = true;
            }
        }
        if (!UsesInternal && (string.IsNullOrWhiteSpace(settings().GwExecutablePath) || !exists(settings().GwExecutablePath)))
        { dialogs.Show(LocExtension.Get("App.GwNotConfigured"), LocExtension.Get("App.Title")); return; }
        var existing = outputs.Where(x => exists(x.OutputPath)).ToArray();
        if (existing.Length > 0)
        {
            var decisions = businessDialogs.ResolveConversionConflicts(existing); if (decisions is null) return;
            outputs = ConversionConflictResolutionFunctions.Apply(outputs, existing, decisions, NumberedPath);
        }
        view.ExecuteActionButton.Content = LocExtension.Get("Common.Stop"); operation.Begin(); await operation.RenderPendingAsync(); logOutput.Document.Blocks.Clear();
        await consoleLog.BeginAsync("convert", commandPreview.Text);
        var progress = new Progress<GwOutputLine>(operation.Report);
        var outcome = await operation.RunAsync(token =>
        {
            var items = outputs.Select(x => (Output: x, Command: commandBuilder.BuildConversion(settings().GwExecutablePath ?? "gw.exe", viewModel.Conversion.SourcePath, x, Options(), viewModel.Conversion.ExpertArguments))).ToArray();
            return new ConversionBatchExecutor(runner, mediaReader, mediaConversion, sequentialMediaConversion).RunAsync(viewModel.Conversion.SourcePath, items, progress, item => dispatcher.Invoke(() =>
            { operation.Begin(); operation.AppendText($"{Environment.NewLine}→ {item.Label}{Environment.NewLine}"); }, DispatcherPriority.ContextIdle), token, settings().Engines.Conversion, acceptSequentialLosses, sourcePcmParameters, targetPcmParameters);
        });
        await operation.FlushPendingAsync(); operation.Apply(operation.Present(outcome)); operation.End();
        view.ExecuteActionButton.Content = LocExtension.Get("Common.Execute");
    }

    private string NumberedPath(string path)
    {
        var folder = Path.GetDirectoryName(path)!; var name = Path.GetFileNameWithoutExtension(path); var extension = Path.GetExtension(path);
        for (var number = 1; number < int.MaxValue; number++) { var candidate = Path.Combine(folder, $"{name} ({number}){extension}"); if (!exists(candidate)) return candidate; }
        throw new IOException(LocExtension.Get("Conversion.NoAvailableOutputName"));
    }

    /// <summary>Le profil RAW d'entrée décrit le fichier ; celui de sortie décrit le résultat demandé.</summary>
    private static IReadOnlyDictionary<string, string>? SelectPcmProfile(string titleKey)
    {
        var dialog = new ManagedStorageConfigurationDialog(LocExtension.Get(titleKey), "RAW", string.Empty, EmulationTapePcmSettings.Describe(new Dictionary<string, string>()), null);
        try { return dialog.ShowDialog() == true ? EmulationTapePcmSettings.Read(dialog.Options).ToParameters() : null; }
        finally { dialog.Close(); }
    }

    internal void CaptureSettings()
    {
        settings().Conversion.AddTags = viewModel.Conversion.AddTags;
        settings().Conversion.SelectedFormats = viewModel.Conversion.SelectedFormats.ToHashSet();
        settings().Conversion.ExplicitExtensions = viewModel.Conversion.ExplicitExtensions.ToDictionary(x => x.Key, x => x.Value.ToHashSet());
        settings().Conversion.EnabledOptions = viewModel.Conversion.CaptureEnabledOptions();
        settings().Conversion.OptionValues = viewModel.Conversion.CaptureValues();
    }

    internal void RestoreSettings() => viewModel.Conversion.ApplySettings(settings().Conversion.AddTags, settings().Conversion.SelectedFormats, settings().Conversion.ExplicitExtensions, settings().Conversion.EnabledOptions, settings().Conversion.OptionValues);
}
