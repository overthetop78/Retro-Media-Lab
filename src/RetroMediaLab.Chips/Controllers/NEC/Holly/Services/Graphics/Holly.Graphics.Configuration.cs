


namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal enum PvrRenderType
{
    OpenGL = 0,
    OpenGLOit = 3,
    Vulkan = 4,
    VulkanOit = 5,
    DirectX11 = 2,
    DirectX11Oit = 6
}

public sealed partial class Holly
{
    public void GraphicsBindFrameSynchronization(Func<bool>? isActive, Action? endFrame) =>
        _graphicsModule.BindFrameSynchronization(isActive, endFrame);

    public bool GraphicsRenderToTextureBuffer
    {
        get => _graphicsModule.RenderToTextureBuffer;
        set => _graphicsModule.RenderToTextureBuffer = value;
    }
    public bool GraphicsTranslucentPolygonDepthMask
    {
        get => _graphicsModule.TranslucentPolygonDepthMask;
        set => _graphicsModule.TranslucentPolygonDepthMask = value;
    }
    public float GraphicsExtraDepthScale
    {
        get => _graphicsModule.ExtraDepthScale;
        set => _graphicsModule.ExtraDepthScale = value;
    }
    public int GraphicsScreenStretching
    {
        get => _graphicsModule.ScreenStretching;
        set => _graphicsModule.ScreenStretching = value;
    }
    public bool GraphicsThreadedRendering
    {
        get => _graphicsModule.ThreadedRendering;
        set => _graphicsModule.ThreadedRendering = value;
    }
    public bool GraphicsVblankPacing
    {
        get => _graphicsModule.VblankPacing;
        set => _graphicsModule.VblankPacing = value;
    }
    public int GraphicsPerPixelLayers
    {
        get => _graphicsModule.PerPixelLayers;
        set => _graphicsModule.PerPixelLayers = value;
    }
    public bool GraphicsNativeDepthInterpolation
    {
        get => _graphicsModule.NativeDepthInterpolation;
        set => _graphicsModule.NativeDepthInterpolation = value;
    }
    public bool GraphicsEmulateFramebuffer
    {
        get => _graphicsModule.EmulateFramebuffer;
        set => _graphicsModule.EmulateFramebuffer = value;
    }

}
