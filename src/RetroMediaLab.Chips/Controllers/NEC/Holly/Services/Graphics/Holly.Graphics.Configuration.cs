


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
    internal static Func<bool>? GraphicsIsFrameSyncActive { get; private set; }
    internal static Action? GraphicsNotifyFrameEnd { get; private set; }

    public static void GraphicsBindFrameSynchronization(Func<bool>? isActive, Action? endFrame)
    {
        GraphicsIsFrameSyncActive = isActive;
        GraphicsNotifyFrameEnd = endFrame;
    }


    internal static PvrRenderType GraphicsRendererType { get; set; } = PvrRenderType.DirectX11;
    internal static bool GraphicsUseMipmaps { get; set; } = true;
    internal static bool GraphicsWidescreen { get; set; }
    internal static bool GraphicsSuperWidescreen { get; set; }
    public static bool GraphicsRenderToTextureBuffer { get; set; }
    public static bool GraphicsTranslucentPolygonDepthMask { get; set; }
    internal static bool GraphicsModifierVolumes { get; set; } = true;
    internal static int GraphicsTextureUpscale { get; set; } = 1;
    internal static int GraphicsMaxFilteredTextureSize { get; set; } = 256;
    public static float GraphicsExtraDepthScale { get; set; } = 1f;
    internal static bool GraphicsCustomTextures { get; set; }
    internal static string[] GraphicsTexturePaths { get; set; } = [];
    internal static string GraphicsTextureDumpPath { get; set; } = string.Empty;
    internal static bool GraphicsPreloadCustomTextures { get; set; }
    internal static bool GraphicsDumpTextures { get; set; }
    internal static bool GraphicsDumpUniqueTextures { get; set; }
    internal static bool GraphicsDumpReplacedTextures { get; set; }
    public static int GraphicsScreenStretching { get; set; } = 100;
    internal static bool GraphicsFog { get; set; } = true;
    internal static bool GraphicsRotate90 { get; set; }
    internal static bool GraphicsPerStripSorting { get; set; }
    internal static bool GraphicsDelayFrameSwapping { get; set; } = !OperatingSystem.IsMacOS();
    internal static uint[] GraphicsCrosshairColor { get; } = new uint[4];
    internal static int GraphicsCrosshairSize { get; set; } = 40;
    internal static int GraphicsSkipFrame { get; set; }
    internal static int GraphicsMaxThreads { get; set; } = 3;
    internal static int GraphicsAutoSkipFrame { get; set; }
    internal static int GraphicsRenderResolution { get; set; } = 480;
    internal static bool GraphicsIntegerScale { get; set; }
    internal static bool GraphicsLinearInterpolation { get; set; } = true;
    internal static bool GraphicsVSync { get; set; } = true;
    internal static long GraphicsPixelBufferSize { get; set; } = 512L * 1024 * 1024;
    internal static int GraphicsAnisotropicFiltering { get; set; } = 1;
    internal static int GraphicsTextureFiltering { get; set; }
    public static bool GraphicsThreadedRendering { get; set; } = true;
    public static bool GraphicsVblankPacing { get; set; }
    internal static bool GraphicsDupeFrames { get; set; }
    public static int GraphicsPerPixelLayers { get; set; } = 32;
    public static bool GraphicsNativeDepthInterpolation { get; set; }
    public static bool GraphicsEmulateFramebuffer { get; set; }
    internal static bool GraphicsFixUpscaleBleedingEdge { get; set; } = true;
    internal static bool GraphicsVideoRouting { get; set; }
    internal static bool GraphicsVideoRoutingScale { get; set; }
    internal static int GraphicsVideoRoutingVRes { get; set; } = 720;
    internal static bool GraphicsOpenGlChecks { get; set; }

    internal static bool GraphicsFastForwardMode => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.FastForward();
    internal static bool GraphicsIsArcade => GraphicsHardware.Arcade;
    internal static bool GraphicsIsNaomi2 => GraphicsHardware.GeometryEnabled;
}
