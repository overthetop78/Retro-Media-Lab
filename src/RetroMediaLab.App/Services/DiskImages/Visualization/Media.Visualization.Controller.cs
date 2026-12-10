using RetroMediaLab.App.Contracts.Rendering.Blocks;
using RetroMediaLab.App.Contracts.Progress;
using RetroMediaLab.App.Contracts.Rendering.Optical;
using RetroMediaLab.App.Contracts.Rendering.Sectors;
using RetroMediaLab.App.Contracts.Rendering.Sequential;
using RetroMediaLab.App.Constants.DiskImages;
using RetroMediaLab.App.Constants.Localization;
using RetroMediaLab.App.Enums.Rendering.Blocks;
using RetroMediaLab.App.Presenters.Visualization;
using RetroMediaLab.App.ViewModels.Main;
using RetroMediaLab.App.Views.Controls.Visualization;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Contracts;

using RetroMediaLab.MediaEngine.Images.Models.Blocks;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Models.Sectors;
using RetroMediaLab.MediaEngine.Images.Models.Sequential;
using RetroMediaLab.MediaEngine.Images.Visualization;
using RetroMediaLab.MediaEngine.Images.Visualization.Providers;
using System.Windows;
using System.Windows.Threading;

namespace RetroMediaLab.App.Services.DiskImages.Visualization;

internal sealed partial class MediaVisualizationController
{
    private static readonly TimeSpan MinimumSectorTrackPresentationInterval = TimeSpan.FromMilliseconds(100);

    private readonly VisualizerTabSection _visualizer;
    private readonly MainWindowViewModel _viewModel;
    private readonly TrackProgressStrip _face0Progress;
    private readonly TrackProgressStrip _face1Progress;
    private readonly MediaVisualizationProviderRegistry? _visualizationProviders;
    private readonly Func<string, object[], string> _localize;
    private readonly SectorMediaView _sectorView;
    private readonly SectorMediaInspectorPresenter _sectorPresenter;
    private readonly BlockMediaView _blockView;
    private readonly BlockMediaInspectorPresenter _blockPresenter;
    private readonly OpticalMediaView _opticalView;
    private readonly OpticalMediaInspectorPresenter _opticalPresenter;
    private readonly SequentialMediaView _sequentialView;
    private readonly SequentialMediaInspectorPresenter _sequentialPresenter;
    private BlockMediaRenderModel? _blockRenderModel;
    private BlockMediaRange? _selectedBlockRange;
    private int? _selectedBlockSurface;
    private MediaImageDocument? _opticalDocument;
    private OpticalMediaRenderModel? _opticalRenderModel;

    internal MediaVisualizationController(
        VisualizerTabSection visualizer,
        MainWindowViewModel viewModel,
        TrackProgressStrip face0Progress,
        TrackProgressStrip face1Progress,
        MediaVisualizationProviderRegistry? visualizationProviders,
        Func<string, object[], string> localize)
    {
        _visualizer = visualizer;
        _viewModel = viewModel;
        _face0Progress = face0Progress;
        _face1Progress = face1Progress;
        _visualizationProviders = visualizationProviders;
        _localize = localize;

        _sectorView = new SectorMediaView();
        _sectorPresenter = new SectorMediaInspectorPresenter(localize);
        _sectorView.SectorSelected += HandleSectorSelected;
        _visualizer.RegisterRepresentationView(MediaRepresentationKind.Sectors, _sectorView);

        _blockView = new BlockMediaView();
        _blockPresenter = new BlockMediaInspectorPresenter(localize);
        _blockView.RangeSelected += HandleBlockRangeSelected;
        _blockView.SurfaceSelected += HandleBlockSurfaceSelected;
        _visualizer.RegisterRepresentationView(MediaRepresentationKind.Blocks, _blockView);

        _opticalView = new OpticalMediaView();
        _opticalPresenter = new OpticalMediaInspectorPresenter(localize);
        _opticalView.TrackSelected += HandleOpticalTrackSelected;
        _opticalView.SectorRequested += HandleOpticalSectorRequested;
        _opticalView.Unloaded += (_, _) => ReleaseOpticalReadSession();
        _visualizer.RegisterRepresentationView(MediaRepresentationKind.OpticalTracks, _opticalView);

        _sequentialView = new SequentialMediaView();
        _sequentialPresenter = new SequentialMediaInspectorPresenter(localize);
        _sequentialView.SegmentSelected += HandleSequentialSegmentSelected;
        _visualizer.RegisterRepresentationView(MediaRepresentationKind.Sequential, _sequentialView);
    }

