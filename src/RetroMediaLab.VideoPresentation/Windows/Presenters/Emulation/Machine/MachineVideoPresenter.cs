using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Surfaces;
using RetroMediaLab.VideoPresentation.Windows.Constants.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Factories.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.VideoPresentation.Windows.Presenters.Emulation.Machine;

internal sealed class MachineVideoPresenter : IDisposable
{
    private IMachineVideoView _view;
    private EventHandler<VideoFrame>? _frameReadyHandler;
    private readonly Func<EmulationVideoRenderer, IEmulationVideoSurface> _createSurface;
    private FrameworkElement _displayHost;
    private readonly PeripheralScreenOverlay _peripheralScreens = new();
    private Size _peripheralVideoSize = Size.Empty;
    private bool _layoutHasPeripheralScreens;
    private bool _showPeripheralScreens = true;
    private IEmulatedMachine _machine;
    private IEmulationVideoSurface _surface;
    private EmulationVideoProcessingConfiguration _videoProcessing;
    private int _framePending;
    private int _uiFramePending;
    private int _peripheralUpdatePending;
    private int _framesInWindow;
    private readonly TimeProvider _measurementClock;
    private long _frameWindowStarted;
    private long _lastUiFrameNotification;
    private double _measuredFramesPerSecond;
    private readonly object _frameRateGate = new();
    private TimeSpan? _emulatedWindowStarted;
    private TimeSpan _previousEmulatedTime;
    private long _previousFrameSequence;
    private EmulationExecutionRate? _executionRate;
    private readonly object _surfaceGate = new();
    private readonly object _fieldGate = new();
    private readonly EmulationVideoFieldComposer _fields = new();
    private readonly object _gpuFrameGate = new();
    private readonly AutoResetEvent _gpuFrameAvailable = new(false);
    private readonly CancellationTokenSource _gpuWorkerCancellation = new();
    private readonly Task _gpuWorker;
    private VideoFrame? _pendingGpuFrame;
    private long _pendingGpuGeneration;
    private sealed record CompletedVideoFrame(VideoFrame Frame, long Generation);
    private readonly object _completionGate = new();
    private CompletedVideoFrame? _latestCompletedFrame;
    private long _lastCompletedGeneration = -1;
    private long _lastCompletedSequence = long.MinValue;
    private volatile bool _disposed;
    private long _shaderLoadGeneration;
    private volatile bool _shaderLoading;
    private volatile bool _shaderPrepared;
    private volatile bool _presentationEnabled;
    private long _presentationGeneration;
    private long _gpuFrameTicket;
    private long _pendingGpuTicket;
    private long _lastSharedGpuTicket;
    private long _historyGeneration = -1;
    private double _layoutImageAspect;
    private Window? _hostWindow;

