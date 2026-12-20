using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public enum PvrFrameBackend
{
    Direct3D11,
    Direct3D11Oit,
    OpenGl = 3,
    Vulkan = 4,
    OpenGlOit = 5,
    VulkanOit = 6,
}

public readonly record struct PvrVulkanFrameOffer(nint Memory, nint Ready, nint Released, ulong AllocationSize,
    uint MemoryTypeIndex, Guid AllocationId, Guid PhysicalDeviceId, Guid DriverId, int Width, int Height)
{
    public int Slot { get; init; }
    public long Generation { get; init; }
    public Action? Consumed { get; init; }
}

public readonly record struct PvrD3D11FrameOffer(nint SharedHandle, int Width, int Height, int Slot,
    long Generation, ulong AcquireKey, Action? Acquired);

public readonly record struct PvrOpenGlFrameOffer(uint Texture, nint Fence, int Width, int Height,
    int Slot, long Generation, Func<nint, bool>? ReturnFence);

public sealed class PvrFrameOutput : IDisposable
{
    private readonly PvrGraphicsModule _module;
    private readonly PvrDisplaySettings _displaySettings = new();

    internal PvrFrameOutput(PvrGraphicsModule module) => _module = module;

    private bool _initialized;
    private PvrGraphicsContext? _graphicsContext;
    private PvrVulkanContext? _vulkanContext;
    private PvrRenderBackend? Renderer => _graphicsContext?.Renderer;

    public double VerticalRefreshRate => _module.ScanGenerator.VerticalRefreshRate;

    public void Initialize(int width, int height) => Initialize(width, height, PvrFrameBackend.Direct3D11);

    public void Initialize(int width, int height, PvrFrameBackend backend, nint window = 0,
        Func<string, nint>? getOpenGlProcAddress = null)
    {
        if (_initialized)
            throw new InvalidOperationException("The renderer is already initialized.");
        if (!Enum.IsDefined(backend))
            throw new ArgumentOutOfRangeException(nameof(backend));
        bool openGl = backend is PvrFrameBackend.OpenGl or PvrFrameBackend.OpenGlOit;
        if (window == 0 && (openGl || backend is PvrFrameBackend.Vulkan or PvrFrameBackend.VulkanOit))
            throw new ArgumentException("The selected renderer requires a host window.", nameof(window));
        if (openGl)
            ArgumentNullException.ThrowIfNull(getOpenGlProcAddress);

        bool ready = false;
        try
        {
            _displaySettings.Width = width;
            _displaySettings.Height = height;
            switch (backend)
            {
                case PvrFrameBackend.Direct3D11:
                case PvrFrameBackend.Direct3D11Oit:
                    bool oit = backend == PvrFrameBackend.Direct3D11Oit;
                    _module.RendererType = oit ? PvrRenderType.DirectX11Oit : PvrRenderType.DirectX11;
                    PvrDx11Context dxContext = PvrDx11Context.Create(_module, _displaySettings, window);
                    _graphicsContext = dxContext;
                    _graphicsContext!.Renderer = _module.Renderer.Backend = oit ? PvrDx11OitRenderer.Create(dxContext) : PvrDx11Renderer.Create(dxContext);
                    break;
                case PvrFrameBackend.OpenGl:
                case PvrFrameBackend.OpenGlOit:
                    bool glOit = backend == PvrFrameBackend.OpenGlOit;
                    _module.RendererType = glOit ? PvrRenderType.OpenGLOit : PvrRenderType.OpenGL;
                    PvrGlGraphicsContext glContext = new(_module, _displaySettings, window, 0, getOpenGlProcAddress!, static () => { }, static _ => { });
                    _graphicsContext = glContext;
                    _graphicsContext!.Renderer = _module.Renderer.Backend = glOit ? PvrGl4.CreateRenderer(glContext) : PvrGles.CreateRenderer(glContext);
                    break;
                case PvrFrameBackend.Vulkan:
                case PvrFrameBackend.VulkanOit:
                    bool vkOit = backend == PvrFrameBackend.VulkanOit;
                    _module.RendererType = vkOit ? PvrRenderType.VulkanOit : PvrRenderType.Vulkan;
                    PvrVulkanContext vkContext = _vulkanContext = PvrVulkanContext.Create(_module, _displaySettings, window, 0);
                    _graphicsContext = vkContext;
                    if (vkOit && !vkContext.HasPerPixel)
                        throw new PvrRendererException("Vulkan OIT requires fragment stores and atomic operations.");
                    _graphicsContext!.Renderer = _module.Renderer.Backend = vkOit ? PvrVulkanOitRenderer.Create(vkContext) : PvrVulkanRenderer.Create(vkContext);
                    break;
            }
            if (!_module.Renderer.Init(_graphicsContext!))
                throw new PvrRendererException($"{backend} initialization failed");
            _initialized = true;
            ready = true;
        }
        finally
        {
            if (!ready)
                ReleaseRenderer();
        }
    }

