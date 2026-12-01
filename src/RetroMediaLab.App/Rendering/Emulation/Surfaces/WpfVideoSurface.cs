using RetroMediaLab.App.Constants.Rendering.Emulation;
using RetroMediaLab.App.Factories.Rendering.Emulation;
using RetroMediaLab.App.Functions.Rendering.Emulation;
using RetroMediaLab.App.Interfaces.Rendering.Emulation;
using RetroMediaLab.App.Rendering.Emulation.Processing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Rendering.Emulation.Surfaces;

internal sealed class WpfVideoSurface : IEmulationVideoSurface
{
    private readonly Image _image = new() { Stretch = Stretch.Fill, Focusable = true };
    private readonly IEmulationVideoProcessingPipeline? _synchronousPipeline;
    private readonly SoftwareVideoFrameProcessingWorker? _worker;
    private long _configurationVersion;
    private bool _disposed;
    private WriteableBitmap? _bitmap;
    private EmulationVideoProcessingConfiguration _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(null);

    internal WpfVideoSurface(IEmulationVideoProcessingPipeline? videoProcessingPipeline = null)
    {
        var pipeline = videoProcessingPipeline ?? EmulationVideoProcessingPipelineFactory.Create(EmulationVideoRenderer.Wpf);
        if (pipeline.Renderer != EmulationVideoRenderer.Wpf)
            throw new ArgumentException(nameof(videoProcessingPipeline));
        if (videoProcessingPipeline is not null || Application.Current is null)
            _synchronousPipeline = pipeline;
        else _worker = new SoftwareVideoFrameProcessingWorker(pipeline);
    }

    public FrameworkElement View => _image;
    public BitmapSource? Snapshot => _bitmap;
    public EmulationVideoRenderer Renderer => EmulationVideoRenderer.Wpf;
    public IntPtr InputHandle => IntPtr.Zero;
    public EmulationVideoProcessingConfiguration VideoProcessing => _videoProcessing;

    public void SetVideoProcessing(EmulationVideoProcessingConfiguration configuration)
    {
        _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(configuration);
        Interlocked.Increment(ref _configurationVersion);
    }

    public void Present(VideoFrame frame) => PresentCore(frame, null);

    public void PresentTransient(VideoFrame frame, VideoFrame source) => PresentCore(frame, source);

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
        _worker.Submit(configuration, frame, outputSize, version, result =>
        {
            if (_disposed || result.Error is not null || result.ProcessedFrame is null) return;
            _image.Dispatcher.BeginInvoke(() =>
            {
                if (_disposed || result.ConfigurationVersion != Interlocked.Read(ref _configurationVersion)) return;
                UpdateBitmap(result.ProcessedFrame, result.Bgra32Pixels);
            }, System.Windows.Threading.DispatcherPriority.Render);
        }, transientSource);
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
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Interlocked.Increment(ref _configurationVersion);
        try { EmulationVideoCleanupFunctions.RunAll(() => _worker?.Dispose(), () => _synchronousPipeline?.Dispose()); }
        finally
        {
            _image.Source = null;
            _bitmap = null;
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
