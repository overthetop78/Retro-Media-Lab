using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

internal enum PvrRenderType
{
    OpenGL = 0,
    OpenGLOit = 3,
    Vulkan = 4,
    VulkanOit = 5,
    DirectX9 = 1,
    DirectX11 = 2,
    DirectX11Oit = 6
}

public static class PvrConfiguration
{
    internal static Func<bool>? IsFrameSyncActive { get; private set; }
    internal static Action? NotifyFrameEnd { get; private set; }

    public static void BindFrameSynchronization(Func<bool>? isActive, Action? endFrame)
    {
        IsFrameSyncActive = isActive;
        NotifyFrameEnd = endFrame;
    }

    internal const bool Clipping = true;

    internal static PvrRenderType RendererType { get; set; } = PvrRenderType.DirectX11;
    internal static bool UseMipmaps { get; set; } = true;
    internal static bool Widescreen { get; set; }
    internal static bool SuperWidescreen { get; set; }
    public static bool RenderToTextureBuffer { get; set; }
    public static bool TranslucentPolygonDepthMask { get; set; }
    internal static bool ModifierVolumes { get; set; } = true;
    internal static int TextureUpscale { get; set; } = 1;
    internal static int MaxFilteredTextureSize { get; set; } = 256;
    public static float ExtraDepthScale { get; set; } = 1f;
    internal static bool CustomTextures { get; set; }
    internal static string[] TexturePaths { get; set; } = [];
    internal static string TextureDumpPath { get; set; } = string.Empty;
    internal static bool PreloadCustomTextures { get; set; }
    internal static bool DumpTextures { get; set; }
    internal static bool DumpUniqueTextures { get; set; }
    internal static bool DumpReplacedTextures { get; set; }
    public static int ScreenStretching { get; set; } = 100;
    internal static bool Fog { get; set; } = true;
    internal static bool FloatVmus { get; set; }
    internal static bool Rotate90 { get; set; }
    internal static bool PerStripSorting { get; set; }
    internal static bool DelayFrameSwapping { get; set; } = !OperatingSystem.IsMacOS();
    internal static uint[] CrosshairColor { get; } = new uint[4];
    internal static int CrosshairSize { get; set; } = 40;
    internal static int SkipFrame { get; set; }
    internal static int MaxThreads { get; set; } = 3;
    internal static int AutoSkipFrame { get; set; }
    internal static int RenderResolution { get; set; } = 480;
    internal static bool IntegerScale { get; set; }
    internal static bool LinearInterpolation { get; set; } = true;
    internal static bool VSync { get; set; } = true;
    internal static long PixelBufferSize { get; set; } = 512L * 1024 * 1024;
    internal static int AnisotropicFiltering { get; set; } = 1;
    internal static int TextureFiltering { get; set; }
    public static bool ThreadedRendering { get; set; } = true;
    public static bool VblankPacing { get; set; }
    internal static bool DupeFrames { get; set; }
    public static int PerPixelLayers { get; set; } = 32;
    public static bool NativeDepthInterpolation { get; set; }
    public static bool EmulateFramebuffer { get; set; }
    internal static bool FixUpscaleBleedingEdge { get; set; } = true;
    internal static bool VideoRouting { get; set; }
    internal static bool VideoRoutingScale { get; set; }
    internal static int VideoRoutingVRes { get; set; } = 720;
    internal static bool OpenGlChecks { get; set; }

    internal static bool FastForwardMode => Sh4DreamcastRuntime.FastForwardMode;
    internal static bool IsArcade => Sh4DreamcastRuntime.Platform.IsArcade;
    internal static bool IsNaomi2 => Sh4DreamcastRuntime.Platform.IsNaomi2;
    internal static MapleDeviceType[] MapleMainDevices => MapleSettings.MainDevices;
}