    public bool TryCopyLastFrame(List<byte> rgb, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (!_initialized)
            return false;

        var renderer = Renderer;
        try
        {
            return renderer?.GetLastFrame(rgb, ref width, ref height) == true;
        }
        finally
        {
            if (renderer is PvrVulkanRenderer)
                _vulkanContext!.Present();
        }
    }

    // The consumer borrows the DXGI handle only for this call and acquires key 0 before reading.
    public bool TryPresentSharedD3D11Frame(Func<nint, int, int, bool> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        return _initialized && Renderer is PvrDx11Renderer renderer
            && renderer.TryPresentSharedFrame(present);
    }

    // The consumer acknowledges acquisition and queues key 0 return before returning from this call.
    public bool TryPresentSharedD3D11Frame(Func<PvrD3D11FrameOffer, bool> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        return _initialized && Renderer is PvrDx11Renderer renderer
            && renderer.TryPresentSharedFrame(present);
    }

    // The consumer waits on the fence in a shared context, completes its reads, then restores the caller's context.
    public bool TryPresentSharedOpenGlFrame(Func<uint, nint, int, int, bool> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        return _initialized && Renderer is PvrOpenGlRenderer renderer
            && renderer.TryPresentSharedFrame(present);
    }

    // A successful ReturnFence transfers the shared sync to the producer before this callback returns.
    public bool TryPresentSharedOpenGlFrame(Func<PvrOpenGlFrameOffer, bool> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        return _initialized && Renderer is PvrOpenGlRenderer renderer
            && renderer.TryPresentSharedFrame(present);
    }

    // Select before rendering so acquisition and presentation use the same path.
    public void PrepareSharedVulkanPresentation(bool available)
    {
        if (_initialized && Renderer is PvrVulkanRenderer)
            _vulkanContext!.PrepareSharedPresentation(available);
    }

    // True means the consumer has queued the ready wait and will signal Released after returning ownership.
    public bool TryPresentSharedVulkanFrame(Func<PvrVulkanFrameOffer, bool> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        if (!_initialized || Renderer is not PvrVulkanRenderer)
            return false;

        var context = _vulkanContext!;
        if (!context.TryPresentSharedFrame(present))
            return false;
        context.Present();
        return true;
    }

    public byte[]? ReadVideoFrame(out int width, out int height) => ReadVideoFrame(out width, out height, null);

    // The provider owns the array; only Width * Height * sizeof(uint) bytes are written.
    public byte[]? ReadVideoFrame(out int width, out int height, Func<int, byte[]>? getDestination)
    {
        if (_initialized && Renderer is PvrDx11Renderer renderer)
            return renderer.ReadVideoFrame(out width, out height, getDestination);
        if (_initialized && Renderer is PvrOpenGlRenderer openGl)
            return openGl.ReadVideoFrame(out width, out height, getDestination);
        if (_initialized && Renderer is PvrVulkanRenderer)
        {
            var context = _vulkanContext!;
            try
            {
                return context.ReadVideoFrame(out width, out height, getDestination);
            }
            finally
            {
                context.Present();
            }
        }
        width = 0;
        height = 0;
        return null;
    }

    // True identifies the supported deferred path, including a request whose pixels are not ready yet.
    public bool TryReadQueuedVideoFrame(long requestedSequence, TimeSpan requestedTimestamp,
        out byte[]? pixels, out int width, out int height, out long sequence, out TimeSpan timestamp,
        Func<int, byte[]>? getDestination = null) =>
        ReadQueuedVideoFrame(requestedSequence, requestedTimestamp, out pixels, out width, out height,
            out sequence, out timestamp, getDestination) != PvrFrameReadbackStatus.Unsupported;

