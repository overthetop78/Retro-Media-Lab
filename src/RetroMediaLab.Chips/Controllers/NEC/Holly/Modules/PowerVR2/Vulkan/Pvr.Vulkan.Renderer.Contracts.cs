using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal abstract unsafe partial class PvrVulkanRenderer : PvrRenderBackend
{
    internal override PvrTexturePalette TexturePalette => _context.TexturePalette;

    private readonly PvrVulkanContext _context;

    protected PvrVulkanRenderer(PvrVulkanContext context) : base(context.Module, context.DisplaySettings)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        ShaderManager = new PvrVulkanShaders(context);
        TextureCache = new PvrVulkanTextureCache(context);
        TexCommandPool = new PvrVulkanCommandPool(context);
        _fbCommandPool = new PvrVulkanCommandPool(context);
        Viewport = new Extent2D(640, 480);
    }

    internal override bool RenderLastFrame() => !ClearLastFrame;

    internal override bool GetLastFrame(List<byte> data, ref int width, ref int height) =>
        GetContext().GetLastFrame(data, ref width, ref height);

    protected PvrVulkanContext GetContext() => _context;

    protected virtual void Resize(int width, int height)
    {
        Viewport.Width = (uint)width;
        Viewport.Height = (uint)height;
    }

    protected readonly PvrVulkanShaders ShaderManager;
    protected PvrVulkanTexture? FogTexture;
    protected PvrVulkanTexture? PaletteTexture;
    protected readonly PvrVulkanCommandPool TexCommandPool;
    private readonly List<PvrVulkanTexture?> _framebufferTextures = [];
    private int _framebufferTexIndex;
    protected readonly PvrVulkanTextureCache TextureCache;
    protected Extent2D Viewport;
    protected CommandBuffer TexCommandBuffer;
    private PvrVulkanQuadPipeline? _quadPipeline;
    private PvrVulkanQuadDrawer? _framebufferDrawer;
    private readonly PvrVulkanCommandPool _fbCommandPool;
    protected bool FramebufferRendered;
    protected RenderContext? RendContext;
}
