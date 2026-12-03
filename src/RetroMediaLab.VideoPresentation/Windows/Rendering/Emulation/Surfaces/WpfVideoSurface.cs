using RetroMediaLab.VideoPresentation.Windows.Constants.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Factories.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Surfaces;

internal sealed class WpfVideoSurface : IEmulationVideoSurface
{
    private readonly Image _image = new() { Stretch = Stretch.Fill, Focusable = true };
    private readonly IEmulationVideoProcessingPipeline? _synchronousPipeline;
    private readonly SoftwareVideoFrameProcessingWorker? _worker;
    private long _configurationVersion;
    private bool _disposed;
    private WriteableBitmap? _bitmap;
    private long _borrowedOutputSize;
    private readonly object _publicationGate = new();
    private readonly HashSet<DispatcherOperation> _pendingPublications = [];
    private EmulationVideoProcessingConfiguration _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(null);

    internal WpfVideoSurface(IEmulationVideoProcessingPipeline? videoProcessingPipeline = null)
    {
        var pipeline = videoProcessingPipeline ?? EmulationVideoProcessingPipelineFactory.Create(EmulationVideoRenderer.Wpf);
        if (pipeline.Renderer != EmulationVideoRenderer.Wpf)
            throw new ArgumentException(nameof(videoProcessingPipeline));
        if (videoProcessingPipeline is not null || Application.Current is null)
            _synchronousPipeline = pipeline;
        else
        {
            _worker = new SoftwareVideoFrameProcessingWorker(pipeline);
            _image.SizeChanged += BorrowedOutputSizeChanged;
        }
    }

    public FrameworkElement View => _image;
    public BitmapSource? Snapshot => _bitmap;
    public Task<BitmapSource?> CaptureSnapshotAsync()
    {
        BitmapSource? snapshot = _bitmap?.CloneCurrentValue();
        snapshot?.Freeze();
        return Task.FromResult(snapshot);
    }
    public EmulationVideoRenderer Renderer => EmulationVideoRenderer.Wpf;
    public IntPtr InputHandle => IntPtr.Zero;
    public EmulationVideoProcessingConfiguration VideoProcessing => _videoProcessing;

    public void SetVideoProcessing(EmulationVideoProcessingConfiguration configuration)
    {
        _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(configuration);
        Interlocked.Increment(ref _configurationVersion);
        if (_worker is not null && _image.Dispatcher.CheckAccess())
            UpdateBorrowedOutputSize();
    }

    public void Present(VideoFrame frame) => PresentCore(frame, null);

    public void PresentTransient(VideoFrame frame, VideoFrame source) => PresentCore(frame, source);

    internal bool CanPresentBorrowed => !_disposed && _worker is not null;

    internal bool TryPresentBorrowed(ReadOnlySpan<byte> pixels, VideoFrame metadata)
    {
        if (_disposed || _worker is null)
            return false;
        long packedSize = Volatile.Read(ref _borrowedOutputSize);
        int width = (int)(packedSize >> 32);
        int height = (int)packedSize;
        var size = new EmulationVideoProcessingSize(
            width > 0 ? width : metadata.Width, height > 0 ? height : metadata.Height);
        return _worker.SubmitBorrowed(_videoProcessing, metadata, pixels, size,
            Interlocked.Read(ref _configurationVersion), CompleteProcessing);
    }

    private void BorrowedOutputSizeChanged(object sender, SizeChangedEventArgs args) => UpdateBorrowedOutputSize();

    private void UpdateBorrowedOutputSize()
    {
        double width = _image.ActualWidth;
        double height = _image.ActualHeight;
        if (_videoProcessing.DisplayTechnology == EmulationVideoDisplayTechnology.FixedPixel)
        {
            var dpi = VisualTreeHelper.GetDpi(_image);
            width *= dpi.DpiScaleX;
            height *= dpi.DpiScaleY;
        }
        int pixelsWide = width > 0 ? Math.Max(1, (int)Math.Round(width)) : 0;
        int pixelsHigh = height > 0 ? Math.Max(1, (int)Math.Round(height)) : 0;
        Volatile.Write(ref _borrowedOutputSize, ((long)pixelsWide << 32) | (uint)pixelsHigh);
    }

