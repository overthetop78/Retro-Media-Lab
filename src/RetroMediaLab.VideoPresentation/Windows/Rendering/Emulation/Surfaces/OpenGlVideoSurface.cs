using RetroMediaLab.VideoPresentation.Windows.Constants.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Factories.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Surfaces;

internal sealed class OpenGlVideoSurface : HwndHost, IEmulationVideoSurface
{
    private const int ProgramCacheCapacity = 8;

    private readonly object _contextGate = new();
    private readonly Dictionary<(EmulationVideoSampling, EmulationVideoDisplayTechnology), OpenGlVideoProcessingProgram> _programs = new();
    private readonly Queue<(EmulationVideoSampling, EmulationVideoDisplayTechnology)> _programOrder = new();
    private IntPtr _hwnd;
    private IntPtr _dc;
    private IntPtr _context;
    private nint _sharedContext;
    private nint _producerContext;
    private uint _sharedTexture;
    private OpenGlVideoProcessingProgram? _sharedProgram;
    private EmulationVideoSampling _sharedSampling;
    private int _sharedWidth;
    private int _sharedHeight;
    private WriteableBitmap? _snapshot;
    private VideoFrame? _snapshotSourceFrame;
    private EmulationVideoProcessingSize _snapshotOutputSize;
    private EmulationVideoProcessingConfiguration _snapshotConfiguration = EmulationVideoProcessingConfigurationFunctions.Normalize(null);
    private readonly IEmulationVideoProcessingPipeline _videoProcessingPipeline;
    private bool _rasterVector;
    private readonly SoftwareEmulationVideoProcessingPipeline _vectorPipeline = new();
    private readonly SoftwareEmulationVideoProcessingPipeline _snapshotPipeline = new();
    private bool _disposed;
    private OpenGlVideoProcessingProgram? _program;
    private EmulationVideoSampling _programSampling;
    private EmulationVideoDisplayTechnology _programDisplayTechnology;
    private uint _texture;
    private uint _historyTexture;
    private ActiveTextureDelegate? _activeTexture;
    private bool _hasHistory;
    private readonly EPaperRefreshClock _ePaperClock = new();
    private byte[]? _deditheringWorkspace;
    private float? _gpuPanelDecoder;
    private readonly FilterDisplayConnection _displayConnection = new();
    private int _historyWidth;
    private int _historyHeight;
    private TimeSpan _historyTimestamp;
    private long _historySequence;
    private EmulationVideoProcessingConfiguration _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(null);
    public FrameworkElement View => this;
    public BitmapSource? Snapshot => EnsureSnapshot();
    public EmulationVideoRenderer Renderer => EmulationVideoRenderer.OpenGL;
    public IntPtr InputHandle => _hwnd;
    public EmulationVideoProcessingConfiguration VideoProcessing => _videoProcessing;
    public Task<BitmapSource?> CaptureSnapshotAsync() => EmulationVideoSnapshotFunctions.CreateAsync(ReadSnapshotSource(), _snapshotConfiguration, _snapshotOutputSize);

    internal OpenGlVideoSurface()
    {
        Focusable = true;
        _videoProcessingPipeline = EmulationVideoProcessingPipelineFactory.Create(EmulationVideoRenderer.OpenGL);
    }