    public int PendingReadbackFrames => !_initialized ? 0 : Renderer switch
    {
        PvrOpenGlRenderer gl => gl.PendingFrameReadbacks,
        PvrDx11Renderer dx => dx.PendingFrameReadbacks,
        PvrVulkanRenderer => _vulkanContext!.PendingFrameReadbacks,
        _ => 0
    };
    public long RecoveredReadbackFrames { get; private set; }
    public int? PendingOpenGlReadbackFrames => _initialized && Renderer is PvrOpenGlRenderer gl
        ? gl.PendingFrameReadbacks : null;

    public long RejectedReadbackRequests { get; private set; }
    public long BackpressuredReadbackRequests { get; private set; }

    public PvrFrameReadbackStatus ReadQueuedVideoFrame(long requestedSequence, TimeSpan requestedTimestamp,
        out byte[]? pixels, out int width, out int height, out long sequence, out TimeSpan timestamp,
        Func<int, byte[]>? getDestination = null)
    {
        pixels = null;
        width = height = 0;
        sequence = 0;
        timestamp = default;
        if (_initialized && Renderer is PvrVulkanRenderer)
        {
            var context = _vulkanContext!;
            try
            {
                pixels = context.ReadQueuedVideoFrame(out width, out height, out sequence, out timestamp, getDestination);
                bool vkBackpressured = pixels is null && context.IsFrameReadbackQueueFull;
                if (vkBackpressured)
                    pixels = context.ReadQueuedVideoFrame(out width, out height, out sequence, out timestamp,
                        getDestination, wait: true);
                return ReadbackStatus(context.EnqueueFrameReadback(requestedSequence, requestedTimestamp), pixels, vkBackpressured);
            }
            finally { context.Present(); }
        }
        if (_initialized && Renderer is PvrOpenGlRenderer openGl && openGl.SupportsQueuedReadback)
        {
            pixels = openGl.ReadQueuedVideoFrame(out width, out height, out sequence, out timestamp, getDestination);
            bool glBackpressured = pixels is null && openGl.IsFrameReadbackQueueFull;
            if (glBackpressured)
                pixels = openGl.ReadQueuedVideoFrame(out width, out height, out sequence, out timestamp,
                    getDestination, wait: true);
            return ReadbackStatus(openGl.EnqueueFrameReadback(requestedSequence, requestedTimestamp), pixels, glBackpressured);
        }
        if (!_initialized || Renderer is not PvrDx11Renderer renderer)
            return PvrFrameReadbackStatus.Unsupported;
        pixels = renderer.ReadQueuedVideoFrame(out width, out height, out sequence, out timestamp, getDestination);
        bool backpressured = pixels is null && renderer.IsFrameReadbackQueueFull;
        if (backpressured)
            pixels = renderer.ReadQueuedVideoFrame(out width, out height, out sequence, out timestamp,
                getDestination, wait: true);
        return ReadbackStatus(renderer.EnqueueFrameReadback(requestedSequence, requestedTimestamp), pixels, backpressured);
    }

    private PvrFrameReadbackStatus ReadbackStatus(bool accepted, byte[]? pixels, bool backpressured = false)
    {
        var status = accepted ? PvrFrameReadbackStatus.RequestAccepted : PvrFrameReadbackStatus.RequestRejected;
        if (!accepted) RejectedReadbackRequests++;
        if (pixels is not null)
        {
            RecoveredReadbackFrames++;
            status |= PvrFrameReadbackStatus.FrameReady;
        }
        if (backpressured)
        {
            BackpressuredReadbackRequests++;
            status |= PvrFrameReadbackStatus.Backpressured;
        }
        return status;
    }

    public void InvalidateFrameReadbacks()
    {
        if (_initialized && Renderer is PvrDx11Renderer renderer)
            renderer.InvalidateFrameReadbacks();
        else if (_initialized && Renderer is PvrOpenGlRenderer openGl)
            openGl.InvalidateFrameReadbacks();
        else if (_initialized && Renderer is PvrVulkanRenderer)
            _vulkanContext!.InvalidateFrameReadbacks();
    }

    public void Dispose()
    {
        if (!_initialized)
            return;
        _initialized = false;
        ReleaseRenderer();
    }

    private void ReleaseRenderer()
    {
        try
        {
            _module.Renderer.Term(Renderer);
        }
        finally
        {
            try
            {
                if (_graphicsContext is { } context)
                {
                    context.Renderer = null;
                    context.Dispose();
                }
            }
            finally
            {
                _vulkanContext = null;
                _graphicsContext = null;
            }
        }
    }
}
