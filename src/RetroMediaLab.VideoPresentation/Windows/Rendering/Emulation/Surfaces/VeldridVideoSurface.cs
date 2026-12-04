using RetroMediaLab.Emulation.Interfaces;
using ID3D11Device = Vortice.Direct3D11.ID3D11Device;
using ID3D11Texture2D = Vortice.Direct3D11.ID3D11Texture2D;
using Vortice.DXGI;
using RetroMediaLab.VideoPresentation.Windows.Functions.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Factories.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing;
using RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Processing.Shaders;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RetroMediaLab.Emulation;
using Veldrid;

namespace RetroMediaLab.VideoPresentation.Windows.Rendering.Emulation.Surfaces;

internal sealed class VeldridVideoSurface : HwndHost, IEmulationVideoSurface
{
    private const int PipelineCacheCapacity = 8;
    private const int SharedMutexAbandoned = 0x80;
    private const int SharedMutexTimeout = 0x102;
    private const string SharedMutexAcquireFailure = "Unexpected shared DXGI mutex acquisition result.";

    private readonly GraphicsBackend _backend;
    private readonly object _deviceGate = new();
    private IntPtr _hwnd;
    private GraphicsDevice? _device;
    private DeviceBuffer? _vertexBuffer;
    private DeviceBuffer? _parameterBuffer;
    private Texture? _texture;
    private TextureView? _textureView;
    private Texture? _historyTexture;
    private TextureView? _historyTextureView;
    private ResourceLayout? _layout;
    private ResourceSet? _set;
    private Pipeline? _pipeline;
    private CommandList? _commands;
    private readonly Dictionary<(EmulationVideoSampling, EmulationVideoDisplayTechnology), (Pipeline Pipeline, Shader[] Shaders)> _pipelines = new();
    private readonly Queue<(EmulationVideoSampling, EmulationVideoDisplayTechnology)> _pipelineOrder = new();
    private int _width;
    private int _height;
    private EmulationVideoSampling _sampling;
    private EmulationVideoDisplayTechnology _displayTechnology;
    private uint _swapchainWidth;
    private uint _swapchainHeight;
    private bool _hasHistory;
    private readonly EPaperRefreshClock _ePaperClock = new();
    private byte[]? _deditheringWorkspace;
    private float? _gpuPanelDecoder;
    private readonly FilterDisplayConnection _displayConnection = new();
    private TimeSpan _historyTimestamp;
    private long _historySequence;
    private WriteableBitmap? _snapshot;
    private VideoFrame? _snapshotSourceFrame;
    private readonly VulkanSharedVideoFrame?[] _vulkanSharedFrames = new VulkanSharedVideoFrame?[2];
    private readonly long[] _vulkanSharedGenerations = new long[2];
    private bool _vulkanSharingUnavailable;
    private sealed class D3D11FrameImport : IDisposable
    {
        internal nint Handle;
        internal long Generation;
        internal Texture? Texture;
        internal IDXGIKeyedMutex? Mutex;

        public void Dispose()
        {
            try { Mutex?.Dispose(); }
            finally
            {
                try { Texture?.Dispose(); }
                finally { Handle = 0; Generation = 0; Texture = null; Mutex = null; }
            }
        }
    }
    private readonly D3D11FrameImport[] _sharedImports = [new(), new()];
    private EmulationVideoProcessingSize _snapshotOutputSize;
    private EmulationVideoProcessingConfiguration _snapshotConfiguration = EmulationVideoProcessingConfigurationFunctions.Normalize(null);
    private readonly IEmulationVideoProcessingPipeline _videoProcessingPipeline;
    private bool _presentedVector;
    private readonly SoftwareEmulationVideoProcessingPipeline _vectorPipeline = new();
    private readonly SoftwareEmulationVideoProcessingPipeline _snapshotPipeline = new();
    private bool _disposed;
    private EmulationVideoProcessingConfiguration _videoProcessing = EmulationVideoProcessingConfigurationFunctions.Normalize(null);

    internal VeldridVideoSurface(GraphicsBackend backend)
    {
        _backend = backend;
        _videoProcessingPipeline = EmulationVideoProcessingPipelineFactory.Create(backend == GraphicsBackend.Vulkan ? EmulationVideoRenderer.Vulkan : EmulationVideoRenderer.Direct3D11);
        Focusable = true;
    }

    public FrameworkElement View => this;
    public BitmapSource? Snapshot => EnsureSnapshot();
    public EmulationVideoRenderer Renderer => _backend == GraphicsBackend.Vulkan ? EmulationVideoRenderer.Vulkan : EmulationVideoRenderer.Direct3D11;
    public IntPtr InputHandle => _hwnd;
    public EmulationVideoProcessingConfiguration VideoProcessing => _videoProcessing;
    public Task<BitmapSource?> CaptureSnapshotAsync() => EmulationVideoSnapshotFunctions.CreateAsync(ReadSnapshotSource(), _snapshotConfiguration, _snapshotOutputSize);