    public void SetVideoProcessing(EmulationVideoProcessingConfiguration configuration)
    {
        var displayTechnologyChanged = _videoProcessing.DisplayTechnology != configuration.DisplayTechnology;
        _videoProcessing = EmulationVideoProcessingConfigurationFunctions.ForRendering(configuration);
        if (displayTechnologyChanged) ResetHistory();
        _snapshot = null;
    }

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        lock (_contextGate) return BuildVideoWindow(hwndParent);
    }

    private HandleRef BuildVideoWindow(HandleRef hwndParent)
    {
        var initialized = false;
        try
        {
            _hwnd = NativeVideoWindowFunctions.Create(hwndParent.Handle, (int)ActualWidth, (int)ActualHeight);
            if (_hwnd == IntPtr.Zero) throw new InvalidOperationException("Unable to create the OpenGL video window.");
            _dc = GetDC(_hwnd);
            var descriptor = new PixelFormatDescriptor
            {
                Size = (ushort)Marshal.SizeOf<PixelFormatDescriptor>(), Version = 1,
                Flags = OpenGlVideoConstants.PixelFormatDrawToWindow |
                    OpenGlVideoConstants.PixelFormatSupportOpenGl |
                    OpenGlVideoConstants.PixelFormatDoubleBuffer,
                PixelType = OpenGlVideoConstants.PixelTypeRgba,
                ColorBits = 32,
                DepthBits = 0,
                LayerType = OpenGlVideoConstants.MainPlane
            };
            var format = ChoosePixelFormat(_dc, ref descriptor);
            if (format == 0 || !SetPixelFormat(_dc, format, ref descriptor))
                throw new InvalidOperationException("OpenGL could not select a compatible pixel format.");
            _context = WglCreateContext(_dc);
            if (_context == IntPtr.Zero) throw new InvalidOperationException("OpenGL could not create a rendering context.");
            WglMakeCurrent(_dc, _context);
            _activeTexture = LoadActiveTexture();
            _activeTexture(OpenGlVideoConstants.Texture0);
            GlGenTextures(1, out _texture);
            GlBindTexture(OpenGlVideoConstants.Texture2D, _texture);
            GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureWrapS, OpenGlVideoConstants.Clamp);
            GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureWrapT, OpenGlVideoConstants.Clamp);
            _activeTexture(OpenGlVideoConstants.Texture1);
            GlGenTextures(1, out _historyTexture);
            GlBindTexture(OpenGlVideoConstants.Texture2D, _historyTexture);
            GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureWrapS, OpenGlVideoConstants.Clamp);
            GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureWrapT, OpenGlVideoConstants.Clamp);
            _activeTexture(OpenGlVideoConstants.Texture0);
            WglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
            initialized = true;
            return new HandleRef(this, _hwnd);
        
        }
        finally
        {
            if (!initialized && _hwnd != IntPtr.Zero) DestroyWindowCore(new HandleRef(this, _hwnd));
        }
    }
    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        lock (_contextGate) DestroyVideoWindow(hwnd);
    }

    private void DestroyVideoWindow(HandleRef hwnd)
    {
        try
        {
            ReleaseSharedContext();
            if (_context != IntPtr.Zero)
            {
                WglMakeCurrent(_dc, _context);
                try
                {
                    EmulationVideoCleanupFunctions.RunAll(
                        () => EmulationVideoCleanupFunctions.DisposeAll(_programs.Values),
                        () => { if (_texture != 0) GlDeleteTextures(1, ref _texture); },
                        () => { if (_historyTexture != 0) GlDeleteTextures(1, ref _historyTexture); },
                        ResetHistory);
                }
                finally
                {
                    try { WglMakeCurrent(IntPtr.Zero, IntPtr.Zero); }
                    finally { WglDeleteContext(_context); }
                }
            }
        }
        finally
        {
            _program = null;
            _programs.Clear();
            _programOrder.Clear();
            _texture = 0;
            _historyTexture = 0;
            _activeTexture = null;
            _context = IntPtr.Zero;
            try { if (_dc != IntPtr.Zero) ReleaseDC(hwnd.Handle, _dc); }
            finally
            {
                _dc = IntPtr.Zero;
                try { NativeVideoWindowFunctions.Destroy(hwnd.Handle); }
                finally { _hwnd = IntPtr.Zero; }
            }
        }
    }

    public void Present(VideoFrame frame)
    {
        lock (_contextGate) PresentCore(frame);
    }

    private void PresentCore(VideoFrame frame)
    {
        if (_context == IntPtr.Zero || _hwnd == IntPtr.Zero) return;
        var clientSize = NativeVideoWindowFunctions.GetClientSize(_hwnd);
        var outputSize = new EmulationVideoProcessingSize(Math.Max(1, clientSize.Width), Math.Max(1, clientSize.Height));
        var configuration = _videoProcessing;
        var vector = configuration.DisplayTechnology == EmulationVideoDisplayTechnology.Vector;
        var nativeVector = vector && frame.VectorSegments.HasValue;
        var rasterVector = vector && !nativeVector;
        var processed = nativeVector
            ? _vectorPipeline.Process(configuration, frame, new(frame.Width, frame.Height), outputSize)
            : frame;
        var gpuConfiguration = nativeVector
            ? new EmulationVideoProcessingConfiguration()
            : rasterVector ? configuration with { Sampling = EmulationVideoSampling.Bilinear, SignalSimulation = new() }
            : configuration;
        if (_rasterVector != rasterVector)
        {
            _hasHistory = false;
            _rasterVector = rasterVector;
        }
        byte[] pixels;
        var pixelOffset = 0;
        if (processed.PixelFormat == EmulationPixelFormat.Xrgb8888
            && processed.Pitch == checked(processed.Width * 4)
            && MemoryMarshal.TryGetArray(processed.Pixels, out var sourceSegment)
            && sourceSegment.Array is not null)
        {
            pixels = sourceSegment.Array;
            pixelOffset = sourceSegment.Offset;
        }
        else pixels = EmulationVideoPixelFunctions.ToBgra32(processed);
        var prepared = EmulationImageRestorationFunctions.ApplyDedithering(
            pixels.AsSpan(pixelOffset, checked(processed.Width * processed.Height * 4)), processed.Width, processed.Height,
            gpuConfiguration.Restoration.Dedithering, ref _deditheringWorkspace);
        if (prepared is not null)
        {
            pixels = prepared;
            pixelOffset = 0;
        }
        var panelSignal = PanelSignalVideoShader.ForPresentation(gpuConfiguration, frame);
        var panelDecoder = panelSignal?.Tuning.Y;
        if (_gpuPanelDecoder != panelDecoder)
        {
            _hasHistory = false;
            _gpuPanelDecoder = panelDecoder;
        }
        var connected = _displayConnection.Apply(
            pixels.AsSpan(pixelOffset, checked(processed.Width * processed.Height * 4)), processed,
            gpuConfiguration, panelSignal.HasValue);
        if (connected is not null)
        {
            pixels = connected;
            pixelOffset = 0;
        }
        nint previousDc = WglGetCurrentDC();
        nint previousContext = WglGetCurrentContext();
        if (!WglMakeCurrent(_dc, _context))
            throw new InvalidOperationException("OpenGL could not activate its rendering context.");
        try
        {
            EnsureProgram(gpuConfiguration);
            var paper = gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.EPaper;
            var refresh = paper ? _ePaperClock.Advance(gpuConfiguration.EPaper, processed.Width, processed.Height, frame.Timestamp) : default;
            if (!paper)
                _ePaperClock.Reset();
            var fixedPixel = gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.FixedPixel;
            var temporalDisplay = gpuConfiguration.DisplayTechnology != EmulationVideoDisplayTechnology.Normal
                || gpuConfiguration.SignalSimulation.StandardIntensity > 0;
            var hasHistory = !paper && temporalDisplay && _hasHistory && _historyWidth == processed.Width && _historyHeight == processed.Height && (fixedPixel ? frame.Timestamp >= _historyTimestamp : frame.Sequence >= _historySequence);
            var elapsedMilliseconds = hasHistory ? (frame.Timestamp - _historyTimestamp).TotalMilliseconds : 0;
            var filter = gpuConfiguration.Sampling is EmulationVideoSampling.Bilinear
                or EmulationVideoSampling.SharpBilinear
                or EmulationVideoSampling.Hq2x
                or EmulationVideoSampling.Hq3x
                or EmulationVideoSampling.Hq4x
                or EmulationVideoSampling.SuperTwoXSai
                or EmulationVideoSampling.SuperEagle
                ? OpenGlVideoConstants.Linear : OpenGlVideoConstants.Nearest;
            if (hasHistory || refresh.HasPrevious || refresh.CaptureHistory)
            {
                _activeTexture!(OpenGlVideoConstants.Texture1);
                GlBindTexture(OpenGlVideoConstants.Texture2D, _historyTexture);
                if (refresh.CaptureHistory) UploadFrame(pixels, pixelOffset, processed.Width, processed.Height, false);
                GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureMinFilter, filter);
                GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureMagFilter, filter);
            }
            _activeTexture!(OpenGlVideoConstants.Texture0);
            GlBindTexture(OpenGlVideoConstants.Texture2D, _texture);
            GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureMinFilter, filter);
            GlTexParameteri(OpenGlVideoConstants.Texture2D, OpenGlVideoConstants.TextureMagFilter, filter);
            UploadFrame(pixels, pixelOffset, processed.Width, processed.Height, rasterVector);
            GlViewport(0, 0, clientSize.Width, clientSize.Height);
            GlClearColor(0, 0, 0, 1); GlClear(OpenGlVideoConstants.ColorBufferBit);
            _program!.Use(gpuConfiguration, processed.Width, processed.Height,
                Math.Max(1, clientSize.Width), Math.Max(1, clientSize.Height),
                hasHistory, elapsedMilliseconds, frame.Sequence,
                panelSignal ?? CrtSignal.From(gpuConfiguration.Crt, frame, EmulationVideoProcessingConfigurationFunctions.EffectiveAspectRatio(gpuConfiguration)),
                gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.Plasma ? FilterPlasmaAutomaticBrightnessLimiter.MeasureBgra(pixels.AsSpan(pixelOffset, processed.Width * processed.Height * 4)) : 0f,
                panelSignal.HasValue, frame.SegmentLevels, refresh);
            GlEnable(OpenGlVideoConstants.Texture2D);
            GlBegin(OpenGlVideoConstants.Quads);
            GlTexCoord2f(0, 1); GlVertex2f(-1, -1);
            GlTexCoord2f(0, 0); GlVertex2f(-1, 1);
            GlTexCoord2f(1, 0); GlVertex2f(1, 1);
            GlTexCoord2f(1, 1); GlVertex2f(1, -1);
            GlEnd();
            _program.Stop();
            SwapBuffers(_dc);
            if (temporalDisplay && !paper)
            {
                (_texture, _historyTexture) = (_historyTexture, _texture);
                _hasHistory = true;
                _historyWidth = processed.Width;
                _historyHeight = processed.Height;
                _historyTimestamp = frame.Timestamp;
                _historySequence = frame.Sequence;
            }
            else if (!nativeVector && !paper) ResetHistory();
            _snapshotSourceFrame = processed;
            _snapshotOutputSize = outputSize;
            _snapshotConfiguration = gpuConfiguration;
            _snapshot = null;
        }
        finally
        {
            if (!WglMakeCurrent(previousDc, previousContext))
                throw new InvalidOperationException("OpenGL could not restore the previous context after CPU presentation.");
        }
    }

    internal bool CanPresentSharedOpenGl => !_disposed && _dc != 0
        && _videoProcessing.DisplayTechnology == EmulationVideoDisplayTechnology.Normal
        && _videoProcessing.Restoration.Dedithering == 0
        && _videoProcessing.SignalSimulation.StandardIntensity == 0
        && !EmulationVideoProcessingConfigurationFunctions.UsesPanelSignal(_videoProcessing);

    internal unsafe bool TryPresentSharedOpenGl(OpenGlVideoFrame shared, VideoFrame frame)
    {
        lock (_contextGate)
        {
            if (!CanPresentSharedOpenGl || GetPixelFormat(_dc) != shared.PixelFormat
                || WglGetCurrentContext() != shared.Context)
                return false;

            nint sourceDc = WglGetCurrentDC();
            bool copySubmitted = false;
            try
            {
                if (_producerContext != shared.Context || _sharedContext == 0)
                {
                    ReleaseSharedContext();
                    _sharedContext = WglCreateContext(_dc);
                    if (_sharedContext == 0 || !WglShareLists(shared.Context, _sharedContext))
                    {
                        ReleaseSharedContext();
                        return false;
                    }
                    _producerContext = shared.Context;
                }

                if (!WglMakeCurrent(_dc, _sharedContext))
                    return false;
                nint waitAddress = WglGetProcAddress("glWaitSync");
                nint copyAddress = WglGetProcAddress("glCopyImageSubData");
                if (waitAddress is 0 or 1 or 2 or 3 or -1 || copyAddress is 0 or 1 or 2 or 3 or -1)
                    return false;

                var configuration = _videoProcessing;
                if (_sharedProgram is null || _sharedSampling != configuration.Sampling)
                {
                    _sharedProgram?.Dispose();
                    _sharedProgram = null;
                    _sharedProgram = new OpenGlVideoProcessingProgram(configuration.Sampling, configuration.DisplayTechnology);
                    _sharedSampling = configuration.Sampling;
                }

                if (_sharedTexture == 0)
                    GlGenTextures(1, out _sharedTexture);
                LoadActiveTexture()(OpenGlVideoConstants.Texture0);
                const uint target = OpenGlVideoConstants.Texture2D;
                GlBindTexture(target, _sharedTexture);
                if (_sharedWidth != frame.Width || _sharedHeight != frame.Height)
                {
                    const int Rgba8 = 0x8058;
                    GlTexImage2D(target, 0, Rgba8, frame.Width, frame.Height, 0,
                        OpenGlVideoConstants.Bgra, OpenGlVideoConstants.UnsignedByte, IntPtr.Zero);
                    _sharedWidth = frame.Width;
                    _sharedHeight = frame.Height;
                }

                uint filter = configuration.Sampling is EmulationVideoSampling.Bilinear or EmulationVideoSampling.SharpBilinear
                    or EmulationVideoSampling.Hq2x or EmulationVideoSampling.Hq3x or EmulationVideoSampling.Hq4x
                    or EmulationVideoSampling.SuperTwoXSai or EmulationVideoSampling.SuperEagle
                    ? OpenGlVideoConstants.Linear : OpenGlVideoConstants.Nearest;
                GlTexParameteri(target, OpenGlVideoConstants.TextureMinFilter, filter);
                GlTexParameteri(target, OpenGlVideoConstants.TextureMagFilter, filter);
                GlTexParameteri(target, OpenGlVideoConstants.TextureWrapS, OpenGlVideoConstants.Clamp);
                GlTexParameteri(target, OpenGlVideoConstants.TextureWrapT, OpenGlVideoConstants.Clamp);
                ((delegate* unmanaged<nint, uint, ulong, void>)waitAddress)(shared.Fence, 0, ulong.MaxValue);
                ((delegate* unmanaged<uint, uint, int, int, int, int, uint, uint, int, int, int, int, int, int, int, void>)copyAddress)(
                    shared.Texture, target, 0, 0, 0, 0, _sharedTexture, target, 0, 0, 0, 0, frame.Width, frame.Height, 1);
                copySubmitted = true;
                var client = NativeVideoWindowFunctions.GetClientSize(_hwnd);
                GlViewport(0, 0, client.Width, client.Height);
                GlClearColor(0, 0, 0, 1);
                GlClear(OpenGlVideoConstants.ColorBufferBit);
                _sharedProgram.Use(configuration, frame.Width, frame.Height, Math.Max(1, client.Width), Math.Max(1, client.Height),
                    false, 0, frame.Sequence,
                    CrtSignal.From(configuration.Crt, frame, EmulationVideoProcessingConfigurationFunctions.EffectiveAspectRatio(configuration)),
                    0, false, null, default);
                GlEnable(target);
                GlBegin(OpenGlVideoConstants.Quads);
                GlTexCoord2f(0, 1); GlVertex2f(-1, -1);
                GlTexCoord2f(0, 0); GlVertex2f(-1, 1);
                GlTexCoord2f(1, 0); GlVertex2f(1, 1);
                GlTexCoord2f(1, 1); GlVertex2f(1, -1);
                GlEnd();
                _sharedProgram.Stop();
                if (GlGetError() != 0 || !SwapBuffers(_dc))
                    return false;

                _snapshotSourceFrame = frame;
                _snapshotOutputSize = new(Math.Max(1, client.Width), Math.Max(1, client.Height));
                _snapshotConfiguration = configuration;
                _snapshot = null;
                return true;
            }
            finally
            {
                try
                {
                    if (copySubmitted)
                    {
                        nint returnedFence = 0;
                        nint deleteAddress = 0;
                        bool transferred = false;
                        try
                        {
                            if (shared.ReturnFence is not null)
                            {
                                nint fenceAddress = WglGetProcAddress("glFenceSync");
                                deleteAddress = WglGetProcAddress("glDeleteSync");
                                if (fenceAddress is not (0 or 1 or 2 or 3 or -1)
                                    && deleteAddress is not (0 or 1 or 2 or 3 or -1))
                                {
                                    const uint syncGpuCommandsComplete = 0x9117;
                                    returnedFence = ((delegate* unmanaged<uint, uint, nint>)fenceAddress)(syncGpuCommandsComplete, 0);
                                    if (returnedFence != 0)
                                    {
                                        GlFlush();
                                        transferred = shared.ReturnFence(returnedFence);
                                    }
                                }
                            }
                        }
                        finally
                        {
                            if (!transferred)
                            {
                                try { GlFinish(); }
                                finally
                                {
                                    if (returnedFence != 0)
                                        ((delegate* unmanaged<nint, void>)deleteAddress)(returnedFence);
                                }
                            }
                        }
                    }
                }
                finally
                {
                    if (!WglMakeCurrent(sourceDc, shared.Context))
                        throw new InvalidOperationException("OpenGL could not restore the producer context.");
                }
            }
        }
    }

    internal unsafe VideoFrame? ReadSnapshotSource()
    {
        lock (_contextGate)
        {
            if (_snapshotSourceFrame is not { } frame || !frame.Pixels.IsEmpty || _sharedTexture == 0)
                return _snapshotSourceFrame;

            nint previousDc = WglGetCurrentDC();
            nint previousContext = WglGetCurrentContext();
            if (!WglMakeCurrent(_dc, _sharedContext))
                return null;
            try
            {
                byte[] pixels = new byte[checked(frame.Pitch * frame.Height)];
                GlBindTexture(OpenGlVideoConstants.Texture2D, _sharedTexture);
                fixed (byte* data = pixels)
                    GlGetTexImage(OpenGlVideoConstants.Texture2D, 0, OpenGlVideoConstants.Bgra,
                        OpenGlVideoConstants.UnsignedByte, (nint)data);
                return _snapshotSourceFrame = frame with { Pixels = pixels };
            }
            finally { WglMakeCurrent(previousDc, previousContext); }
        }
    }

    private void ReleaseSharedContext()
    {
        if (_sharedContext == 0)
            return;
        nint previousDc = WglGetCurrentDC();
        nint previousContext = WglGetCurrentContext();
        try
        {
            if (WglMakeCurrent(_dc, _sharedContext))
            {
                _sharedProgram?.Dispose();
                if (_sharedTexture != 0)
                    GlDeleteTextures(1, ref _sharedTexture);
            }
        }
        finally
        {
            try { WglMakeCurrent(previousDc, previousContext); }
            finally
            {
                WglDeleteContext(_sharedContext);
                _sharedContext = _producerContext = 0;
                _sharedProgram = null;
                _sharedTexture = 0;
                _sharedWidth = _sharedHeight = 0;
            }
        }
    }

    private static void UploadFrame(byte[] pixels, int offset, int width, int height, bool srgb)
    {
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            var format = srgb ? OpenGlVideoConstants.Srgb8Alpha8 : OpenGlVideoConstants.Rgba;
            GlTexImage2D(OpenGlVideoConstants.Texture2D, 0, (int)format, width, height, 0,
                OpenGlVideoConstants.Bgra, OpenGlVideoConstants.UnsignedByte, IntPtr.Add(handle.AddrOfPinnedObject(), offset));
        }
        finally { handle.Free(); }
    }

    public new void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { base.Dispose(); }
        finally
        {
            _snapshot = null;
            _snapshotSourceFrame = null;
            EmulationVideoCleanupFunctions.RunAll(_videoProcessingPipeline.Dispose, _snapshotPipeline.Dispose, _vectorPipeline.Dispose);
        }
    }

    public void ResetHistory()
    {
        _displayConnection.ResetHistory();
        _ePaperClock.Reset();
        _hasHistory = false;
        _historyWidth = 0;
        _historyHeight = 0;
        _historyTimestamp = TimeSpan.Zero;
        _historySequence = 0;
        _snapshotPipeline.ResetTemporalHistory();
        _vectorPipeline.ResetTemporalHistory();
    }

    private void EnsureProgram(EmulationVideoProcessingConfiguration configuration)
    {
        if (_program is not null && _programSampling == configuration.Sampling
            && _programDisplayTechnology == configuration.DisplayTechnology) return;
        var key = (configuration.Sampling, configuration.DisplayTechnology);
        if (!_programs.TryGetValue(key, out var program))
        {
            program = new OpenGlVideoProcessingProgram(configuration.Sampling, configuration.DisplayTechnology);
            _programs.Add(key, program);
            _programOrder.Enqueue(key);
            if (_programs.Count > ProgramCacheCapacity)
            {
                var oldest = _programOrder.Dequeue();
                _programs.Remove(oldest, out var retired);
                retired!.Dispose();
            }
        }

        _program = program;
        _programSampling = configuration.Sampling;
        _programDisplayTechnology = configuration.DisplayTechnology;
        ResetHistory();
    }

    private BitmapSource? EnsureSnapshot()
        => EmulationVideoSnapshotFunctions.Ensure(ref _snapshot, ReadSnapshotSource(), _snapshotPipeline, _snapshotConfiguration, _snapshotOutputSize);

    private static ActiveTextureDelegate LoadActiveTexture()
    {
        var address = WglGetProcAddress("glActiveTexture");
        if (address == IntPtr.Zero || address == new IntPtr(1) || address == new IntPtr(2)
            || address == new IntPtr(3) || address == new IntPtr(-1))
            address = WglGetProcAddress("glActiveTextureARB");
        if (address == IntPtr.Zero || address == new IntPtr(1) || address == new IntPtr(2)
            || address == new IntPtr(3) || address == new IntPtr(-1))
            throw new InvalidOperationException("OpenGL multitexturing is unavailable.");
        return Marshal.GetDelegateForFunctionPointer<ActiveTextureDelegate>(address);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PixelFormatDescriptor
    {
        public ushort Size, Version; public uint Flags; public byte PixelType, ColorBits, RedBits, RedShift,
            GreenBits, GreenShift, BlueBits, BlueShift, AlphaBits, AlphaShift, AccumBits, AccumRedBits,
            AccumGreenBits, AccumBlueBits, AccumAlphaBits, DepthBits, StencilBits, AuxBuffers, LayerType, Reserved;
        public uint LayerMask, VisibleMask, DamageMask;
    }
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")] private static extern int ChoosePixelFormat(IntPtr dc, ref PixelFormatDescriptor descriptor);
    [DllImport("gdi32.dll")] private static extern bool SetPixelFormat(IntPtr dc, int format, ref PixelFormatDescriptor descriptor);
    [DllImport("gdi32.dll")] private static extern bool SwapBuffers(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern int GetPixelFormat(nint dc);
    [DllImport("opengl32.dll", EntryPoint = "wglShareLists")] private static extern bool WglShareLists(nint source, nint destination);
    [DllImport("opengl32.dll", EntryPoint = "wglGetCurrentContext")] private static extern nint WglGetCurrentContext();
    [DllImport("opengl32.dll", EntryPoint = "wglGetCurrentDC")] private static extern nint WglGetCurrentDC();
    [DllImport("opengl32.dll", EntryPoint = "glFinish")] private static extern void GlFinish();
    [DllImport("opengl32.dll", EntryPoint = "glFlush")] private static extern void GlFlush();
    [DllImport("opengl32.dll", EntryPoint = "glGetError")] private static extern uint GlGetError();
    [DllImport("opengl32.dll", EntryPoint = "glGetTexImage")] private static extern void GlGetTexImage(uint target, int level, uint format, uint type, nint pixels);
    [DllImport("opengl32.dll", EntryPoint = "wglCreateContext")] private static extern IntPtr WglCreateContext(IntPtr dc);
    [DllImport("opengl32.dll", EntryPoint = "wglMakeCurrent")] private static extern bool WglMakeCurrent(IntPtr dc, IntPtr context);
    [DllImport("opengl32.dll", EntryPoint = "wglDeleteContext")] private static extern bool WglDeleteContext(IntPtr context);
    [DllImport("opengl32.dll", EntryPoint = "wglGetProcAddress", CharSet = CharSet.Ansi)]
    private static extern IntPtr WglGetProcAddress(string name);
    [DllImport("opengl32.dll", EntryPoint = "glViewport")] private static extern void GlViewport(int x, int y, int width, int height);
    [DllImport("opengl32.dll", EntryPoint = "glClearColor")] private static extern void GlClearColor(float red, float green, float blue, float alpha);
    [DllImport("opengl32.dll", EntryPoint = "glClear")] private static extern void GlClear(uint mask);
    [DllImport("opengl32.dll", EntryPoint = "glGenTextures")] private static extern void GlGenTextures(int count, out uint texture);
    [DllImport("opengl32.dll", EntryPoint = "glDeleteTextures")] private static extern void GlDeleteTextures(int count, ref uint texture);
    [DllImport("opengl32.dll", EntryPoint = "glBindTexture")] private static extern void GlBindTexture(uint target, uint texture);
    [DllImport("opengl32.dll", EntryPoint = "glTexParameteri")] private static extern void GlTexParameteri(uint target, uint name, uint value);
    [DllImport("opengl32.dll", EntryPoint = "glTexImage2D")] private static extern void GlTexImage2D(uint target, int level, int internalFormat, int width, int height, int border, uint format, uint type, IntPtr pixels);
    [DllImport("opengl32.dll", EntryPoint = "glEnable")] private static extern void GlEnable(uint capability);
    [DllImport("opengl32.dll", EntryPoint = "glBegin")] private static extern void GlBegin(uint mode);
    [DllImport("opengl32.dll", EntryPoint = "glEnd")] private static extern void GlEnd();
    [DllImport("opengl32.dll", EntryPoint = "glTexCoord2f")] private static extern void GlTexCoord2f(float x, float y);
    [DllImport("opengl32.dll", EntryPoint = "glVertex2f")] private static extern void GlVertex2f(float x, float y);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void ActiveTextureDelegate(uint texture);
}