    internal MachineVideoPresenter(IMachineVideoView view, IEmulatedMachine machine,
        EmulationVideoRenderer renderer,
        EmulationVideoProcessingConfiguration? videoProcessing = null,
        Func<EmulationVideoRenderer, IEmulationVideoSurface>? createSurface = null,
        TimeProvider? measurementClock = null)
    {
        _measurementClock = measurementClock ?? TimeProvider.System;
        _frameWindowStarted = _measurementClock.GetTimestamp();
        _view = view;
        _createSurface = createSurface ?? EmulationVideoSurfaceFactory.Create;
        _displayHost = view.DisplayHost;
        _machine = machine;
        _frameReadyHandler = (_, frame) => VideoFrameReady(machine, frame);
        _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(videoProcessing);
        var initialized = false;
        try
        {
            _surface = CreateSurface(renderer);
            _gpuWorker = Task.Factory.StartNew(ProcessGpuFrames, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            _view.SetVideoView(_surface.View);
            _shaderPrepared = _surface.Renderer == EmulationVideoRenderer.Wpf;
            _displayHost.SizeChanged += DisplayHostSizeChanged;
            _machine.Video.FrameReady += _frameReadyHandler;
            _machine.Video.PeripheralScreensChanged += PeripheralScreensChanged;
            ConnectSharedVideo(_machine);
            _view.VideoHost.IsVisibleChanged += VideoHostVisibilityChanged;
            _view.VideoHost.Loaded += VideoHostLoaded;
            _view.VideoHost.Unloaded += VideoHostUnloaded;
            UpdatePresentationVisibility();
            FitScreen();
            initialized = true;
        }
        finally { if (!initialized) Dispose(); }
    }

    internal FrameworkElement InputView => _surface.View;
    internal IntPtr InputHandle => _surface.InputHandle;
    internal EmulationVideoRenderer Renderer => _surface.Renderer;
    internal EmulationVideoProcessingConfiguration VideoProcessing => _videoProcessing;
    internal System.Windows.Media.Imaging.BitmapSource? Snapshot
    {
        get { lock (_surfaceGate) return _surface.Snapshot; }
    }

    internal Task<System.Windows.Media.Imaging.BitmapSource?> CaptureSnapshotAsync()
    {
        lock (_surfaceGate)
        {
            if (_presentationEnabled) return _surface.CaptureSnapshotAsync();
            var (frame, _) = PresentationFrame();
            if (!EmulationVideoPixelFunctions.HasPixels(frame)) return _surface.CaptureSnapshotAsync();
            return EmulationVideoSnapshotFunctions.CreateAsync(frame, _videoProcessing, new EmulationVideoProcessingSize(
                Math.Max(1, (int)_view.Screen.ActualWidth), Math.Max(1, (int)_view.Screen.ActualHeight)));
        }
    }
    internal double MeasuredFramesPerSecond => _measuredFramesPerSecond;
    internal EmulationExecutionRate? ExecutionRate { get { lock (_frameRateGate) return _executionRate; } }
    internal bool IsShaderLoading => _shaderLoading;
    private long _presentedFrameCount;
    internal long PresentedFrameCount => Interlocked.Read(ref _presentedFrameCount);
    internal event EventHandler<VideoFrame>? FramePresented;
    internal event EventHandler? SurfaceChanged;
    internal event Action<bool>? ShaderLoadingChanged;

    internal void SetPresentation(IMachineVideoView presentation)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (ReferenceEquals(_view, presentation)) return;
        var previous = _view;
        var visibility = previous.VideoHost.Visibility;
        Unsubscribe(previous);
        previous.DetachVideoView();
        try
        {
            presentation.SetVideoView(_surface.View);
            _view = presentation;
            presentation.VideoHost.Visibility = visibility;
            presentation.SetShaderLoading(_shaderLoading);
            Subscribe(presentation);
            SetDisplayHost(presentation.DisplayHost);
            UpdatePresentationVisibility();
            RequestCurrentFrame();
        }
        catch
        {
            Unsubscribe(presentation);
            presentation.DetachVideoView();
            _view = previous;
            previous.SetVideoView(_surface.View);
            Subscribe(previous);
            SetDisplayHost(previous.DisplayHost);
            UpdatePresentationVisibility();
            throw;
        }

        void Subscribe(IMachineVideoView view)
        {
            view.VideoHost.IsVisibleChanged += VideoHostVisibilityChanged;
            view.VideoHost.Loaded += VideoHostLoaded;
            view.VideoHost.Unloaded += VideoHostUnloaded;
        }
        void Unsubscribe(IMachineVideoView view)
        {
            view.VideoHost.IsVisibleChanged -= VideoHostVisibilityChanged;
            view.VideoHost.Loaded -= VideoHostLoaded;
            view.VideoHost.Unloaded -= VideoHostUnloaded;
        }
    }

    internal void SetMachine(IEmulatedMachine machine)
    {
        if (ReferenceEquals(_machine, machine)) return;
        _peripheralScreens.Hide();
        DisconnectSharedVideo(_machine);
        _machine.Video.FrameReady -= _frameReadyHandler;
        _machine.Video.PeripheralScreensChanged -= PeripheralScreensChanged;
        lock (_surfaceGate)
        {
            Interlocked.Increment(ref _presentationGeneration);
            Interlocked.Exchange(ref _latestCompletedFrame, null);
            lock (_fieldGate) _fields.Reset();
            Volatile.Write(ref _machine, machine);
        }
        _frameReadyHandler = (_, frame) => VideoFrameReady(machine, frame);
        _machine.Video.FrameReady += _frameReadyHandler;
        _machine.Video.PeripheralScreensChanged += PeripheralScreensChanged;
        ConnectSharedVideo(machine);
        ResetFrameRate();
        RequestCurrentFrame();
    }

    internal void SetRenderer(EmulationVideoRenderer renderer) => SetRenderer(renderer, null);

    private void SetRenderer(EmulationVideoRenderer renderer, VideoFrame? fallback)
    {
        if (_surface.Renderer == renderer) return;
        var replacement = CreateSurface(renderer);
        IEmulationVideoSurface previous;
        VideoFrame? lastFrame;
        bool installed = false;
        try
        {
            lock (_surfaceGate)
            {
                previous = _surface;
                lastFrame = _machine.Video.LatestFrame ?? fallback;
                lastFrame ??= previous switch
                {
                    VeldridVideoSurface veldrid => veldrid.ReadSnapshotSource(),
                    OpenGlVideoSurface openGl => openGl.ReadSnapshotSource(),
                    _ => null
                };
                Interlocked.Increment(ref _presentationGeneration);
                _surface = replacement;
                installed = true;
            }
        }
        finally
        {
            if (!installed)
                replacement.Dispose();
        }
        try { _view.SetVideoView(replacement.View); }
        finally { previous.Dispose(); }
        SurfaceChanged?.Invoke(this, EventArgs.Empty);
        _shaderPrepared = replacement.Renderer == EmulationVideoRenderer.Wpf;
        if (_shaderPrepared) SetShaderLoading(false);
        else if (_shaderLoading) Interlocked.Increment(ref _shaderLoadGeneration);
        FitScreenToLatestFrame();
        RequestCurrentFrame(lastFrame);
    }