    internal int SectorRevealedTrackCount => _sectorView.RevealedTrackCount;

    internal SequentialMediaRenderModel? SequentialRenderModel { get; private set; }

    internal async Task<bool> PresentAsync(MediaImageDocument document, CancellationToken cancellationToken)
    {
        ReleaseOpticalReadSession();
        using var activity = new RetroMediaLab.MediaEngine.Services.MediaDriveOperationScope(document.Source.Drive);
        document = _visualizationProviders?.PrepareDocument(document) ?? document;
        var descriptor = _visualizationProviders?.CreateDescriptor(document);
        if (descriptor is null) return false;

        if (document.Representation is SectorMediaImageRepresentation sectorRepresentation)
        {
            await PresentSectorImageAsync(document, descriptor, sectorRepresentation.Image, cancellationToken, true);
        }
        else
        {
            if (document.Representation is BlockMediaImageRepresentation)
            {
                await PresentBlockImageAsync(document, descriptor, cancellationToken);
                return true;
            }
            else if (document.Representation is OpticalMediaImageRepresentation)
            {
                _opticalDocument = document;
                _opticalRenderModel = _opticalPresenter.BuildRenderModel(document);
                CancelOpticalSectorRead();
                _opticalView.SetDocument(_opticalRenderModel);
            }
            else if (document.Representation is SequentialMediaImageRepresentation)
            {
                SequentialRenderModel = _sequentialPresenter.BuildRenderModel(document);
                _sequentialView.SetDocument(SequentialRenderModel);
                ConfigureSequentialProgress(SequentialRenderModel);
            }

            _visualizer.ShowDocument(document, descriptor);
            if (document.Representation is SequentialMediaImageRepresentation && SequentialRenderModel is not null)
            {
                _visualizer.Overview.ConfigureSequential(SequentialRenderModel);
                _visualizer.SetInspectorModel(_sequentialPresenter.BuildInspectorModel(SequentialRenderModel, null));
            }
        }

        return descriptor.RepresentationKind != MediaRepresentationKind.Flux;
    }

