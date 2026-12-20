using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;
using Silk.NET.Vulkan;
using Vortice.Direct3D11;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal interface IPvrOverlay
{
    void UpdateStyle();
    bool IsOpen { get; }
    void DrawOsd();
    nint DrawData { get; }
}

internal interface IPvrOverlayRenderer
{
    void NewFrame();
    void Shutdown();
}

internal interface IPvrDx11OverlayRenderer : IPvrOverlayRenderer
{
    void Init(ID3D11Device device, ID3D11DeviceContext deviceContext);
    void RenderDrawData(nint drawData);
}

internal interface IPvrOpenGlOverlayRenderer : IPvrOverlayRenderer
{
    void Init();
    void RenderDrawData(nint drawData);
}

internal readonly record struct PvrVulkanOverlayInitInfo(
    Instance Instance,
    PhysicalDevice PhysicalDevice,
    PvrVulkanDevice Device,
    uint QueueFamily,
    Queue Queue,
    PipelineCache PipelineCache,
    DescriptorPool DescriptorPool,
    Silk.NET.Vulkan.RenderPass RenderPass,
    uint MinImageCount,
    uint ImageCount,
    Action<Result>? CheckResult);

internal interface IPvrVulkanOverlayRenderer : IPvrOverlayRenderer
{
    bool Init(PvrVulkanOverlayInitInfo info, Func<string, nint> getProcAddress);
    void RenderDrawData(nint drawData, CommandBuffer commandBuffer);
    DescriptorSet AddTexture(Silk.NET.Vulkan.Sampler sampler, ImageView imageView, ImageLayout layout);
    void RemoveTexture(DescriptorSet descriptorSet);
}

internal sealed class PvrHostOverlay
{
    internal void Clear()
    {
        Frontend = null;
        Direct3D11 = null;
        OpenGl = null;
        Vulkan = null;
    }

    internal IPvrOverlay? Frontend { get; set; }
    internal IPvrDx11OverlayRenderer? Direct3D11 { get; set; }
    internal IPvrOpenGlOverlayRenderer? OpenGl { get; set; }
    internal IPvrVulkanOverlayRenderer? Vulkan { get; set; }
}