    internal void SetVideoProcessing(EmulationVideoProcessingConfiguration configuration)
    {
        var normalized = EmulationVideoProcessingConfigurationFunctions.Normalize(configuration);
        if (_videoProcessing == normalized) return;
        var wasLcd = EmulationVideoProcessingConfigurationFunctions.UsesLcdPanel(_videoProcessing);
        var isLcd = EmulationVideoProcessingConfigurationFunctions.UsesLcdPanel(normalized);
        var plasmaChanged = (_videoProcessing.DisplayTechnology == EmulationVideoDisplayTechnology.Plasma
            || normalized.DisplayTechnology == EmulationVideoDisplayTechnology.Plasma)
            && (_videoProcessing.DisplayTechnology != normalized.DisplayTechnology || _videoProcessing.Plasma != normalized.Plasma);
        var rebuildsShader = _surface.Renderer != EmulationVideoRenderer.Wpf
            && (EmulationVideoProcessingConfigurationFunctions.SamplingForDisplay(_videoProcessing)
                != EmulationVideoProcessingConfigurationFunctions.SamplingForDisplay(normalized)
                || _videoProcessing.DisplayTechnology != normalized.DisplayTechnology);
        _videoProcessing = normalized;
        lock (_surfaceGate)
        {
            _surface.SetVideoProcessing(normalized);
            if (wasLcd || isLcd || plasmaChanged) _surface.ResetHistory();
            if (rebuildsShader)
            {
                Interlocked.Increment(ref _shaderLoadGeneration);
                _shaderPrepared = false;
            }
        }
        if (_presentationEnabled) FitScreenToLatestFrame();
        RequestCurrentFrame();
    }

    internal void SetVisible(bool visible) => _view.VideoHost.Visibility = visible ? Visibility.Visible : Visibility.Hidden;

    internal void SetDisplayHost(FrameworkElement displayHost)
    {
        if (ReferenceEquals(_displayHost, displayHost)) return;
        _displayHost.SizeChanged -= DisplayHostSizeChanged;
        _displayHost = displayHost;
        _displayHost.SizeChanged += DisplayHostSizeChanged;
        UpdatePresentationVisibility();
        FitScreen();
    }

    internal void FitScreen()
    {
        if (FitScreenToLatestFrame()) RequestCurrentFrame();
    }

    private bool FitScreenToLatestFrame()
    {
        var frame = _machine.Video.LatestFrame;
        var imageAspect = frame is { Width: > 0, Height: > 0 }
            ? FrameAspectRatio(frame) : MachineVideoPresentationConstants.DefaultAspectRatio;
        return FitScreen(imageAspect);
    }

    private bool FitScreen(double imageAspect, bool updateLayout = false)
    {
        var (width, height) = EmulationVideoProcessingConfigurationFunctions.AspectRatioDimensions(
            EmulationVideoProcessingConfigurationFunctions.EffectiveAspectRatio(_videoProcessing));
        var screenAspect = height > 0 ? (double)width / height : imageAspect;
        double availableWidth = _displayHost.ActualWidth;
        double availableHeight = _displayHost.ActualHeight;
        var (screen, image) = EmulationVideoLayoutFunctions.FitDisplay(
            availableWidth, availableHeight, screenAspect, imageAspect);
        _layoutHasPeripheralScreens = HasVisiblePeripheralScreens;
        if (_layoutHasPeripheralScreens && !image.IsEmpty
            && (availableWidth - image.Width) / 2 < PeripheralScreenLayout.MinimumSideMargin
            && (availableHeight - image.Height) / 2 < PeripheralScreenLayout.MinimumVerticalMargin)
        {
            double margin = Math.Min(PeripheralScreenLayout.PreferredSideMargin, availableWidth * 0.15);
            (screen, image) = EmulationVideoLayoutFunctions.FitDisplay(
                availableWidth - 2 * margin, availableHeight, screenAspect, imageAspect);
        }
        _peripheralVideoSize = image;
        UpdatePeripheralScreens();
        var resized = false;
        if (!image.IsEmpty)
        {
            SetSize(_view.Screen, screen);
            var surface = _surface.View;
            surface.HorizontalAlignment = HorizontalAlignment.Center;
            surface.VerticalAlignment = VerticalAlignment.Center;
            resized = SetSize(surface, image);
            if (resized && updateLayout) _view.Screen.UpdateLayout();
        }
        Volatile.Write(ref _layoutImageAspect, imageAspect);
        return resized;

        static bool SetSize(FrameworkElement element, Size size)
        {
            var widthChanged = double.IsNaN(element.Width) || Math.Abs(element.Width - size.Width) >= 0.5d;
            var heightChanged = double.IsNaN(element.Height) || Math.Abs(element.Height - size.Height) >= 0.5d;
            if (widthChanged) element.Width = size.Width;
            if (heightChanged) element.Height = size.Height;
            return widthChanged || heightChanged;
        }
    }

