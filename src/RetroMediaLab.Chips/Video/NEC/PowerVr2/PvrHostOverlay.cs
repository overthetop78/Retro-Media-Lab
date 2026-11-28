using RetroMediaLab.Chips.Video.NEC.PowerVr2.Vulkan;
using Silk.NET.Vulkan;
using Vortice.Direct3D11;
using Vortice.Direct3D9;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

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

internal interface IPvrDx9OverlayRenderer : IPvrOverlayRenderer
{
    void Init(IDirect3DDevice9 device);
    void RenderDrawData(nint drawData);
    void InvalidateDeviceObjects();
    void CreateDeviceObjects();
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

internal static class PvrHostOverlay
{
    internal static IPvrOverlay? Frontend { get; set; }
    internal static IPvrDx11OverlayRenderer? Direct3D11 { get; set; }
    internal static IPvrDx9OverlayRenderer? Direct3D9 { get; set; }
    internal static IPvrOpenGlOverlayRenderer? OpenGl { get; set; }
    internal static IPvrVulkanOverlayRenderer? Vulkan { get; set; }
}