    private async Task PresentBlockImageAsync(MediaImageDocument document, MediaVisualizationDescriptor descriptor, CancellationToken cancellationToken)
    {
        _blockRenderModel = _blockPresenter.BuildRenderModel(document);
        var originalRanges = _blockRenderModel.Ranges.ToArray();
        var scannedRanges = originalRanges.Select(range => range with { State = BlockMediaRangeState.Unknown }).ToArray();
        var rangeStarts = originalRanges.Select(range => range.Start).ToArray();
        _blockRenderModel = _blockRenderModel with { Ranges = scannedRanges };
        _selectedBlockRange = null;
        _selectedBlockSurface = null;
        _blockView.SetDocument(_blockRenderModel);

        var positions = descriptor.Elements.Select(element => element.Position).Distinct().Order().ToArray();
        _face0Progress.Configure(descriptor.ProgressUnit, 0, positions, descriptor.Surfaces.Count > 1 ? _localize("Visual.All", []) : _localize(DiskImageResourceKeys.VisualSurface, [0]));
        _viewModel.ProgressVisibility = Visibility.Visible;
        _viewModel.Face0ProgressVisibility = positions.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _viewModel.Face1ProgressVisibility = Visibility.Collapsed;

        _visualizer.ShowDocument(document, descriptor);
        _visualizer.SetInspectorModel(_blockPresenter.BuildInspectorModel(_blockRenderModel, null));
        foreach (var element in descriptor.Elements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var readable = await BlockMediaVisualizationProvider.ReadElementAsync(document, element, cancellationToken);
            var rangeIndex = Array.BinarySearch(rangeStarts, element.Position);
            if (rangeIndex < 0) rangeIndex = Math.Max(0, ~rangeIndex - 1);
            var end = element.Position + (element.Length ?? 1);
            for (var index = rangeIndex; index < scannedRanges.Length && scannedRanges[index].Start < end; index++)
                scannedRanges[index] = originalRanges[index] with { State = readable ? originalRanges[index].State : BlockMediaRangeState.Unknown };
            await _visualizer.Dispatcher.InvokeAsync(() =>
            {
                _face0Progress.SetState(element.Position, readable ? TrackSegmentState.Success : TrackSegmentState.Failed);
                _visualizer.Overview.MarkBlockRange(element.Surface ?? 0, element.Position, readable ? scannedRanges.ElementAtOrDefault(rangeIndex)?.State ?? BlockMediaRangeState.Unknown : BlockMediaRangeState.Unknown);
                _blockView.RefreshRanges();
            }, DispatcherPriority.Background, cancellationToken);
        }
    }