    internal void ResetFrameRate()
    {
        lock (_frameRateGate)
        {
            _framesInWindow = MachineVideoPresentationConstants.InactiveFramePending;
            _frameWindowStarted = _measurementClock.GetTimestamp();
            _measuredFramesPerSecond = MachineVideoPresentationConstants.EmptyMeasurement;
            _emulatedWindowStarted = null;
            _previousEmulatedTime = TimeSpan.Zero;
            _previousFrameSequence = 0;
            _executionRate = null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _presentationEnabled = false;
        try
        {
            EmulationVideoCleanupFunctions.RunAll(
                _peripheralScreens.Dispose,
                () => DisconnectSharedVideo(_machine),
                () => _machine.Video.FrameReady -= _frameReadyHandler,
                () => _machine.Video.PeripheralScreensChanged -= PeripheralScreensChanged,
                () => _displayHost.SizeChanged -= DisplayHostSizeChanged,
                () => _view.VideoHost.IsVisibleChanged -= VideoHostVisibilityChanged,
                () => _view.VideoHost.Loaded -= VideoHostLoaded,
                () => _view.VideoHost.Unloaded -= VideoHostUnloaded,
                () => { if (_hostWindow is not null) _hostWindow.StateChanged -= HostWindowStateChanged; });
        }
        finally
        {
            _hostWindow = null;
            lock (_fieldGate) _fields.Reset();
            lock (_gpuFrameGate)
            {
                _pendingGpuFrame = null;
                _latestCompletedFrame = null;
            }
            try
            {
                EmulationVideoCleanupFunctions.RunAll(
                    _gpuWorkerCancellation.Cancel,
                    () => _gpuFrameAvailable.Set(),
                    () => { try { _gpuWorker?.GetAwaiter().GetResult(); } catch (OperationCanceledException) { } });
            }
            finally
            {
                EmulationVideoCleanupFunctions.RunAll(
                    () => { lock (_surfaceGate) EmulationVideoCleanupFunctions.RunAll(() => _surface?.SuspendPresentation(), () => _surface?.Dispose()); },
                    _gpuWorkerCancellation.Dispose,
                    _gpuFrameAvailable.Dispose);
            }
        }
    }
    private void DisplayHostSizeChanged(object sender, SizeChangedEventArgs args) => FitScreen();

    private void VideoHostVisibilityChanged(object sender, DependencyPropertyChangedEventArgs args) => UpdatePresentationVisibility();
    private void VideoHostLoaded(object sender, RoutedEventArgs args) => UpdatePresentationVisibility();
    private void VideoHostUnloaded(object sender, RoutedEventArgs args) => SetPresentationEnabled(false);
    private void HostWindowStateChanged(object? sender, EventArgs args) => UpdatePresentationVisibility();

    private void UpdatePresentationVisibility()
    {
        if (_disposed) return;
        var window = Window.GetWindow(_view.VideoHost);
        if (!ReferenceEquals(window, _hostWindow))
        {
            if (_hostWindow is not null) _hostWindow.StateChanged -= HostWindowStateChanged;
            _hostWindow = window;
            if (window is not null) window.StateChanged += HostWindowStateChanged;
        }
        SetPresentationEnabled(_view.VideoHost.IsLoaded && _view.VideoHost.IsVisible && window?.WindowState != WindowState.Minimized);
    }

    private void SetPresentationEnabled(bool enabled)
    {
        lock (_gpuFrameGate)
        {
            if (_presentationEnabled == enabled) return;
            Interlocked.Increment(ref _presentationGeneration);
            _presentationEnabled = enabled;
            if (!enabled) _pendingGpuFrame = null;
        }
        if (!enabled)
        {
            try { _peripheralScreens.Hide(); }
            finally { _surface.SuspendPresentation(); }
        }
        else RequestCurrentFrame();
    }

    private void RequestCurrentFrame(VideoFrame? fallback = null)
    {
        var generation = Volatile.Read(ref _presentationGeneration);
        _view.Dispatcher.BeginInvoke(() =>
        {
            if (_disposed || !_presentationEnabled || generation != Volatile.Read(ref _presentationGeneration))
                return;
            var frame = _machine.Video.LatestFrame;
            if (frame is null && fallback is not null)
            {
                lock (_fieldGate) _fields.Receive(fallback, _machine.Video.FramesPerSecond);
                frame = fallback;
            }
            if (frame is not null)
                QueueFrame(frame);
        }, DispatcherPriority.Loaded);
    }

    private void ConnectSharedVideo(IEmulatedMachine machine)
    {
        machine.Video.TrySetBorrowedFramePresenter(
            (ReadOnlySpan<byte> pixels, int width, int height, int pitch, long sequence, TimeSpan timestamp) =>
                TryPresentBorrowedFrame(machine, pixels, width, height, pitch, sequence, timestamp),
            _frameReadyHandler, () => CanDeferBorrowedFrame(machine));
        machine.Video.TrySetD3D11FramePresenter(
            frame => TryPresentSharedFrame(machine, frame.Width, frame.Height, frame.Sequence, frame.Timestamp,
                (surface, metadata) => surface is VeldridVideoSurface d3d11 && d3d11.TryPresentD3D11(frame, metadata)),
            () => CanPresentSharedFrame(machine, EmulationVideoRenderer.Direct3D11), keyedTransfer: true);
        machine.Video.TrySetOpenGlFramePresenter(
            frame => TryPresentSharedFrame(machine, frame.Width, frame.Height, frame.Sequence, frame.Timestamp,
                (surface, metadata) => surface is OpenGlVideoSurface openGl && openGl.TryPresentSharedOpenGl(frame, metadata)),
            () => CanPresentSharedFrame(machine, EmulationVideoRenderer.OpenGL));
        machine.Video.TrySetVulkanFramePresenter(
            frame => TryPresentSharedFrame(machine, frame.Width, frame.Height, frame.Sequence, frame.Timestamp,
                (surface, metadata) => surface is VeldridVideoSurface vulkan && vulkan.TryPresentVulkan(frame, metadata)),
            () => CanPresentSharedFrame(machine, EmulationVideoRenderer.Vulkan));
    }

    private static void DisconnectSharedVideo(IEmulatedMachine machine)
    {
        machine.Video.TrySetBorrowedFramePresenter(null);
        machine.Video.TrySetD3D11FramePresenter(null);
        machine.Video.TrySetOpenGlFramePresenter(null);
        machine.Video.TrySetVulkanFramePresenter(null);
    }

    private bool CanDeferBorrowedFrame(IEmulatedMachine machine)
    {
        if (_disposed || !_presentationEnabled || !Monitor.TryEnter(_surfaceGate)) return false;
        try
        {
            return ReferenceEquals(_machine, machine) && _surface is WpfVideoSurface { CanPresentBorrowed: true }
                && EmulationVideoProcessingConfigurationFunctions.DeinterlacingForDisplay(_videoProcessing)
                    == EmulationDeinterlacingMode.Off;
        }
        finally { Monitor.Exit(_surfaceGate); }
    }

    private bool TryPresentBorrowedFrame(IEmulatedMachine machine, ReadOnlySpan<byte> pixels,
        int width, int height, int pitch, long sequence, TimeSpan timestamp)
    {
        if (_disposed || !_presentationEnabled || !Monitor.TryEnter(_surfaceGate)) return false;
        var metadata = new VideoFrame(ReadOnlyMemory<byte>.Empty, width, height, pitch,
            EmulationPixelFormat.Xrgb8888, (float)width / height, sequence, timestamp);
        long generation = Volatile.Read(ref _presentationGeneration);
        try
        {
            if (_disposed || !_presentationEnabled || !ReferenceEquals(_machine, machine)
                || _surface is not WpfVideoSurface { CanPresentBorrowed: true } wpf
                || EmulationVideoProcessingConfigurationFunctions.DeinterlacingForDisplay(_videoProcessing)
                    != EmulationDeinterlacingMode.Off
                || FrameAspectRatio(metadata) != Volatile.Read(ref _layoutImageAspect))
                return false;
            PrepareHistory(generation);
            if (!wpf.TryPresentBorrowed(pixels, metadata)) return false;
            lock (_fieldGate) _fields.Reset();
        }
        finally { Monitor.Exit(_surfaceGate); }
        UpdateFrameRate(metadata);
        NotifyFrameCompleted(metadata, generation);
        return true;
    }

    private bool CanPresentSharedFrame(IEmulatedMachine machine, EmulationVideoRenderer renderer)
    {
        if (_disposed || !_presentationEnabled || !Monitor.TryEnter(_surfaceGate))
            return false;
        try
        {
            return ReferenceEquals(_machine, machine) && _surface.Renderer == renderer
                && (_surface is VeldridVideoSurface { CanPresentD3D11: true }
                    or VeldridVideoSurface { CanPresentVulkan: true }
                    or OpenGlVideoSurface { CanPresentSharedOpenGl: true });
        }
        finally { Monitor.Exit(_surfaceGate); }
    }

    private bool TryPresentSharedFrame(IEmulatedMachine machine, int width, int height, long sequence, TimeSpan timestamp,
        Func<IEmulationVideoSurface, VideoFrame, bool> present)
    {
        if (_disposed || !_presentationEnabled || !Monitor.TryEnter(_surfaceGate))
            return false;

        var frame = new VideoFrame(ReadOnlyMemory<byte>.Empty, width, height, checked(width * 4),
            EmulationPixelFormat.Xrgb8888, (float)width / height, sequence, timestamp);
        long generation = Volatile.Read(ref _presentationGeneration);
        try
        {
            if (_disposed || !_presentationEnabled || !ReferenceEquals(_machine, machine)
                || FrameAspectRatio(frame) != Volatile.Read(ref _layoutImageAspect)
                || !present(_surface, frame))
                return false;
            _lastSharedGpuTicket = Interlocked.Increment(ref _gpuFrameTicket);
            lock (_fieldGate) _fields.Reset();
        }
        catch (Exception error)
        {
            Trace.TraceWarning("Shared video presentation failed: {0}", error);
            return false;
        }
        finally
        {
            Monitor.Exit(_surfaceGate);
        }
        UpdateFrameRate(frame);
        NotifyFrameCompleted(frame, generation);
        return true;
    }

    private void VideoFrameReady(object? sender, VideoFrame frame)
    {
        if (!ReferenceEquals(sender, _machine)) return;
        long generation = Volatile.Read(ref _presentationGeneration);
        lock (_fieldGate)
        {
            if (_disposed || !ReferenceEquals(sender, _machine)
                || generation != Volatile.Read(ref _presentationGeneration)) return;
            UpdateFrameRate(frame);
            if (EmulationVideoPixelFunctions.HasPixels(frame))
                _fields.Receive(frame, _machine.Video.FramesPerSecond);
            else _fields.Reset();
        }
        if (!EmulationVideoPixelFunctions.HasPixels(frame))
        {
            NotifyFrameCompleted(frame, generation);
            return;
        }
        if (!_presentationEnabled)
        {
            if (!_disposed) NotifyFrameCompleted(frame, generation);
            return;
        }
        if (FrameAspectRatio(frame) == Volatile.Read(ref _layoutImageAspect))
        {
            QueueFrame(frame, generation);
            return;
        }

        _view.Dispatcher.BeginInvoke(() =>
        {
            if (_disposed || !_presentationEnabled || generation != Volatile.Read(ref _presentationGeneration)) return;
            var latest = _machine.Video.LatestFrame ?? frame;
            var aspect = FrameAspectRatio(latest);
            if (aspect == Volatile.Read(ref _layoutImageAspect)) return;
            FitScreen(aspect, updateLayout: true);
            QueueFrame(latest, generation);
        }, DispatcherPriority.Render);
    }

    private (VideoFrame? Output, VideoFrame? Source) PresentationFrame()
    {
        lock (_fieldGate)
        {
            if (_disposed) return (null, null);
            if (_fields.Latest is null && _machine.Video.LatestFrame is { } frame
                && EmulationVideoPixelFunctions.HasPixels(frame))
            {
                _fields.Receive(frame, _machine.Video.FramesPerSecond);
            }
            return (_fields.Compose(EmulationVideoProcessingConfigurationFunctions.DeinterlacingForDisplay(_videoProcessing)), _fields.Latest);
        }
    }

    private VideoFrame PresentFrame(VideoFrame fallback)
    {
        var (output, source) = PresentationFrame();
        if (output is not null && source is not null && !ReferenceEquals(output, source))
            _surface.PresentTransient(WithVideoSignal(output, source), WithVideoSignal(source, source));
        else
        {
            var displayed = output ?? fallback;
            _surface.Present(WithVideoSignal(displayed, displayed));
        }
        return source ?? fallback;
    }

    private VideoFrame WithVideoSignal(VideoFrame frame, VideoFrame source)
    {
        if (_videoProcessing.DisplayTechnology != EmulationVideoDisplayTechnology.Crt
            && !EmulationVideoProcessingConfigurationFunctions.UsesPanelSignal(_videoProcessing)) return frame;

        return frame with
        {
            SignalStandard = source.SignalStandard ?? _machine.Runtime.Region,
            SignalFieldRate = source.SignalFieldRate > 0 ? source.SignalFieldRate : _machine.Video.FramesPerSecond,
            SignalFieldHeight = source.SignalFieldHeight > 0 ? source.SignalFieldHeight : source.Height
        };
    }

    private void QueueFrame(VideoFrame frame, long? submissionGeneration = null)
    {
        long generation = submissionGeneration ?? Volatile.Read(ref _presentationGeneration);
        if (_disposed || !_presentationEnabled || generation != Volatile.Read(ref _presentationGeneration)) return;
        if (!EmulationVideoPixelFunctions.HasPixels(frame))
        {
            NotifyFrameCompleted(frame, generation);
            return;
        }
        if (_surface.Renderer == EmulationVideoRenderer.Wpf)
        {
            if (Interlocked.Exchange(ref _framePending, MachineVideoPresentationConstants.ActiveFramePending)
                != MachineVideoPresentationConstants.InactiveFramePending) return;
            _view.Dispatcher.BeginInvoke(() =>
            {
                try { PresentOnUi(frame, generation); }
                finally { Interlocked.Exchange(ref _framePending, MachineVideoPresentationConstants.InactiveFramePending); }
            });
            return;
        }
        if (!_shaderPrepared) SetShaderLoading(true);
        lock (_gpuFrameGate)
        {
            if (_disposed || !_presentationEnabled) return;
            _pendingGpuTicket = Interlocked.Increment(ref _gpuFrameTicket);
            _pendingGpuFrame = frame;
            _pendingGpuGeneration = generation;
            _gpuFrameAvailable.Set();
        }
    }

    private void ProcessGpuFrames()
    {
        while (true)
        {
            _gpuFrameAvailable.WaitOne();
            if (_gpuWorkerCancellation.IsCancellationRequested) return;
            while (true)
            {
                VideoFrame? frame;
                long presentationGeneration;
                long ticket;
                lock (_gpuFrameGate)
                {
                    frame = _pendingGpuFrame;
                    ticket = _pendingGpuTicket;
                    presentationGeneration = _pendingGpuGeneration;
                    _pendingGpuFrame = null;
                }
                if (frame is null) break;
                Exception? error = null;
                long generation = 0;
                try
                {
                    lock (_surfaceGate)
                    {
                        if (_disposed || !_presentationEnabled
                            || ticket < _lastSharedGpuTicket
                            || presentationGeneration != Volatile.Read(ref _presentationGeneration)) continue;
                        PrepareHistory(presentationGeneration);
                        frame = PresentFrame(frame);
                        generation = Volatile.Read(ref _shaderLoadGeneration);
                        _shaderPrepared = true;
                    }
                }
                catch (Exception exception) { error = exception; }
                if (error is not null)
                {
                    _view.Dispatcher.BeginInvoke(() =>
                    {
                        if (presentationGeneration == Volatile.Read(ref _presentationGeneration))
                            FallbackAfterGpuFailure(frame);
                    });
                    lock (_gpuFrameGate) _pendingGpuFrame = null;
                    break;
                }
                if (presentationGeneration != Volatile.Read(ref _presentationGeneration)) continue;
                CompleteShaderLoading(generation);
                NotifyFrameCompleted(frame, presentationGeneration);
            }
        }
    }

    private void PresentOnUi(VideoFrame frame, long generation)
    {
        if (_disposed || !_presentationEnabled) return;
        lock (_surfaceGate)
        {
            if (_disposed || !_presentationEnabled || generation != Volatile.Read(ref _presentationGeneration)) return;
            PrepareHistory(generation);
            frame = PresentFrame(frame);
        }
        CompleteShaderLoading(Volatile.Read(ref _shaderLoadGeneration));
        NotifyFrameCompleted(frame, generation);
    }

    private void PrepareHistory(long generation)
    {
        if (_historyGeneration == generation) return;
        _surface.ResetHistory();
        _historyGeneration = generation;
    }

    private void SetShaderLoading(bool loading)
    {
        if (_shaderLoading == loading) return;
        _shaderLoading = loading;
        if (_view.Dispatcher.CheckAccess()) ShaderLoadingChanged?.Invoke(loading);
        else _view.Dispatcher.BeginInvoke(() =>
        {
            if (!_disposed && _shaderLoading == loading) ShaderLoadingChanged?.Invoke(loading);
        });
    }

    private void CompleteShaderLoading(long generation)
    {
        if (!_shaderLoading || generation != Volatile.Read(ref _shaderLoadGeneration)) return;
        _view.Dispatcher.BeginInvoke(() =>
        {
            if (generation == Volatile.Read(ref _shaderLoadGeneration)) SetShaderLoading(false);
        });
    }

    private void FallbackAfterGpuFailure(VideoFrame frame)
    {
        if (_disposed) return;
        SetRenderer(EmulationVideoRenderer.Wpf, frame);
    }

    private void FrameCompleted(CompletedVideoFrame completed)
    {
        if (_disposed || completed.Generation != Volatile.Read(ref _presentationGeneration)) return;
        VideoFrame frame = completed.Frame;
        if (_lastCompletedGeneration == completed.Generation && _lastCompletedSequence == frame.Sequence) return;
        _lastCompletedGeneration = completed.Generation;
        _lastCompletedSequence = frame.Sequence;
        Interlocked.Increment(ref _presentedFrameCount);
        if (_layoutHasPeripheralScreens != HasVisiblePeripheralScreens)
            FitScreenToLatestFrame();
        UpdatePeripheralScreens();
        FramePresented?.Invoke(this, frame);
    }

    private bool HasVisiblePeripheralScreens => _showPeripheralScreens && _machine.Video.PeripheralScreens.Count != 0;

    internal void TogglePeripheralScreens()
    {
        if (_disposed || _machine.Video.PeripheralScreens.Count == 0)
            return;
        _showPeripheralScreens = !_showPeripheralScreens;
        FitScreenToLatestFrame();
        UpdatePeripheralScreens();
    }

    private void PeripheralScreensChanged(object? sender, EventArgs args)
    {
        if (_disposed || Interlocked.Exchange(ref _peripheralUpdatePending, 1) != 0)
            return;

        _view.Dispatcher.BeginInvoke(() =>
        {
            Interlocked.Exchange(ref _peripheralUpdatePending, 0);
            if (_disposed || !_presentationEnabled)
                return;
            if (_layoutHasPeripheralScreens != HasVisiblePeripheralScreens)
                FitScreenToLatestFrame();
            else
                UpdatePeripheralScreens();
        }, DispatcherPriority.Render);
    }

    private void UpdatePeripheralScreens()
    {
        if (_presentationEnabled)
            _peripheralScreens.Update(_displayHost, _peripheralVideoSize, _showPeripheralScreens ? _machine.Video.PeripheralScreens : []);
    }

    internal static double FrameAspectRatio(VideoFrame frame) => frame.AspectRatio > 0 && float.IsFinite(frame.AspectRatio) ? frame.AspectRatio : frame.Width / (double)frame.ImageHeight;
    private void NotifyFrameCompleted(VideoFrame frame, long generation)
    {
        var completed = new CompletedVideoFrame(frame, generation);
        lock (_completionGate)
        {
            if (_disposed || generation != Volatile.Read(ref _presentationGeneration)) return;
            Interlocked.Exchange(ref _latestCompletedFrame, completed);
        }
        var now = Stopwatch.GetTimestamp();
        var previous = Interlocked.Read(ref _lastUiFrameNotification);
        if (previous != 0 && Stopwatch.GetElapsedTime(previous, now)
                < TimeSpan.FromMilliseconds(MachineVideoPresentationConstants.UiFrameNotificationMilliseconds))
            return;
        if (_view.Dispatcher.CheckAccess())
        {
            Interlocked.Exchange(ref _lastUiFrameNotification, now);
            FrameCompleted(Interlocked.Exchange(ref _latestCompletedFrame, null) ?? completed);
            return;
        }
        if (Interlocked.CompareExchange(ref _uiFramePending, 1, 0) != 0) return;
        Interlocked.Exchange(ref _lastUiFrameNotification, now);
        _view.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var latest = Interlocked.Exchange(ref _latestCompletedFrame, null);
                if (latest is not null) FrameCompleted(latest);
            }
            finally { Interlocked.Exchange(ref _uiFramePending, 0); }
        });
    }

    private void UpdateFrameRate(VideoFrame frame)
    {
        lock (_frameRateGate)
        {
            if (_disposed) return;
            var now = _measurementClock.GetTimestamp();
            // A new sequence or emulated-time origin starts a new measurement, never a negative rate.
            if (_emulatedWindowStarted is null || frame.Sequence <= _previousFrameSequence || frame.Timestamp < _previousEmulatedTime)
            {
                _frameWindowStarted = now;
                _emulatedWindowStarted = frame.Timestamp;
                _framesInWindow = MachineVideoPresentationConstants.InactiveFramePending;
                _measuredFramesPerSecond = MachineVideoPresentationConstants.EmptyMeasurement;
                _executionRate = null;
            }
            else _framesInWindow++;
            _previousFrameSequence = frame.Sequence;
            _previousEmulatedTime = frame.Timestamp;
            var elapsed = _measurementClock.GetElapsedTime(_frameWindowStarted, now);
            if (elapsed < TimeSpan.FromSeconds(MachineVideoPresentationConstants.FrameRateWindowSeconds)) return;
            _measuredFramesPerSecond = _framesInWindow / elapsed.TotalSeconds;
            _executionRate = EmulationSdk.MachineExecution.MeasureExecutionRate(frame.Timestamp - _emulatedWindowStarted.Value,
                elapsed, _machine.Runtime.ProcessorClockHz);
            _framesInWindow = MachineVideoPresentationConstants.InactiveFramePending;
            _frameWindowStarted = now;
            _emulatedWindowStarted = frame.Timestamp;
        }
    }

    private IEmulationVideoSurface CreateSurface(EmulationVideoRenderer renderer)
    {
        IEmulationVideoSurface surface;
        try { surface = _createSurface(renderer); }
        catch when (renderer != EmulationVideoRenderer.Wpf)
        {
            surface = _createSurface(EmulationVideoRenderer.Wpf);
        }
        var configured = false;
        try
        {
            surface.SetVideoProcessing(_videoProcessing);
            configured = true;
            return surface;
        }
        finally { if (!configured) surface.Dispose(); }
    }
}
