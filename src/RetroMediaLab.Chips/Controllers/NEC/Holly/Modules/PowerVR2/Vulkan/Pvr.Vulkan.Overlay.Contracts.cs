using Silk.NET.Vulkan;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal sealed unsafe partial class PvrVulkanOverlay : IDisposable
{
    private readonly List<PvrVulkanOwned<CommandBuffer>?> _commandBuffers = [];
    private readonly PvrVulkanQuadDrawer?[] _drawers = new PvrVulkanQuadDrawer?[8];
    private PvrVulkanQuadPipeline? _pipeline;
    private PvrVulkanTexture? _crosshairTexture;
    private PvrVulkanQuadDrawer? _crosshairDrawer;
}