    private void PresentCore(VideoFrame frame, VideoFrame? transientSource)
    {
        var configuration = _videoProcessing;
        var width = _image.ActualWidth;
        var height = _image.ActualHeight;
        if (configuration.DisplayTechnology == EmulationVideoDisplayTechnology.FixedPixel)
        {
            var dpi = VisualTreeHelper.GetDpi(_image);
            width *= dpi.DpiScaleX;
            height *= dpi.DpiScaleY;
        }
        var outputSize = new EmulationVideoProcessingSize(
            width > 0 ? Math.Max(1, (int)Math.Round(width)) : frame.Width,
            height > 0 ? Math.Max(1, (int)Math.Round(height)) : frame.Height);
        var version = Interlocked.Read(ref _configurationVersion);
        if (_worker is null)
        {
            var processed = _synchronousPipeline!.Process(configuration, frame,
                new EmulationVideoProcessingSize(frame.Width, frame.Height), outputSize);
            UpdateBitmap(processed);
            return;
        }
        _worker.Submit(configuration, frame, outputSize, version, CompleteProcessing, transientSource);
    }

    private void CompleteProcessing(CpuVideoFrameProcessingResult result)
    {
        if (_disposed || result.Error is not null || result.ProcessedFrame is null)
        {
            result.Dispose();
            return;
        }

        lock (_publicationGate)
        {
            if (_disposed || result.ConfigurationVersion != Interlocked.Read(ref _configurationVersion))
            {
                result.Dispose();
                return;
            }

            var operation = _image.Dispatcher.BeginInvoke(() =>
            {
                try
                {
                    if (!_disposed && result.ConfigurationVersion == Interlocked.Read(ref _configurationVersion))
                        UpdateBitmap(result.ProcessedFrame, result.Bgra32Pixels);
                }
                finally { result.Dispose(); }
            }, DispatcherPriority.Render);
            _pendingPublications.Add(operation);
            operation.Completed += PublicationFinished;
            operation.Aborted += PublicationFinished;
            if (operation.Status is DispatcherOperationStatus.Aborted or DispatcherOperationStatus.Completed)
                PublicationFinished(operation, EventArgs.Empty);

            void PublicationFinished(object? sender, EventArgs args)
            {
                result.Dispose();
                lock (_publicationGate)
                    _pendingPublications.Remove(operation);
            }
        }
    }

    private void AbortPendingPublications()
    {
        DispatcherOperation[] pending;
        lock (_publicationGate)
        {
            if (_pendingPublications.Count == 0)
                return;
            pending = [.. _pendingPublications];
            _pendingPublications.Clear();
        }
        foreach (var operation in pending)
            operation.Abort();
    }

    public void ResetHistory()
    {
        Interlocked.Increment(ref _configurationVersion);
        _worker?.ResetHistory();
        _synchronousPipeline?.ResetTemporalHistory();
    }

    public void SuspendPresentation()
    {
        Interlocked.Increment(ref _configurationVersion);
        _worker?.Suspend();
        AbortPendingPublications();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Interlocked.Increment(ref _configurationVersion);
        try { EmulationVideoCleanupFunctions.RunAll(() => _worker?.Dispose(), () => _synchronousPipeline?.Dispose()); }
        finally
        {
            try { AbortPendingPublications(); }
            finally
            {
                _image.SizeChanged -= BorrowedOutputSizeChanged;
                _image.Source = null;
                _bitmap = null;
            }
        }
    }

    private void UpdateBitmap(VideoFrame processed, byte[]? convertedPixels = null)
    {
        ArraySegment<byte> pixels = default;
        bool direct = convertedPixels is null && EmulationVideoPixelFunctions.TryGetXrgbArray(processed, out pixels);
        int pitch = direct ? processed.Pitch : checked(processed.Width * EmulationVideoPixelConstants.BytesPerBgraPixel);
        PixelFormat format = direct ? PixelFormats.Bgr32 : PixelFormats.Bgra32;
        if (!direct)
            pixels = new ArraySegment<byte>(convertedPixels ?? EmulationVideoPixelFunctions.ToBgra32(processed));

        if (_bitmap is null || _bitmap.PixelWidth != processed.Width
            || _bitmap.PixelHeight != processed.Height || _bitmap.Format != format)
        {
            _bitmap = new WriteableBitmap(processed.Width, processed.Height, 96, 96, format, null);
            _image.Source = _bitmap;
        }
        _bitmap.WritePixels(new Int32Rect(0, 0, processed.Width, processed.Height), pixels.Array!, pitch, pixels.Offset);
    }}