    public void SetVideoProcessing(EmulationVideoProcessingConfiguration configuration)
    {
        var displayTechnologyChanged = _videoProcessing.DisplayTechnology != configuration.DisplayTechnology;
        _videoProcessing = EmulationVideoProcessingConfigurationFunctions.ForRendering(configuration);
        if (displayTechnologyChanged)
        {
            _hasHistory = false;
            _historyTimestamp = TimeSpan.Zero;
            _historySequence = 0;
        }
        _snapshot = null;
    }

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        _hwnd = NativeVideoWindowFunctions.Create(hwndParent.Handle, (int)ActualWidth, (int)ActualHeight);
        if (_hwnd == IntPtr.Zero) throw new InvalidOperationException("Unable to create the emulation video window.");
        return new HandleRef(this, _hwnd);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        NativeVideoWindowFunctions.Destroy(hwnd.Handle);
        _hwnd = IntPtr.Zero;
    }

    public void Present(VideoFrame frame)
    {
        lock (_deviceGate) PresentCore(frame);
    }

    public void ResetHistory()
    {
        lock (_deviceGate)
        {
            _displayConnection.ResetHistory();
            _ePaperClock.Reset();
            _hasHistory = false;
            _historyTimestamp = TimeSpan.Zero;
            _historySequence = 0;
            _snapshotPipeline.ResetTemporalHistory();
            _vectorPipeline.ResetTemporalHistory();
        }
    }

    internal bool CanPresentD3D11 => !_disposed && _hwnd != IntPtr.Zero && _backend == GraphicsBackend.Direct3D11
        && _videoProcessing.DisplayTechnology == EmulationVideoDisplayTechnology.Normal
        && _videoProcessing.Restoration.Dedithering == 0
        && !EmulationVideoProcessingConfigurationFunctions.UsesPanelSignal(_videoProcessing);

    internal unsafe bool TryPresentD3D11(D3D11VideoFrame shared, VideoFrame frame)
    {
        lock (_deviceGate)
        {
            var configuration = _videoProcessing;
            if (!CanPresentD3D11 || (uint)shared.Slot >= _sharedImports.Length)
                return false;
            if (shared.Generation != 0 && shared.Generation < _sharedImports[shared.Slot].Generation)
                return false;

            EnsureDevice();
            if (_texture is not null && (_width != frame.Width || _height != frame.Height
                || _texture.Format != Veldrid.PixelFormat.B8_G8_R8_A8_UNorm))
                _device!.WaitForIdle();
            EnsureFrameResources(frame.Width, frame.Height, false);
            EnsurePipeline(configuration.Sampling, configuration.DisplayTechnology);
            ResizeSwapchainToClient();
            var imported = EnsureSharedTexture(shared);
            nint pointer = imported.Mutex!.NativePointer;
            var acquire = (delegate* unmanaged[Stdcall]<nint, ulong, uint, int>)(*(nint**)pointer)[8];
            var client = NativeVideoWindowFunctions.GetClientSize(_hwnd);
            int acquired = acquire(pointer, shared.AcquireKey, 0);
            if (acquired == SharedMutexTimeout)
                return false;
            if (acquired == SharedMutexAbandoned)
            {
                imported.Dispose();
                return false;
            }
            if (acquired != 0)
            {
                Marshal.ThrowExceptionForHR(acquired);
                throw new COMException(SharedMutexAcquireFailure, acquired);
            }
            bool released = true;
            try
            {
                shared.Acquired?.Invoke();
                _device!.UpdateBuffer(_parameterBuffer!, 0, Parameters(configuration, frame.Width, frame.Height,
                    Math.Max(1, client.Width), Math.Max(1, client.Height), false, 0, frame.Sequence,
                    CrtSignal.From(configuration.Crt, frame, EmulationVideoProcessingConfigurationFunctions.EffectiveAspectRatio(configuration)),
                    0, false, null, default));
                _commands!.Begin();
                _commands.CopyTexture(imported.Texture!, _texture!);
                DrawProcessedFrame(_device.MainSwapchain.Framebuffer);
                _commands.End();
                _device.SubmitCommands(_commands);
            }
            finally
            {
                try { imported.Mutex.ReleaseSync(0); }
                catch (Exception error)
                {
                    released = false;
                    System.Diagnostics.Trace.TraceWarning("D3D11 shared frame release after submission failed: {0}", error);
                    imported.Dispose();
                }
            }
            if (!released)
                return false;
            try { _device!.SwapBuffers(_device.MainSwapchain); }
            catch (Exception error)
            {
                System.Diagnostics.Trace.TraceWarning("D3D11 swapchain presentation failed: {0}", error);
                return false;
            }
            _hasHistory = false;
            _historyTimestamp = TimeSpan.Zero;
            _historySequence = 0;
            _snapshotSourceFrame = frame;
            _snapshotOutputSize = new(Math.Max(1, client.Width), Math.Max(1, client.Height));
            _snapshotConfiguration = configuration;
            _snapshot = null;
            return true;
        }
    }

    internal bool CanPresentVulkan => !_disposed && _hwnd != IntPtr.Zero && _backend == GraphicsBackend.Vulkan
        && !_vulkanSharingUnavailable && _videoProcessing.DisplayTechnology == EmulationVideoDisplayTechnology.Normal
        && _videoProcessing.Restoration.Dedithering == 0
        && _videoProcessing.SignalSimulation.StandardIntensity == 0
        && !EmulationVideoProcessingConfigurationFunctions.UsesPanelSignal(_videoProcessing);

    internal bool TryPresentVulkan(VulkanVideoFrame shared, VideoFrame frame)
    {
        lock (_deviceGate)
        {
            if (!CanPresentVulkan)
                return false;
            if ((uint)shared.Slot >= (uint)_vulkanSharedFrames.Length
                || shared.Generation < _vulkanSharedGenerations[shared.Slot])
                return false;

            EnsureDevice();
            if (_vulkanSharingUnavailable)
                return false;
            if (_vulkanSharedFrames[shared.Slot] is not { } imported || !imported.Matches(shared))
            {
                _vulkanSharedFrames[shared.Slot]?.Dispose();
                _vulkanSharedFrames[shared.Slot] = null;
                try
                {
                    imported = _vulkanSharedFrames[shared.Slot] = new(_device!, shared);
                    _vulkanSharedGenerations[shared.Slot] = shared.Generation;
                }
                catch (Exception ex) when (ex is InvalidOperationException or VeldridException)
                {
                    _vulkanSharingUnavailable = true;
                    System.Diagnostics.Trace.TraceWarning("Vulkan frame sharing unavailable: {0}", ex.Message);
                    return false;
                }
            }

            var configuration = _videoProcessing;
            EnsureFrameResources(frame.Width, frame.Height, false, rgba: true);
            EnsurePipeline(configuration.Sampling, configuration.DisplayTechnology);
            ResizeSwapchainToClient();
            var client = NativeVideoWindowFunctions.GetClientSize(_hwnd);
            _device!.UpdateBuffer(_parameterBuffer!, 0, Parameters(configuration, frame.Width, frame.Height,
                Math.Max(1, client.Width), Math.Max(1, client.Height), false, 0, frame.Sequence,
                CrtSignal.From(configuration.Crt, frame, EmulationVideoProcessingConfigurationFunctions.EffectiveAspectRatio(configuration)),
                0, false, null, default));

            _commands!.Begin();
            DrawProcessedFrame(_device.MainSwapchain.Framebuffer);
            _commands.End();
            imported.CopyTo(_texture!);
            shared.Consumed?.Invoke();

            // The producer must wait for the return signal once the copy is queued.
            try
            {
                _device.SubmitCommands(_commands);
                _device.SwapBuffers(_device.MainSwapchain);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Vulkan swapchain presentation failed: {0}", ex.Message);
                return false;
            }

            _hasHistory = false;
            _historyTimestamp = TimeSpan.Zero;
            _historySequence = 0;
            _snapshotSourceFrame = frame;
            _snapshotOutputSize = new(Math.Max(1, client.Width), Math.Max(1, client.Height));
            _snapshotConfiguration = configuration;
            _snapshot = null;
            return true;
        }
    }

    private D3D11FrameImport EnsureSharedTexture(D3D11VideoFrame shared)
    {
        var target = _sharedImports[shared.Slot];
        if (target.Handle == shared.SharedHandle && target.Generation == shared.Generation && target.Texture is not null
            && target.Texture.Width == shared.Width && target.Texture.Height == shared.Height)
            return target;

        if (target.Texture is not null) _device!.WaitForIdle();
        target.Dispose();
        nint pointer = _device!.GetD3D11Info().Device;
        Marshal.AddRef(pointer);
        using var device = new ID3D11Device(pointer);
        var opened = device.OpenSharedResource<ID3D11Texture2D>(shared.SharedHandle);
        bool imported = false;
        try
        {
            target.Mutex = opened.QueryInterface<IDXGIKeyedMutex>();
            target.Texture = _device.ResourceFactory.CreateTexture((ulong)opened.NativePointer,
                TextureDescription.Texture2D((uint)shared.Width, (uint)shared.Height, 1, 1,
                    Veldrid.PixelFormat.B8_G8_R8_A8_UNorm, TextureUsage.Sampled));
            imported = true;
            GC.SuppressFinalize(opened);
            target.Handle = shared.SharedHandle;
            target.Generation = shared.Generation;
            return target;
        }
        finally
        {
            if (!imported)
            {
                opened.Dispose();
                target.Dispose();
            }
        }
    }

    internal VideoFrame? ReadSnapshotSource()
    {
        lock (_deviceGate)
        {
            if (_snapshotSourceFrame is not { } frame || !frame.Pixels.IsEmpty || _device is null || _texture is null)
                return _snapshotSourceFrame;

            using var staging = _device.ResourceFactory.CreateTexture(TextureDescription.Texture2D(
                (uint)frame.Width, (uint)frame.Height, 1, 1, _texture.Format, TextureUsage.Staging));
            using var commands = _device.ResourceFactory.CreateCommandList();
            commands.Begin();
            commands.CopyTexture(_texture, staging);
            commands.End();
            _device.SubmitCommands(commands);
            if (_backend == GraphicsBackend.Vulkan)
                _device.WaitForIdle();
            var map = _device.Map(staging, Veldrid.MapMode.Read);
            try
            {
                byte[] pixels = new byte[checked(frame.Pitch * frame.Height)];
                for (int row = 0; row < frame.Height; row++)
                    Marshal.Copy(map.Data + checked(row * (int)map.RowPitch), pixels, row * frame.Pitch, frame.Pitch);
                if (_texture.Format == Veldrid.PixelFormat.R8_G8_B8_A8_UNorm)
                    for (int i = 0; i < pixels.Length; i += 4)
                        (pixels[i], pixels[i + 2]) = (pixels[i + 2], pixels[i]);
                return _snapshotSourceFrame = frame with { Pixels = pixels };
            }
            finally
            {
                _device.Unmap(staging);
            }
        }
    }

    private void DisposeSharedTexture()
    {
        EmulationVideoCleanupFunctions.RunAll(_sharedImports[0].Dispose, _sharedImports[1].Dispose);
    }

    private void PresentCore(VideoFrame frame)
    {
        if (_hwnd == IntPtr.Zero) return;
        var clientSize = NativeVideoWindowFunctions.GetClientSize(_hwnd);
        var outputSize = new EmulationVideoProcessingSize(Math.Max(1, clientSize.Width), Math.Max(1, clientSize.Height));
        var configuration = _videoProcessing;
        var vector = configuration.DisplayTechnology == EmulationVideoDisplayTechnology.Vector;
        if (_presentedVector && !(vector && frame.VectorSegments.HasValue)) _vectorPipeline.ResetTemporalHistory();
        _presentedVector = vector && frame.VectorSegments.HasValue;
        var nativeVector = vector && frame.VectorSegments.HasValue;
        var rasterVector = vector && !nativeVector;
        var processed = nativeVector
            ? _vectorPipeline.Process(configuration, frame, new(frame.Width, frame.Height), outputSize)
            : frame;
        var gpuConfiguration = nativeVector
            ? new EmulationVideoProcessingConfiguration()
            : rasterVector ? configuration with { Sampling = EmulationVideoSampling.Bilinear, SignalSimulation = new() }
            : configuration;
        byte[]? convertedPixels = null;
        ReadOnlySpan<byte> pixels;
        if (processed.PixelFormat == EmulationPixelFormat.Xrgb8888
            && processed.Pitch == checked(processed.Width * 4))
            pixels = processed.Pixels.Span;
        else
        {
            convertedPixels = EmulationVideoPixelFunctions.ToBgra32(processed);
            pixels = convertedPixels;
        }
        var prepared = EmulationImageRestorationFunctions.ApplyDedithering(pixels, processed.Width, processed.Height,
            gpuConfiguration.Restoration.Dedithering, ref _deditheringWorkspace);
        if (prepared is not null) pixels = prepared.AsSpan(0, pixels.Length);
        var panelSignal = PanelSignalVideoShader.ForPresentation(gpuConfiguration, frame);
        var panelDecoder = panelSignal?.Tuning.Y;
        if (_gpuPanelDecoder != panelDecoder)
        {
            _hasHistory = false;
            _gpuPanelDecoder = panelDecoder;
        }
        var connected = _displayConnection.Apply(pixels, processed, gpuConfiguration, panelSignal.HasValue);
        if (connected is not null) pixels = connected.AsSpan(0, checked(processed.Width * processed.Height * 4));
        EnsureDevice();
        EnsureFrameResources(processed.Width, processed.Height, rasterVector);
        EnsurePipeline(gpuConfiguration.Sampling, gpuConfiguration.DisplayTechnology);
        // Le worker possède le redimensionnement GPU ; le thread WPF ne doit jamais attendre sa porte.
        ResizeSwapchainToClient();
        var paper = gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.EPaper;
        var refresh = paper ? _ePaperClock.Advance(gpuConfiguration.EPaper, processed.Width, processed.Height, frame.Timestamp) : default;
        if (!paper)
            _ePaperClock.Reset();
        _device!.UpdateTexture(_texture!, pixels, 0, 0, 0, (uint)processed.Width, (uint)processed.Height, 1, 0, 0);
        var fixedPixel = gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.FixedPixel;
        var plasma = gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.Plasma;
        var segmentDisplay = gpuConfiguration.DisplayTechnology == EmulationVideoDisplayTechnology.SegmentDisplay;
        var temporalDisplay = fixedPixel || plasma || segmentDisplay || rasterVector
            || paper
            || gpuConfiguration.SignalSimulation.StandardIntensity > 0;
        var hasHistory = !paper && temporalDisplay && _hasHistory && (fixedPixel || segmentDisplay ? frame.Timestamp >= _historyTimestamp : frame.Sequence >= _historySequence);
        var elapsedMilliseconds = hasHistory ? (frame.Timestamp - _historyTimestamp).TotalMilliseconds : 0;
        _device!.UpdateBuffer(_parameterBuffer!, 0, Parameters(
            gpuConfiguration, processed.Width, processed.Height,
            Math.Max(1, clientSize.Width), Math.Max(1, clientSize.Height),
            hasHistory, elapsedMilliseconds, frame.Sequence,
            panelSignal ?? CrtSignal.From(gpuConfiguration.Crt, frame, EmulationVideoProcessingConfigurationFunctions.EffectiveAspectRatio(gpuConfiguration)),
            plasma ? FilterPlasmaAutomaticBrightnessLimiter.MeasureBgra(pixels) : 0f, panelSignal.HasValue, frame.SegmentLevels, refresh));
        _commands!.Begin();
        if (refresh.CaptureHistory)
            _commands.CopyTexture(_texture!, _historyTexture!);
        DrawProcessedFrame(_device.MainSwapchain.Framebuffer);
        _commands.End();
        _device.SubmitCommands(_commands);
        _device.SwapBuffers(_device.MainSwapchain);
        if (temporalDisplay && !paper)
        {
            _device.UpdateTexture(_historyTexture!, pixels, 0, 0, 0, (uint)processed.Width, (uint)processed.Height, 1, 0, 0);
            _hasHistory = true;
            _historyTimestamp = frame.Timestamp;
            _historySequence = frame.Sequence;
        }
        else
        {
            _hasHistory = false;
            _historyTimestamp = TimeSpan.Zero;
            _historySequence = 0;
        }
        _snapshotSourceFrame = processed;
        _snapshotOutputSize = outputSize;
        _snapshotConfiguration = gpuConfiguration;
        _snapshot = null;
    }

    private void EnsureDevice()
    {
        if (_device is null)
        {
            var options = new GraphicsDeviceOptions(false, null, true, ResourceBindingModel.Improved, true, true);
            var source = SwapchainSource.CreateWin32(_hwnd, NativeVideoWindowFunctions.ModuleHandle);
            var clientSize = NativeVideoWindowFunctions.GetClientSize(_hwnd);
            _swapchainWidth = (uint)clientSize.Width;
            _swapchainHeight = (uint)clientSize.Height;
            var swapchain = new SwapchainDescription(source, _swapchainWidth, _swapchainHeight, null, false, true);
            if (_backend == GraphicsBackend.Vulkan)
            {
                try
                {
                    _device = GraphicsDevice.CreateVulkan(options, swapchain, VulkanSharedVideoFrame.DeviceOptions);
                }
                catch (VeldridException)
                {
                    _vulkanSharingUnavailable = true;
                    _device = GraphicsDevice.CreateVulkan(options, swapchain);
                }
            }
            else
                _device = GraphicsDevice.CreateD3D11(options, swapchain);
            _commands = _device.ResourceFactory.CreateCommandList();
            _layout = _device.ResourceFactory.CreateResourceLayout(new ResourceLayoutDescription(
                new ResourceLayoutElementDescription("VideoParameters", ResourceKind.UniformBuffer, ShaderStages.Fragment),
                new ResourceLayoutElementDescription("Source", ResourceKind.TextureReadOnly, ShaderStages.Fragment),
                new ResourceLayoutElementDescription("History", ResourceKind.TextureReadOnly, ShaderStages.Fragment),
                new ResourceLayoutElementDescription("PointSampler", ResourceKind.Sampler, ShaderStages.Fragment),
                new ResourceLayoutElementDescription("LinearSampler", ResourceKind.Sampler, ShaderStages.Fragment)));
        }
    }

    private void EnsureFrameResources(int width, int height, bool srgb, bool rgba = false)
    {
        var format = rgba ? Veldrid.PixelFormat.R8_G8_B8_A8_UNorm
            : srgb ? Veldrid.PixelFormat.B8_G8_R8_A8_UNorm_SRgb : Veldrid.PixelFormat.B8_G8_R8_A8_UNorm;
        if (_texture is not null && _width == width && _height == height && _texture.Format == format) return;
        var factory = _device!.ResourceFactory;
        Texture? texture = null;
        TextureView? textureView = null;
        Texture? historyTexture = null;
        TextureView? historyTextureView = null;
        DeviceBuffer? parameterBuffer = null;
        ResourceSet? set = null;
        DeviceBuffer? vertexBuffer = null;
        try
        {
            texture = factory.CreateTexture(TextureDescription.Texture2D((uint)width, (uint)height, 1, 1, format, TextureUsage.Sampled));
            textureView = factory.CreateTextureView(texture);
            historyTexture = factory.CreateTexture(TextureDescription.Texture2D((uint)width, (uint)height, 1, 1, format, TextureUsage.Sampled));
            historyTextureView = factory.CreateTextureView(historyTexture);
            parameterBuffer = factory.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<VideoParameters>(), BufferUsage.UniformBuffer));
            set = factory.CreateResourceSet(new ResourceSetDescription(_layout!, parameterBuffer, textureView, historyTextureView, _device.PointSampler, _device.LinearSampler));
            var vertices = new[]
            {
                new Vertex(-1, -1, 0, 1), new Vertex(-1, 1, 0, 0),
                new Vertex(1, -1, 1, 1), new Vertex(1, 1, 1, 0)
            };
            vertexBuffer = factory.CreateBuffer(new BufferDescription((uint)(vertices.Length * Marshal.SizeOf<Vertex>()), BufferUsage.VertexBuffer));
            _device.UpdateBuffer(vertexBuffer, 0, vertices);
            DisposeFrameResources();
            _texture = texture; texture = null;
            _textureView = textureView; textureView = null;
            _historyTexture = historyTexture; historyTexture = null;
            _historyTextureView = historyTextureView; historyTextureView = null;
            _parameterBuffer = parameterBuffer; parameterBuffer = null;
            _set = set; set = null;
            _vertexBuffer = vertexBuffer; vertexBuffer = null;
            _width = width;
            _height = height;
            _hasHistory = false;
            _historyTimestamp = TimeSpan.Zero;
            _historySequence = 0;
        }
        finally
        {
            EmulationVideoCleanupFunctions.DisposeAll(new IDisposable?[]
            {
                set, parameterBuffer, textureView, texture, historyTextureView, historyTexture, vertexBuffer
            });
        }
    }

    private void EnsurePipeline(EmulationVideoSampling sampling, EmulationVideoDisplayTechnology displayTechnology)
    {
        if (_pipeline is not null && _sampling == sampling && _displayTechnology == displayTechnology) return;

        var key = (sampling, displayTechnology);
        if (!_pipelines.TryGetValue(key, out var cached))
            cached = CreatePipeline(sampling, displayTechnology);

        _pipeline = cached.Pipeline;
        _sampling = sampling;
        _displayTechnology = displayTechnology;
        _hasHistory = false;
        _historyTimestamp = TimeSpan.Zero;
        _historySequence = 0;
    }

    private (Pipeline Pipeline, Shader[] Shaders) CreatePipeline(EmulationVideoSampling sampling, EmulationVideoDisplayTechnology displayTechnology)
    {
        var factory = _device!.ResourceFactory;
        Shader[]? shaders = null;
        Pipeline? pipeline = null;
        try
        {
            var output = _device.MainSwapchain.Framebuffer.OutputDescription;
            var outputEncodesSrgb = output.ColorAttachments[0].Format is
                Veldrid.PixelFormat.B8_G8_R8_A8_UNorm_SRgb or Veldrid.PixelFormat.R8_G8_B8_A8_UNorm_SRgb;
            var fragment = VeldridVideoProcessingShaders.Fragment(sampling, displayTechnology, outputEncodesSrgb);
            shaders = VeldridShaderBytecode.Create(factory, VeldridVideoProcessingShaders.Vertex, fragment);
            var shaderSet = PresentationShaderSet(shaders);
            pipeline = factory.CreateGraphicsPipeline(new GraphicsPipelineDescription(
                BlendStateDescription.SingleOverrideBlend, DepthStencilStateDescription.Disabled,
                RasterizerStateDescription.CullNone, PrimitiveTopology.TriangleStrip, shaderSet,
                [_layout!], output));

            if (_pipelines.Count == PipelineCacheCapacity)
            {
                var oldest = _pipelineOrder.Dequeue();
                var retired = _pipelines[oldest];
                _pipelines.Remove(oldest);
                _device.DisposeWhenIdle(retired.Pipeline);
                foreach (var shader in retired.Shaders) _device.DisposeWhenIdle(shader);
            }

            var key = (sampling, displayTechnology);
            var result = (Pipeline: pipeline, Shaders: shaders);
            _pipelines.Add(key, result);
            _pipelineOrder.Enqueue(key);
            pipeline = null;
            shaders = null;
            return result;
        }
        finally
        {
            EmulationVideoCleanupFunctions.DisposeAll(new IDisposable?[] { pipeline }.Concat(shaders ?? Array.Empty<Shader>()));
        }
    }

    private void DisposePipelines()
    {
        try
        {
            EmulationVideoCleanupFunctions.DisposeAll(_pipelines.Values.SelectMany(
                entry => new IDisposable[] { entry.Pipeline }.Concat(entry.Shaders)));
        }
        finally
        {
            _pipelines.Clear();
            _pipelineOrder.Clear();
            _pipeline = null;
        }
    }

    private void ResizeSwapchainToClient()
    {
        if (_device is null || _hwnd == IntPtr.Zero) return;
        var clientSize = NativeVideoWindowFunctions.GetClientSize(_hwnd);
        if ((uint)clientSize.Width == _swapchainWidth && (uint)clientSize.Height == _swapchainHeight) return;
        _device.ResizeMainWindow((uint)clientSize.Width, (uint)clientSize.Height);
        _swapchainWidth = (uint)clientSize.Width;
        _swapchainHeight = (uint)clientSize.Height;
    }

    private static ShaderSetDescription PresentationShaderSet(Shader[] shaders) => new(
        [new VertexLayoutDescription(
            new VertexElementDescription("Position", VertexElementSemantic.TextureCoordinate, VertexElementFormat.Float2),
            new VertexElementDescription("TexCoord", VertexElementSemantic.TextureCoordinate, VertexElementFormat.Float2))], shaders);

    private void DrawProcessedFrame(Framebuffer target)
    {
        _commands!.SetFramebuffer(target);
        _commands.ClearColorTarget(0, RgbaFloat.Black);
        _commands.SetPipeline(_pipeline!);
        _commands.SetVertexBuffer(0, _vertexBuffer!);
        _commands.SetGraphicsResourceSet(0, _set!);
        _commands.Draw(4);
    }

    private BitmapSource? EnsureSnapshot()
        => EmulationVideoSnapshotFunctions.Ensure(ref _snapshot, ReadSnapshotSource(), _snapshotPipeline, _snapshotConfiguration, _snapshotOutputSize);

    private void DisposeFrameResources()
    {
        _ePaperClock.Reset();
        var resources = new IDisposable?[]
        {
            _set, _parameterBuffer, _textureView, _texture, _historyTextureView, _historyTexture, _vertexBuffer
        };
        _set = null;
        _parameterBuffer = null;
        _textureView = null;
        _texture = null;
        _historyTextureView = null;
        _historyTexture = null;
        _vertexBuffer = null;
        _hasHistory = false;
        _historyTimestamp = TimeSpan.Zero;
        _historySequence = 0;
        EmulationVideoCleanupFunctions.DisposeAll(resources);
    }

    public new void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            lock (_deviceGate)
            {
                try { _device?.WaitForIdle(); }
                finally
                {
                    EmulationVideoCleanupFunctions.RunAll(
                        DisposeSharedTexture, () => _vulkanSharedFrames[0]?.Dispose(),
                        () => _vulkanSharedFrames[1]?.Dispose(), DisposeFrameResources, DisposePipelines,
                        () => _layout?.Dispose(),
                        () => _commands?.Dispose(), () => _device?.Dispose());
                }
            }
        }
        finally
        {
            _snapshot = null;
            _snapshotSourceFrame = null;
            _commands = null;
            _layout = null;
            _device = null;
            EmulationVideoCleanupFunctions.RunAll(() => base.Dispose(), _videoProcessingPipeline.Dispose, _snapshotPipeline.Dispose, _vectorPipeline.Dispose);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Vertex(float X, float Y, float U, float V);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct VideoParameters(
        Vector4 Adjustments,
        Vector4 Processing,
        Vector4 Output,
        Vector4 CrtRaster,
        Vector4 CrtTuning,
        Vector4 CrtPhosphor,
        Vector4 CrtGeometry,
        Vector4 VectorPhosphor,
        Vector4 VectorBeam,
        Vector4 FixedDisplay,
        Vector4 FixedSpatial,
        Vector4 FixedTechnology,
        Vector4 FixedTemporal,
        Vector4 PlasmaEffect,
        Vector4 PlasmaTemporal,
        Vector4 PlasmaDisplay,
        Vector4 Restoration,
        Vector4 SegmentGeometry,
        Vector4 SegmentShape,
        Vector4 SegmentEmission,
        Vector4 SegmentOptical,
        Vector4 SegmentTemporal,
        Vector4 SegmentOptics,
        Vector4 General,
        Vector4 Restoration2,
        Vector4 Signal,
        Vector4 VfdDisplay,
        Vector4 VfdStructure,
        Vector4 LedMatrixStructure,
        Vector4 DotMatrixGeometry,
        Vector4 DotMatrixOptics,
        Vector4 EPaperInkAndColor,
        Vector4 EPaperSurface,
        Vector4 EPaperTemporal,
        Vector4 Projection,
        Vector4 ProjectionScreen);

    private static VideoParameters Parameters(EmulationVideoProcessingConfiguration configuration,
        int sourceWidth, int sourceHeight, int outputWidth, int outputHeight,
        bool hasHistory, double elapsedMilliseconds, long sequence, CrtSignal crtSignal,
        float averageLuminance, bool decodePanelOnGpu, VideoSegmentLevels? nativeSegments, EPaperRefresh refresh)
    {
        var adjustments = configuration.Adjustments;
        var fixedPixel = FixedPixelVideoShaderParameters.From(configuration, sourceWidth, sourceHeight, hasHistory, elapsedMilliseconds);
        var plasma = PlasmaVideoShaderParameters.From(configuration, hasHistory, sequence, averageLuminance);
        var vfd = VfdVideoShaderParameters.From(configuration, sourceWidth, sourceHeight);
        var ledMatrix = LedMatrixVideoShaderParameters.From(configuration, sourceWidth, sourceHeight);
        var dotMatrix = DotMatrixVideoShaderParameters.From(configuration, sourceWidth, sourceHeight);
        var segmentDisplay = SegmentDisplayVideoShaderParameters.From(configuration, hasHistory, elapsedMilliseconds, nativeSegments);
        var ePaper = EPaperVideoShaderParameters.From(configuration, sourceWidth, sourceHeight, refresh);
        var projection = ProjectionVideoParameters.From(configuration.Projection);
        var vector = VectorRasterVideoShader.Parameters(configuration, outputWidth, outputHeight, hasHistory, elapsedMilliseconds);
        return new VideoParameters(
            new Vector4(configuration.DisplayTechnology is EmulationVideoDisplayTechnology.Crt or EmulationVideoDisplayTechnology.Vector
                ? VideoBrightnessParameterFunctions.CrtBeamGain(adjustments.Brightness)
                : EmulationImageAdjustmentFunctions.BrightnessAmount(adjustments.Brightness),
                EmulationImageAdjustmentFunctions.ContrastGain(adjustments.Contrast),
                EmulationImageAdjustmentFunctions.GammaParameter(adjustments.Gamma),
                EmulationImageAdjustmentFunctions.SaturationGain(adjustments.Saturation)),
            new Vector4(EmulationImageAdjustmentFunctions.SharpnessAmount(adjustments.Sharpness), (float)configuration.Sampling, sourceWidth, sourceHeight),
            new Vector4(outputWidth, outputHeight, (float)elapsedMilliseconds, crtSignal.BeamExponent),
            crtSignal.Raster, crtSignal.Tuning, crtSignal.Phosphor, new Vector4(crtSignal.Curvature, decodePanelOnGpu ? 1f : 0f, 0f, 0f),
            vector.Phosphor, vector.Beam,
            fixedPixel.Display, fixedPixel.Spatial, fixedPixel.Technology,
            fixedPixel.Temporal, plasma.Effect, plasma.Temporal, plasma.Display,
            new Vector4(configuration.Restoration.DetailRecovery / 100f, 0f, 0f, 0f),
            segmentDisplay.Geometry, segmentDisplay.Shape, segmentDisplay.Emission,
            segmentDisplay.Optical, segmentDisplay.Temporal, segmentDisplay.Optics,
            new Vector4((float)configuration.DisplayTechnology, hasHistory ? 1f : 0f, sequence % 4096, (float)elapsedMilliseconds),
            new Vector4(0f, 0f, configuration.Restoration.Debanding / 100f, 0f),
            new Vector4((float)configuration.SignalSimulation.Connection, configuration.SignalSimulation.ConnectionIntensity / 100f, (float)configuration.SignalSimulation.Standard, configuration.SignalSimulation.StandardIntensity / 100f),
            vfd.Display, vfd.Structure,
            ledMatrix,
            dotMatrix.Geometry, dotMatrix.Optics,
            ePaper.InkAndColor, ePaper.PaperSurface, ePaper.Temporal,
            projection.Optics, projection.Screen);
    }
}
