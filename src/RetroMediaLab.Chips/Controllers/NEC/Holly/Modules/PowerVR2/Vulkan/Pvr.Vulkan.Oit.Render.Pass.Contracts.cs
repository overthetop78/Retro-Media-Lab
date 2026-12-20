using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using Silk.NET.Vulkan;
using VkRenderPass = Silk.NET.Vulkan.RenderPass;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal partial class PvrVulkanOitRenderPasses : IDisposable
{
    private readonly PvrVulkanContext _context;

    internal PvrVulkanOitRenderPasses(PvrVulkanContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    internal VkRenderPass GetRenderPass(bool initial, bool last, bool loadClear = false)
    {
        int index = (initial ? 1 : 0) | (last ? 2 : 0) | (loadClear ? 4 : 0);
        _renderPasses[index] ??= MakeRenderPass(initial, last, loadClear);
        return _renderPasses[index]!.Handle;
    }

    internal void Reset()
    {
        for (int index = 0; index < _renderPasses.Length; index++)
        {
            _renderPasses[index]?.Dispose();
            _renderPasses[index] = null;
        }
    }

    public void Dispose() => Reset();

    protected PvrVulkanContext GetContext() => _context;

    protected virtual AttachmentDescription GetAttachment0Description(bool initial, bool last, bool loadClear) =>
        new(0, Format.R8G8B8A8Unorm, SampleCountFlags.Count1Bit,
            initial && loadClear ? AttachmentLoadOp.Clear : AttachmentLoadOp.Load, AttachmentStoreOp.Store,
            AttachmentLoadOp.DontCare, AttachmentStoreOp.DontCare,
            GetContext().Module.EmulateFramebuffer && initial ? ImageLayout.TransferSrcOptimal : ImageLayout.ShaderReadOnlyOptimal,
            GetContext().Module.EmulateFramebuffer && last ? ImageLayout.TransferSrcOptimal : ImageLayout.ShaderReadOnlyOptimal);

    protected virtual List<SubpassDependency> GetSubpassDependencies()
    {
        if (GetContext().Module.EmulateFramebuffer)
            return [new(2, uint.MaxValue, PipelineStageFlags.ColorAttachmentOutputBit,
                PipelineStageFlags.TransferBit | PipelineStageFlags.HostBit, AccessFlags.ColorAttachmentWriteBit,
                AccessFlags.TransferReadBit | AccessFlags.HostReadBit, DependencyFlags.ByRegionBit)];
        else
            return [new(2, uint.MaxValue, PipelineStageFlags.ColorAttachmentOutputBit, PipelineStageFlags.FragmentShaderBit,
                AccessFlags.ColorAttachmentWriteBit, AccessFlags.ShaderReadBit, DependencyFlags.ByRegionBit)];
    }

    private readonly PvrVulkanOwned<VkRenderPass>?[] _renderPasses = new PvrVulkanOwned<VkRenderPass>?[8];
}

internal sealed class PvrVulkanOitRttRenderPasses : PvrVulkanOitRenderPasses
{
    internal PvrVulkanOitRttRenderPasses(PvrVulkanContext context) : base(context) { }

    protected override AttachmentDescription GetAttachment0Description(bool initial, bool last, bool loadClear) =>
        new(0, Format.R8G8B8A8Unorm, SampleCountFlags.Count1Bit, AttachmentLoadOp.Clear, AttachmentStoreOp.Store,
            AttachmentLoadOp.DontCare, AttachmentStoreOp.DontCare, ImageLayout.Undefined,
            GetContext().Module.RenderToTextureBuffer && last ? ImageLayout.TransferSrcOptimal : ImageLayout.ShaderReadOnlyOptimal);

    protected override List<SubpassDependency> GetSubpassDependencies()
    {
        if (GetContext().Module.RenderToTextureBuffer)
            return [new(2, uint.MaxValue, PipelineStageFlags.ColorAttachmentOutputBit,
                PipelineStageFlags.TransferBit | PipelineStageFlags.HostBit, AccessFlags.ColorAttachmentWriteBit,
                AccessFlags.TransferReadBit | AccessFlags.HostReadBit)];
        else
            return [new(2, uint.MaxValue, PipelineStageFlags.ColorAttachmentOutputBit, PipelineStageFlags.FragmentShaderBit,
                AccessFlags.ColorAttachmentWriteBit, AccessFlags.ShaderReadBit)];
    }
}