    internal async Task PresentSectorImageAsync(MediaImageDocument document, MediaVisualizationDescriptor descriptor, SectorImage image, CancellationToken cancellationToken, bool showProgress = false)
    {
        var geometry = _sectorPresenter.BuildGeometryModel(image);
        if (showProgress)
        {
            var cylindersBySurface = geometry.Surfaces.ToDictionary(surface => surface.Index, surface => (IReadOnlyList<int>)surface.Tracks.Select(track => track.Cylinder).ToArray());
            _face0Progress.Configure( MediaVisualizationLayoutConstants.FaceOne, cylindersBySurface.GetValueOrDefault(MediaVisualizationLayoutConstants.FaceOne) ?? [], _localize(DiskImageResourceKeys.VisualSide, [MediaVisualizationLayoutConstants.FaceOne]));
            _face1Progress.Configure( MediaVisualizationLayoutConstants.FaceTwo, cylindersBySurface.GetValueOrDefault(MediaVisualizationLayoutConstants.FaceTwo) ?? [], _localize(DiskImageResourceKeys.VisualSide, [MediaVisualizationLayoutConstants.FaceTwo]));
            _viewModel.ProgressVisibility = Visibility.Visible;
            _viewModel.Face0ProgressVisibility = cylindersBySurface.ContainsKey(MediaVisualizationLayoutConstants.FaceOne) ? Visibility.Visible : Visibility.Collapsed;
            _viewModel.Face1ProgressVisibility = cylindersBySurface.ContainsKey(MediaVisualizationLayoutConstants.FaceTwo) ? Visibility.Visible : Visibility.Collapsed;
        }

        _sectorView.SetDocument(geometry, descriptor);
        _visualizer.ShowDocument(document, descriptor);
        var lastPresentation = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var position in geometry.Surfaces.SelectMany(surface => surface.Tracks.Select(track => (Surface: surface.Index, track.Cylinder))).OrderBy(item => item.Cylinder).ThenBy(item => item.Surface))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var track = _sectorPresenter.AnalyzeTrack(image, position.Surface, position.Cylinder);
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(lastPresentation);
            var remaining = RemainingSectorTrackPresentationDelay(elapsed);
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining, cancellationToken);
            await _visualizer.Dispatcher.InvokeAsync(() =>
            {
                _sectorView.RevealTrack(position.Surface, track);
                _visualizer.Overview.MarkSectorTrack(position.Surface, track);
                if (showProgress)
                {
                    var progress = position.Surface == MediaVisualizationLayoutConstants.FaceOne ? _face0Progress : _face1Progress;
                    progress.SetState(position.Cylinder, TrackSegmentState.Success);
                }
            }, DispatcherPriority.Background, cancellationToken);
            lastPresentation = System.Diagnostics.Stopwatch.GetTimestamp();
        }
    }

    internal void ConfigureSequentialProgress(SequentialMediaRenderModel model)
    {
        var rowCount = model.Segments.Count >= MediaVisualizationLayoutConstants.MinimumSegmentCountForSplitProgress ? MediaVisualizationLayoutConstants.SegmentProgressPageCount : MediaVisualizationLayoutConstants.SingleProgressPageCount;
        var rowSize = (model.Segments.Count + rowCount - 1) / rowCount;
        var firstCount = Math.Min(rowSize, model.Segments.Count);
        var secondCount = Math.Max(0, model.Segments.Count - firstCount);
        _face0Progress.Configure( MediaVisualizationProgressUnit.Segment, MediaVisualizationLayoutConstants.SegmentProgressPageOne, Enumerable.Range(0, firstCount).Select(index => (long)index).ToArray(), _localize(DiskImageResourceKeys.ExplorerTape, []));
        if (secondCount > 0)
        {
            _face1Progress.Configure(
                MediaVisualizationProgressUnit.Segment,
                MediaVisualizationLayoutConstants.SegmentProgressPageTwo,
                Enumerable.Range(0, secondCount).Select(index => (long)index).ToArray(),
                _localize(DiskImageResourceKeys.ExplorerTape, []));
        }

        _viewModel.ProgressVisibility = Visibility.Visible;
        _viewModel.Face0ProgressVisibility = firstCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        _viewModel.Face1ProgressVisibility = secondCount > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void RevealSequentialSegment(int completedSegmentCount)
    {
        _sequentialView.RevealThrough(completedSegmentCount);
        if (SequentialRenderModel is not { } model
            || completedSegmentCount <= 0
            || completedSegmentCount > model.Segments.Count)
            return;
        _visualizer.Overview.MarkSequentialSegment(model.Segments[completedSegmentCount - 1]);
    }

    internal static TimeSpan RemainingSectorTrackPresentationDelay(TimeSpan elapsedSincePresentation)
    {
        var remaining = MinimumSectorTrackPresentationInterval - elapsedSincePresentation;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    private void HandleSectorSelected(int surface, SectorMediaElement? sector) => _visualizer.SetInspectorModel(surface, sector is null ? null : _sectorPresenter.BuildInspectorModel(surface, sector));

    private void HandleBlockRangeSelected(BlockMediaRange? range)
    {
        _selectedBlockRange = range;
        UpdateBlockInspector();
    }

    private void HandleBlockSurfaceSelected(int? surface)
    {
        _selectedBlockSurface = surface;
        UpdateBlockInspector();
    }

    private void UpdateBlockInspector() => _visualizer.SetInspectorModel(_blockRenderModel is null ? null : _blockPresenter.BuildInspectorModel(_blockRenderModel, _selectedBlockRange, _selectedBlockSurface));

    private void HandleOpticalTrackSelected(OpticalMediaTrack? track)
    {
        CancelOpticalSectorRead();
        _visualizer.SetInspectorModel(_opticalDocument is null || _opticalRenderModel is null ? null : _opticalPresenter.BuildInspectorModel(_opticalDocument, _opticalRenderModel, track));
        if (track is not null) HandleOpticalSectorRequested(track.TrackNumber, track.FirstSector);
    }

    private void HandleSequentialSegmentSelected(RetroMediaLab.App.Contracts.Rendering.Sequential.SequentialMediaSegment? segment) => _visualizer.SetInspectorModel(SequentialRenderModel is null ? null : _sequentialPresenter.BuildInspectorModel(SequentialRenderModel, segment));
}
